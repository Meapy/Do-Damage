//! The game world as the client sees it: the map's tiles, the objects on it, and our player's
//! movement. Ported from the AIR client's `Map`, `Square`, `GameObject` and `Player`, keeping
//! their arithmetic (positions are `f64`, as AS3's `Number`).
//!
//! Times are milliseconds since the game started (`GameSprite.lastUpdate_`).

mod apply;
pub mod combat;
pub mod condition;
mod movement;
pub mod random;

use bsk_data::GameData;
use bsk_proto::{stat, LayerTile, NewTick, ObjectData, StatData, StatValue, Update};
use std::collections::HashMap;

pub use apply::TURRET_HEAD_Z;
pub use combat::{Hit, Impact, Projectile};
pub use movement::{move_speed, MoveInput, GHOST_SPEED, SPEED_STAT};
pub use random::Random;

/// Other objects glide to a tick's positions over this much of the tick's time, so one that
/// moves every tick is still moving when the next tick comes a little late.
const GLIDE_SLACK: f64 = 1.3;

/// How long other objects keep their walk frames after a glide ends, ms, so one walking steadily
/// doesn't flash its standing frame whenever a tick comes late. A tick that leaves it where it
/// was stops them at once.
const WALK_HOLD_MS: i32 = 100;

/// How long the attack frames last after a shot, ms (`GameObject.ATTACK_PERIOD`), and how long
/// one pass through them takes when shots come slower than that.
pub const ATTACK_PERIOD: i32 = 300;

/// The quickest a skin's two-frame cycle (attack or walk) may run, ms: each frame then shows for
/// at least 80 ms, about five frames at 60 Hz. Faster, a high dexterity or speed would restart or
/// alias the cycle on the same frame and the skin would look frozen.
pub const MIN_ANIM_CYCLE: i32 = 160;

/// The tile type of a square nothing has been sent for (`Square.tileType_` default).
pub const NO_TILE: u16 = 255;
/// The Crucible's `Background`: its floors float in open air, so shots fly on over the sky
/// between and through their gaps instead of stopping where the ground ends.
pub const BACKGROUND_OPEN_AIR: u8 = 9;

/// On stacked floors, the furthest the ground may rise or fall between one square and the next
/// for us to walk on (a stair's step is half a tile); more is a wall or a drop (`World.Step` on
/// the server).
pub const STEP: f64 = 0.75;
/// On stacked floors, how far apart in height things can still hit each other
/// (`Entity.LevelReach`).
pub const LEVEL_REACH: f64 = 1.5;
/// A railing (`<Rail>`, its colour) goes along an edge whose ground drops at least this far
/// (`railed`).
pub const RAIL_DROP: f64 = 0.6;

/// A square of a floor changed (`World::patch_floors`): its floor, its square (`x + y *
/// width`), its ground before and after (`NO_TILE`: none).
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct FloorChange {
    pub level: u8,
    pub index: u32,
    pub was: u16,
    pub now: u16,
}

/// A world of floors stacked one above another (`Layers`): the map is the lowest, and each floor
/// above it `height` tiles above the one below. Everything then has a height (`GameObj.z`): it
/// walks on the floor at its height, and only hits and is hit by what is on its own.
pub struct Levels {
    pub height: f64,
    /// The floors above the map, their squares' ground (`NO_TILE` where there is none).
    upper: Vec<Vec<u16>>,
}

pub struct GameObj {
    pub id: i32,
    pub object_type: u16,
    pub x: f64,
    pub y: f64,
    tick_x: f64,
    tick_y: f64,
    pos_at_tick_x: f64,
    pos_at_tick_y: f64,
    move_x: f64,
    move_y: f64,
    last_tick_update_time: i32,
    /// How long the glide to the tick position takes, ms.
    glide_ms: f64,
    /// Every stat the server has sent, latest value.
    pub stats: rustc_hash::FxHashMap<u8, StatValue>,
    stat_updated_at: rustc_hash::FxHashMap<u8, i32>,
    /// Whether it shows its walk frames: we hold a direction, or it glides (or just did) to a
    /// tick that moved it.
    pub moving: bool,
    /// Until when it walks (other objects; `WALK_HOLD_MS` past the glide's end).
    walk_until: i32,
    /// How fast it walks, tiles/ms (for the walk frames' pace): our move speed, or how far the
    /// server moved it over the last tick.
    pub walk_speed: f64,
    /// The direction it last moved in, radians (for facing).
    pub facing: f64,
    /// The way it's going, easing round as it turns (`<Heading/>`: art seen from above).
    pub heading: Option<f64>,
    /// When it last attacked and toward which world angle (for the attack frames).
    pub attack_start: i32,
    pub attack_angle: f64,
    /// How high it stands, in tiles, on stacked floors (0 elsewhere), and on which floor: ours as
    /// we walk, others' from the server's HEIGHT stat on the ground where they are.
    pub z: f64,
    pub level: u8,
    /// When the attack frames' current pass began, and how long a pass takes (ms): the time
    /// between shots, kept between `MIN_ANIM_CYCLE` and `ATTACK_PERIOD`.
    attack_cycle_start: i32,
    attack_cycle: i32,
    /// Killed by one of our shots, before the server says so, and when (the projectile clock).
    pub dead: bool,
    pub dead_at: i32,
    /// Its `<Animation>` state, and the (animation, frame) showing now.
    animations: bsk_data::Animations,
    pub anim_frame: Option<(usize, usize)>,
}

