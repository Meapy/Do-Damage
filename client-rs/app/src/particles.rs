//! Particles (`objects/particles`): the sparks of projectile hits and deaths, the server's
//! effects (`ShowEffect`: heals, novas, thrown grenades, lightning...) and area attacks (`Aoe`).
//!
//! The AIR client adds each effect to the map as an object that spawns particles; here an
//! effect spawns its particles at once into one list. A particle is a small square of colour
//! with a dark outline (`TextureRedrawer.redrawSolidSquare`), standing `z` tiles above its spot.
//! Sizes are the AIR client's (`size / 100 × 5` pixels at 50 pixels a tile) and scale with the map.

use crate::sprites::Sprites;
use crate::view::Camera;
use bsk_data::{GameData, TextureData, TextureRef};
use bsk_proto::ShowEffect;
use bsk_render::{AtlasRect, Quad, Renderer, Tint};
use bsk_world::{Impact, World};
use std::borrow::Cow;
use std::f64::consts::PI;

pub(crate) mod cache;
pub(crate) mod relic;
pub(crate) mod turret;
pub(crate) mod decree;
pub(crate) mod maw;
pub(crate) mod glyph;
pub(crate) mod blades;
pub(crate) mod judgement;
pub(crate) mod ballad;
mod between;
mod flow;
mod realm;
mod ink;
pub(crate) mod soul;
mod storm;
mod summit;
mod wager;
mod wyrm;
mod tide;

#[derive(Clone, Debug)]
enum Motion {
    /// Moves by its velocity.
    Plain,
    /// Moves, shrinking as it ages (`SparkParticle`).
    Spark,
    /// Moves, leaving sparks behind (`SparkerParticle`).
    Sparker,
    /// Arcs up and down while it flies, leaving sparks; not drawn itself (`ThrowParticle`).
    Throw,
    /// Stays beside an object as it rises (`HealParticle`).
    Follow { id: i32, angle: f64, dist: f64 },
    /// Drifts along a line, swaying (`StreamParticle`).
    Stream { px: f64, py: f64, xd: f64, yd: f64, period: f64 },
    /// Speeds toward an object until it reaches it (`FlowParticle`).
    Flow { id: i32, max_dist: f64, speed: f64 },
    /// Moves, its rise changing by `acc` tiles a second each second (`ParticleGenerator`).
    Rising { acc: f64 },
    /// Spirals in on a point as it sinks (`VortexParticle`), growing to `max_size` pixels.
    Vortex { cx: f64, cy: f64, ax: f64, ay: f64, max_size: f64 },
    /// Circles a point, the circle widening to `max_rad` (`CircleParticle`); `speed` is
    /// radians a frame at 60 frames a second.
    Orbit { cx: f64, cy: f64, angle: f64, speed: f64, rad: f64, rise: f64, max_rad: f64 },
    /// A soul escaping a fallen boss (`Souls`): circles a point, drifting out by `out` and up by
    /// `rise` tiles a millisecond, fading in and out over its life; `speed` as `Orbit`'s.
    Soul { cx: f64, cy: f64, angle: f64, speed: f64, rad: f64, out: f64, rise: f64 },
    /// Thrown: moves by its velocity, falling by `g` tiles a millisecond each millisecond, and
    /// bounces where it lands.
    Ballistic { g: f64 },
    /// Circles object `id` wherever it goes, as `Soul` circles its spot; gone with the object.
    Swirl { id: i32, angle: f64, speed: f64, rad: f64, out: f64, rise: f64 },
    /// Flies to object `id` (or, with none, the spot tx, ty), turning toward it as it goes and
    /// faster, leaving sparks; gone once it's there. `speed`: tiles a millisecond.
    Seek { id: i32, tx: f64, ty: f64, speed: f64 },
}

/// A particle drawn as a picture: its frames (none for a blank one), each with its size in
/// pixels at 50 a tile and how long it shows, ms; standing on its spot, or centred on it.
#[derive(Clone, Debug)]
struct Image {
    frames: Vec<(Option<AtlasRect>, f32, f32, i32)>,
    standing: bool,
}

#[derive(Clone, Debug)]
struct Particle {
    x: f64,
    y: f64,
    z: f64,
    /// Tiles a millisecond.
    vx: f64,
    vy: f64,
    vz: f64,
    color: u32,
    /// The AIR client's size: `size / 100 × 5` pixels.
    size: f64,
    life: i32,
    left: i32,
    motion: Motion,
    image: Option<Image>,
    /// How opaque it's drawn (a pet's shot's sparks are as faint as the shot).
    alpha: f32,
    /// Times that again, whatever its motion does to `alpha`: another player's spell or shot,
    /// faded as Options, Visuals says (`Particles::muting`).
    dim: f32,
    /// On stacked floors, the height of the floor it was made on (ours then), which its own
    /// height is above.
    floor: f64,
    /// Not shown, nor moving, for this many ms more.
    delay: i32,
    /// Fades out over the second half of its life, from `opacity`.
    fade: bool,
    opacity: f32,
    /// Grows by this much a millisecond (the AIR size units).
    grow: f64,
}

impl Particle {
    fn new(x: f64, y: f64, z: f64, color: u32, size: f64, life: i32, motion: Motion) -> Self {
        Particle { x, y, z, vx: 0.0, vy: 0.0, vz: 0.0, color, size, life, left: life, motion, image: None, alpha: 1.0, dim: 1.0, floor: 0.0, delay: 0, fade: false, opacity: 1.0, grow: 0.0 }
    }

    fn with_image(mut self, image: Option<Image>) -> Self {
        self.image = image;
        self
    }

    fn moving(mut self, vx: f64, vy: f64, vz: f64) -> Self {
        (self.vx, self.vy, self.vz) = (vx, vy, vz);
        self
    }
}

/// `FlashDescription`: an object tinted toward a colour, pulsing.
#[derive(Clone, Copy, Debug)]
struct Flash {
    start: i32,
    color: u32,
    period: i32,
    repeats: i32,
}

/// A hit whose colours come from a texture, worked out when the sprites are at hand.
#[derive(Clone, Debug)]
struct Pending {
    impact: Impact,
    /// The struck object's type and size, if it was an object.
    target: Option<(u16, i32)>,
    /// How opaque its sparks are.
    alpha: f32,
}

/// Every live particle, and the effects on objects and the camera.
#[derive(Default)]
pub struct Particles {
    list: Vec<Particle>,
    pending: Vec<Pending>,
    /// Texture colours by object type (`BloodComposition`), and by projectile look.
    colors: rustc_hash::FxHashMap<u16, Vec<u32>>,
    flashes: rustc_hash::FxHashMap<i32, Flash>,
    /// `Camera.startJitter`: when the shaking started.
    jitter_since: Option<i32>,
    rng: u64,
    /// Options: particles off.
    pub disabled: bool,
    /// Options: other players' pets' effects off.
    pub hide_pets: bool,
    /// How opaque other players' shots, spells and Necromantic powers are drawn (Options,
    /// Visuals; 0 hides them).
    pub others: f32,
    /// How much fainter the particles, decals and auras being made now are (0: as they are):
    /// `1 - others` while another player's effect is made.
    pub(crate) muting: f32,
    /// Options: how pets' shots look (other players' pets' also as faint as `others`).
    pub pet_shots: crate::options::PetShots,
    /// The last heal burst (`ShowEffect` 1): when, its colour, and its particles in `list`. A
    /// pet's heal or strike sends one beside the line from the pet, so it goes with that line.
    last_burst: Option<(i32, u32, std::ops::Range<usize>)>,
    /// A hidden pet's line (when, colour): the burst that follows it is hidden too.
    pet_line: Option<(i32, u32)>,
    /// Objects' own effects (`<Effect>`), by object id.
    emitters: rustc_hash::FxHashMap<i32, Emitter>,
    /// The Conductors standing (`storm.rs`): whose, where and until when.
    conductors: Vec<(i32, f64, f64, i32)>,
    /// Strokes of lightning (`storm.rs`).
    bolts: Vec<storm::Bolt>,
    /// Nocthul's brush strokes (`ink.rs`).
    sweeps: Vec<ink::Sweep>,
    /// Ouroveth's jaws, shutting on the floor (`wyrm.rs`).
    bites: Vec<wyrm::Bite>,
    /// Mirabel's cards, dice and ball in the air (`wager.rs`).
    table: wager::Table,
    /// Caedryn's crafts and what else is drawn on the Summit (`summit.rs`).
    top: summit::Top,
    /// How dark the floor is (0 to 1): what stands on it, and what gives its own light, isn't
    /// (`Climb::darkness`).
    pub gloom: f32,
    /// Where players in a skin walked (`auras.rs` leaves footprints and trails there).
    pub trails: crate::auras::Trails,
    /// On stacked floors, our height: the floor new particles are made on.
    floor: f64,
    /// Objects thrown (`ShowEffect` 16 naming an object, the islands' barman's bottle) waiting
    /// for their art (`object_effects`): the object, from, to, flight ms and the trail's colour.
    thrown: Vec<(u16, (f64, f64), (f64, f64), i32, u32)>,
    /// Ground marks (`ShowEffect` 40): where something is about to land.
    marks: Vec<GroundMark>,
    /// The time of the last update, for the marks.
    now: i32,
    /// The Necromantic items' pictures on the ground (`relic`).
    decals: Vec<relic::Decal>,
    /// The Necromantic items' auras: particles round an object for a while (`relic`).
    auras: Vec<relic::Aura>,
    /// Effects to show later (`--effect` tests): when, and which.
    delayed: Vec<(i32, ShowEffect)>,
    /// The height and floor of the last effect's spot, for its decals.
    here: (f64, u8),
    /// The last Chaos Beam (`relic`, look 29): its object and when. The plain lightning and blast
    /// the server sends with it, for older clients, aren't drawn.
    chaos_on: Option<(i32, i32)>,
    /// The Ascendants' forcefields shown (`relic`, looks 30 and 32): their anchor and until when.
    /// The plain rings the server sends round them, for older clients, aren't drawn.
    fields: Vec<(i32, i32)>,
    /// The last ward cast (`relic`, look 33): its Father and when. The plain blast the server
    /// sends with it, for older clients, isn't drawn.
    ward_on: Option<(i32, i32)>,
    /// The last look of the Black Between's gear (`relic`, the Vial of Cascading Dusk's looks 43
    /// to 45, and `between`, 104 to 108): its user and when. The plain throw, bursts and lightning
    /// the server sends after them, for older clients, aren't drawn.
    dusk_on: Option<(i32, i32)>,
    /// The Father's wards on players, by player id (`relic`, looks 34 to 37), for the shell drawn
    /// round them (`ward.rs`).
    wards: rustc_hash::FxHashMap<i32, WardLook>,
    /// The Crucible's ground as we last knew it, for what builds and falls round us
    /// (`relic::GroundWatch`, `crucible_ground`).
    crucible: relic::GroundWatch,
    /// How far through the Duat's changed squares we are (`relic::FloorWatch`, `duat_ground`).
    duat: relic::FloorWatch,
    /// The Mechanics' turrets standing (`turret.rs`, looks 54 to 57): their plates and links.
    turrets: Vec<turret::TurretLook>,
    /// The Druids' pearls lying in their pools (`tide.rs`, looks 61 to 65).
    pools: Vec<tide::PoolLook>,
    /// The Monks' Flowing Strikes: their ways and lotuses (`flow.rs`, look 66).
    flows: Vec<flow::FlowLook>,
    /// The Kings' seals' marks on the ground and the crowns over the Condemned (`decree.rs`, looks
    /// 67 to 69).
    seals: Vec<decree::SealLook>,
    crowns: Vec<decree::Crown>,
    /// The Sharklords' Maws of the Deep: their fins and jaws (`maw.rs`, look 70).
    maws: Vec<maw::MawLook>,
    /// The Palemasters' hands on their way, and the souls they have out (`soul.rs`, look 138).
    hands: Vec<soul::HandLook>,
    rips: Vec<soul::Rip>,
    /// The Vaelith's Wings of Judgement (`judgement.rs`, looks 74 to 76): when each one's wings
    /// began to fold, and the stars where they opened.
    folds: Vec<judgement::FoldLook>,
    stars: Vec<judgement::StarMark>,
    /// The Adepts' lines of light and the glyphs they closed (`glyph.rs`, looks 125 and 126).
    lines: Vec<glyph::Line>,
    glyphs: Vec<glyph::GlyphLook>,
    /// The ground a Devil's Signature set burning.
    cinders: Vec<glyph::Cinder>,
    /// The Blademasters' arts and Thousand Cuts (`blades.rs`, looks 130 and 131), and everyone's chains.
    blades: Vec<blades::BladeLook>,
    chains: Vec<blades::Chain>,
    /// The way our own Blademaster aims and the art a cut would be now (`Game::aim_blades`).
    pub blade_aim: Option<(f64, i32)>,
    /// The Bards' songs (`ballad.rs`, looks 77 to 80): when each one's beats fall.
    songs: Vec<ballad::SongClock>,
    /// The songs' sounds to play (`ballad.rs`, made by `lute.rs`); the game plays them.
    pub cues: Vec<crate::lute::Cue>,
    /// Each Bard's streak of Perfect notes, and our own notes heard before the server judged them.
    bards: ballad::Band,
    /// The Monks' Chi as we last saw it, by player id (`chi.rs`).
    pub chi: crate::chi::ChiMemory,
    /// The Crucible's caches' charges in flight to their champions (`cache.rs`, look 59).
    shells: Vec<cache::Shell>,
    /// The realm's signature items' powers (`realm.rs`, looks 81 to 103 and 127 to 129).
    realms: Vec<realm::RealmLook>,
    /// The Black Between's gear at work (`between.rs`, looks 104 to 108).
    betweens: Vec<between::BetweenLook>,
}

