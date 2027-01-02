//! Objects: players, monsters, items, walls, portals... (`ObjectProperties.as`, `ObjectLibrary.as`).

use crate::texture::TextureData;
use crate::xml::Element;

/// The game object class an entry is drawn and handled as (`ObjectLibrary.TYPE_MAP`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum ObjectClass {
    GameObject,
    Player,
    Character,
    Wall,
    ConnectedWall,
    CaveWall,
    DoubleWall,
    Container,
    OneWayContainer,
    Portal,
    GuildHallPortal,
    Projectile,
    Equipment,
    Merchant,
    Sign,
    SpiderWeb,
    Stalagmite,
    /// Everything else, by name (shops, NPCs, boards...): drawn as a plain object for now.
    Other(String),
}

impl ObjectClass {
    fn parse(s: &str) -> Self {
        match s {
            "" | "GameObject" => Self::GameObject,
            "Player" => Self::Player,
            "Character" => Self::Character,
            "Wall" => Self::Wall,
            "ConnectedWall" => Self::ConnectedWall,
            "CaveWall" => Self::CaveWall,
            "DoubleWall" => Self::DoubleWall,
            "Container" => Self::Container,
            "OneWayContainer" => Self::OneWayContainer,
            "Portal" => Self::Portal,
            "GuildHallPortal" => Self::GuildHallPortal,
            "Projectile" => Self::Projectile,
            "Equipment" => Self::Equipment,
            "Merchant" => Self::Merchant,
            "Sign" => Self::Sign,
            "SpiderWeb" => Self::SpiderWeb,
            "Stalagmite" => Self::Stalagmite,
            other => Self::Other(other.to_owned()),
        }
    }

    /// Drawn as a 3D block (walls) rather than a sprite.
    pub fn is_wall(&self) -> bool {
        matches!(self, Self::Wall | Self::ConnectedWall | Self::CaveWall | Self::DoubleWall)
    }
}

/// `<Projectile id="n">` of a weapon or monster (`ProjectileProperties.as`). AS3 reads Speed,
/// LifetimeMS and Size as ints.
#[derive(Debug, Clone, PartialEq)]
pub struct ProjectileDesc {
    pub bullet_type: i32,
    /// The object (by id) whose texture the projectile shows.
    pub object_id: String,
    pub lifetime: i32,
    pub speed: i32,
    /// -1: use the container's size.
    pub size: i32,
    pub min_damage: i32,
    pub max_damage: i32,
    /// Condition effect names it inflicts.
    pub effects: Vec<String>,
    pub multi_hit: bool,
    pub passes_cover: bool,
    pub armor_piercing: bool,
    pub wavy: bool,
    pub parametric: bool,
    pub boomerang: bool,
    pub amplitude: f64,
    pub frequency: f64,
    /// `<ZigZag/>`: its `amplitude` sways it in straight strokes with sharp turns (a triangle
    /// wave of the same height and `frequency`) rather than smoothly.
    pub zigzag: bool,
    pub magnitude: f64,
    /// `<TurnRate>`: degrees a second it turns as it flies (positive: towards larger angles,
    /// clockwise on screen), so it goes round a circle; a whole turn in its lifetime brings it
    /// back where it was fired (the Duat's Hour Keeper). 0: straight.
    pub turn_rate: f64,
    /// `<CircleTurnAngle>` and `<CircleTurnDelay>`: it flies straight out for the delay (ms), then
    /// circles where it was fired at that distance, the angle (degrees, positive clockwise) every
    /// delay's length (the Hidden Interregnum's spinners and axes). 0: it doesn't.
    pub circle_angle: f64,
    pub circle_delay: f64,
    /// `<Acceleration>`, `<AccelerationDelay>` and `<SpeedClamp>`: from the delay (ms) on its speed
    /// changes by this much a second, up to the clamp (down to it, if it slows; 0 stops it). All in
    /// `speed`'s units, 10 a tile a second. 0: it keeps its speed.
    pub acceleration: f64,
    pub acceleration_delay: f64,
    pub speed_clamp: f64,
    /// `<ParticleTrail>`: sparks of a colour left behind it as it flies.
    pub trail: Option<Trail>,
    /// `<Harmless/>`: it hits no one and nothing stops it, only shows where something is (the
    /// Duat's still shards, an arrow pointing where each will go).
    pub harmless: bool,
}