impl GameObj {
    pub fn stat_int(&self, id: u8) -> Option<i32> {
        match self.stats.get(&id) {
            Some(StatValue::Int(v)) => Some(*v),
            _ => None,
        }
    }

    /// A countdown stat, adjusted for the time since the server last sent it.
    pub fn stat_int_remaining(&self, id: u8, time: i32) -> Option<i32> {
        let value = self.stat_int(id)?;
        if value < 0 {
            return None;
        }
        let updated_at = *self.stat_updated_at.get(&id)?;
        Some(
            value
                .saturating_sub(time.saturating_sub(updated_at).max(0))
                .max(0),
        )
    }

    /// The height the server gives it (`stat::HEIGHT`), in tiles.
    pub fn stat_height(&self) -> f64 {
        self.stat_int(stat::HEIGHT).unwrap_or(0) as f64 / 1000.0
    }

    pub fn stat_str(&self, id: u8) -> Option<&str> {
        match self.stats.get(&id) {
            Some(StatValue::Str(s)) => Some(s),
            _ => None,
        }
    }

    pub fn name(&self) -> Option<&str> {
        self.stat_str(stat::NAME).filter(|n| !n.is_empty())
    }

    /// A player who died and lingers at their grave as a ghost (`stat::GHOST`).
    pub fn is_ghost(&self) -> bool {
        self.stat_int(stat::GHOST).is_some_and(|g| g > 0)
    }

    /// Whose pet this is (`PetOwner`, a player's object id), if it's a pet.
    pub fn pet_owner(&self) -> Option<i32> {
        self.stat_int(143)
    }

    /// Condition effects, first and second batch.
    pub fn conditions(&self) -> [u32; 2] {
        [self.stat_int(29).unwrap_or(0) as u32, self.stat_int(120).unwrap_or(0) as u32]
    }

    /// It attacked toward `angle` at `time`. A shot starts the attack frames over only once the
    /// pass under way is done and back on its first frame, at the pace the shots come; quicker
    /// shots leave the frames running, so both always show. It goes on facing the way it shot
    /// until it next moves, rather than turning back to the way it last walked.
    pub fn note_attack(&mut self, time: i32, angle: f64) {
        self.facing = angle;
        let interval = time.saturating_sub(self.attack_start);
        let since = time.saturating_sub(self.attack_cycle_start);
        let attacking = interval < ATTACK_PERIOD;
        let on_first = since.rem_euclid(self.attack_cycle) * 2 < self.attack_cycle;
        if !attacking || (since >= self.attack_cycle && on_first) {
            self.attack_cycle = if attacking { interval.clamp(MIN_ANIM_CYCLE, ATTACK_PERIOD) } else { ATTACK_PERIOD };
            self.attack_cycle_start = time;
        }
        self.attack_start = time;
        self.attack_angle = angle;
    }

    /// How far through a pass of the attack frames it is at `time` (0 to 1), or `None` once it
    /// hasn't attacked for `ATTACK_PERIOD`.
    pub fn attack_phase(&self, time: i32) -> Option<f64> {
        (time < self.attack_start + ATTACK_PERIOD)
            .then(|| (time - self.attack_cycle_start).rem_euclid(self.attack_cycle) as f64 / self.attack_cycle as f64)
    }

    fn apply_stats(&mut self, stats: &[StatData], time: i32) {
        for s in stats {
            self.stats.insert(s.id, s.value.clone());
            if stat::is_expiry(s.id) {
                self.stat_updated_at.insert(s.id, time);
            }
        }
    }
}

/// Numbers each World made, so caches can tell a new map from the old one.
static NEXT_WORLD_ID: std::sync::atomic::AtomicU64 = std::sync::atomic::AtomicU64::new(1);