/// How a player's ward has looked of late: its censer's colour, when it was raised and last
/// struck, and the percent of it left then.
#[derive(Clone, Copy, Debug)]
pub struct WardLook {
    pub color: u32,
    pub gained: i32,
    pub hit: i32,
    pub left: i32,
}

/// A circle on the ground (`ShowEffect` 40, the Black Between's telegraphs): its outline at once,
/// filling from its middle out to its edge over `ms`, when whatever is coming lands; then a
/// moment's flash.
#[derive(Clone, Copy, Debug)]
struct GroundMark {
    x: f64,
    y: f64,
    radius: f64,
    color: u32,
    start: i32,
    ms: i32,
    /// 0: a circle filling in; 1: the Mysterious One's rift opening out; 2: where a boss that
    /// teleports is about to appear; 3: a steady tint of colour, 4: a steady ring, neither filling
    /// nor flashing (the Duat's halves, auras and marks on players, which older clients draw as
    /// plain circles) (pos2.y 0, 1, -1, -2 and -3); 5: a steady ring with a wedge `part` of the
    /// way round it filled, from the top clockwise (how far a mark held in the Duat has charged;
    /// pos2.y -4 less the part, which older clients draw as a ring).
    style: u8,
    /// A charge mark's part filled, 0 to 1.
    part: f64,
    /// Who it follows (pos2.y -10): Tavrex's bolt hunting a climber (style 6).
    follow: Option<i32>,
    /// The height it lies at (ours when it came) and so its floor, on stacked floors: drawn with
    /// that floor's ground, not under a raised one.
    z: f64,
    level: u8,
}

/// How long a filled mark flashes before it goes, ms.
const MARK_FLASH: i32 = 180;

/// An object's effect at work.
#[derive(Clone, Copy, Debug)]
enum Emitter {
    /// `ParticleGenerator`: seconds running, particles made.
    Custom { total: f64, made: i64 },
    /// `XMLEffect`: seconds to the next particle.
    Xml { wait: f64 },
    /// `FountainEffect`, `VentEffect`, `VortexEffect`, `SkyBeamEffect`: a particle every
    /// `period` seconds; seconds to the next, and (sky beam) the radius they fall in.
    Steady { wait: f64, period: f64, radius: f64 },
    /// One-off effects (`CircleEffect`, `ExplosionComplexEffect`), already given off.
    Done,
}

/// How far from us objects' effects run, tiles.
const EFFECT_RANGE: f64 = 22.0;

/// An Empowered monster's glow (GLOW_ENEMY_COLOR, the server's Empowered.GlowCalm and
/// GlowEnraged): a realm event that came Empowered has no Souls effect of its own in its XML,
/// so the souls swirling round it are drawn from its glow.
pub const EMPOWERED_GLOWS: [u32; 2] = [0x9B5CFF, 0xFF4FD8];

/// The souls round an Empowered monster of `scale` times a normal size (its SIZE stat / 100):
/// the Elder forms' Souls (Resurrection.xml), wider for a bigger one, pinker when it rages.
pub fn empowered_souls(scale: f64, enraged: bool) -> bsk_data::EffectProps {
    let scale = scale.clamp(0.5, 4.0);
    bsk_data::EffectProps {
        id: "Souls".into(),
        particle: String::new(),
        cooldown: 0.0,
        color: if enraged { 0xFF8FE6 } else { 0x7DFFCF },
        color2: if enraged { 0x9B5CFF } else { 0x148C5E },
        rate: 6.0 + 4.0 * scale,
        speed: 0.05,
        speed_variance: 0.5,
        spread: 0.0,
        life: 1.8,
        life_variance: 0.45,
        size: 5,
        friction: 0.0,
        rise: 0.6,
        rise_variance: 0.0,
        rise_acc: 0.0,
        range_x: 0,
        range_y: 0,
        z_offset: 0.3,
        min_radius: 0.5 * scale,
        max_radius: 1.8 * scale,
        amount: 1,
        bitmap: None,
    }
}

/// At most this many particles at once, so a busy fight stays smooth.
const MAX_PARTICLES: usize = 6000;

impl Particles {
    /// A random number in [0, 1).
    fn random(&mut self) -> f64 {
        if self.rng == 0 {
            self.rng = 0x9E37_79B9_7F4A_7C15;
        }
        self.rng ^= self.rng << 13;
        self.rng ^= self.rng >> 7;
        self.rng ^= self.rng << 17;
        (self.rng >> 11) as f64 / (1u64 << 53) as f64
    }

    /// `RandomUtil.plusMinus`.
    fn pm(&mut self, range: f64) -> f64 {
        self.random() * range * 2.0 - range
    }

    fn add(&mut self, mut p: Particle) {
        p.dim *= 1.0 - self.muting;
        if !self.disabled && self.list.len() < MAX_PARTICLES && p.dim > 0.0 {
            p.floor = self.floor;
            self.list.push(p);
        }
    }

    /// How player `id`'s ward has looked of late (`relic`, looks 34 to 37).
    pub fn ward_look(&self, id: i32) -> Option<WardLook> {
        self.wards.get(&id).copied()
    }

    /// A new world: nothing carries over.
    pub fn clear(&mut self) {
        self.marks.clear();
        self.conductors.clear();
        self.hands.clear();
        self.rips.clear();
        self.bolts.clear();
        self.sweeps.clear();
        self.bites.clear();
        self.table_clear();
        self.top_clear();
        self.decals.clear();
        self.auras.clear();
        self.delayed.clear();
        self.list.clear();
        self.pending.clear();
        self.flashes.clear();
        self.emitters.clear();
        self.fields.clear();
        self.wards.clear();
        self.turrets.clear();
        self.pools.clear();
        self.flows.clear();
        self.seals.clear();
        self.crowns.clear();
        self.maws.clear();
        self.folds.clear();
        self.songs.clear();
        self.cues.clear();
        self.stars.clear();
        self.lines.clear();
        self.glyphs.clear();
        self.cinders.clear();
        self.blades.clear();
        self.chains.clear();
        self.blade_aim = None;
        self.shells.clear();
        self.realms.clear();
        self.betweens.clear();
        self.ward_on = None;
        self.dusk_on = None;
        self.jitter_since = None;
    }

    /// `SparkerParticle`s from `start` to `end`.
    fn sparker(&mut self, start: (f64, f64), end: (f64, f64), color: u32, size: f64, life: i32) {
        let life = life.max(1);
        let (vx, vy) = ((end.0 - start.0) / life as f64, (end.1 - start.1) / life as f64);
        self.add(Particle::new(start.0, start.1, 0.0, color, size, life, Motion::Sparker).moving(vx, vy, 0.0));
    }

    #[allow(clippy::too_many_arguments)]
    /// `SparkParticle`: drifting `dx`, `dy` tiles a second, shrinking.
    fn spark(&mut self, x: f64, y: f64, z: f64, color: u32, size: f64, life: i32, dx: f64, dy: f64) {
        self.add(Particle::new(x, y, z, color, size, life, Motion::Spark).moving(dx / 1000.0, dy / 1000.0, 0.0));
    }

    /// `AOEEffect` (and `NovaEffect`): sparkers out to the edge of a circle.
    fn nova(&mut self, x: f64, y: f64, radius: f64, color: u32, size: f64) {
        let n = (4.0 + radius * 2.0) as i32;
        for i in 0..n {
            let a = i as f64 * 2.0 * PI / n as f64;
            self.sparker((x, y), (x + radius * a.cos(), y + radius * a.sin()), color, size, 200);
        }
    }

    /// `Aoe`: the blast of an area attack.
    pub fn aoe(&mut self, x: f64, y: f64, radius: f64, color: u32) {
        self.nova(x, y, radius, color & 0xFF_FFFF, 200.0);
    }

    /// Projectiles struck something (the world's `impacts`): sparks once the colours are known.
    pub fn impacts(&mut self, world: &mut World) {
        self.floor = world.my_z();
        for impact in std::mem::take(&mut world.impacts) {
            // (a soul's are its body's)
            let target = impact.target.and_then(|id| world.objects.get(&id)).map(|o| world.soul_body(o).unwrap_or(o)).map(|o| (o.object_type, o.stat_int(2).unwrap_or(100)));
            if impact.target.is_some() && target.is_none() {
                continue;
            }
            let alpha = match impact.pet_owner {
                Some(owner) if Some(owner) == world.me => self.pet_shots.look(true).1,
                Some(_) => self.pet_shots.look(false).1 * self.others,
                None if impact.others => self.others,
                None => 1.0,
            };
            if alpha > 0.0 {
                self.pending.push(Pending { impact, target, alpha });
            }
        }
    }

    /// `Damage` from the server for someone else's hit: an explosion of the target's colours.
    pub fn damaged(&mut self, world: &World, target_id: i32, kill: bool) {
        let Some(o) = world.objects.get(&target_id) else { return };
        let impact = Impact { x: o.x, y: o.y, target: Some(target_id), kill, look: String::new(), angle: 0.0, speed: 0, pet_owner: None, others: false };
        let o = world.soul_body(o).unwrap_or(o);
        self.pending.push(Pending { impact, target: Some((o.object_type, o.stat_int(2).unwrap_or(100))), alpha: 1.0 });
    }

    /// Turn the hits waiting for their colours into sparks (`HitEffect`, `ExplosionEffect`).
    pub fn realize(&mut self, sprites: &Sprites, data: &GameData) {
        for Pending { impact, target, alpha } in std::mem::take(&mut self.pending) {
            let (colors, size, count) = match target {
                Some((t, size)) => (self.blood(sprites, data, t), size as f64, if impact.kill { 30 } else { 10 }),
                None => {
                    let Some(&t) = data.object_ids.get(&impact.look) else { continue };
                    (self.texture_colors(sprites, data, t), 100.0, 3)
                }
            };
            if colors.is_empty() {
                continue;
            }
            let explode = impact.kill || impact.speed == 0;
            for _ in 0..count {
                let color = colors[(self.random() * colors.len() as f64) as usize % colors.len()];
                let life = 200 + (self.random() * 100.0) as i32;
                let (vx, vy) = if explode {
                    (self.random() - 0.5, self.random() - 0.5)
                } else {
                    // Back the way the projectile came (`HitEffect`).
                    let s = impact.speed as f64 / 600.0;
                    (s * (impact.angle + PI).cos() + (self.random() - 0.5) * 0.4, s * (impact.angle + PI).sin() + (self.random() - 0.5) * 0.4)
                };
                let mut p = Particle::new(impact.x, impact.y, 0.5, color, size, life, Motion::Plain).moving(vx * 0.008, vy * 0.008, 0.0);
                p.alpha = alpha;
                self.add(p);
            }
        }
    }