/// A projectile's trail (`ProjectileProperties.particleTrail_`): its colour (the element's text,
/// magenta when none), how thick (`intensity`, 1 the AIR client's) and how long each spark lasts.
#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Trail {
    pub color: u32,
    pub intensity: f64,
    pub life: i32,
}

impl Trail {
    fn of(xml: &Element) -> Option<Trail> {
        xml.child("ParticleTrail").map(|t| {
            let color = crate::xml::as3_int(t.text.trim()) as u32 & 0xFF_FFFF;
            Trail {
                color: if color == 0 { 0xFF00FF } else { color },
                intensity: t.attr_number("intensity", 1.0).clamp(0.05, 4.0),
                life: t.attr_int("lifetimeMS", 600).clamp(50, 3000),
            }
        })
    }
}

/// What a shot's look is besides its picture (the Elder dungeons' shots: tools/elder/shots.py).
#[derive(Debug, Clone, Copy, PartialEq, Default)]
pub struct ShotLook {
    /// `<Body w="32" back="8"/>`: only so many pixels of its picture's width are the shot, the rest
    /// its wake, so its `Size` is measured by them; and the shot's middle, where it hits, is
    /// `back` pixels ahead of the picture's.
    pub body: Option<(i32, i32)>,
    /// `<Glow size="1.2" strength="0.4">0xff8030</Glow>`: the light it throws on the floor under it:
    /// its colour, how wide next to the shot's body and how strong.
    pub glow: Option<(u32, f32, f32)>,
    /// `<ParticleTrail>` on the look: the sparks every such shot leaves, whoever fires it.
    pub trail: Option<Trail>,
}

impl ShotLook {
    fn of(xml: &Element) -> ShotLook {
        ShotLook {
            body: xml.child("Body").map(|b| (b.attr_int("w", 32).clamp(1, 256), b.attr_int("back", 0).clamp(-128, 128))),
            glow: xml.child("Glow").map(|g| {
                let color = crate::xml::as3_int(g.text.trim()) as u32 & 0xFF_FFFF;
                (color, g.attr_number("size", 1.0).clamp(0.1, 6.0) as f32, g.attr_number("strength", 0.4).clamp(0.0, 1.0) as f32)
            }),
            trail: Trail::of(xml),
        }
    }
}

impl ProjectileDesc {
    /// How far along its path it is `elapsed` ms after it was fired, at `speed_mul` times its speed
    /// (`ProjectileDesc.Distance` on the server).
    pub fn distance(&self, elapsed: f64, speed_mul: f64) -> f64 {
        let v0 = self.speed as f64 / 10000.0;
        let mut d = elapsed * v0;
        let t = elapsed - self.acceleration_delay;
        if self.acceleration != 0.0 && t > 0.0 {
            let a = self.acceleration / 1.0e7;
            let clamp = self.speed_clamp.max(0.0) / 10000.0;
            let gain = if a > 0.0 { clamp.max(v0) } else { clamp.min(v0) } - v0;
            let until = gain / a;
            d += if t > until { 0.5 * until * gain + (t - until) * gain } else { 0.5 * a * t * t };
        }
        d * speed_mul
    }

    fn from_xml(xml: &Element) -> Self {
        let (min_damage, max_damage) = if xml.has("Damage") {
            (xml.int("Damage", 0), xml.int("Damage", 0))
        } else {
            (xml.int("MinDamage", 0), xml.int("MaxDamage", 0))
        };
        ProjectileDesc {
            bullet_type: xml.attr_int("id", 0),
            object_id: xml.text_of("ObjectId").unwrap_or("").to_owned(),
            lifetime: xml.int("LifetimeMS", 0),
            speed: xml.int("Speed", 0),
            size: if xml.has("Size") { crate::xml::to_int32(xml.number("Size", 0.0)) } else { -1 },
            min_damage,
            max_damage,
            effects: xml.children_named("ConditionEffect").map(|c| c.text.clone()).collect(),
            multi_hit: xml.has("MultiHit"),
            passes_cover: xml.has("PassesCover"),
            armor_piercing: xml.has("ArmorPiercing"),
            wavy: xml.has("Wavy"),
            parametric: xml.has("Parametric"),
            boomerang: xml.has("Boomerang"),
            amplitude: xml.number("Amplitude", 0.0),
            frequency: xml.number("Frequency", 1.0),
            zigzag: xml.has("ZigZag"),
            magnitude: xml.number("Magnitude", 3.0),
            turn_rate: xml.number("TurnRate", 0.0),
            circle_angle: xml.number("CircleTurnAngle", 0.0),
            circle_delay: xml.number("CircleTurnDelay", 0.0),
            acceleration: xml.number("Acceleration", 0.0),
            acceleration_delay: xml.number("AccelerationDelay", 0.0),
            speed_clamp: xml.number("SpeedClamp", 0.0),
            harmless: xml.has("Harmless"),
            trail: Trail::of(xml),
        }
    }
}