pub struct World {
    pub width: i32,
    pub height: i32,
    pub name: String,
    /// Different for every World made.
    id: u64,
    tiles: Vec<u16>,
    /// The squares whose tile was set or changed, in order (for caches of what's drawn there).
    tile_log: Vec<u32>,
    /// Squares a tile has been set on (`Map.squares_` entries that exist).
    known: Vec<bool>,
    /// The static object standing on each square (`Square.obj_`).
    occupant: rustc_hash::FxHashMap<(i32, i32), i32>,
    /// On stacked floors: the floors above the map, and the static objects standing on them.
    pub levels: Option<Levels>,
    /// On stacked floors, every floor above the lowest drawn see-through (`/floors`, to test: to
    /// see what is under them).
    pub see_through: bool,
    level_occupant: rustc_hash::FxHashMap<(i32, i32, u8), i32>,
    /// How many times the floors above the map have come (`set_layers`): for caches of what's
    /// drawn on them.
    layers_gen: u32,
    /// Squares of any floor changed since we came (`patch_floors`): which floor, which square
    /// (`x + y * width`), and its ground before and after (`NO_TILE`: none), oldest first, for
    /// what's shown as ground comes and goes (`particles::duat_ground`).
    floor_log: Vec<FloorChange>,
    /// On stacked floors, put (a Goto) where our squares haven't come yet, so our floor isn't
    /// known: our height comes from the server's (our `Height` stat) or, once the squares come,
    /// from the ground (`climb`).
    lost_height: Option<(f64, f64)>,
    /// On stacked floors, the ticks left to take our height from the server after a Goto (a teleport
    /// to someone on another floor, a summon): the server sends it with the Goto's next tick.
    await_height: u8,
    /// The world's `Background` (MapInfo): what is drawn where there is no ground (`SKY_SUNSET`).
    pub background: u8,
    /// A realm (the realm or Realm 2): the Realm Bond holds, and a Realmforged weapon does more
    /// (`bsk_data::realm`, the server's `Player.InRealm`).
    pub realm_bond: bool,
    pub objects: rustc_hash::FxHashMap<i32, GameObj>,
    /// Our player's object id.
    pub me: Option<i32>,
    /// In a picture of someone else's world (the Nexus's Scrying Glass), the player it follows:
    /// what we'd see as them (floors over them see-through), though we don't play them.
    pub watched: Option<i32>,
    /// An object monsters' shots fly through: a replay's player, whose hits come from the
    /// recording, each with its shot (`app/src/replay/sync.rs`).
    pub untouchable: Option<i32>,
    pub last_tick_id: i32,
    /// When other objects were last moved (`update`): where a new tick's glide starts from.
    last_update: Option<i32>,
    /// The ground's effect on our speed (`Player.moveMultiplier_`), and sinking.
    move_multiplier: f64,
    /// The speed of the ground under us, before sinking (`on_move`).
    ground_speed: f64,
    sink_level: i32,
    /// Our velocity carried over from the last step (tiles/ms), for sliding on slippery ground
    /// (`<SlideAmount>`, the Ice Tomb's lake ice).
    slide: (f64, f64),
    /// The way our keys walk us, a world angle, or none standing still (or held there): a wall or a
    /// push doesn't change it. A Blademaster's cut depends on it.
    pub heading: Option<f64>,
    pub projectiles: Vec<Projectile>,
    /// Where projectiles struck since the app last took them (for the sparks).
    pub impacts: Vec<combat::Impact>,
    /// Seeded with the map's seed: shot and ground damage rolls, in step with the server's.
    pub random: Random,
    /// Our next shot's bullet id (`GameObject.getBulletId`, from 1).
    pub next_bullet_id: i32,
    /// Our weapon's volleys so far: a weapon with `<AlternateProjectiles/>` fires its projectiles
    /// in turn, counted as the server counts them (`Player.NoteWeaponShot`).
    pub weapon_volleys: i32,
    /// When the last Battle Mage bolts flew (the imprint, `bsk_data::imprint`).
    pub last_bolts: Option<i32>,
    anim_seed: u32,
    last_ground_damage: HashMap<(i32, i32), i32>,
    /// We died and linger at our grave: we drift through walls at `movement::GHOST_SPEED`, and
    /// nothing hits us.
    pub ghost: bool,
    /// Where our ghost drifts by itself (after the player it follows), while no key is held.
    pub ghost_to: Option<(f64, f64)>,
    /// Monsters' shots that hurt us lately: when, and what their stack has dealt
    /// (`combat::stacked_on`).
    recent_hits: Vec<(Projectile, i32, i32)>,
}