    /// `BloodComposition.getBloodComposition`: the texture's colours, some swapped for blood.
    fn blood(&mut self, sprites: &Sprites, data: &GameData, object_type: u16) -> Vec<u32> {
        let colors = self.texture_colors(sprites, data, object_type);
        let Some(d) = data.objects.get(&object_type) else { return colors };
        let prob: f64 = d.xml.text_of("BloodProb").and_then(|p| p.trim().parse().ok()).unwrap_or(0.0);
        if prob <= 0.0 {
            return colors;
        }
        let blood = d.xml.text_of("BloodColor").map_or(0xFF0000, |c| bsk_data::xml::as3_int(c) as u32) & 0xFF_FFFF;
        (0..colors.len()).map(|i| if self.random() < prob { blood } else { colors[i] }).collect()
    }

    /// Every opaque pixel's colour in an object's texture (`BloodComposition.getColors`).
    fn texture_colors(&mut self, sprites: &Sprites, data: &GameData, object_type: u16) -> Vec<u32> {
        if let Some(c) = self.colors.get(&object_type) {
            return c.clone();
        }
        let colors = data.objects.get(&object_type).map_or_else(Vec::new, |d| pixels(sprites, &d.texture));
        self.colors.insert(object_type, colors.clone());
        colors
    }

    /// `GameServerConnection.onShowEffect`.
    pub fn show_effect(&mut self, e: &ShowEffect, world: &World, now: i32) {
        self.floor = world.my_z();
        let color = e.color & 0xFF_FFFF;
        let at = |id: i32| world.objects.get(&id).map(|o| (o.x, o.y));
        let (p1, p2) = ((e.pos1.x as f64, e.pos1.y as f64), (e.pos2.x as f64, e.pos2.y as f64));
        let go = at(e.target_object_id);
        // Other players' pets' effects (Doomed pets: PetHeal, PetStrike): the line from the pet,
        // and the burst on whoever it healed or hit, sent with it.
        if self.hide_pets {
            if e.effect_type == 7 && world.is_others_pet(e.target_object_id) {
                if let Some((_, _, range)) = self.last_burst.take().filter(|b| b.0 == now && b.1 == color) {
                    if range.end <= self.list.len() {
                        self.list.drain(range);
                    }
                }
                self.pet_line = Some((now, color));
                return;
            }
            // the burst after it: a strike's on whoever it hit, a nova's (PetNova) round its target
            if (e.effect_type == 1 || e.effect_type == 5) && self.pet_line.take() == Some((now, color)) {
                return;
            }
        }
        if matches!(e.effect_type, 5 | 11) && self.chaos_on.is_some_and(|(id, at)| id == e.target_object_id && (0..500).contains(&(now - at))) {
            return;
        }
        if e.effect_type == 5 && self.ward_on.is_some_and(|(id, at)| id == e.target_object_id && (0..500).contains(&(now - at))) {
            return;
        }
        if matches!(e.effect_type, 4 | 8 | 11) && self.dusk_on.is_some_and(|(id, at)| id == e.target_object_id && (0..500).contains(&(now - at))) {
            return;
        }
        if e.effect_type == 10 {
            self.fields.retain(|f| now < f.1);
            if self.fields.iter().any(|f| f.0 == e.target_object_id) {
                return;
            }
        }
        match e.effect_type {
            // HealEffect: ten rising squares around the object.
            1 => {
                let Some(_) = go else { return };
                let start = self.list.len();
                for i in 0..10 {
                    let angle = 2.0 * PI * i as f64 / 10.0;
                    let size = (3 + (self.random() * 5.0) as i32) as f64 * 20.0;
                    let dist = 0.3 + 0.4 * self.random();
                    let (z, vz) = (self.random() * 0.3, 0.1 + self.random() * 0.1);
                    let motion = Motion::Follow { id: e.target_object_id, angle, dist };
                    self.add(Particle::new(0.0, 0.0, z, color, size, 1000, motion).moving(0.0, 0.0, vz * 0.008));
                }
                self.last_burst = Some((now, color, start..self.list.len()));
            }
            // TeleportEffect: blue squares rising where it happened.
            2 => {
                for _ in 0..20 {
                    let (angle, dist) = (2.0 * PI * self.random(), 0.7 * self.random());
                    let life = 500 + (1000.0 * self.random()) as i32;
                    let p = Particle::new(p1.0 + dist * angle.cos(), p1.1 + dist * angle.sin(), 0.0, 0x0000FF, 50.0, life, Motion::Plain);
                    self.add(p.moving(0.0, 0.0, 0.1 * 0.008));
                }
            }
            // StreamEffect: squares drifting from pos1 to pos2.
            3 => {
                for _ in 0..5 {
                    let size = (3 + (self.random() * 5.0) as i32) as f64 * 20.0;
                    let life = 1500 + (self.random() * 3000.0) as i32;
                    let (dx, dy) = ((p2.0 - p1.0) / life as f64, (p2.1 - p1.1) / life as f64);
                    let speed = (dx * dx + dy * dy).sqrt().max(1e-9);
                    let motion = Motion::Stream { px: p1.0, py: p1.1, xd: dy / speed * 0.25, yd: -dx / speed * 0.25, period: 0.25 + self.random() * 0.5 };
                    self.add(Particle::new(p1.0, p1.1, 1.85, color, size, life, motion).moving(dx, dy, 0.0));
                }
            }
            // ThrowEffect: a grenade's arc from the thrower to where it lands.
            4 => {
                let start = go.unwrap_or(p2);
                let life = if e.duration == 0 { 1500 } else { e.duration * 1000 };
                let (vx, vy) = ((p1.0 - start.0) / life as f64, (p1.1 - start.1) / life as f64);
                self.add(Particle::new(start.0, start.1, 0.0, color, 0.0, life, Motion::Throw).moving(vx, vy, 0.0));
            }
            // NovaEffect: radius in pos1.x.
            5 => {
                if let Some((x, y)) = go {
                    self.nova(x, y, p1.0, color, 10.0);
                }
            }
            // PoisonEffect: sparks bursting off the object.
            6 => {
                if let Some((x, y)) = go {
                    for _ in 0..10 {
                        let (dx, dy) = (self.pm(4.0), self.pm(4.0));
                        self.spark(x, y, 0.75, color, 100.0, 400, dx, dy);
                    }
                }
            }
            // LineEffect: sparks along the line from the object to pos1.
            7 => {
                if let Some((x, y)) = go {
                    for i in 0..30 {
                        let t = i as f64 / 30.0;
                        let (dx, dy) = (self.pm(1.0), self.pm(1.0));
                        self.spark(x + (p1.0 - x) * t, y + (p1.1 - y) * t, 0.5, color, 100.0, 700, dx, dy);
                    }
                }
            }
            // BurstEffect: from pos1 out to the circle through pos2.
            8 => {
                if go.is_some() {
                    let r = (p2.0 - p1.0).hypot(p2.1 - p1.1);
                    for i in 0..24 {
                        let a = i as f64 * 2.0 * PI / 24.0;
                        let life = 100 + (self.random() * 200.0) as i32;
                        self.sparker(p1, (p1.0 + r * a.cos(), p1.1 + r * a.sin()), color, 100.0, life);
                    }
                }
            }
            // FlowEffect: squares speeding from pos1 to the object.
            9 => {
                if let Some((x, y)) = go {
                    for _ in 0..5 {
                        let size = (3 + (self.random() * 5.0) as i32) as f64 * 20.0;
                        let max_dist = (x - p1.0).hypot(y - p1.1);
                        let motion = Motion::Flow { id: e.target_object_id, max_dist, speed: self.random() * 5.0 };
                        self.add(Particle::new(p1.0, p1.1, 0.5, color, size, 10_000, motion));
                    }
                }
            }
            // RingEffect: a thin ring of radius pos1.x.
            10 => {
                if let Some((x, y)) = go {
                    let r = p1.0;
                    for i in 0..12 {
                        let a = i as f64 * 2.0 * PI / 12.0;
                        let (c, s) = (a.cos(), a.sin());
                        self.sparker((x + r * 0.9 * c, y + r * 0.9 * s), (x + r * c, y + r * s), color, 0.0, 200);
                    }
                }
            }
            // LightningEffect: a jagged line of sparks to pos1, pos2.x their size.
            11 => {
                if let Some((x, y)) = go {
                    let dist = (p1.0 - x).hypot(p1.1 - y);
                    let n = ((dist * 3.0) as i32).max(1);
                    for i in 0..n {
                        let t = i as f64 / n as f64;
                        let k = i.min(n - i) as f64;
                        let (jx, jy) = (self.pm(dist / 200.0 * k), self.pm(dist / 200.0 * k));
                        let life = (1000.0 - t * 900.0) as i32;
                        self.spark(x + (p1.0 - x) * t + jx, y + (p1.1 - y) * t + jy, 0.5, color, p2.0, life, 0.0, 0.0);
                    }
                }
            }
            // CollapseEffect: from the circle through pos2 into pos1.
            12 => {
                if go.is_some() {
                    let r = (p2.0 - p1.0).hypot(p2.1 - p1.1);
                    for i in 0..24 {
                        let a = i as f64 * 2.0 * PI / 24.0;
                        self.sparker((p1.0 + r * a.cos(), p1.1 + r * a.sin()), p1, color, 300.0, 200);
                    }
                }
            }
            // ConeBlastEffect: a 60° fan toward pos1, radius pos2.x.
            13 => {
                if let Some((x, y)) = go {
                    let aim = (p1.1 - y).atan2(p1.0 - x);
                    let arc = PI / 3.0;
                    for i in 0..7 {
                        let a = aim - arc / 2.0 + i as f64 * arc / 7.0;
                        self.sparker((x, y), (x + p2.0 * a.cos(), y + p2.0 * a.sin()), color, 200.0, 100);
                    }
                }
            }
            // The camera shakes for a moment (`Camera.startJitter`, which shook for good).
            14 => {
                self.jitter_since = Some(now);
            }
            // FlashDescription: period pos1.x seconds, pos1.y times.
            15 if go.is_some() => {
                let flash = Flash { start: now, color, period: ((p1.0 * 1000.0) as i32).max(1), repeats: p1.1 as i32 };
                self.flashes.insert(e.target_object_id, flash);
            }
            // ThrowProjectileEffect: an object thrown in an arc; drawn as a throw, or as the object
            // itself tumbling over (with its art, in `object_effects`) when one is named
            16 => {
                let life = if e.duration > 0 { e.duration } else { 1000 };
                if e.object_type != 0 {
                    self.thrown.push((e.object_type, p2, p1, life, if color == 0 { 0xFFFFFF } else { color }));
                    return;
                }
                let (vx, vy) = ((p1.0 - p2.0) / life as f64, (p1.1 - p2.1) / life as f64);
                self.add(Particle::new(p2.0, p2.1, 0.0, 0xFFFFFF, 0.0, life, Motion::Throw).moving(vx, vy, 0.0));
            }
            // GroundMark: a circle at pos1, radius pos2.x, filling over `duration` ms; pos2.y its
            // style (negative for a boss's arrival, which clients before it drew as a plain mark)
            40 => {
                let radius = (p2.0).clamp(0.2, 20.0);
                let style = if p2.1 >= 0.5 {
                    1
                } else if p2.1 <= -9.5 {
                    6
                } else if p2.1 <= -3.5 {
                    5
                } else if p2.1 <= -2.5 {
                    4
                } else if p2.1 <= -1.5 {
                    3
                } else if p2.1 <= -0.5 {
                    2
                } else {
                    0
                };
                let z = world.my_z();
                let level = world.levels.as_ref().map_or(0, |l| ((z + 0.01) / l.height).floor().max(0.0) as u8);
                let part = if style == 5 { (-p2.1 - 4.0).clamp(0.0, 1.0) } else { 0.0 };
                self.marks.push(GroundMark { x: p1.0, y: p1.1, radius, color, start: now, ms: e.duration.clamp(1, 20_000), style, part, follow: (style == 6).then_some(e.target_object_id), z, level });
            }
            // a Necromantic item's power at work (`relic`)
            41 => self.relic(e, world, now),
            // InspireEffect: the object flashes gold.
            17 if go.is_some() => {
                let flash = Flash { start: now, color, period: ((p2.0 * 1000.0) as i32).max(1), repeats: (p2.1 as i32).max(1) };
                self.flashes.insert(e.target_object_id, flash);
            }
            _ => {}
        }
    }