/// How an object's 3D model looks (the Nexus's scenery, tools/nexus_garden/scenery3d.py). Copies of
/// one object differ by where they stand (`pick`), so a grove isn't one tree over and over and
/// each looks the same every time.
#[derive(Debug, Clone, PartialEq)]
pub struct ModelLook {
    /// `<Model>` and any more of them: one is picked for each copy.
    pub models: Vec<String>,
    /// `<ModelTexture>`s: the model's own, the object's `<Texture>` being its sprite (the wiki's
    /// picture of it). One is picked for each copy, or with `times` they're shown in turn. None:
    /// the object's `<Texture>` is the model's.
    pub textures: Vec<TextureData>,
    /// `<ModelTexture time="0.5">`: how long each is shown, in ms.
    pub times: Vec<i32>,
    /// `<ModelTurns>`: how many ways round a copy may stand, one if not said.
    pub turns: u32,
    /// `<ModelContrast>`: how much of the light on it comes from one side.
    pub contrast: f64,
    /// `<ModelShadow>`: how dark its shadow on the ground is.
    pub shadow: f32,
    /// `<ModelDepthSort/>`: its faces drawn back to front for the view, not lowest first.
    pub depth_sort: bool,
}

impl ModelLook {
    fn from_xml(xml: &Element) -> Self {
        let textures: Vec<&Element> = xml.children_named("ModelTexture").collect();
        let times: Vec<i32> = textures.iter().filter_map(|t| t.attr("time")?.parse::<f64>().ok()).map(|s| (s * 1000.0).max(1.0) as i32).collect();
        ModelLook {
            models: xml.children_named("Model").map(|m| m.text.trim().to_owned()).collect(),
            times: if times.len() == textures.len() { times } else { Vec::new() },
            textures: textures.into_iter().map(TextureData::image).collect(),
            turns: xml.int("ModelTurns", 1).max(1) as u32,
            contrast: xml.number("ModelContrast", 0.25),
            shadow: xml.number("ModelShadow", 0.0) as f32,
            depth_sort: xml.has("ModelDepthSort"),
        }
    }

    /// A number for the copy standing at (x, y), the same every time: what's picked for it.
    pub fn pick(x: f64, y: f64) -> u32 {
        let h = (x.floor() as i32 as u32).wrapping_mul(0x9E37_79B1) ^ (y.floor() as i32 as u32).wrapping_mul(0x85EB_CA77);
        let h = (h ^ (h >> 15)).wrapping_mul(0x2C1B_3C6D);
        h ^ (h >> 13)
    }

    /// The model of the copy at (x, y).
    pub fn model(&self, pick: u32) -> Option<&str> {
        self.models.get(pick as usize % self.models.len().max(1)).map(String::as_str)
    }

    /// How far round it's turned, in degrees, over the object's own `<Rotation>`.
    pub fn turn(&self, pick: u32) -> f64 {
        ((pick >> 8) % self.turns) as f64 * 360.0 / self.turns as f64
    }

    /// Its own texture at `time` (ms), if it has one.
    pub fn texture(&self, pick: u32, time: i32) -> Option<&TextureData> {
        if self.times.is_empty() {
            return self.textures.get((pick >> 16) as usize % self.textures.len().max(1));
        }
        // (each copy at its own point of the round, so a row of lanterns doesn't blink as one)
        let round: i32 = self.times.iter().sum();
        let mut at = time.wrapping_add((pick % 60_000) as i32).rem_euclid(round);
        let shown = self.times.iter().position(|&t| {
            at -= t;
            at < 0
        });
        self.textures.get(shown?)
    }
}