impl World {
    pub fn new(width: i32, height: i32, name: &str, seed: u32) -> Self {
        let n = (width.max(0) * height.max(0)) as usize;
        Self {
            width,
            height,
            name: name.to_owned(),
            id: NEXT_WORLD_ID.fetch_add(1, std::sync::atomic::Ordering::Relaxed),
            tiles: vec![NO_TILE; n],
            tile_log: Vec::new(),
            known: vec![false; n],
            occupant: Default::default(),
            levels: None,
            see_through: false,
            level_occupant: Default::default(),
            layers_gen: 0,
            floor_log: Vec::new(),
            lost_height: None,
            await_height: 0,
            background: 0,
            realm_bond: false,
            objects: Default::default(),
            me: None,
            watched: None,
            untouchable: None,
            last_tick_id: -1,
            last_update: None,
            move_multiplier: 1.0,
            ground_speed: 1.0,
            sink_level: 0,
            slide: (0.0, 0.0),
            heading: None,
            projectiles: Vec::new(),
            impacts: Vec::new(),
            random: Random::new(seed),
            next_bullet_id: 1,
            weapon_volleys: 0,
            last_bolts: None,
            anim_seed: 0x9E37_79B9,
            last_ground_damage: HashMap::new(),
            ghost: false,
            ghost_to: None,
            recent_hits: Vec::new(),
        }
    }

    fn index(&self, x: i32, y: i32) -> Option<usize> {
        (x >= 0 && y >= 0 && x < self.width && y < self.height).then(|| (x + y * self.width) as usize)
    }

    /// The tile type at a square, if one has been sent.
    pub fn tile(&self, x: i32, y: i32) -> Option<u16> {
        self.index(x, y).filter(|&i| self.known[i]).map(|i| self.tiles[i])
    }

    /// `NO_TILE` is ground gone (the Black Between's causeway in the fight): the square goes back
    /// to never sent, as the void's are, so the sky shows there and it can't be walked on.
    pub fn set_tile(&mut self, x: i32, y: i32, tile_type: u16) {
        if tile_type == NO_TILE {
            if let Some(i) = self.index(x, y).filter(|&i| self.known[i]) {
                self.tiles[i] = NO_TILE;
                self.known[i] = false;
                self.tile_log.push(i as u32);
            }
            return;
        }
        if let Some(i) = self.index(x, y) {
            if !self.known[i] || self.tiles[i] != tile_type {
                self.tile_log.push(i as u32);
            }
            self.tiles[i] = tile_type;
            self.known[i] = true;
        }
    }

    /// `Layers`: this is a world of stacked floors, these the floors above the map.
    pub fn set_layers(&mut self, height: f64, tiles: &[LayerTile]) {
        let n = (self.width.max(0) * self.height.max(0)) as usize;
        let count = tiles.iter().map(|t| t.level as usize).max().unwrap_or(0);
        let mut upper = vec![vec![NO_TILE; n]; count];
        for t in tiles {
            match (t.level as usize).checked_sub(1) {
                Some(level) => {
                    if let Some(i) = self.index(t.x as i32, t.y as i32) {
                        upper[level][i] = t.tile_type;
                    }
                }
                // the map's own squares, all of them up front (the islands' rock is worked out
                // from a floor's every square)
                None => self.set_tile(t.x as i32, t.y as i32, t.tile_type),
            }
        }
        self.levels = Some(Levels { height, upper });
        self.layers_gen = self.layers_gen.wrapping_add(1);
        // the static objects already here go on their floors
        let ids: Vec<i32> = self.objects.keys().copied().collect();
        for id in ids {
            self.restand(id);
        }
    }

    /// `FloorTiles`: squares of the floors changed while we're here (the Duat's map built as the
    /// run gets there). The map's own go in its tile log, as `Update`'s do; the floors' above
    /// it too (the caches of what's drawn work out each logged square again, on every floor).
    pub fn patch_floors(&mut self, tiles: &[LayerTile]) {
        for t in tiles {
            let Some(i) = self.index(t.x as i32, t.y as i32) else { continue };
            let level = t.level as usize;
            let was = self.level_tile(t.level, t.x as i32, t.y as i32).unwrap_or(NO_TILE);
            if level == 0 {
                self.set_tile(t.x as i32, t.y as i32, t.tile_type);
            } else {
                let n = self.tiles.len();
                let Some(levels) = self.levels.as_mut() else { continue };
                while levels.upper.len() < level {
                    levels.upper.push(vec![NO_TILE; n]);
                }
                levels.upper[level - 1][i] = t.tile_type;
                self.tile_log.push(i as u32);
            }
            if was != t.tile_type {
                self.floor_log.push(FloorChange { level: t.level, index: i as u32, was, now: t.tile_type });
            }
        }
    }

    /// The squares of the floors changed since we came (`patch_floors`), oldest first.
    pub fn floor_log(&self) -> &[FloorChange] {
        &self.floor_log
    }

    /// Changes each time the floors above the map come (`set_layers`).
    pub fn layers_gen(&self) -> u32 {
        self.layers_gen
    }