    /// `--effect <type>` (tests): show that effect on us (0: an area attack beside us; 101 to 138
    /// the Necromantic items' looks, `relic::look`; 140 to 148 the Ascendant's forcefields by tier;
    /// 2xx look xx too, for the looks from 39 on).
    pub fn test_effect(&mut self, effect_type: u16, world: &World, now: i32) {
        if effect_type >= 200 {
            self.test_relic((effect_type - 200).min(255) as u8, world, now);
            return;
        }
        let effect_type = effect_type as u8;
        if (140..=148).contains(&effect_type) {
            self.test_field(effect_type - 140, world, now);
            return;
        }
        if effect_type > 100 {
            self.test_relic(effect_type - 100, world, now);
            return;
        }
        let Some(me) = world.player() else { return };
        let (x, y) = (me.x as f32, me.y as f32);
        if effect_type == 0 {
            self.aoe(me.x + 2.0, me.y, 2.0, 0xFF0000);
            return;
        }
        let e = ShowEffect {
            effect_type,
            target_object_id: me.id,
            pos1: bsk_proto::WorldPos { x: x + 3.0, y: y - 2.0 },
            pos2: bsk_proto::WorldPos { x: if matches!(effect_type, 11 | 13) { 3.0 } else { x + 1.5 }, y },
            color: 0xFF40C0FF,
            duration: 0,
            object_type: 0,
            source_id: None,
        };
        let e = match effect_type {
            5 | 10 => ShowEffect { pos1: bsk_proto::WorldPos { x: 3.0, y: 0.0 }, ..e },
            8 | 12 => ShowEffect { pos1: bsk_proto::WorldPos { x, y }, pos2: bsk_proto::WorldPos { x: x + 2.5, y }, ..e },
            15 => ShowEffect { pos1: bsk_proto::WorldPos { x: 0.5, y: 4.0 }, ..e },
            // a boss's arrival mark (style -1), filling over 1.2 s
            40 => ShowEffect { pos2: bsk_proto::WorldPos { x: 1.2, y: -1.0 }, duration: 1200, color: 0xFFB040FF, ..e },
            _ => e,
        };
        self.show_effect(&e, world, now);
    }

    /// Move every particle `dt` ms on; drop the finished ones.
    pub fn update(&mut self, world: &World, now: i32, dt: i32) {
        self.floor = world.my_z();
        self.now = now;
        self.marks.retain(|m| now - m.start < m.ms + if m.style >= 3 { 0 } else { MARK_FLASH });
        for m in &mut self.marks {
            if let Some(o) = m.follow.and_then(|id| world.objects.get(&id)) {
                (m.x, m.y) = (o.x, o.y);
            }
        }
        self.conductor_auras(now, dt);
        self.bolts.retain(|b| now < b.start + b.ms);
        self.sweeps.retain(|s| !s.over(now));
        self.bites.retain(|b| !b.over(now));
        self.table_update(world, now);
        self.top_update(world, now);
        for (_, e) in self.delayed.extract_if(.., |(at, _)| *at <= now).collect::<Vec<_>>() {
            self.relic(&e, world, now);
        }
        self.relic_update(world, now);
        self.turret_update(world, now, dt);
        self.tide_update(world, now);
        self.flow_update(now);
        self.realm_update(world, now);
        self.decree_update(now);
        self.maw_update(now);
        self.soul_update(world, now);
        self.between_update(world, now);
        self.judgement_update(now);
        self.glyph_update(world, now);
        self.blades_update(world, now);
        self.ballad_update(world, now);
        self.cache_update(world, now);
        // the steps of everyone in a skin (only the Realm Pass's leave marks, `auras.rs`), and of
        // pets whose effect leaves a trail (`petfx.rs`)
        for obj in world.objects.values() {
            let pet_trail = || obj.stat_int(bsk_proto::stat::PET_FX).is_some_and(|fx| (0..=255).contains(&fx) && crate::petfx::trails(fx as u8));
            if obj.stat_int(76).unwrap_or(0) != 0 || pet_trail() {
                self.trails.walk(obj.id, obj.x, obj.y, now);
            }
            // a Monk's Chi, for its orbs' flashes as it's built and spent (`chi.rs`)
            if let Some(chi) = obj.stat_int(bsk_proto::stat::CHI) {
                self.chi.see(obj.id, chi, now);
            }
        }
        self.chi.prune(now);
        self.trails.prune(now);
        let dt = dt.max(0);
        let mut spawned = Vec::new();
        let mut list = std::mem::take(&mut self.list);
        list.retain_mut(|p| {
            if p.delay > 0 {
                p.delay -= dt;
                return true;
            }
            p.left -= dt;
            if p.left <= 0 {
                return false;
            }
            let d = dt as f64;
            if p.fade {
                p.alpha = p.opacity * (2.0 * p.left as f64 / p.life as f64).min(1.0) as f32;
            }
            p.size = (p.size + p.grow * d).max(0.0);
            match p.motion {
                Motion::Plain | Motion::Spark => {
                    p.x += p.vx * d;
                    p.y += p.vy * d;
                    p.z += p.vz * d;
                }
                Motion::Rising { acc } => {
                    p.vz += acc / 1000.0 * d / 1000.0;
                    p.x += p.vx * d;
                    p.y += p.vy * d;
                    p.z += p.vz * d;
                }
                Motion::Vortex { cx, cy, ax, ay, max_size } => {
                    let to = (cx - p.x).atan2(cy - p.y);
                    p.x += (to.sin() * 4.0 + ax) * d * 0.0006;
                    p.y += (to.cos() * 4.0 + ay) * d * 0.0006;
                    p.z -= 0.5 * d * 0.0006;
                    // Its size grows in pixels; the AIR units are 20 a pixel.
                    p.size = (p.size + d * 0.01 * 20.0).min(max_size * 20.0);
                    if p.z <= 0.0 {
                        return false;
                    }
                }
                Motion::Orbit { cx, cy, ref mut angle, speed, ref mut rad, rise, max_rad } => {
                    p.x = cx + *rad * angle.cos();
                    p.y = cy + *rad * angle.sin();
                    *angle += speed * d / (1000.0 / 60.0);
                    *rad = (*rad + rise * d / 1000.0).min(max_rad);
                }
                Motion::Soul { cx, cy, ref mut angle, speed, ref mut rad, out, rise } => {
                    *angle += speed * d / (1000.0 / 60.0);
                    *rad += out * d;
                    p.x = cx + *rad * angle.cos();
                    p.y = cy + *rad * angle.sin();
                    p.z += rise * d;
                    let age = 1.0 - p.left as f64 / p.life as f64;
                    p.alpha = ((age * PI).sin() * 1.3).min(1.0) as f32;
                }
                Motion::Sparker => {
                    p.x += p.vx * d;
                    p.y += p.vy * d;
                    p.z = (p.z + p.vz * d).max(0.0);
                    spawned.push((p.x, p.y, p.z, p.color, 100.0 * (p.z + 1.0), 600));
                }
                Motion::Ballistic { g } => {
                    p.vz -= g * d;
                    p.x += p.vx * d;
                    p.y += p.vy * d;
                    p.z += p.vz * d;
                    if p.z <= 0.0 {
                        p.z = 0.0;
                        if p.vz < 0.0 {
                            p.vz = -p.vz * 0.3;
                            p.vx *= 0.5;
                            p.vy *= 0.5;
                        }
                    }
                }
                Motion::Swirl { id, ref mut angle, speed, ref mut rad, out, rise } => {
                    let Some(o) = world.objects.get(&id) else { return false };
                    *angle += speed * d / (1000.0 / 60.0);
                    *rad = (*rad + out * d).max(0.0);
                    p.x = o.x + *rad * angle.cos();
                    p.y = o.y + *rad * angle.sin();
                    p.z = (p.z + rise * d).max(0.0);
                    let age = 1.0 - p.left as f64 / p.life as f64;
                    p.alpha = ((age * PI).sin() * 1.4).min(1.0) as f32;
                }
                Motion::Seek { id, ref mut tx, ref mut ty, ref mut speed } => {
                    if let Some(o) = world.objects.get(&id) {
                        (*tx, *ty) = (o.x, o.y);
                    }
                    let (dx, dy) = (*tx - p.x, *ty - p.y);
                    let dist = dx.hypot(dy);
                    if dist < 0.3 {
                        return false;
                    }
                    *speed += 0.000_02 * d;
                    let k = (0.006 * d).min(1.0);
                    p.vx += (dx / dist * *speed - p.vx) * k;
                    p.vy += (dy / dist * *speed - p.vy) * k;
                    p.vz += ((0.6 - p.z) * 0.004 - p.vz) * k;
                    p.x += p.vx * d;
                    p.y += p.vy * d;
                    p.z += p.vz * d;
                    spawned.push((p.x, p.y, p.z, p.color, p.size * 0.6, 280));
                }
                Motion::Throw => {
                    p.z = (p.left as f64 / p.life as f64 * PI).sin() * 2.0;
                    p.x += p.vx * d;
                    p.y += p.vy * d;
                    spawned.push((p.x, p.y, p.z, p.color, 100.0 * (p.z + 1.0), 400));
                }
                Motion::Follow { id, angle, dist } => {
                    let Some(o) = world.objects.get(&id) else { return false };
                    p.x = o.x + dist * angle.cos();
                    p.y = o.y + dist * angle.sin();
                    p.z += p.vz * d;
                }
                Motion::Stream { ref mut px, ref mut py, xd, yd, period } => {
                    *px += p.vx * d;
                    *py += p.vy * d;
                    let f = (p.left as f64 / 1000.0 / period).sin();
                    p.x = *px + xd * f;
                    p.y = *py + yd * f;
                }
                Motion::Flow { id, ref mut max_dist, ref mut speed } => {
                    let Some(o) = world.objects.get(&id) else { return false };
                    let to = (o.x - p.x).hypot(o.y - p.y);
                    if to < 0.5 {
                        return false;
                    }
                    *speed += 8.0 * d / 1000.0;
                    *max_dist -= *speed * d / 1000.0;
                    let target = (to - *speed * d / 1000.0).min(*max_dist).max(0.0);
                    let k = target / to;
                    p.x = o.x - (o.x - p.x) * k;
                    p.y = o.y - (o.y - p.y) * k;
                }
            }
            true
        });
        self.list = list;
        for (x, y, z, color, size, life) in spawned {
            let (dx, dy) = (self.pm(1.0), self.pm(1.0));
            self.spark(x, y, z, color, size, life, dx, dy);
        }
        // In i64: a flash that repeats "forever" (a huge count) overflowed i32.
        self.flashes.retain(|_, f| now as i64 <= f.start as i64 + f.period as i64 * f.repeats as i64);
    }