#[derive(Debug, Clone)]
pub struct ObjectDesc {
    pub object_type: u16,
    pub id: String,
    /// The name players see, in their language (`GameData::rename`).
    pub display_id: String,
    /// That name as the data has it.
    pub english: String,
    pub class: ObjectClass,
    pub texture: TextureData,
    /// `<Top>`: a wall's top face.
    pub top: Option<TextureData>,
    /// `<WallBase>`: a tall wall's (`<WallHeight>`) sides below its topmost tile, which keep
    /// `texture` (the Ice Tomb's frosted brow over plain blocks of ice).
    pub wall_base: Option<TextureData>,
    /// `<Model>`: the name of a 3D model.
    pub model: Option<String>,
    /// How that model is dressed, turned and lit (`ModelLook`).
    pub model_look: ModelLook,
    pub shadow_size: i32,
    pub player: bool,
    pub enemy: bool,
    pub draw_on_ground: bool,
    /// `<GroundSize>`: how many tiles across a `DrawOnGround` object lies, centred on it (1: its
    /// own square). The Nexus garden's realm portals are sunk into the floor this way.
    pub ground_size: f64,
    pub draw_under: bool,
    /// `<SkyUnder/>`: a model hanging into the sky under a floating island (its rocky underside,
    /// a bridge's piers), drawn before every floor (`view::draw`).
    pub sky_under: bool,
    pub occupy_square: bool,
    pub full_occupy: bool,
    pub enemy_occupy_square: bool,
    pub is_static: bool,
    pub no_mini_map: bool,
    pub z: f64,
    pub flying: bool,
    pub color: Option<u32>,
    pub show_name: bool,
    pub dont_face_attacks: bool,
    /// `<Restless/>`: it goes through its walking frames where it stands too, slowly (the upper
    /// Crucible's champions, whose cloaks and lightning never hold still; a lit storm rod).
    pub restless: bool,
    /// `<Detail>`: its pictures are this many times finer than its size counts on, and drawn as many
    /// times smaller, so its `Size` (which its fight may set) stays what it was with old, coarser
    /// pictures (the Elder bosses': tools/elder/looks.py).
    pub detail: f32,
    /// `<Heading/>`: seen from above, its art pointing right, and drawn turned the way it's going, a
    /// little off the ground (Ouroveth, the Crucible's serpent, and every length of him): for its
    /// looks up to this `AltTexture`; past it, it stands as others do.
    pub heading: Option<i32>,
    /// A shot's look, besides its picture.
    pub shot: ShotLook,
    pub dont_face_movement: bool,
    pub min_size: i32,
    pub max_size: i32,
    pub size_step: i32,
    pub angle_correction: f64,
    pub rotation: f64,
    pub shadow_color: u32,
    pub projectiles: rustc_hash::FxHashMap<i32, ProjectileDesc>,
    /// `<Animation>`s, played now and then over the texture.
    pub animations: Vec<crate::animation::AnimationData>,
    /// `<Effect>`: particles the object gives off (a fountain's spray, a torch's sparks).
    pub effect: Option<EffectProps>,
    /// `<Corpse/>` (ours): a fallen boss's remains, drawn lying on the ground, grey.
    pub corpse: bool,
    /// `<TurretHead>`: a Mechanic's turret, and its head's index in its texture's sheet.
    pub turret_head: Option<i32>,
    /// `<Loot/>` on a container: a loot bag.
    pub loot: bool,
    /// `<NexusPortal/>`: a portal to a realm or the Nexus.
    pub nexus_portal: bool,
    /// `<Company/>`: one of the Lantern Company.
    pub company: bool,
    /// `<Reflection/>`: water shows it upside down, as it does players.
    pub reflection: bool,
    /// `<KaClone/>`: one of the Scroll of the Ka's clones, a pale violet ghost of its player.
    pub ka_clone: bool,
    /// `<PaleSoul/>`: an enemy's soul out of its body, drawn as a ghost of it (a Palemaster's).
    pub pale_soul: bool,
    pub xml: Element,
}