    /// How many floors there are (1 on a flat map).
    pub fn level_count(&self) -> usize {
        self.levels.as_ref().map_or(1, |l| l.upper.len() + 1)
    }

    /// A square's ground on a floor (0 the map).
    pub fn level_tile(&self, level: u8, x: i32, y: i32) -> Option<u16> {
        if level == 0 {
            return self.tile(x, y);
        }
        let i = self.index(x, y)?;
        let t = *self.levels.as_ref()?.upper.get(level as usize - 1)?.get(i)?;
        (t != NO_TILE).then_some(t)
    }

    /// How high the ground of a square on a floor is: the floor's height plus its ground's lift.
    pub fn surface(&self, level: u8, x: i32, y: i32, data: &GameData) -> Option<f64> {
        let tile = self.level_tile(level, x, y).filter(|&t| t != NO_TILE)?;
        let base = self.levels.as_ref().map_or(0.0, |l| l.height * level as f64);
        Some(base + data.grounds.get(&tile).map_or(0.0, |g| g.lift))
    }

    /// On stacked floors, the floor holding square (x, y) for something at height z: the one
    /// whose ground is nearest, within `STEP`. Always the map on a flat one.
    pub fn level_at(&self, x: i32, y: i32, z: f64, data: &GameData) -> Option<u8> {
        if self.levels.is_none() {
            return Some(0);
        }
        let mut best: Option<(f64, u8)> = None;
        for level in 0..self.level_count() as u8 {
            if let Some(s) = self.surface(level, x, y, data) {
                let d = (s - z).abs();
                if d <= STEP && best.is_none_or(|(b, _)| d < b) {
                    best = Some((d, level));
                }
            }
        }
        best.map(|(_, level)| level)
    }

    /// The floor at square (x, y) whose ground is nearest height z, however far.
    pub fn nearest_level(&self, x: i32, y: i32, z: f64, data: &GameData) -> Option<u8> {
        (0..self.level_count() as u8)
            .filter_map(|l| self.surface(l, x, y, data).map(|s| ((s - z).abs(), l)))
            .min_by(|a, b| a.0.total_cmp(&b.0))
            .map(|(_, l)| l)
    }

    /// The static object standing on a square of a floor.
    pub fn occupant_at(&self, level: u8, x: i32, y: i32) -> Option<&GameObj> {
        if level == 0 {
            return self.occupant(x, y);
        }
        self.level_occupant.get(&(x, y, level)).and_then(|id| self.objects.get(id))
    }

    /// Square (x, y) for something at height z: its ground and what stands on it, on the floor
    /// at that height (neither if there is none). The map's square on a flat map.
    pub fn square_at(&self, x: i32, y: i32, z: f64, data: &GameData) -> (Option<u16>, Option<&GameObj>) {
        if self.levels.is_none() {
            return (self.tile(x, y), self.occupant(x, y));
        }
        match self.level_at(x, y, z, data) {
            Some(level) => (self.level_tile(level, x, y), self.occupant_at(level, x, y)),
            None => (None, None),
        }
    }

    /// Whether the ground at (x, y), `s` high, drops toward its side (nx, ny): nothing beside it
    /// as high (within `by`), on any floor.
    #[allow(clippy::too_many_arguments)]
    pub fn drops(&self, x: i32, y: i32, s: f64, nx: i32, ny: i32, by: f64, data: &GameData) -> bool {
        !(0..self.level_count() as u8).filter_map(|l| self.surface(l, x + nx, y + ny, data)).any(|v| v >= s - by)
    }

    /// Whether the ground of floor `level` at (x, y) has a railing along its side toward (nx, ny):
    /// it has a `<Rail>` and drops there by `RAIL_DROP`, or over water (slow ground: a pond under a
    /// little bridge) by its `<RailDrop>`; not at a bridge's ends, where it steps down to its
    /// banks. The view draws it (`view::floors`), and it stops us (`movement`).
    pub fn railed(&self, level: u8, x: i32, y: i32, nx: i32, ny: i32, data: &GameData) -> bool {
        let Some(g) = self.level_tile(level, x, y).and_then(|t| data.grounds.get(&t)) else { return false };
        if !g.xml.has("Rail") {
            return false;
        }
        let Some(s) = self.surface(level, x, y, data) else { return false };
        if self.drops(x, y, s, nx, ny, RAIL_DROP, data) {
            return true;
        }
        let rail_drop = g.xml.number("RailDrop", RAIL_DROP);
        self.drops(x, y, s, nx, ny, rail_drop, data)
            && self.level_at(x + nx, y + ny, s, data).and_then(|l| self.level_tile(l, x + nx, y + ny)).and_then(|t| data.grounds.get(&t)).is_some_and(|g| g.speed < 1.0)
    }