    /// Objects' own effects (`ParticleEffect.fromProps`): start them for objects near us, give
    /// off what's due, and forget objects that have gone.
    pub fn object_effects(&mut self, world: &World, data: &GameData, sprites: &Sprites, dt: i32) {
        let Some(me) = world.player() else { return };
        let (mx, my) = (me.x, me.y);
        let secs = dt.max(0) as f64 / 1000.0;
        // what was thrown since, as the thrown object's own picture arcing over, leaving sparks
        for (object_type, from, to, life, color) in std::mem::take(&mut self.thrown) {
            let image = data.objects.get(&object_type).and_then(|d| match &d.texture.pick(0).main {
                bsk_data::TextureRef::Image { set, index } => still(sprites, set, *index, 5.0),
                _ => None,
            });
            let (vx, vy) = ((to.0 - from.0) / life as f64, (to.1 - from.1) / life as f64);
            let mut p = Particle::new(from.0, from.1, 0.0, color, 0.0, life, Motion::Throw).moving(vx, vy, 0.0);
            p.image = image;
            self.add(p);
        }
        self.emitters.retain(|id, _| world.objects.get(id).is_some_and(|o| (o.x - mx).hypot(o.y - my) <= EFFECT_RANGE + 4.0));
        if self.disabled {
            return;
        }
        let near: Vec<(i32, f64, f64, Cow<bsk_data::EffectProps>, f64)> = world
            .objects
            .values()
            .filter(|o| (o.x - mx).hypot(o.y - my) <= EFFECT_RANGE)
            .filter(|o| !(self.hide_pets && world.others_pet(o)))
            .filter_map(|o| {
                let d = data.objects.get(&o.object_type)?;
                if let Some(e) = d.effect.as_ref() {
                    return Some((o.id, o.x, o.y, Cow::Borrowed(e), d.z));
                }
                // an Empowered monster without souls of its own (a realm event's)
                let glow = if d.enemy { o.stat_int(115).unwrap_or(0) as u32 } else { 0 };
                EMPOWERED_GLOWS.contains(&glow).then(|| {
                    let scale = o.stat_int(2).unwrap_or(100) as f64 / 100.0;
                    (o.id, o.x, o.y, Cow::Owned(empowered_souls(scale, glow == EMPOWERED_GLOWS[1])), d.z)
                })
            })
            .collect();
        for (id, x, y, e, z) in near {
            let e: &bsk_data::EffectProps = &e;
            let state = match self.emitters.get(&id) {
                Some(s) => *s,
                None => {
                    let s = match e.id.as_str() {
                        "CustomParticles" => Emitter::Custom { total: 0.0, made: 0 },
                        "XMLEffect" => Emitter::Xml { wait: 0.0 },
                        "Fountain" | "FountainSnowy" | "Vent" | "Vortex" => Emitter::Steady { wait: 0.0, period: 0.05, radius: 0.0 },
                        "SkyBeam" => Emitter::Steady { wait: 0.0, period: 0.03, radius: e.min_radius },
                        "Souls" => Emitter::Steady { wait: 0.0, period: 1.0 / e.rate.max(0.5), radius: 0.0 },
                        _ => Emitter::Done,
                    };
                    self.emitters.insert(id, s);
                    // One-off effects go off when the object first comes near.
                    if matches!(s, Emitter::Done) {
                        self.one_off(x, y, e);
                    }
                    s
                }
            };
            match state {
                Emitter::Custom { total, made } => {
                    let total = total + secs;
                    let due = (e.rate * total) as i64 - made;
                    let image = e.bitmap.as_ref().and_then(|(set, index)| still(sprites, set, *index, e.size as f32 / 100.0 * 5.0));
                    for _ in 0..due.min(60) {
                        let life = ((e.life + e.life_variance * (2.0 * self.random() - 1.0)) * 1000.0) as i32;
                        let vx = e.speed + e.speed_variance * (2.0 * self.random() - 1.0);
                        let vy = e.speed + e.speed_variance * (2.0 * self.random() - 1.0);
                        let vz = e.rise + e.rise_variance * (2.0 * self.random() - 1.0);
                        let px = x + e.range_x as f64 * (2.0 * self.random() - 1.0);
                        let py = y + e.range_y as f64 * (2.0 * self.random() - 1.0);
                        // A square of `size` pixels: that's `size × 20` in the AIR units.
                        let p = Particle::new(px, py, z + e.z_offset, e.color & 0xFF_FFFF, e.size as f64 * 20.0, life.max(1), Motion::Rising { acc: e.rise_acc });
                        self.add(p.moving(vx / 1000.0, vy / 1000.0, vz / 1000.0).with_image(image.clone()));
                    }
                    self.emitters.insert(id, Emitter::Custom { total, made: made + due });
                }
                Emitter::Xml { wait } => {
                    let wait = wait - secs;
                    if wait >= 0.0 {
                        self.emitters.insert(id, Emitter::Xml { wait });
                        continue;
                    }
                    self.emitters.insert(id, Emitter::Xml { wait: e.cooldown });
                    let Some(desc) = data.particles.get(&e.particle) else { continue };
                    // XMLParticle: drifts half a tile a second in some direction.
                    let a = 2.0 * PI * self.random();
                    let image = self.animated(sprites, desc);
                    let life = (desc.duration * 1000.0) as i32;
                    let p = Particle::new(x, y, desc.z, 0xFFFFFF, 0.0, life.max(1), Motion::Plain);
                    self.add(p.moving(a.cos() * 0.5 / 1000.0, a.sin() * 0.5 / 1000.0, 0.0).with_image(image));
                }
                Emitter::Steady { mut wait, period, radius } => {
                    wait -= secs;
                    let mut n = 0;
                    while wait < 0.0 && n < 20 {
                        wait += period;
                        n += 1;
                        self.steady(x, y, e, radius);
                    }
                    let radius = (radius + e.rise * secs).min(e.max_radius);
                    self.emitters.insert(id, Emitter::Steady { wait: wait.max(-period), period, radius });
                }
                Emitter::Done => {}
            }
        }
    }

    /// Projectiles' trails (`<ParticleTrail>`, `Projectile.draw`): sparks of the trail's colour
    /// left behind each such shot in flight, about 50 a second (times its intensity), drifting off
    /// as they shrink. Hidden with the shots they follow (Options: others' shots, pets').
    pub fn trails(&mut self, world: &World, data: &GameData, dt: i32) {
        if self.disabled || dt <= 0 {
            return;
        }
        self.floor = world.my_z();
        let mut due = Vec::new();
        // a look's own sparks thin out when the air is full of shots
        let crowd = (150.0 / world.projectiles.len().max(1) as f64).min(1.0);
        for p in &world.projectiles {
            let Some(desc) = world.projectile_desc(p, data) else { continue };
            let look = || {
                let t = p.look.or_else(|| data.object_ids.get(&desc.object_id).copied())?;
                let trail = data.objects.get(&t)?.shot.trail?;
                Some(bsk_data::Trail { intensity: trail.intensity * crowd, ..trail })
            };
            let Some(trail) = desc.trail.or_else(look) else { continue };
            let ally = !p.damages_players && Some(p.owner_id) != world.me;
            if (ally && self.others <= 0.0) || (world.pet_shot(p, data) && (self.hide_pets || self.pet_shots == crate::options::PetShots::Hidden)) {
                continue;
            }
            due.push((p.x, p.y, p.z, trail, if ally { 1.0 - self.others } else { 0.0 }));
        }
        for (x, y, z, trail, muting) in due {
            self.muting = muting;
            let n = 50.0 * trail.intensity * dt as f64 / 1000.0;
            let n = n.floor() as usize + usize::from(self.random() < n.fract());
            for _ in 0..n.min(8) {
                let (dx, dy) = (self.pm(1.2), self.pm(1.2));
                let size = 80.0 + self.random() * 50.0;
                let (jx, jy, jz) = (self.pm(0.08), self.pm(0.08), self.pm(0.1));
                self.spark(x + jx, y + jy, z.max(0.3) + jz, trail.color, size, trail.life, dx, dy);
            }
        }
        self.muting = 0.0;
    }

    /// One particle of a steady effect.
    fn steady(&mut self, x: f64, y: f64, e: &bsk_data::EffectProps, radius: f64) {
        match e.id.as_str() {
            // FountainEffect: thrown up at 6.5 tiles a second, falling back under gravity.
            "Fountain" | "FountainSnowy" => {
                let a = 2.0 * PI * self.random();
                let color = if e.id == "FountainSnowy" { 0xFFFFFF } else { 0x4165D5 };
                let p = Particle::new(x, y, 0.75, color, 100.0, 1380, Motion::Rising { acc: -9.8 });
                self.add(p.moving(a.cos() * 0.8 / 1000.0, a.sin() * 0.8 / 1000.0, 6.5 / 1000.0));
            }
            // VentEffect: bubbles rising a tile.
            "Vent" => {
                let (a, d, r) = (self.random() * PI, self.random() * 0.4, self.random());
                let speed = (2.5 - r * 1.5).floor().max(1.0);
                let p = Particle::new(x + d * a.cos(), y + d * a.sin(), 0.0, 0x26CAFF, 75.0 + r * 50.0, (1000.0 / speed) as i32, Motion::Plain);
                self.add(p.moving(0.0, 0.0, speed / 1000.0));
            }
            // VortexEffect: from six tiles out, swirling in and down.
            "Vortex" => {
                let a = 2.0 * PI * self.random();
                let (px, py) = (x + a.cos() * 6.0, y + a.sin() * 6.0);
                let turn = (x - px).atan2(y - py) + PI / 2.0 - PI / 6.0;
                let pull = 2.5 + 0.5 * self.random();
                let max_size = 3.5 + 2.0 * self.random();
                let motion = Motion::Vortex { cx: x, cy: y, ax: turn.sin() * pull, ay: turn.cos() * pull, max_size };
                self.add(Particle::new(px, py, 1.0, e.color & 0xFF_FFFF, 0.0, 3400, motion));
            }
            // Souls (ours): wisps circling the object, a few of the second colour, drifting up and
            // out as they fade: the souls escaping a fallen boss's remains, or swirling round its
            // Empowered form. speed: radians a frame at 60 frames a second; rise: tiles a second.
            "Souls" => {
                let angle = 2.0 * PI * self.random();
                let rad = e.min_radius + self.random() * (e.max_radius - e.min_radius) * 0.5;
                let life = ((e.life + e.life_variance * (2.0 * self.random() - 1.0)) * 1000.0).max(200.0) as i32;
                let out = (e.max_radius - rad).max(0.0) * 0.6 / life as f64;
                let color = if self.random() < 0.7 { e.color } else { e.color2 };
                let size = (e.size as f64 + (self.random() * 3.0).floor()) * 20.0;
                let z = e.z_offset + self.random() * 0.5;
                let speed = e.speed * (0.7 + 0.6 * self.random());
                let motion = Motion::Soul { cx: x, cy: y, angle, speed, rad, out, rise: e.rise / 1000.0 };
                let mut p = Particle::new(x + rad * angle.cos(), y + rad * angle.sin(), z, color & 0xFF_FFFF, size, life, motion);
                p.alpha = 0.0;
                self.add(p);
            }
            // SkyBeamEffect: falling from on high within a widening circle.
            "SkyBeam" => {
                let (a, d) = (2.0 * PI * self.random(), self.random() * radius);
                let speed = (e.speed + (e.max_radius - d)).max(0.1);
                let life = (e.z_offset / speed * 1000.0) as i32;
                let p = Particle::new(x + d * a.cos(), y + d * a.sin(), e.z_offset, e.color & 0xFF_FFFF, 80.0 + self.random() * 40.0, life.max(1), Motion::Plain);
                self.add(p.moving(0.0, 0.0, -speed / 1000.0));
            }
            _ => {}
        }
    }