/// `EffectProperties`: an object's `<Effect>`. Numbers left out (or zero, as the AIR client
/// reads them with `||`) take its defaults.
#[derive(Debug, Clone, PartialEq)]
pub struct EffectProps {
    /// Which effect: `CustomParticles`, `XMLEffect`, `Circle`, `ExplosionComplex`...
    pub id: String,
    /// `XMLEffect`'s particle (from particles.xml), and how often it comes, seconds.
    pub particle: String,
    pub cooldown: f64,
    pub color: u32,
    pub color2: u32,
    /// Particles a second.
    pub rate: f64,
    pub speed: f64,
    pub speed_variance: f64,
    pub spread: f64,
    /// Seconds.
    pub life: f64,
    pub life_variance: f64,
    /// Pixels.
    pub size: i32,
    pub friction: f64,
    /// Upward speed, tiles a second, and its change a second.
    pub rise: f64,
    pub rise_variance: f64,
    pub rise_acc: f64,
    pub range_x: i32,
    pub range_y: i32,
    pub z_offset: f64,
    pub min_radius: f64,
    pub max_radius: f64,
    pub amount: i32,
    /// An image instead of a square of colour.
    pub bitmap: Option<(String, u32)>,
}

impl EffectProps {
    pub fn from_xml(xml: &Element) -> Self {
        // `Number(x) || default`: missing, unreadable or zero all give the default.
        let num = |name: &str, default: f64| xml.attr(name).and_then(|v| v.trim().parse::<f64>().ok()).filter(|v| *v != 0.0).unwrap_or(default);
        let int = |name: &str, default: i32| xml.attr(name).map(crate::xml::as3_int).filter(|v| *v != 0).unwrap_or(default);
        let color = |name: &str| xml.attr(name).map_or(0, |v| crate::xml::as3_int(v) as u32);
        EffectProps {
            id: xml.text.trim().to_owned(),
            particle: xml.attr("particle").unwrap_or("").to_owned(),
            cooldown: xml.attr_number("cooldown", 0.0),
            color: color("color"),
            color2: color("color2"),
            rate: num("rate", 5.0),
            speed: num("speed", 0.0),
            speed_variance: num("speedVariance", 0.5),
            spread: num("spread", 0.0),
            life: num("life", 1.0),
            life_variance: num("lifeVariance", 0.0),
            size: int("size", 3),
            friction: num("friction", 0.0),
            rise: num("rise", 3.0),
            rise_variance: num("riseVariance", 0.0),
            rise_acc: num("riseAcc", 0.0),
            range_x: int("rangeX", 0),
            range_y: int("rangeY", 0),
            z_offset: num("zOffset", 0.0),
            min_radius: num("minRadius", 0.0),
            max_radius: num("maxRadius", 1.0),
            amount: int("amount", 1),
            bitmap: xml.attr("bitmapFile").filter(|f| !f.is_empty()).map(|f| (f.to_owned(), xml.attr_int("bitmapIndex", 0) as u32)),
        }
    }
}

/// `ParticleProperties`: a particle `XMLEffect`s give off (particles.xml).
#[derive(Debug, Clone)]
pub struct ParticleDesc {
    pub texture: crate::texture::TextureData,
    /// `TextureRedrawer.redraw` size (100: five times the sprite).
    pub size: i32,
    pub z: f64,
    /// Seconds.
    pub duration: f64,
    pub animations: Vec<crate::animation::AnimationData>,
}

impl ParticleDesc {
    pub fn from_xml(xml: &Element) -> Self {
        ParticleDesc {
            texture: crate::texture::TextureData::from_xml(xml),
            size: xml.int("Size", 100),
            z: xml.number("Z", 0.0),
            duration: xml.number("Duration", 0.0),
            animations: xml.children_named("Animation").map(crate::animation::AnimationData::from_xml).collect(),
        }
    }
}

/// OP items without the `<Admin/>` tag that can't be traded: the server's `Item.OpItems`
/// (source/Shared/resources/Item.cs). Keep the two lists the same.
const OP_ITEMS: [&str; 36] = [
    "Doomie", "Doomie Amulet", "Doomie Ninjaspell", "Doomie Robe", "Doomie Staff", "Doomie Star",
    "Doomie Stick", "Doomie Yolo", "Nuke", "God Rushing", "Doomed Gods", "Doomed Hero Badge",
    "Class Test", "Test Auraa Generator", "XP Booster Test",
    "Apple", "Gift", "Keys", "TKeys", "LH Lost Halls Debug Item", "Test TP", "Shatters TP",
    "Test Close", "Test Ring", "Snowy Spawner", "InvinceMe", "tots", "frpk", "frs", "tgs",
    "Prod Enemy Item", "Test Horn", "GH1 Key", "GH2 Key", "GH3 Key", "GH4 Key",
];