    /// Whether an object is on our floor (always, on a flat map): what we can interact with, and
    /// the signs and boards that show over things, are only those on it.
    pub fn on_my_floor(&self, obj: &GameObj) -> bool {
        self.levels.is_none() || self.player().is_none_or(|me| (obj.z - me.z).abs() <= LEVEL_REACH)
    }

    /// Our height (0 on a flat map).
    pub fn my_z(&self) -> f64 {
        self.player().map_or(0.0, |p| p.z)
    }

    /// On stacked floors, where everything other than us stands: the floor at the height the
    /// server gives, and the ground's height there (so it climbs a stair as it glides up).
    fn settle_heights(&mut self, data: &GameData) {
        let Some(h) = self.levels.as_ref().map(|l| l.height) else { return };
        let ids: Vec<i32> = self.objects.keys().copied().filter(|&id| Some(id) != self.me).collect();
        for id in ids {
            let Some(o) = self.objects.get(&id) else { continue };
            if data.objects.get(&o.object_type).is_some_and(|d| d.is_static) {
                continue;
            }
            let (x, y, target) = (o.x, o.y, o.stat_height());
            let level = self.level_at(x as i32, y as i32, target, data).unwrap_or((target / h).round().max(0.0) as u8);
            let z = self.surface(level, x as i32, y as i32, data).unwrap_or(target);
            if let Some(o) = self.objects.get_mut(&id) {
                (o.z, o.level) = (z, level);
            }
        }
    }

    /// Different for every World made.
    pub fn id(&self) -> u64 {
        self.id
    }

    /// Every square a tile has been sent for, with its tile: kept when we leave, to give the map
    /// back if we come again (`restore_squares`).
    pub fn known_squares(&self) -> Vec<(u32, u16)> {
        self.known.iter().enumerate().filter(|(_, k)| **k).map(|(i, _)| (i as u32, self.tiles[i])).collect()
    }

    /// The squares `known_squares` kept, on the same map again; ones sent since stay as sent.
    pub fn restore_squares(&mut self, squares: &[(u32, u16)]) {
        for &(i, tile) in squares {
            let i = i as usize;
            if i < self.known.len() && !self.known[i] {
                self.tiles[i] = tile;
                self.known[i] = true;
                self.tile_log.push(i as u32);
            }
        }
    }

    /// The squares (`x + y * width`) whose tile was set or changed, oldest first.
    pub fn tile_log(&self) -> &[u32] {
        &self.tile_log
    }

    pub fn occupant(&self, x: i32, y: i32) -> Option<&GameObj> {
        self.occupant.get(&(x, y)).and_then(|id| self.objects.get(id))
    }

    pub fn player(&self) -> Option<&GameObj> {
        self.me.and_then(|id| self.objects.get(&id))
    }

    /// Another player's pet (ours is ours).
    pub fn others_pet(&self, obj: &GameObj) -> bool {
        obj.pet_owner().is_some_and(|owner| Some(owner) != self.me)
    }

    /// Whether `id` is another player's pet.
    pub fn is_others_pet(&self, id: i32) -> bool {
        self.objects.get(&id).is_some_and(|o| self.others_pet(o))
    }

    /// `Update`: new tiles, new objects, removed objects.
    pub fn apply_update(&mut self, update: &Update, data: &GameData, time: i32) {
        for t in update.tiles.iter() {
            self.set_tile(t.x as i32, t.y as i32, t.tile_type as u16);
        }
        // our floor, now its squares have come
        if let Some((x, y)) = self.lost_height {
            if !update.tiles.is_empty() && self.player().is_some_and(|p| (p.x - x).abs() < 1e-6 && (p.y - y).abs() < 1e-6) && self.climb(x, y, data) {
                self.lost_height = None;
            }
        }
        for o in update.new_objs.iter() {
            self.add_object(o, data, time);
        }
        for id in update.drops.iter() {
            self.remove_object(*id);
        }
    }

    fn add_object(&mut self, o: &ObjectData, data: &GameData, time: i32) {
        let (x, y) = (o.status.pos.x as f64, o.status.pos.y as f64);
        let id = o.status.object_id;
        self.remove_object(id);
        let mut obj = GameObj {
            id,
            object_type: o.object_type as u16,
            x,
            y,
            tick_x: x,
            tick_y: y,
            pos_at_tick_x: x,
            pos_at_tick_y: y,
            move_x: 0.0,
            move_y: 0.0,
            last_tick_update_time: time,
            glide_ms: 0.0,
            stats: Default::default(),
            stat_updated_at: Default::default(),
            moving: false,
            walk_until: i32::MIN / 2,
            walk_speed: 0.0,
            facing: 0.0,
            heading: None,
            attack_start: i32::MIN / 2,
            attack_angle: 0.0,
            attack_cycle_start: i32::MIN / 2,
            attack_cycle: ATTACK_PERIOD,
            dead: false,
            dead_at: 0,
            animations: Default::default(),
            anim_frame: None,
            z: 0.0,
            level: 0,
        };
        obj.apply_stats(&o.status.stats, time);
        if let Some(h) = self.levels.as_ref().map(|l| l.height) {
            obj.z = obj.stat_height();
            obj.level = (obj.z / h).round().max(0.0) as u8;
        }
        self.objects.insert(id, obj);
        self.place(id, x, y, data);
    }