    /// Start a one-off effect for a newly seen object: `CircleEffect` or `ExplosionComplexEffect`.
    fn one_off(&mut self, x: f64, y: f64, e: &bsk_data::EffectProps) {
        match e.id.as_str() {
            "Circle" | "Heart" => {
                let n = e.amount.max(1);
                for i in 0..n {
                    let angle = 2.0 * PI / n as f64 * i as f64;
                    let size = 100.0 + self.random() * 20.0;
                    let z = 0.2 + self.random() * 0.2;
                    let motion = Motion::Orbit { cx: x, cy: y, angle, speed: e.speed, rad: e.min_radius, rise: e.rise, max_rad: e.max_radius };
                    self.add(Particle::new(x + e.min_radius * angle.cos(), y + e.min_radius * angle.sin(), z, e.color & 0xFF_FFFF, size, (e.life * 1000.0) as i32, motion));
                }
            }
            // SnowflakeEffect: six arms reaching out, sparking as they go.
            "Snowflake" => {
                let life = ((e.life * 1000.0) as i32).max(1);
                let r = e.min_radius + self.random() * (e.max_radius - e.min_radius);
                for i in 0..6 {
                    let a = i as f64 * 2.0 * PI / 6.0;
                    let size = e.size as f64;
                    let p = Particle::new(x, y, 0.0, e.color & 0xFF_FFFF, size, life, Motion::Sparker);
                    self.add(p.moving(r * a.cos() / life as f64, r * a.sin() / life as f64, 0.0));
                }
            }
            "ExplosionComplex" => {
                let life = ((e.life * 1000.0) as i32).max(1);
                for _ in 0..e.amount.max(1) {
                    let a = self.random() * PI * 2.0;
                    let r = e.min_radius + self.random() * (e.max_radius - e.min_radius);
                    let (vx, vy) = (r * a.cos() / life as f64, r * a.sin() / life as f64);
                    self.add(Particle::new(x, y, 0.2, e.color & 0xFF_FFFF, e.size as f64, life, Motion::Plain).moving(vx, vy, 0.0));
                }
            }
            _ => {}
        }
    }

    /// An `XMLEffect` particle's picture: one of its animations (each as likely as its
    /// `prob`), or its texture.
    fn animated(&mut self, sprites: &Sprites, desc: &bsk_data::ParticleDesc) -> Option<Image> {
        let k = desc.size as f32 / 100.0 * 5.0;
        let frame = |tex: &TextureData| -> (Option<AtlasRect>, f32, f32) {
            match &tex.pick(0).main {
                TextureRef::Image { set, index } => match (sprites.tile(set, *index), sprites.tile_src(set, *index)) {
                    (Some(r), Some(src)) => (Some(r), src.w as f32 * k, src.h as f32 * k),
                    _ => (None, 0.0, 0.0),
                },
                _ => (None, 0.0, 0.0),
            }
        };
        let pick = self.random();
        let mut acc = 0.0;
        let anim = desc.animations.iter().find(|a| {
            acc += a.prob;
            pick < acc
        });
        let frames: Vec<_> = match anim {
            Some(a) => a.frames.iter().map(|f| {
                let (r, w, h) = frame(&f.texture);
                (r, w, h, f.time.max(1))
            }).collect(),
            None => {
                let (r, w, h) = frame(&desc.texture);
                vec![(r, w, h, i32::MAX)]
            }
        };
        Some(Image { frames, standing: true })
    }

    /// The camera's shake after an Earthquake: a rumble of under a tenth of a tile, smooth rather
    /// than a new jolt each frame, within a fifth of a second, settling over `JITTER_MS`, then
    /// still. (`Camera.update` built it up to half a tile over ten seconds and never stopped it
    /// until the world changed; a quarter of a tile at random each frame was still too much.)
    /// Another Earthquake starts it again.
    pub fn jitter(&mut self, now: i32) -> (f64, f64) {
        const JITTER_MS: i32 = 1300;
        const RISE_MS: f64 = 150.0;
        let Some(since) = self.jitter_since else { return (0.0, 0.0) };
        let t = now - since;
        if t >= JITTER_MS || t < 0 {
            self.jitter_since = None;
            return (0.0, 0.0);
        }
        let t = t as f64;
        let k = if t < RISE_MS { t / RISE_MS } else { 1.0 - (t - RISE_MS) / (JITTER_MS as f64 - RISE_MS) };
        let j = 0.09 * k;
        let secs = t / 1000.0;
        (j * (secs * std::f64::consts::TAU * 11.0).sin(), j * (secs * std::f64::consts::TAU * 8.0 + 1.3).sin())
    }

    /// `FlashDescription.apply`: the tint an object wears now, if it flashes.
    pub fn flash_tint(&self, object_id: i32, now: i32) -> Option<Tint> {
        let f = self.flashes.get(&object_id)?;
        let t = (now - f.start).rem_euclid(f.period) as f32 / f.period as f32;
        let k = (t * std::f32::consts::PI).sin() * 0.5;
        let [r, g, b] = bsk_render::rgb_f32(f.color);
        Some(Tint { mul: [1.0 - k, 1.0 - k, 1.0 - k, 1.0], add: [k * r, k * g, k * b] })
    }

    /// Draw every particle: a square of colour with a dark edge.
    /// The ground marks, drawn on the ground under everything standing on it: a faint disc, the
    /// part filled so far, and the outline; a white flash once it's full.
    /// The marks on floor `level` (0 the map), after its ground.
    pub fn draw_marks(&self, cam: &Camera, renderer: &mut Renderer, level: u8) {
        const SIDES: usize = 40;
        self.draw_decals(cam, renderer, level);
        self.draw_turrets(cam, renderer, level);
        self.draw_pools(cam, renderer, level);
        self.draw_flows(cam, renderer, level);
        self.draw_seals(cam, renderer, level);
        self.draw_maws(cam, renderer, level);
        self.draw_stars(cam, renderer, level);
        self.draw_glyphs(cam, renderer, level);
        self.draw_blades_ground(cam, renderer, level);
        self.draw_realm_ground(cam, renderer, level);
        self.draw_between_ground(cam, renderer, level);
        if level == 0 {
            self.draw_top_ground(cam, renderer);
        }
        for m in self.marks.iter().filter(|m| m.level == level) {
            let t = (self.now - m.start) as f64 / m.ms as f64;
            let fill = t.clamp(0.0, 1.0);
            let flash = t >= 1.0;
            let at = |r: f64, a: f64| cam.to_screen(m.x + r * a.cos(), m.y + r * a.sin(), m.z);
            let centre = cam.to_screen(m.x, m.y, m.z);
            let disc = |renderer: &mut Renderer, r: f64, rgb: u32, alpha: f32| {
                for i in 0..SIDES {
                    let (a0, a1) = (2.0 * PI * i as f64 / SIDES as f64, 2.0 * PI * (i + 1) as f64 / SIDES as f64);
                    renderer.triangle(renderer.white(), [centre, at(r, a0), at(r, a1)], [[0.5, 0.5]; 3], Tint::color(rgb, alpha));
                }
            };
            // a bolt hunting whoever it follows: a broken ring turning on them, closing to its size
            // as it settles, four marks pointing in
            if m.style == 6 {
                let k = 1.0 + 0.8 * (1.0 - fill).powi(2);
                let turn = self.now as f64 / 260.0;
                disc(renderer, m.radius * k, m.color, 0.08 + 0.1 * fill as f32);
                for q in 0..4 {
                    let a = turn + q as f64 * PI / 2.0;
                    for i in 0..8 {
                        let (a0, a1) = (a + i as f64 * 0.13, a + (i + 1) as f64 * 0.13);
                        let (r1, r0) = (m.radius * k, m.radius * k - 0.16);
                        renderer.triangle(renderer.white(), [at(r1, a0), at(r1, a1), at(r0, a1)], [[0.5, 0.5]; 3], Tint::color(m.color, 0.95));
                        renderer.triangle(renderer.white(), [at(r1, a0), at(r0, a1), at(r0, a0)], [[0.5, 0.5]; 3], Tint::color(m.color, 0.95));
                    }
                    let b = a + 0.52;
                    renderer.triangle(renderer.white(), [at(m.radius * k - 0.2, b - 0.16), at(m.radius * k - 0.2, b + 0.16), at(m.radius * k - 0.75, b)], [[0.5, 0.5]; 3], Tint::color(0xFFFFFF, 0.9));
                }
                continue;
            }
            // the steady ones: a tint, or a ring, for as long as they last
            if m.style == 3 {
                disc(renderer, m.radius, m.color, 0.2);
                continue;
            }
            if m.style == 5 {
                // a faint disc, the wedge charged so far bright over it, and the ring
                disc(renderer, m.radius, m.color, 0.16);
                let n = (SIDES as f64 * m.part).ceil() as usize;
                for i in 0..n {
                    let a0 = -PI / 2.0 + 2.0 * PI * m.part * i as f64 / n as f64;
                    let a1 = -PI / 2.0 + 2.0 * PI * m.part * (i + 1) as f64 / n as f64;
                    renderer.triangle(renderer.white(), [centre, at(m.radius, a0), at(m.radius, a1)], [[0.5, 0.5]; 3], Tint::color(m.color, 0.6));
                }
            }
            if m.style == 4 || m.style == 5 {
                let inner = (m.radius - 0.14).max(0.0);
                for i in 0..SIDES {
                    let (a0, a1) = (2.0 * PI * i as f64 / SIDES as f64, 2.0 * PI * (i + 1) as f64 / SIDES as f64);
                    let (o0, o1, i0, i1) = (at(m.radius, a0), at(m.radius, a1), at(inner, a0), at(inner, a1));
                    let tint = Tint::color(m.color, 0.85);
                    renderer.triangle(renderer.white(), [o0, o1, i1], [[0.5, 0.5]; 3], tint);
                    renderer.triangle(renderer.white(), [o0, i1, i0], [[0.5, 0.5]; 3], tint);
                }
                continue;
            }
            if flash {
                let rgb = match m.style {
                    1 => 0xE0B0FF,
                    2 => m.color,
                    _ => 0xFFFFFF,
                };
                disc(renderer, m.radius, rgb, 0.55);
                continue;
            }
            if m.style == 1 {
                self.draw_rift(cam, renderer, m, fill);
                continue;
            }
            if m.style == 2 {
                self.draw_arrival(cam, renderer, m, fill);
                continue;
            }
            disc(renderer, m.radius, m.color, 0.14);
            if fill > 0.0 {
                disc(renderer, m.radius * fill, m.color, 0.32);
            }
            // the outline: a band a tenth of a tile wide just inside the edge
            let inner = (m.radius - 0.1).max(0.0);
            for i in 0..SIDES {
                let (a0, a1) = (2.0 * PI * i as f64 / SIDES as f64, 2.0 * PI * (i + 1) as f64 / SIDES as f64);
                let (o0, o1, i0, i1) = (at(m.radius, a0), at(m.radius, a1), at(inner, a0), at(inner, a1));
                let tint = Tint::color(m.color, 0.9);
                renderer.triangle(renderer.white(), [o0, o1, i1], [[0.5, 0.5]; 3], tint);
                renderer.triangle(renderer.white(), [o0, i1, i0], [[0.5, 0.5]; 3], tint);
            }
        }
    }

    /// Where a boss that teleports is about to appear (a mark of style 2): unlike the marks of what
    /// will land, no filling disc, but a ring of its colour on the spot, four arcs closing in on it
    /// as they turn, and a bright core growing in its middle, until it arrives and the spot flashes.
    fn draw_arrival(&self, cam: &Camera, renderer: &mut Renderer, m: &GroundMark, fill: f64) {
        const SIDES: usize = 40;
        let z = m.z;
        let at = |r: f64, a: f64| cam.to_screen(m.x + r * a.cos(), m.y + r * a.sin(), z);
        let centre = cam.to_screen(m.x, m.y, z);
        let white = renderer.white();
        let band = |renderer: &mut Renderer, r: f64, w: f64, a0: f64, a1: f64, rgb: u32, alpha: f32| {
            let (o0, o1, i0, i1) = (at(r, a0), at(r, a1), at((r - w).max(0.0), a0), at((r - w).max(0.0), a1));
            renderer.triangle(white, [o0, o1, i1], [[0.5, 0.5]; 3], Tint::color(rgb, alpha));
            renderer.triangle(white, [o0, i1, i0], [[0.5, 0.5]; 3], Tint::color(rgb, alpha));
        };
        let step = 2.0 * PI / SIDES as f64;
        // the spot: a faint disc and a thin ring
        for i in 0..SIDES {
            let (a0, a1) = (step * i as f64, step * (i + 1) as f64);
            renderer.triangle(white, [centre, at(m.radius, a0), at(m.radius, a1)], [[0.5, 0.5]; 3], Tint::color(m.color, 0.1));
            band(renderer, m.radius, 0.08, a0, a1, m.color, 0.85);
        }
        // four arcs closing in from twice as far out, turning faster as they come
        let r = m.radius * (1.0 + (1.0 - fill));
        let spin = (self.now - m.start) as f64 / 1000.0 * (1.0 + 2.5 * fill);
        let alpha = (0.45 + 0.5 * fill) as f32;
        for arc in 0..4 {
            let base = spin + arc as f64 * PI / 2.0;
            for k in 0..6 {
                let (a0, a1) = (base + k as f64 * 0.15, base + (k + 1) as f64 * 0.15);
                band(renderer, r, 0.14, a0, a1, m.color, alpha);
            }
        }
        // the core, growing until it comes
        let core = m.radius * 0.45 * fill;
        if core > 0.02 {
            for i in 0..SIDES {
                let (a0, a1) = (step * i as f64, step * (i + 1) as f64);
                renderer.triangle(white, [centre, at(core, a0), at(core, a1)], [[0.5, 0.5]; 3], Tint::color(0xFFFFFF, 0.25 + 0.35 * fill as f32));
            }
        }
    }