impl ObjectDesc {
    /// Whether its name has `query` (in lower case) in it, in the player's language or English.
    pub fn called(&self, query: &str) -> bool {
        self.display_id.to_lowercase().contains(query) || self.english.to_lowercase().contains(query)
    }

    /// Whether the server refuses to let this item be traded, sold on the market or dropped for
    /// others: admin items and the OP ones around them, the Realmforged items, and what's marked
    /// `<Untradeable/>` (the Lantern Company's gifts). Everything else can, Soulbound or not.
    pub fn untradeable(&self) -> bool {
        self.xml.has("Admin") || self.xml.has("Realmforged") || self.xml.has("Untradeable") || OP_ITEMS.contains(&self.id.as_str())
    }

    /// Weapons: `<NumProjectiles>` (1), `<ArcGap>` in degrees (11.25), `<RateOfFire>` (1).
    pub fn num_projectiles(&self) -> i32 {
        self.xml.int("NumProjectiles", 1)
    }

    pub fn arc_gap_degrees(&self) -> f64 {
        self.xml.number("ArcGap", 11.25)
    }

    pub fn rate_of_fire(&self) -> f64 {
        self.xml.number("RateOfFire", 1.0)
    }

    /// `<ProtectFromSink>`: doesn't sink into water.
    pub fn protect_from_sink(&self) -> bool {
        self.xml.has("ProtectFromSink")
    }

    pub fn from_xml(xml: &Element) -> Self {
        let (mut min_size, mut max_size, mut size_step) = (100, 100, 5);
        if xml.has("Size") {
            min_size = xml.int("Size", 100);
            max_size = min_size;
            if max_size == -1 {
                (min_size, max_size) = (0, 0);
            }
        } else {
            min_size = xml.int("MinSize", min_size);
            max_size = xml.int("MaxSize", max_size);
            size_step = xml.int("SizeStep", size_step);
        }
        let draw_on_ground = xml.has("DrawOnGround");
        ObjectDesc {
            object_type: xml.attr_int("type", 0) as u16,
            id: xml.attr("id").unwrap_or("").to_owned(),
            display_id: display_name(xml.text_of("DisplayId"), xml.attr("id")),
            english: display_name(xml.text_of("DisplayId"), xml.attr("id")),
            class: ObjectClass::parse(xml.text_of("Class").unwrap_or("")),
            texture: TextureData::from_xml(xml),
            top: xml.child("Top").map(TextureData::from_xml),
            wall_base: xml.child("WallBase").map(TextureData::from_xml),
            model: xml.text_of("Model").map(str::to_owned),
            model_look: ModelLook::from_xml(xml),
            shadow_size: xml.int("ShadowSize", 100),
            player: xml.has("Player"),
            enemy: xml.has("Enemy"),
            draw_on_ground,
            ground_size: xml.number("GroundSize", 1.0).max(1.0),
            draw_under: draw_on_ground || xml.has("DrawUnder"),
            sky_under: xml.has("SkyUnder"),
            occupy_square: xml.has("OccupySquare"),
            full_occupy: xml.has("FullOccupy"),
            enemy_occupy_square: xml.has("EnemyOccupySquare"),
            is_static: xml.has("Static"),
            no_mini_map: xml.has("NoMiniMap"),
            z: xml.number("Z", 0.0),
            flying: xml.has("Flying"),
            color: xml.child("Color").map(|c| crate::xml::as3_int(&c.text) as u32),
            show_name: xml.has("ShowName"),
            dont_face_attacks: xml.has("DontFaceAttacks"),
            restless: xml.has("Restless"),
            detail: xml.number("Detail", 1.0).max(0.1) as f32,
            heading: xml.child("Heading").map(|h| crate::xml::as3_int(&h.text)),
            shot: ShotLook::of(xml),
            dont_face_movement: xml.has("DontFaceMovement"),
            min_size,
            max_size,
            size_step: size_step.max(1),
            angle_correction: xml.number("AngleCorrection", 0.0) * std::f64::consts::PI / 4.0,
            rotation: xml.number("Rotation", 0.0),
            shadow_color: xml.int("ShadowColor", 0) as u32,
            projectiles: xml
                .children_named("Projectile")
                .map(|p| {
                    let d = ProjectileDesc::from_xml(p);
                    (d.bullet_type, d)
                })
                .collect(),
            animations: xml.children_named("Animation").map(crate::animation::AnimationData::from_xml).collect(),
            effect: xml.child("Effect").map(EffectProps::from_xml),
            corpse: xml.has("Corpse"),
            turret_head: xml.has("TurretHead").then(|| xml.int("TurretHead", -1)),
            loot: xml.has("Loot"),
            nexus_portal: xml.has("NexusPortal"),
            company: xml.has("Company"),
            reflection: xml.has("Reflection"),
            ka_clone: xml.has("KaClone"),
            pale_soul: xml.has("PaleSoul"),
            xml: xml.clone(),
        }
    }
}