    pub fn remove_object(&mut self, id: i32) {
        if let Some(obj) = self.objects.remove(&id) {
            let key = (obj.x as i32, obj.y as i32);
            if self.occupant.get(&key) == Some(&id) {
                self.occupant.remove(&key);
            }
            let key = (key.0, key.1, obj.level);
            if self.level_occupant.get(&key) == Some(&id) {
                self.level_occupant.remove(&key);
            }
        }
    }

    /// An object already here when the floors came (`set_layers`): its height, and a static
    /// one onto its floor's squares.
    fn restand(&mut self, id: i32) {
        let Some(h) = self.levels.as_ref().map(|l| l.height) else { return };
        let Some(o) = self.objects.get_mut(&id) else { return };
        o.z = o.stat_height();
        o.level = (o.z / h).round().max(0.0) as u8;
        let (key, level) = ((o.x as i32, o.y as i32), o.level);
        if level > 0 && self.occupant.get(&key) == Some(&id) {
            self.occupant.remove(&key);
            self.level_occupant.insert((key.0, key.1, level), id);
        }
    }

    /// `GameObject.moveTo`: set the position, and for static objects claim the square.
    fn place(&mut self, id: i32, x: f64, y: f64, data: &GameData) -> bool {
        if x < 0.0 || y < 0.0 || x >= self.width as f64 || y >= self.height as f64 {
            return false;
        }
        let Some(obj) = self.objects.get_mut(&id) else { return false };
        let old = (obj.x as i32, obj.y as i32);
        obj.x = x;
        obj.y = y;
        let is_static = data.objects.get(&obj.object_type).is_some_and(|d| d.is_static);
        if is_static && obj.level > 0 {
            let (old, level) = ((old.0, old.1, obj.level), obj.level);
            if self.level_occupant.get(&old) == Some(&id) {
                self.level_occupant.remove(&old);
            }
            self.level_occupant.insert((x as i32, y as i32, level), id);
        } else if is_static {
            if self.occupant.get(&old) == Some(&id) {
                self.occupant.remove(&old);
            }
            self.occupant.insert((x as i32, y as i32), id);
        }
        true
    }

    /// `NewTick`: other objects head for their new positions over the tick; stats change.
    ///
    /// Unlike `GameObject.onTickPos`, the glide starts wherever the object is drawn (no jump back
    /// to the last target), takes a little longer than the tick (`GLIDE_SLACK`), and stops at
    /// the target. So a monster walking steadily keeps moving when the next tick is a few ms
    /// late, never runs past where the server has it and then back, and never jumps.
    pub fn apply_new_tick(&mut self, tick: &NewTick, time: i32) {
        // The glide starts from where objects were last drawn, at the time they were drawn there.
        let start = self.last_update.unwrap_or(time).min(time);
        for s in tick.statuses.iter() {
            let is_me = Some(s.object_id) == self.me;
            let Some(obj) = self.objects.get_mut(&s.object_id) else { continue };
            if tick.tick_time != 0 && !is_me {
                let (dx, dy) = (s.pos.x as f64 - obj.tick_x, s.pos.y as f64 - obj.tick_y);
                obj.last_tick_update_time = start;
                obj.tick_x = s.pos.x as f64;
                obj.tick_y = s.pos.y as f64;
                obj.pos_at_tick_x = obj.x;
                obj.pos_at_tick_y = obj.y;
                obj.glide_ms = tick.tick_time as f64 * GLIDE_SLACK;
                obj.move_x = (obj.tick_x - obj.pos_at_tick_x) / obj.glide_ms;
                obj.move_y = (obj.tick_y - obj.pos_at_tick_y) / obj.glide_ms;
                // Walk frames while it glides; past the glide's end too if this tick moved it.
                let glide_end = start + obj.glide_ms as i32;
                if dx != 0.0 || dy != 0.0 {
                    obj.walk_until = glide_end + WALK_HOLD_MS;
                    obj.walk_speed = dx.hypot(dy) / tick.tick_time as f64;
                } else {
                    // It stopped: it walks the rest of the way, if any, then stands.
                    let rest = if obj.move_x == 0.0 && obj.move_y == 0.0 { start } else { glide_end };
                    obj.walk_until = obj.walk_until.min(rest);
                }
            }
            obj.apply_stats(&s.stats, time);
            // put somewhere our floor isn't known yet, or just moved there by the server: the
            // server's height for us
            if is_me && (self.lost_height.is_some() || self.await_height > 0) && s.stats.iter().any(|st| st.id == stat::HEIGHT) {
                if let Some(h) = self.levels.as_ref().map(|l| l.height) {
                    obj.z = obj.stat_height();
                    obj.level = (obj.z / h).round().max(0.0) as u8;
                    self.lost_height = None;
                    self.await_height = 0;
                }
            }
        }
        self.await_height = self.await_height.saturating_sub(1);
        self.last_tick_id = tick.tick_id;
    }