    /// The Mysterious One's rift opening on the ground (a mark of style 1): the void's black
    /// spreading out from him to the mark's edge, its spiral arms of dusk and dawn turning inside
    /// it, faster as it grows, stars caught in them, a ring of gold and violet at its edge, and the
    /// whole circle it will reach faintly marked from the start.
    fn draw_rift(&self, cam: &Camera, renderer: &mut Renderer, m: &GroundMark, fill: f64) {
        const SIDES: usize = 48;
        let z = m.z;
        let at = |r: f64, a: f64| cam.to_screen(m.x + r * a.cos(), m.y + r * a.sin(), z);
        let centre = cam.to_screen(m.x, m.y, z);
        let white = renderer.white();
        let tri = |renderer: &mut Renderer, pts: [[f32; 2]; 3], rgb: u32, alpha: f32| {
            renderer.triangle(white, pts, [[0.5, 0.5]; 3], Tint::color(rgb, alpha));
        };
        // where it will reach: a faint violet disc and a thin ring
        for i in 0..SIDES {
            let (a0, a1) = (2.0 * PI * i as f64 / SIDES as f64, 2.0 * PI * (i + 1) as f64 / SIDES as f64);
            tri(renderer, [centre, at(m.radius, a0), at(m.radius, a1)], 0x3A1868, 0.16);
            let (o0, o1, i0, i1) = (at(m.radius, a0), at(m.radius, a1), at(m.radius - 0.12, a0), at(m.radius - 0.12, a1));
            let rim = if i % 2 == 0 { 0xB040FF } else { 0xFFD24A };
            tri(renderer, [o0, o1, i1], rim, 0.75);
            tri(renderer, [o0, i1, i0], rim, 0.75);
        }
        // the rift so far: black, edged in light, its arms turning
        let r = (m.radius * fill.powf(0.8)).max(0.3);
        let spin = (self.now - m.start) as f64 / 1000.0 * (1.5 + 3.0 * fill);
        for i in 0..SIDES {
            let (a0, a1) = (2.0 * PI * i as f64 / SIDES as f64, 2.0 * PI * (i + 1) as f64 / SIDES as f64);
            tri(renderer, [centre, at(r, a0), at(r, a1)], 0x07051A, 0.85);
            let (o0, o1, i0, i1) = (at(r + 0.15, a0), at(r + 0.15, a1), at(r, a0), at(r, a1));
            tri(renderer, [o0, o1, i1], 0xE0B0FF, 0.8);
            tri(renderer, [o0, i1, i0], 0xE0B0FF, 0.8);
        }
        // two arms of each colour, curling in to the middle
        for arm in 0..4 {
            let colour = if arm % 2 == 0 { 0xB040FF } else { 0xFFD24A };
            let base = spin + arm as f64 * PI / 2.0;
            let steps = 16;
            for k in 0..steps {
                let (t0, t1) = (k as f64 / steps as f64, (k + 1) as f64 / steps as f64);
                let (a0, a1) = (base + t0 * 2.6, base + t1 * 2.6);
                let (r0, r1) = (r * (1.0 - t0 * 0.92), r * (1.0 - t1 * 0.92));
                let w = 0.22 * r * (1.0 - t0 * 0.7);
                let (p0, p1) = (at(r0, a0), at(r1, a1));
                let (q0, q1) = (at((r0 - w).max(0.0), a0 + 0.12), at((r1 - w).max(0.0), a1 + 0.12));
                let alpha = 0.75 * (1.0 - t0 * 0.5) as f32;
                tri(renderer, [p0, p1, q1], colour, alpha);
                tri(renderer, [p0, q1, q0], colour, alpha);
            }
        }
        // a few stars caught in it, turning with it
        for k in 0..10 {
            let a = spin * 0.7 + k as f64 * 2.4;
            let d = r * (0.2 + 0.08 * k as f64);
            let [sx, sy] = at(d.min(r * 0.95), a);
            let side = (0.12 * cam.scale) as f32;
            renderer.fill(sx - side / 2.0, sy - side / 2.0, side, side, 0xFFFFFF, 0.9);
        }
    }

    pub fn draw(&self, cam: &Camera, renderer: &mut Renderer) {
        let k = cam.scale / 50.0;
        for p in self.list.iter().filter(|p| p.delay <= 0) {
            if let Some(img) = &p.image {
                // The frame showing now, by how long the particle has been about.
                let mut t = p.life - p.left;
                let frame = img.frames.iter().find(|f| {
                    if t < f.3 {
                        return true;
                    }
                    t -= f.3;
                    false
                });
                if let Some(&(Some(rect), w, h, _)) = frame.or(img.frames.last()) {
                    let [sx, sy] = cam.to_screen(p.x, p.y, p.z + p.floor);
                    let (w, h) = (w * k as f32, h * k as f32);
                    let top = if img.standing { sy - h } else { sy - h / 2.0 };
                    let mut tint = Tint::NONE;
                    tint.mul[3] = p.dim;
                    renderer.sprite(rect, Quad::rect((sx - w / 2.0).round(), top.round(), w, h), tint);
                }
                continue;
            }
            let size = match p.motion {
                Motion::Throw => continue,
                Motion::Spark => p.size * p.left as f64 / p.life as f64,
                _ => p.size,
            };
            let side = (size / 100.0 * 5.0).floor() * k;
            let [sx, sy] = cam.to_screen(p.x, p.y, p.z + p.floor);
            let edge = (1.0 * k).max(1.0) as f32;
            let half = (side / 2.0) as f32;
            let alpha = p.alpha * p.dim;
            renderer.fill(sx - half - edge, sy - half - edge, 2.0 * (half + edge), 2.0 * (half + edge), 0x000000, 0.6 * alpha);
            if side > 0.0 {
                renderer.fill(sx - half, sy - half, 2.0 * half, 2.0 * half, p.color, alpha);
            }
        }
    }
}

/// A still picture for a particle: tile `index` of `set`, `k` times its size.
fn still(sprites: &Sprites, set: &str, index: u32, k: f32) -> Option<Image> {
    let (rect, src) = (sprites.tile(set, index)?, sprites.tile_src(set, index)?);
    Some(Image { frames: vec![(Some(rect), src.w as f32 * k, src.h as f32 * k, i32::MAX)], standing: false })
}

/// The colours of every opaque pixel of a texture's first frame.
fn pixels(sprites: &Sprites, tex: &TextureData) -> Vec<u32> {
    let src = match &tex.pick(0).main {
        TextureRef::Image { set, index } => sprites.tile_src(set, *index),
        TextureRef::Animated { set, index } => sprites.char_src(set, *index, 0, 0),
        _ => None,
    };
    let Some(src) = src else { return Vec::new() };
    sprites.pixels(src).pixels().filter(|p| p[3] != 0).map(|p| u32::from_be_bytes([0, p[0], p[1], p[2]])).collect()
}

#[cfg(test)]
mod tests {
    use super::*;
    use bsk_proto::WorldPos;

    fn effect(effect_type: u8, target: i32, pos1: (f32, f32), pos2: (f32, f32)) -> ShowEffect {
        ShowEffect {
            effect_type,
            target_object_id: target,
            pos1: WorldPos { x: pos1.0, y: pos1.1 },
            pos2: WorldPos { x: pos2.0, y: pos2.1 },
            color: 0xFFFF0000,
            duration: 0,
            object_type: 0,
            source_id: None,
        }
    }

    #[test]
    fn effects_spawn_and_fade() {
        let world = World::new(10, 10, "test", 1);
        let mut p = Particles::default();
        // A grenade (no thrower known: from pos2), and an area attack.
        p.show_effect(&effect(4, 99, (5.0, 5.0), (1.0, 1.0)), &world, 0);
        p.aoe(5.0, 5.0, 2.0, 0xFFFF0000);
        assert_eq!(p.list.len(), 1 + 8);
        p.update(&world, 100, 100);
        // The throw and the sparkers leave sparks behind.
        assert!(p.list.len() > 9);
        p.update(&world, 2100, 2000);
        assert!(p.list.is_empty());
        // Effects on unknown objects do nothing.
        p.show_effect(&effect(5, 99, (3.0, 0.0), (0.0, 0.0)), &world, 0);
        assert!(p.list.is_empty());
    }