/// The name shown to players. A `{lang.key}` DisplayId is a language-file key the
/// client doesn't load, so the object's `id` (its plain English name) stands in.
pub(crate) fn display_name(display_id: Option<&str>, id: Option<&str>) -> String {
    match display_id {
        Some(d) if !(d.starts_with('{') && d.ends_with('}')) => d.to_owned(),
        _ => id.or(display_id).unwrap_or("").to_owned(),
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn copies_of_a_model_differ_by_where_they_stand() {
        let look = |s: &str| {
            let doc = roxmltree::Document::parse(s).unwrap();
            ModelLook::from_xml(&Element::from_node(doc.root_element()))
        };
        let tree = look(r#"<Object><Model>A</Model><Model>B</Model><ModelTurns>8</ModelTurns><ModelDepthSort/>
            <ModelTexture><File>f</File><Index>0x01</Index></ModelTexture><ModelTexture><File>f</File><Index>0x02</Index></ModelTexture></Object>"#);
        let picks: Vec<u32> = (0..400).map(|k| ModelLook::pick((k % 20) as f64 + 0.5, (k / 20) as f64 + 0.5)).collect();
        // the same place, the same look; and every look there is turns up among 400 of them
        assert_eq!(ModelLook::pick(3.5, 7.5), ModelLook::pick(3.2, 7.9));
        let count = |f: &dyn Fn(u32) -> String| picks.iter().map(|&p| f(p)).collect::<std::collections::HashSet<_>>().len();
        assert_eq!(count(&|p| tree.model(p).unwrap().to_owned()), 2);
        assert_eq!(count(&|p| tree.turn(p).to_string()), 8);
        assert_eq!(count(&|p| format!("{:?}", tree.texture(p, 0))), 2);
        // shown in turn, each for its time
        let lamp = look(r#"<Object><Model>L</Model><ModelTexture time="0.6"><File>f</File><Index>1</Index></ModelTexture>
            <ModelTexture time="0.2"><File>f</File><Index>2</Index></ModelTexture></Object>"#);
        assert_eq!((lamp.times.clone(), lamp.turn(77)), (vec![600, 200], 0.0));
        let lit = (0..800).filter(|&t| lamp.texture(5, t) == Some(&lamp.textures[0])).count();
        assert_eq!(lit, 600);
        // a building as before: one model, its own texture, no turning
        let house = look("<Object><Model>NG House</Model><ModelContrast>0.5</ModelContrast></Object>");
        assert_eq!((house.model(9), house.turn(9), house.contrast, house.depth_sort), (Some("NG House"), 0.0, 0.5, false));
        assert!(house.texture(9, 0).is_none());
    }

    #[test]
    fn a_shot_look_has_a_body_and_a_glow() {
        let look = |s: &str| {
            let doc = roxmltree::Document::parse(s).unwrap();
            ShotLook::of(&Element::from_node(doc.root_element()))
        };
        let all = look(r#"<Object><Body w="32" back="8"/><Glow size="1.1" strength="0.5">0xFF8000</Glow><ParticleTrail intensity="0.2" lifetimeMS="300">0x00FF00</ParticleTrail></Object>"#);
        assert_eq!((all.body, all.glow), (Some((32, 8)), Some((0xFF8000, 1.1, 0.5))));
        assert!(all.trail.is_some());
        let plain = look("<Object/>");
        assert!(plain.body.is_none() && plain.glow.is_none() && plain.trail.is_none());
    }
}