    /// `Goto`: an object (often us) is moved at once.
    pub fn apply_goto(&mut self, id: i32, x: f64, y: f64, time: i32, data: &GameData) {
        if self.place(id, x, y, data) {
            // on stacked floors, we stand on the ground where we're put (a move put back by the
            // server would otherwise leave our height where it went)
            if Some(id) == self.me && !self.climb(x, y, data) && self.levels.is_some() {
                self.lost_height = Some((x, y));
            }
            // the floor we were put on is the server's (a teleport to someone at the Sky Bar lands
            // there, not under it): its height comes with the next tick or two
            if Some(id) == self.me && self.levels.is_some() {
                self.await_height = 3;
            }
            if let Some(o) = self.objects.get_mut(&id) {
                o.last_tick_update_time = time;
                (o.tick_x, o.tick_y, o.pos_at_tick_x, o.pos_at_tick_y) = (x, y, x, y);
                (o.move_x, o.move_y) = (0.0, 0.0);
                o.walk_until = time;
            }
        }
    }

    /// Advance to `time`: other objects glide toward their tick positions; our player walks.
    /// Returns our new position if it changed.
    pub fn update(&mut self, time: i32, dt: i32, input: &MoveInput, data: &GameData) -> Option<(f64, f64)> {
        self.animate(time, data);
        self.last_update = Some(time);
        let ids: Vec<i32> = self.objects.keys().copied().filter(|&id| Some(id) != self.me).collect();
        for id in ids {
            let Some(o) = self.objects.get_mut(&id) else { continue };
            o.moving = time < o.walk_until;
            if o.move_x == 0.0 && o.move_y == 0.0 {
                continue;
            }
            let to = o.move_y.atan2(o.move_x);
            o.heading = Some(o.heading.map_or(to, |h| {
                use std::f64::consts::PI;
                let off = (to - h + PI).rem_euclid(2.0 * PI) - PI;
                h + off * (1.0 - (-dt.max(0) as f64 / 70.0).exp())
            }));
            let tick_dt = (time - o.last_tick_update_time).max(0) as f64;
            let (nx, ny) = if tick_dt >= o.glide_ms {
                // Arrived: it waits there for the next tick.
                (o.move_x, o.move_y) = (0.0, 0.0);
                (o.tick_x, o.tick_y)
            } else {
                o.facing = o.move_y.atan2(o.move_x);
                (o.pos_at_tick_x + tick_dt * o.move_x, o.pos_at_tick_y + tick_dt * o.move_y)
            };
            self.place(id, nx, ny, data);
        }
        self.settle_heights(data);
        self.walk(dt, input, data)
    }
}

impl World {
    /// An enemy shot toward `angle`: it turns to it, unless it's one that goes on facing the way it
    /// moves (`<DontFaceAttacks/>`).
    pub fn enemy_attacked(&mut self, id: i32, time: i32, angle: f64, data: &GameData) {
        let Some(o) = self.objects.get_mut(&id) else { return };
        let was = o.facing;
        o.note_attack(time, angle);
        if data.objects.get(&o.object_type).is_some_and(|d| d.dont_face_attacks) {
            o.facing = was;
        }
    }

    /// Steps `<Animation>`s (`Animations.getTexture`); characters with walk frames have none.
    fn animate(&mut self, time: i32, data: &GameData) {
        let seed = &mut self.anim_seed;
        let mut random = || {
            // xorshift32: the AIR client uses Math.random here, so any source will do.
            *seed ^= *seed << 13;
            *seed ^= *seed >> 17;
            *seed ^= *seed << 5;
            (*seed >> 8) as f64 / (1u32 << 24) as f64
        };
        for o in self.objects.values_mut() {
            let Some(desc) = data.objects.get(&o.object_type) else { continue };
            if !desc.animations.is_empty() {
                o.anim_frame = o.animations.frame(&desc.animations, time, &mut random);
            }
        }
    }
}

#[cfg(test)]
mod tests;