    #[test]
    fn others_effects_fade_with_the_option() {
        let mut data = GameData::default();
        data.add_objects(r#"<Objects><Object type="0x20" id="Hero"><Class>Player</Class><Player/></Object></Objects>"#).unwrap();
        let mut world = World::new(10, 10, "test", 1);
        let tiles: Vec<_> = (0..100).map(|i| bsk_proto::GroundTile { x: i % 10, y: i / 10, tile_type: 0 }).collect();
        let hero = bsk_proto::ObjectData { object_type: 0x20, status: bsk_proto::ObjectStatus { object_id: 1, pos: WorldPos { x: 5.5, y: 5.5 }, stats: Default::default() } };
        world.apply_update(&bsk_proto::Update { tiles: tiles.into(), new_objs: vec![hero].into(), drops: Default::default() }, &data, 0);
        world.me = Some(1);
        // the Bow of the Event Horizon's black hole: a decal and an aura
        let mut e = effect(41, 1, (5.5, 5.5), (3.0, relic::look::SINGULARITY as f32));
        e.duration = 2000;
        // another player's at 40%: everything it makes as faint
        let mut p = Particles::default();
        p.muting = 0.6;
        p.show_effect(&e, &world, 0);
        p.muting = 0.0;
        assert_eq!(p.decals.len(), 1);
        assert_eq!(p.auras.len(), 1);
        assert!(p.list.iter().all(|q| (q.dim - 0.4).abs() < 1e-6));
        p.update(&world, 300, 300);
        assert!(!p.list.is_empty() && p.list.iter().all(|q| (q.dim - 0.4).abs() < 1e-6), "the aura's particles too");
        // hidden: nothing at all
        let mut p = Particles::default();
        p.muting = 1.0;
        p.show_effect(&e, &world, 0);
        assert!(p.decals.is_empty() && p.auras.is_empty() && p.list.is_empty());
    }

    #[test]
    fn show_effect_names_its_player_when_the_server_does() {
        // effect 41 with nothing set, as servers before 2.5.5 send it, then with the player
        let mut body = vec![0u8; 31];
        body[0] = 41;
        let Ok(bsk_proto::ServerMessage::ShowEffect(old)) = bsk_proto::ServerMessage::decode(15, &body) else { panic!() };
        assert_eq!(old.source_id, None);
        body.extend(7i32.to_be_bytes());
        let Ok(bsk_proto::ServerMessage::ShowEffect(new)) = bsk_proto::ServerMessage::decode(15, &body) else { panic!() };
        assert_eq!(new.source_id, Some(7));
    }

    #[test]
    fn arrival_marks_have_their_own_style() {
        let world = World::new(10, 10, "test", 1);
        let mut p = Particles::default();
        for (y, style) in [(0.0, 0), (1.0, 1), (-1.0, 2), (-2.0, 3), (-3.0, 4), (-4.25, 5)] {
            let mut e = effect(40, 99, (5.0, 5.0), (1.2, y));
            e.duration = 800;
            p.show_effect(&e, &world, 1000);
            assert_eq!(p.marks.last().unwrap().style, style);
        }
        // a charge mark carries how far it has charged
        assert!((p.marks.last().unwrap().part - 0.25).abs() < 1e-6);
    }

    #[test]
    fn ground_marks_fill_then_go() {
        let world = World::new(10, 10, "test", 1);
        let mut p = Particles::default();
        let mut e = effect(40, 99, (5.0, 5.0), (1.6, 0.0));
        e.duration = 1500;
        p.show_effect(&e, &world, 1000);
        assert_eq!(p.marks.len(), 1);
        assert!((p.marks[0].radius - 1.6).abs() < 1e-6);
        // still there while it fills and as it flashes, gone after
        p.update(&world, 2400, 1400);
        assert_eq!(p.marks.len(), 1);
        p.update(&world, 2600, 200);
        assert_eq!(p.marks.len(), 1);
        p.update(&world, 2700, 100);
        assert!(p.marks.is_empty());
        // shown even with particles off: they warn of what's coming
        p.disabled = true;
        p.show_effect(&e, &world, 3000);
        assert_eq!(p.marks.len(), 1);
    }

    #[test]
    fn objects_give_off_their_effects() {
        let mut data = GameData::default();
        data.add_objects(
            r#"<Objects>
                <Object type="0x20" id="Hero"><Class>Player</Class><Player/></Object>
                <Object type="0x30" id="Fount"><Class>GameObject</Class>
                    <Effect color="0x6FA8DC" rate="20" life=".5" size="8" rangeX="1" rangeY="1">CustomParticles</Effect></Object>
                <Object type="0x31" id="Ring"><Class>GameObject</Class>
                    <Effect color="0xFF0000" amount="12" life="2" minRadius="1" maxRadius="3" rise="1" speed="0.05">Circle</Effect></Object>
            </Objects>"#,
        )
        .unwrap();
        let mut world = World::new(10, 10, "test", 1);
        let tiles: Vec<_> = (0..100).map(|i| bsk_proto::GroundTile { x: i % 10, y: i / 10, tile_type: 0 }).collect();
        let obj = |id: i32, t: i32, x: f32| bsk_proto::ObjectData {
            object_type: t,
            status: bsk_proto::ObjectStatus { object_id: id, pos: WorldPos { x, y: 5.5 }, stats: Default::default() },
        };
        let update = bsk_proto::Update { tiles: tiles.into(), new_objs: vec![obj(1, 0x20, 5.5), obj(2, 0x30, 6.5), obj(3, 0x31, 3.5)].into(), drops: Default::default() };
        world.apply_update(&update, &data, 0);
        world.me = Some(1);
        let sprites = Sprites::default();
        let mut p = Particles::default();
        // The ring goes off at once; the fountain gives off 20 a second.
        p.object_effects(&world, &data, &sprites, 0);
        assert_eq!(p.list.len(), 12);
        p.object_effects(&world, &data, &sprites, 1000);
        assert_eq!(p.list.len(), 12 + 20);
        // Gone objects stop.
        world.apply_update(&bsk_proto::Update { drops: vec![2].into(), ..Default::default() }, &data, 0);
        p.object_effects(&world, &data, &sprites, 1000);
        assert_eq!(p.list.len(), 32);
        assert!(!p.emitters.contains_key(&2));
    }

    #[test]
    fn the_chaos_beam_stands_in_for_the_plain_lightning() {
        let data = GameData::default();
        let mut world = World::new(10, 10, "test", 1);
        let tiles: Vec<_> = (0..100).map(|i| bsk_proto::GroundTile { x: i % 10, y: i / 10, tile_type: 0 }).collect();
        let obj = |id: i32| bsk_proto::ObjectData { object_type: 0x70a4, status: bsk_proto::ObjectStatus { object_id: id, pos: WorldPos { x: 5.5, y: 5.5 }, stats: Default::default() } };
        world.apply_update(&bsk_proto::Update { tiles: tiles.into(), new_objs: vec![obj(7), obj(8)].into(), drops: Default::default() }, &data, 0);
        let mut p = Particles::default();
        // the beam's own look: particles, the rift and its crackling
        p.show_effect(&effect(41, 7, (5.5, 5.5), (2.5, relic::look::CHAOS as f32)), &world, 1000);
        let n = p.list.len();
        assert!(n > 100);
        assert!(!p.decals.is_empty() && !p.auras.is_empty());
        // the lightning and ring sent with it for older clients aren't drawn too
        p.show_effect(&effect(11, 7, (5.5, -0.5), (450.0, 0.0)), &world, 1000);
        p.show_effect(&effect(5, 7, (2.5, 0.0), (7.0, 255.0)), &world, 1000);
        assert_eq!(p.list.len(), n);
        // but another's are, and a later one's
        p.show_effect(&effect(5, 8, (2.5, 0.0), (8.0, 255.0)), &world, 1000);
        assert!(p.list.len() > n);
        let n = p.list.len();
        p.show_effect(&effect(5, 7, (2.5, 0.0), (7.0, 255.0)), &world, 2000);
        assert!(p.list.len() > n);
    }

    #[test]
    fn a_turret_keeps_its_plate_until_its_time_or_its_blast() {
        let data = GameData::default();
        let mut world = World::new(10, 10, "test", 1);
        let tiles: Vec<_> = (0..100).map(|i| bsk_proto::GroundTile { x: i % 10, y: i / 10, tile_type: 0 }).collect();
        let obj = |id: i32, x: f32| bsk_proto::ObjectData { object_type: 0x70a4, status: bsk_proto::ObjectStatus { object_id: id, pos: WorldPos { x, y: 5.5 }, stats: Default::default() } };
        // the turret (7) and its Mechanic (8), two tiles apart: near enough to overclock it
        world.apply_update(&bsk_proto::Update { tiles: tiles.into(), new_objs: vec![obj(7, 5.5), obj(8, 3.5)].into(), drops: Default::default() }, &data, 0);
        let mut p = Particles::default();
        let built = |ms: i32| ShowEffect { duration: ms, object_type: 350, source_id: Some(8), ..effect(41, 7, (5.5, 5.5), (9.0, relic::look::TURRET_BUILD as f32)) };
        p.show_effect(&built(4000), &world, 0);
        assert_eq!(p.turrets.len(), 1);
        assert!(!p.list.is_empty(), "its building shows");
        p.update(&world, 50, 50);
        assert!(p.turrets[0].linked_for_tests(), "its Mechanic beside it overclocks it");
        // a shot from its muzzle flashes there; one from elsewhere doesn't
        p.list.clear();
        p.turret_shot(1.0, 1.0, 0.0, 100);
        assert!(p.list.is_empty());
        p.turret_shot(5.9, 5.5, 0.0, 100);
        assert!(!p.list.is_empty());
        // built again (seen again): still one plate
        p.show_effect(&ShowEffect { pos2: WorldPos { x: 9.0, y: relic::look::TURRET_SEEN as f32 }, ..built(3000) }, &world, 1000);
        assert_eq!(p.turrets.len(), 1);
        // its time up: gone
        let mut now = 1000;
        while now < 4500 {
            now += 50;
            p.update(&world, now, 50);
        }
        assert!(p.turrets.is_empty());
        // or its blast takes it at once
        p.show_effect(&built(8000), &world, now);
        p.show_effect(&effect(41, 7, (5.5, 5.5), (3.5, relic::look::TURRET_BLAST as f32)), &world, now);
        assert!(p.turrets.is_empty() && !p.decals.is_empty());
    }

    #[test]
    fn a_cache_charge_flies_to_its_champion_and_lands() {
        let data = GameData::default();
        let mut world = World::new(12, 12, "test", 1);
        let tiles: Vec<_> = (0..144).map(|i| bsk_proto::GroundTile { x: i % 12, y: i / 12, tile_type: 0 }).collect();
        let champion = bsk_proto::ObjectData { object_type: 0x70a4, status: bsk_proto::ObjectStatus { object_id: 7, pos: WorldPos { x: 9.5, y: 5.5 }, stats: Default::default() } };
        world.apply_update(&bsk_proto::Update { tiles: tiles.into(), new_objs: vec![champion].into(), drops: Default::default() }, &data, 0);
        let mut p = Particles::default();
        // a jar broken at (1.5, 5.5), its charge to land on the champion in 600 ms
        let launch = ShowEffect { duration: 600, object_type: 1, ..effect(41, 7, (1.5, 5.5), (2.4, relic::look::CACHE_LAUNCH as f32)) };
        p.show_effect(&launch, &world, 0);
        assert_eq!(p.shells.len(), 1, "its charge flies");
        assert!(!p.list.is_empty(), "the cache bursts");
        let mut now = 0;
        while now < 500 {
            now += 50;
            p.update(&world, now, 50);
        }
        assert_eq!(p.shells.len(), 1, "still on its way");
        let decals = p.decals.len();
        while now < 700 {
            now += 50;
            p.update(&world, now, 50);
        }
        assert!(p.shells.is_empty() && p.decals.len() > decals, "it lands, and its blast shows");
        // with no champion in sight, the cache only bursts
        p.show_effect(&ShowEffect { target_object_id: 99, ..launch }, &world, now);
        assert!(p.shells.is_empty());
    }

    #[test]
    fn relic_looks_show_then_go() {
        let world = World::new(10, 10, "test", 1);
        let mut p = Particles::default();
        // (118 to 121: the Arena's pickups, drawn by `arenapowers.rs`, not here; 126 only fades a line;
        // 71 is retired)
        for look in (1..=relic::look::LAST).filter(|l| !(118..=121).contains(l) && *l != relic::look::GLYPH_FADE && *l != relic::look::RETIRED_FEED && *l != relic::look::HEARD) {
            let mut e = effect(41, 99, (5.0, 5.0), (2.0, look as f32));
            e.duration = 1500;
            p.show_effect(&e, &world, 0);
            assert!(!p.list.is_empty() || !p.decals.is_empty() || !p.auras.is_empty() || !p.turrets.is_empty() || !p.pools.is_empty() || !p.flows.is_empty() || !p.seals.is_empty() || !p.crowns.is_empty() || !p.maws.is_empty() || !p.realms.is_empty() || !p.betweens.is_empty(), "look {look} shows nothing");
            let mut now = 0;
            while now < 12_000 {
                now += 50;
                p.update(&world, now, 50);
            }
            assert!(p.list.is_empty() && p.decals.is_empty() && p.auras.is_empty() && p.turrets.is_empty() && p.pools.is_empty() && p.flows.is_empty() && p.seals.is_empty() && p.crowns.is_empty() && p.maws.is_empty() && p.realms.is_empty() && p.betweens.is_empty() && p.blades.is_empty() && p.hands.is_empty() && p.rips.is_empty(), "look {look} stays");
        }
        // an unknown look does nothing, and particles off shows nothing
        p.show_effect(&effect(41, 99, (5.0, 5.0), (2.0, 250.0)), &world, 0);
        p.disabled = true;
        p.show_effect(&effect(41, 99, (5.0, 5.0), (2.0, 1.0)), &world, 0);
        assert!(p.list.is_empty() && p.decals.is_empty() && p.auras.is_empty());
    }

    #[test]
    fn flash_and_jitter() {
        let world = World::new(10, 10, "test", 1);
        let mut p = Particles::default();
        p.show_effect(&effect(14, 0, (0.0, 0.0), (0.0, 0.0)), &world, 1000);
        let (jx, jy) = p.jitter(1600);
        assert!(jx.abs() <= 0.09 && jy.abs() <= 0.09 && (jx, jy) != (0.0, 0.0));
        // it stops after a second or so, and a new one starts it again
        assert_eq!(p.jitter(2400), (0.0, 0.0));
        assert_eq!(p.jitter(21_000), (0.0, 0.0));
        p.show_effect(&effect(14, 0, (0.0, 0.0), (0.0, 0.0)), &world, 22_000);
        assert!(p.jitter_since.is_some());
        assert_eq!(p.jitter(30_000), (0.0, 0.0));
        assert!(p.flash_tint(7, 0).is_none());
    }
}
