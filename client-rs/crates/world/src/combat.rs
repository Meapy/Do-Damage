//! Projectiles and hits (`Projectile.as`, `Player.shoot`/`doShoot`, `GameObject.damageWithDefense`),
//! with AS3's arithmetic. The world reports what the client must tell the server as [`Hit`]s.

use crate::condition::{self, has};
use crate::{GameObj, World, LEVEL_REACH, NO_TILE};
use bsk_data::{imprint, realm, shiny, wisdom};
use bsk_data::{GameData, ObjectClass, ProjectileDesc};
use std::collections::HashSet;
use std::f64::consts::PI;

const MIN_ATTACK_FREQ: f64 = 0.0015;
const MAX_ATTACK_FREQ: f64 = 0.008;
const MIN_ATTACK_MULT: f64 = 0.5;
const MAX_ATTACK_MULT: f64 = 2.0;
/// `GameObject.radius_`: every object is hit within half a tile.
const HIT_RADIUS: f64 = 0.5;
/// How long a monster we think our shot killed waits for the server to remove it. The server
/// can deal less than we reckoned (it turned invulnerable or healed before the shot arrived, its
/// damage roll differs from ours, or it works out defense differently); kept marked dead, it
/// could no longer be shot and its own shots were dropped, so after this it's a target again.
const UNCONFIRMED_KILL_MS: i32 = 1000;

const STAT_HP: u8 = 1;
const STAT_INVENTORY_0: u8 = 8;
/// `INVDATA0`: the weapon's item data (its imprints).
const STAT_INVENTORY_DATA_0: u8 = 122;
/// `INVDATA1`: the ability's item data (a Realmforged one's temper).
const STAT_INVENTORY_DATA_1: u8 = 123;
const STAT_ATTACK: u8 = 20;
const STAT_DEFENSE: u8 = 21;
const STAT_DEXTERITY: u8 = 28;
const STAT_WISDOM: u8 = 27;

#[derive(Debug, Clone)]
pub struct Projectile {
    pub owner_id: i32,
    pub bullet_id: i32,
    /// The weapon or monster that fired it, and which of its projectiles.
    pub container_type: u16,
    pub bullet_type: i32,
    pub angle: f64,
    /// Where it points as it flies: its angle, or for a shot that weaves, swerves, loops or comes
    /// back, the way it's moving now, so its sprite leads with its tip ([`Projectile::heading_at`]).
    pub heading: f64,
    pub start_time: i32,
    pub start_x: f64,
    pub start_y: f64,
    pub speed_mul: f64,
    pub damage: i32,
    /// Monsters' projectiles hurt players; players' hurt monsters.
    pub damages_players: bool,
    pub x: f64,
    pub y: f64,
    pub z: f64,
    /// On stacked floors, the height of the floor it flies along (its shooter's when fired): it
    /// stops where that floor ends and only hits what stands on it.
    pub floor: f64,
    /// How long it flies, when the weapon's imprints change it (else its description's), and
    /// whether they stop it piercing.
    pub life: Option<i32>,
    pub no_pierce: bool,
    /// The object it looks like when not its projectile's own: the imprints' Sigil for a shot
    /// they change (`imprint::Shot::sigil`). Our own shots only; others see the weapon's.
    pub look: Option<u16>,
    hit: HashSet<i32>,
}

/// What a projectile did that the server must hear about.
#[derive(Debug, Clone, PartialEq)]
pub enum Hit {
    /// A monster's projectile hit us: PlayerHit. `pierced`: it ignores defense (`ArmorPiercing`).
    /// `stacked`: it flew on top of a shot that just hit us, and `damage` is only what it adds
    /// to that one ([`stacked_on`]).
    Player { bullet_id: i32, owner_id: i32, damage: i32, pierced: bool, stacked: bool },
    /// Our projectile hit a monster: EnemyHit (`kill` if it should die of it). `pierced`: the shot
    /// ignores defense, or the monster has none left ([`armor_broken`]).
    Enemy { time: i32, bullet_id: i32, target_id: i32, kill: bool, damage: i32, pierced: bool },
    /// A monster's projectile hit something else (another player, an obstacle): OtherHit.
    Other { time: i32, bullet_id: i32, owner_id: i32, target_id: i32 },
    /// A monster's projectile left the map or hit empty ground: SquareHit.
    Square { time: i32, bullet_id: i32, owner_id: i32 },
    /// We stood on damaging ground: GroundDamage.
    Ground { time: i32, x: f64, y: f64, damage: i32 },
}

/// Where a projectile struck, for the sparks it throws (`HitEffect`, `ExplosionEffect`).
#[derive(Debug, Clone, PartialEq)]
pub struct Impact {
    pub x: f64,
    pub y: f64,
    /// The object struck (sparks in its colours, an explosion if it died of it); `None` for an
    /// obstacle, sparks in the projectile's colours.
    pub target: Option<i32>,
    pub kill: bool,
    /// The object (by id) the projectile looks like, its direction and speed.
    pub look: String,
    pub angle: f64,
    pub speed: i32,
    /// Whose pet fired it, for a pet's shot (drawn faintly, as the options say).
    pub pet_owner: Option<i32>,
    /// Another player's shot (not a pet's), drawn as faintly as the options draw those shots.
    pub others: bool,
}

/// Stacked shots, as the server judges them (`Player.StackedShots`): monsters' shots fired within
/// 40 ms of each other, that look the same, point within 4 degrees of each other and are within
/// 0.4 tiles of each other at `time`. They look like one shot, so they hit as one: the strongest.
const STACK_FIRED_WITHIN_MS: i32 = 40;
const STACK_HIT_WITHIN_MS: i32 = 250;
const STACK_OVERLAP_TILES: f64 = 0.4;
const STACK_SAME_ANGLE: f64 = 4.0 * PI / 180.0;

pub fn stacked_on(a: &Projectile, a_desc: &ProjectileDesc, b: &Projectile, b_desc: &ProjectileDesc, time: i32) -> bool {
    if a_desc.object_id != b_desc.object_id || (a.start_time - b.start_time).abs() > STACK_FIRED_WITHIN_MS {
        return false;
    }
    if bound_to_pi(a.angle - b.angle).abs() > STACK_SAME_ANGLE {
        return false;
    }
    let (ax, ay) = a.position_at(a_desc, (time - a.start_time).max(0));
    let (bx, by) = b.position_at(b_desc, (time - b.start_time).max(0));
    (ax - bx).hypot(ay - by) <= STACK_OVERLAP_TILES
}

/// A Mechanic's turret's shot hits in full out to this many tiles, then weaker and weaker, to this
/// share of its damage at the end of its reach (the server's `Turret.FALLOFF_NEAR`, `FALLOFF_FLOOR`).
pub const TURRET_FALLOFF_NEAR: f64 = 3.0;
pub const TURRET_FALLOFF_FLOOR: f64 = 0.5;

/// A turret's shot's damage `dist` tiles from where it was fired, its reach `reach` (the server's
/// `Turret.Falloff`).
pub fn turret_falloff(damage: i32, dist: f64, reach: f64) -> i32 {
    if reach <= TURRET_FALLOFF_NEAR || dist <= TURRET_FALLOFF_NEAR {
        return damage;
    }
    let f = ((dist - TURRET_FALLOFF_NEAR) / (reach - TURRET_FALLOFF_NEAR)).min(1.0);
    (damage as f64 * (1.0 - (1.0 - TURRET_FALLOFF_FLOOR) * f)) as i32
}

/// `Trig.boundToPI`.
pub fn bound_to_pi(a: f64) -> f64 {
    let mut a = a;
    while a < -PI {
        a += 2.0 * PI;
    }
    while a > PI {
        a -= 2.0 * PI;
    }
    a
}

/// `GameObject.damageWithDefense` as the server works it out (`StatsManager.DamageWithDefense`):
/// Armored gives players 1.5x defense and mobs 2x defense, and keeps it against armor piercing and
/// Armor Broken. AS3 truncates to int at each assignment.
pub fn damage_with_defense(damage: i32, defense: i32, armor_piercing: bool, conditions: [u32; 2], player: bool) -> i32 {
    let mut def = defense;
    if has(conditions, condition::ARMORED) {
        if player {
            def += def / 2;
        } else {
            def *= 2;
        }
    } else if armor_piercing || has(conditions, condition::ARMOR_BROKEN) {
        def = 0;
    }
    if has(conditions, condition::EXPOSED) {
        def -= 20;
    }
    let min = damage * 2 / 20;
    let mut d = min.max(damage - def);
    if has(conditions, condition::INVULNERABLE) {
        d = 0;
    }
    if has(conditions, condition::PETRIFIED) {
        d = (d as f64 * 0.9) as i32;
    }
    if has(conditions, condition::CURSE) {
        d = (d as f64 * 1.25) as i32;
    }
    d
}

/// Whether Armor Broken leaves a target no defense: not while it's Armored, which keeps it.
pub fn armor_broken(conditions: [u32; 2]) -> bool {
    has(conditions, condition::ARMOR_BROKEN) && !has(conditions, condition::ARMORED)
}

/// A hit of `damage` (after defense) taken in an Ascendant's forcefield that takes `percent` off:
/// the server's `Player.ShieldedDamage`, the part taken off rounded to the nearest point.
pub fn shielded(damage: i32, percent: i32) -> i32 {
    if damage <= 0 || percent <= 0 {
        return damage;
    }
    damage - (damage * percent + 50) / 100
}

/// Frontline, the sword classes' passive (the server's `Player.Frontline`): every hit (after
/// defense and a forcefield) loses this share, rounded to the nearest point.
pub const FRONTLINE_CUT_PERCENT: i32 = 5;
/// The weapon slot type of swords: a class whose first slot takes them is Frontline.
pub const SWORD_SLOT: i32 = 1;

/// What a hit of `damage` leaves a Frontline class with (`Player.FrontlineCut`).
pub fn frontline(damage: i32) -> i32 {
    if damage <= 0 {
        return damage;
    }
    damage - (damage * FRONTLINE_CUT_PERCENT + 50) / 100
}

/// Whether the class of this object type is Frontline: its first slot takes swords.
pub fn frontline_class(data: &GameData, object_type: u16) -> bool {
    data.objects
        .get(&object_type)
        .and_then(|d| d.xml.text_of("SlotTypes"))
        .and_then(|s| s.split(',').next())
        .and_then(|s| s.trim().parse::<i32>().ok())
        == Some(SWORD_SLOT)
}

/// What overlapping forcefields take off together: the strongest in full, each after it at half
/// the one before (rounded down), at most 90: the server's `Player.StackedShield`.
pub fn stacked_shield(percents: impl IntoIterator<Item = i32>) -> i32 {
    let mut p: Vec<i32> = percents.into_iter().filter(|&p| p > 0).collect();
    p.sort_unstable_by(|a, b| b.cmp(a));
    p.iter().take(30).enumerate().map(|(i, &v)| v >> i).sum::<i32>().min(90)
}

/// How fast a shot turns (`TurnRate`), radians a millisecond.
fn turn_per_ms(desc: &ProjectileDesc) -> f64 {
    desc.turn_rate.to_radians() / 1000.0
}

impl Projectile {
    #[allow(clippy::too_many_arguments)]
    pub fn new(owner_id: i32, bullet_id: i32, container_type: u16, bullet_type: i32, angle: f64, start_time: i32, x: f64, y: f64, speed_mul: f64, damage: i32, damages_players: bool) -> Self {
        Projectile {
            owner_id,
            bullet_id,
            container_type,
            bullet_type,
            angle: bound_to_pi(angle),
            heading: bound_to_pi(angle),
            start_time,
            start_x: x,
            start_y: y,
            speed_mul,
            damage,
            damages_players,
            x,
            y,
            z: 0.5,
            floor: 0.0,
            life: None,
            no_pierce: false,
            look: None,
            hit: HashSet::new(),
        }
    }

    /// The way it's moving `elapsed` ms after it was fired: its angle, turned by its `TurnRate`,
    /// unless its path bends otherwise (`Wavy`, `Parametric`, `Boomerang` or an `Amplitude`), then
    /// the direction between where it is a moment before and where it is.
    pub fn heading_at(&self, desc: &ProjectileDesc, elapsed: i32) -> f64 {
        if !(desc.wavy || desc.parametric || desc.boomerang || desc.amplitude != 0.0 || desc.circle_delay != 0.0) {
            return if desc.turn_rate != 0.0 { bound_to_pi(self.angle + turn_per_ms(desc) * elapsed as f64) } else { self.angle };
        }
        let (a, b) = if elapsed >= 8 { (elapsed - 8, elapsed) } else { (elapsed, elapsed + 8) };
        let ((x0, y0), (x1, y1)) = (self.position_at(desc, a), self.position_at(desc, b));
        if (x1 - x0).hypot(y1 - y0) < 1e-9 {
            return self.heading;
        }
        (y1 - y0).atan2(x1 - x0)
    }

    /// `Projectile.positionAt`.
    pub fn position_at(&self, desc: &ProjectileDesc, elapsed: i32) -> (f64, f64) {
        let (mut x, mut y) = (self.start_x, self.start_y);
        let elapsed = elapsed as f64;
        let lifetime = desc.lifetime as f64;
        let mut dist = desc.distance(elapsed, self.speed_mul);
        let phase = if self.bullet_id.rem_euclid(2) == 0 { 0.0 } else { PI };
        if desc.wavy {
            let theta = self.angle + PI / 64.0 * (phase + 6.0 * PI * elapsed / 1000.0).sin();
            x += dist * theta.cos();
            y += dist * theta.sin();
        } else if desc.parametric {
            let t = elapsed / lifetime * 2.0 * PI;
            let px = t.sin() * if self.bullet_id.rem_euclid(2) != 0 { 1.0 } else { -1.0 };
            let py = (2.0 * t).sin() * if self.bullet_id.rem_euclid(4) < 2 { 1.0 } else { -1.0 };
            let (sin, cos) = self.angle.sin_cos();
            x += (px * cos - py * sin) * desc.magnitude;
            y += (px * sin + py * cos) * desc.magnitude;
        } else if desc.turn_rate != 0.0 {
            // round a circle of radius speed / turn, from its angle on
            let w = turn_per_ms(desc);
            let r = desc.speed as f64 / 10000.0 * self.speed_mul / w;
            let (a0, a1) = (self.angle, self.angle + w * elapsed);
            x += r * (a1.sin() - a0.sin());
            y += r * (a0.cos() - a1.cos());
        } else if desc.circle_delay != 0.0 {
            // straight out, then round where it was fired
            let round = (elapsed - desc.circle_delay).max(0.0);
            let a = self.angle + desc.circle_angle.to_radians() / desc.circle_delay * round;
            dist = desc.distance(elapsed.min(desc.circle_delay), self.speed_mul);
            x += dist * a.cos();
            y += dist * a.sin();
        } else {
            if desc.boomerang {
                let halfway = lifetime * ((desc.speed as f64 * self.speed_mul) / 10000.0) / 2.0;
                if dist > halfway {
                    dist = halfway - (dist - halfway);
                }
            }
            x += dist * self.angle.cos();
            y += dist * self.angle.sin();
            if desc.amplitude != 0.0 {
                let turn = phase + elapsed / lifetime * desc.frequency * 2.0 * PI;
                // a sine, or with `ZigZag` a triangle wave through the same points
                let deflection = desc.amplitude * if desc.zigzag { 2.0 / PI * turn.sin().asin() } else { turn.sin() };
                x += deflection * (self.angle + PI / 2.0).cos();
                y += deflection * (self.angle + PI / 2.0).sin();
            }
        }
        (x, y)
    }
}

/// The id of the body this is the soul of, if it's one (`stat::SOUL_OF`).
pub fn soul_of(o: &GameObj) -> Option<i32> {
    o.stat_int(bsk_proto::stat::SOUL_OF).filter(|&id| id != 0)
}

/// Something shots can hit, as it stands this frame (`World::targets`).
struct Target {
    id: i32,
    /// Whose health a hit on it takes: its own id, or a soul's body's (`World::soul_body`). A shot
    /// that pierces strikes only one of the two.
    flesh: i32,
    x: f64,
    y: f64,
    z: f64,
    /// A monster: players' shots hit it.
    enemy: bool,
    /// A player or a Mechanic's turret: monsters' shots hit it.
    ours: bool,
}

impl World {
    /// The projectile description for a projectile, from its container.
    pub fn projectile_desc<'a>(&self, p: &Projectile, data: &'a GameData) -> Option<&'a ProjectileDesc> {
        data.objects.get(&p.container_type)?.projectiles.get(&p.bullet_type)
    }

    /// Whether a pet (or an ally) fired it: its shots are its owner's, fired from the pet (a
    /// Character), where a player's come from a weapon or ability.
    pub fn pet_shot(&self, p: &Projectile, data: &GameData) -> bool {
        !p.damages_players && data.objects.get(&p.container_type).is_some_and(|c| c.class == ObjectClass::Character)
    }

    pub fn add_projectile(&mut self, mut p: Projectile) {
        p.floor = self.objects.get(&p.owner_id).map_or(0.0, |o| o.z);
        self.projectiles.push(p);
    }

    /// `Player.attackFrequency` (shots per millisecond, before the weapon's rate of fire).
    fn attack_frequency(&self, dexterity: i32, conditions: [u32; 2]) -> f64 {
        if has(conditions, condition::DAZED) {
            return MIN_ATTACK_FREQ;
        }
        let mut f = MIN_ATTACK_FREQ + dexterity as f64 / 75.0 * (MAX_ATTACK_FREQ - MIN_ATTACK_FREQ);
        if has(conditions, condition::BERSERK) {
            f *= 1.25;
        }
        f
    }

    /// `Player.attackMultiplier`.
    fn attack_multiplier(&self, attack: i32, conditions: [u32; 2]) -> f64 {
        if has(conditions, condition::WEAK) {
            return MIN_ATTACK_MULT;
        }
        let mut m = MIN_ATTACK_MULT + attack as f64 / 75.0 * (MAX_ATTACK_MULT - MIN_ATTACK_MULT);
        if has(conditions, condition::DAMAGING) {
            m *= 1.25;
        }
        m
    }

    /// `Player.shoot` toward the world angle `angle` at `time`: the projectiles fired (to send
    /// as PlayerShoot), or none if it's too soon, we can't, or there's no weapon.
    /// `last_move` is when the last Move went out: shots more than 600 ms after it do no damage.
    pub fn shoot(&mut self, time: i32, angle: f64, last_move: i32, data: &GameData) -> Vec<Projectile> {
        let Some(me) = self.me else { return vec![] };
        let Some(player) = self.objects.get(&me) else { return vec![] };
        let conditions = player.conditions();
        if has(conditions, condition::STUNNED) || has(conditions, condition::PAUSED) || has(conditions, condition::PETRIFIED) {
            return vec![];
        }
        let weapon_type = player.stat_int(STAT_INVENTORY_0).unwrap_or(-1);
        let Some(weapon) = (weapon_type > 0).then(|| data.objects.get(&(weapon_type as u16))).flatten() else {
            return vec![];
        };
        // imprints work on Enthroned gear only, corruption on any weapon (untiered and Realmforged
        // ones take it in December), as the server has it (`ImprintShot.Of`, `Corrupted`)
        let ascended = weapon.xml.has("Ascended");
        let data0 = player.stat_str(STAT_INVENTORY_DATA_0).unwrap_or("");
        let imprints = if ascended || !weapon.xml.has("Realmforged") && (imprint::corruption(data0) != [0; 4] || imprint::reversed(data0)) {
            let data = data0;
            let set = if ascended { imprint::parse(data) } else { [0; 4] };
            let mut s = imprint::Shot::of(set, weapon.xml.int("SlotType", 0), weapon.num_projectiles())
                .corrupted(imprint::corruption(data));
            s.reversed = imprint::reversed(data);
            s
        } else if weapon.xml.has("Realmforged") {
            // a Realmforged weapon: its temper and the Realm Bond (`ImprintShot.Realm`), the
            // awakened Tesseract's half a tile further, the Lion's Pounce's armour left whole
            let data = player.stat_str(STAT_INVENTORY_DATA_0).unwrap_or("");
            let temper = realm::temper(data);
            let form = realm::form_name(&weapon.xml, data);
            let reach = match (form, weapon.projectiles.get(&0)) {
                (Some("Tesseract"), Some(p)) if realm::awakened(temper) => p.speed * p.lifetime / 1000 + 5,
                _ => 0,
            };
            let mut s = imprint::Shot::realm(temper, self.realm_bond, reach, form == Some("Lion's Pounce"))
                .corrupted(imprint::corruption(data));
            s.reversed = imprint::reversed(data);
            s
        } else {
            imprint::Shot::default()
        };
        // a Shiny one's rolls after all of that (`ShinyAt`)
        let imprints = match shiny::parse(data0) {
            Some(s) => imprints.shined(s.damage, s.rate, s.range),
            None => imprints,
        };
        let attack_period = 1.0 / self.attack_frequency(player.stat_int(STAT_DEXTERITY).unwrap_or(0), conditions)
            * (1.0 / (weapon.rate_of_fire() * imprints.rate_mult));
        if (time as f64) < player.attack_start as f64 + attack_period {
            return vec![];
        }
        let att_mult = self.attack_multiplier(player.stat_int(STAT_ATTACK).unwrap_or(0), conditions);
        // a weapon whose volleys alternate fires its projectiles in turn
        self.weapon_volleys += 1;
        let alternate = weapon.xml.has("AlternateProjectiles") && weapon.projectiles.len() > 1;
        let bullet_type = if alternate { (self.weapon_volleys - 1).rem_euclid(weapon.projectiles.len() as i32) } else { 0 };
        let mut shots = self.do_shoot_with(time, weapon_type, bullet_type, angle, att_mult, last_move, data, Some(&imprints));
        // the Battle Mage's bolts: two beside the shot, at 40% of the wand's rate
        if imprints.battle_mage && self.last_bolts.is_none_or(|t| time as f64 >= t as f64 + attack_period / imprint::BATTLE_MAGE_RATE) {
            if let Some(&bolt) = data.object_ids.get(imprint::BATTLE_MAGE_BOLT) {
                self.last_bolts = Some(time);
                let arc = imprint::BATTLE_MAGE_ARC * PI / 180.0;
                for a in [angle - arc, angle + arc] {
                    shots.extend(self.bolt(time, bolt, a, last_move, data));
                }
            }
        }
        if let Some(player) = self.objects.get_mut(&me) {
            player.note_attack(time, angle);
        }
        shots
    }

    /// A Battle Mage bolt: its object's projectile, its damage rolled as the server rolls it, with
    /// no attack multiplier.
    fn bolt(&mut self, time: i32, bolt: u16, angle: f64, last_move: i32, data: &GameData) -> Option<Projectile> {
        let me = self.me?;
        let player = self.objects.get(&me)?;
        let desc = data.objects.get(&bolt)?.projectiles.get(&0)?;
        let (px, py) = (player.x, player.y);
        let speed_mult = inspired_speed(player);
        let bullet_id = self.next_bullet_id;
        self.next_bullet_id += 1;
        let mut damage = self.random.next_int_range(desc.min_damage as u32, desc.max_damage as u32) as i32;
        if time > last_move + 600 {
            damage = 0;
        }
        let mut p = Projectile::new(me, bullet_id, bolt, 0, angle, time, px + angle.cos() * 0.3, py + angle.sin() * 0.3, speed_mult, damage, false);
        p.floor = player.z;
        self.projectiles.push(p.clone());
        Some(p)
    }

    /// The shots of an ability that has `<Activate>Shoot</Activate>` (`Player.useAltWeapon`):
    /// the item's projectiles. The AIR client leaves out the attack multiplier here, but the
    /// server (`Player.PlayerShoot`) applies it to every shot, so we do too, and half of
    /// Wisdom's share in ability damage ([`wisdom::ability_mult`]) with it.
    pub fn shoot_ability(&mut self, time: i32, item_type: i32, angle: f64, last_move: i32, data: &GameData) -> Vec<Projectile> {
        let Some(player) = self.player() else { return vec![] };
        let wis_mult = wisdom::ability_mult_for(data, player.object_type, player.stat_int(STAT_WISDOM).unwrap_or(0), true);
        let att_mult = self.attack_multiplier(player.stat_int(STAT_ATTACK).unwrap_or(0), player.conditions()) * wis_mult;
        // a tempered Realmforged ability's shots, less what its form takes for its power
        // (`Player.RealmAbilityShot`)
        let ability_data = player.stat_str(STAT_INVENTORY_DATA_1).unwrap_or("");
        let tempered = data.objects.get(&(item_type as u16)).filter(|d| d.xml.has("Realmforged")).map(|d| {
            let form = realm::form_name(&d.xml, ability_data).unwrap_or("");
            imprint::Shot::percent(realm::ability_percent(realm::temper(ability_data)) * realm::form_shot_percent(form) / 100)
        });
        // a Shiny one's power on top
        let shot = match shiny::parse(ability_data).filter(|s| s.power != 0) {
            Some(s) => Some(tempered.unwrap_or_default().shined(s.power, 0, 0)),
            None => tempered,
        };
        self.do_shoot_with(time, item_type, 0, angle, att_mult, last_move, data, shot.as_ref())
    }

    /// Shots that come down where they were aimed (an ability with `<ToCursor/>`, the Quiver of
    /// the Solar Cyclone's): each one's flight cut short to end at (`x`, `y`), as the server
    /// bursts it there (`Player.BetweenShot`).
    pub fn land_at(&mut self, shots: &mut [Projectile], x: f64, y: f64, data: &GameData) {
        for s in shots.iter_mut() {
            let Some(desc) = self.projectile_desc(s, data) else { continue };
            let per_ms = desc.speed as f64 / 10000.0 * s.speed_mul;
            if per_ms <= 0.0 {
                continue;
            }
            let reach = (x - s.start_x).hypot(y - s.start_y);
            let life = ((reach / per_ms).ceil() as i32).clamp(1, s.life.unwrap_or(desc.lifetime));
            s.life = Some(life);
            if let Some(p) = self.projectiles.iter_mut().find(|p| p.owner_id == s.owner_id && p.bullet_id == s.bullet_id) {
                p.life = Some(life);
            }
        }
    }

    /// `Player.doShoot`: the item's projectiles fanned around `angle`, each rolling its damage.
    /// The weapon's imprints, if any, change their damage (on the roll, as the server does), their
    /// number, how far they fly and whether they pierce.
    #[allow(clippy::too_many_arguments)]
    fn do_shoot_with(
        &mut self,
        time: i32,
        item_type: i32,
        bullet_type: i32,
        angle: f64,
        att_mult: f64,
        last_move: i32,
        data: &GameData,
        imprints: Option<&imprint::Shot>,
    ) -> Vec<Projectile> {
        let Some(me) = self.me else { return vec![] };
        let Some(player) = self.objects.get(&me) else { return vec![] };
        let Some(item) = data.objects.get(&(item_type as u16)) else { return vec![] };
        let Some(desc) = item.projectiles.get(&bullet_type) else { return vec![] };
        let (px, py, floor) = (player.x, player.y, player.z);
        let speed_mult = inspired_speed(player);
        let num = imprints.map_or(item.num_projectiles(), |i| i.num_projectiles(item.num_projectiles()));
        let arc_gap = item.arc_gap_degrees() * PI / 180.0;
        let mut a = angle - arc_gap * (num - 1) as f64 / 2.0;
        // a weapon's volley may give each shot its own projectile, by its place in the volley (the
        // Elysian Staff's `<VolleyProjectiles>0,0,1</VolleyProjectiles>`), as the server picks them
        let volley: Vec<i32> = match imprints.and(item.xml.text_of("VolleyProjectiles")) {
            Some(v) => v.split(',').map(|n| n.trim().parse().unwrap_or(0)).collect(),
            None => Vec::new(),
        };
        let mut shots = Vec::new();
        for n in 0..num {
            let (bullet_type, desc) = match volley.get((n as usize).min(volley.len().saturating_sub(1))) {
                Some(&t) if !volley.is_empty() => match item.projectiles.get(&t) {
                    Some(d) => (t, d),
                    None => (bullet_type, desc),
                },
                _ => (bullet_type, desc),
            };
            let (min, max) = (desc.min_damage, desc.max_damage);
            let bullet_id = self.next_bullet_id;
            self.next_bullet_id += 1;
            let roll = self.random.next_int_range(min as u32, max as u32) as i32;
            let roll = imprints.map_or(roll, |i| i.damage(roll));
            // uint × Number assigned to an int: truncated.
            let mut damage = (roll as f64 * att_mult) as i32;
            if time > last_move + 600 {
                damage = 0;
            }
            let (mut sx, mut sy) = (px + angle.cos() * 0.3, py + angle.sin() * 0.3);
            let life = imprints.map_or(desc.lifetime, |i| i.lifetime(desc.speed, desc.lifetime));
            // a reversed staff: from the far end of the shot's flight back to where it was fired
            let mut heading = a;
            if imprints.is_some_and(|i| i.reversed) {
                let reach = desc.speed as f64 / 10000.0 * speed_mult * life as f64;
                (sx, sy) = (sx + a.cos() * reach, sy + a.sin() * reach);
                heading = a + PI;
            }
            let mut p = Projectile::new(me, bullet_id, item_type as u16, bullet_type, heading, time, sx, sy, speed_mult, damage, false);
            p.floor = floor;
            if let Some(i) = imprints {
                p.life = (life != desc.lifetime).then_some(life);
                p.no_pierce = i.no_pierce;
                if i.sigil {
                    p.look = data.object_ids.get(imprint::SIGIL).copied();
                }
            }
            shots.push(p.clone());
            self.projectiles.push(p);
            a += arc_gap;
        }
        shots
    }

    /// Move every projectile to `time`; drop the finished ones; report hits. Also ground damage.
    pub fn update_projectiles(&mut self, time: i32, data: &GameData) -> Vec<Hit> {
        let mut hits = Vec::new();
        for o in self.objects.values_mut() {
            if o.dead && time - o.dead_at > UNCONFIRMED_KILL_MS {
                o.dead = false;
            }
        }
        let mut projectiles = std::mem::take(&mut self.projectiles);
        let targets = if projectiles.is_empty() { Vec::new() } else { self.targets(data) };
        projectiles.retain_mut(|p| self.step_projectile(p, time, data, &targets, &mut hits));
        self.projectiles = projectiles;
        self.ground_damage(time, data, &mut hits);
        hits
    }

    /// `Projectile.update`: false when the projectile is done.
    fn step_projectile(&mut self, p: &mut Projectile, time: i32, data: &GameData, targets: &[Target], hits: &mut Vec<Hit>) -> bool {
        let Some(desc) = self.projectile_desc(p, data) else { return false };
        let elapsed = time - p.start_time;
        if elapsed > p.life.unwrap_or(desc.lifetime) {
            return false;
        }
        let (x, y) = p.position_at(desc, elapsed);
        let inside = x >= 0.0 && y >= 0.0 && x < self.width as f64 && y < self.height as f64;
        let (sx, sy) = (x as i32, y as i32);
        let (tile, obstacle) = self.square_at(sx, sy, p.floor, data);
        // no ground stops a shot, but in open air (the Crucible's sky) it flies on over the gap
        let void = tile.unwrap_or(NO_TILE) == NO_TILE && self.background != crate::BACKGROUND_OPEN_AIR;
        if !inside || void {
            if p.damages_players {
                hits.push(Hit::Square { time, bullet_id: p.bullet_id, owner_id: p.owner_id });
            }
            return false;
        }
        p.heading = p.heading_at(desc, elapsed);
        p.x = x;
        p.y = y;
        if desc.harmless {
            return true;
        }
        // Blocked by what stands on the square.
        if let Some(obstacle) = obstacle {
            if let Some(od) = data.objects.get(&obstacle.object_type) {
                let damages_enemies = !p.damages_players;
                if (!od.enemy || !damages_enemies) && (od.enemy_occupy_square || (!desc.passes_cover && od.occupy_square)) {
                    if p.damages_players {
                        hits.push(Hit::Other { time, bullet_id: p.bullet_id, owner_id: p.owner_id, target_id: obstacle.id });
                    } else {
                        let pet_owner = self.pet_shot(p, data).then_some(p.owner_id);
                        let others = pet_owner.is_none() && !p.damages_players && Some(p.owner_id) != self.me;
                        self.impacts.push(Impact { x, y, target: None, kill: false, look: desc.object_id.clone(), angle: p.angle, speed: desc.speed, pet_owner, others });
                    }
                    return false;
                }
            }
        }
        let Some(target_id) = self.hit_target(p, x, y, desc, targets) else { return true };
        let me = self.me;
        let target = &self.objects[&target_id];
        let tdesc = data.objects.get(&target.object_type);
        let target_is_enemy = tdesc.is_some_and(|d| d.enemy);
        let send = (me.is_some() && p.damages_players) || (target_is_enemy && Some(p.owner_id) == me);
        let pet_owner = self.pet_shot(p, data).then_some(p.owner_id);
        let others = pet_owner.is_none() && !p.damages_players && Some(p.owner_id) != self.me;
        let impact = Impact { x, y, target: Some(target_id), kill: false, look: desc.object_id.clone(), angle: p.angle, speed: desc.speed, pet_owner, others };
        self.impacts.push(impact);
        if send {
            let defense_of = |o: &GameObj| o.stat_int(STAT_DEFENSE).unwrap_or_else(|| data.objects.get(&o.object_type).map_or(0, |d| d.xml.int("Defense", 0)));
            // an enemy's soul out of its body (`PaleSoul.cs`): the hit is its body's, against half its
            // defense; with the body out of sight, by what the soul says of it
            let soul = soul_of(target).is_some();
            let body = self.soul_body(target);
            let defense = body.map_or_else(|| defense_of(target), |b| bsk_proto::stat::soul_defense(defense_of(b)));
            let struck = body.unwrap_or(target);
            // a Mechanic's turret's shot weakens over its reach (the server's `Turret.Falloff`)
            let damage = if data.objects.get(&p.container_type).is_some_and(|d| d.turret_head.is_some()) {
                turret_falloff(p.damage, (x - p.start_x).hypot(y - p.start_y), desc.speed as f64 * desc.lifetime as f64 / 10000.0)
            } else {
                p.damage
            };
            let dmg = damage_with_defense(damage, defense, desc.armor_piercing, struck.conditions(), tdesc.is_some_and(|d| d.player));
            if Some(target_id) == me {
                let (damage, stacked) = self.unstacked_damage(p, desc, dmg, time, data);
                hits.push(Hit::Player { bullet_id: p.bullet_id, owner_id: p.owner_id, damage, pierced: desc.armor_piercing, stacked });
            } else if target_is_enemy {
                // a King's Tribute on us: more on every shot, armour or no (`Player.Decree.cs`)
                let tribute = me.and_then(|m| self.objects.get(&m)).and_then(|m| m.stat_int(bsk_proto::stat::TRIBUTE)).unwrap_or(0).clamp(0, 10);
                // Condemned by a King's decree: a little more from every hit (`StatsManager`)
                let condemned = struck.stat_int(bsk_proto::stat::CONDEMNED).unwrap_or(0) > 0;
                let dmg = if condemned { (dmg as f64 * (1.0 + bsk_proto::stat::CONDEMNED_PERCENT as f64 / 100.0)) as i32 } else { dmg };
                // a Sharklord's Blood in the Water: more on a Bloodied enemy (`Player.Maw.cs`)
                let sharklord = me.and_then(|m| self.objects.get(&m)).is_some_and(|m| m.object_type == bsk_proto::stat::SHARKLORD);
                let (hp, max_hp) = (struck.stat_int(STAT_HP).unwrap_or(0), struck.stat_int(0).unwrap_or(0));
                let dmg = if sharklord && (!soul || body.is_some()) && dmg > 0 && bsk_proto::stat::bloodied(hp, max_hp) { dmg * (100 + bsk_proto::stat::BLOODIED_PERCENT) / 100 } else { dmg };
                let dmg = if dmg > 0 { dmg + tribute * bsk_proto::stat::TRIBUTE_DAMAGE } else { dmg };
                let spent = |o: &GameObj| o.stat_int(STAT_HP).is_some_and(|hp| hp <= dmg);
                let dead = (!soul || body.is_some()) && spent(struck);
                // wounded enough, a soul tears: nothing more strikes it
                let torn = soul && dmg > 0 && spent(target);
                let struck_id = struck.id;
                let pierced = desc.armor_piercing || armor_broken(struck.conditions());
                hits.push(Hit::Enemy { time, bullet_id: p.bullet_id, target_id, kill: dead, damage: dmg, pierced });
                if let Some(i) = self.impacts.last_mut() {
                    i.kill = dead;
                }
                for id in [dead.then_some(struck_id), (torn || (dead && soul)).then_some(target_id)].into_iter().flatten() {
                    if let Some(t) = self.objects.get_mut(&id) {
                        t.dead = true;
                        t.dead_at = time;
                    }
                }
            } else if !desc.multi_hit || p.no_pierce {
                hits.push(Hit::Other { time, bullet_id: p.bullet_id, owner_id: p.owner_id, target_id });
            }
        }
        if desc.multi_hit && !p.no_pierce {
            p.hit.insert(soul_of(&self.objects[&target_id]).unwrap_or(target_id));
            true
        } else {
            false
        }
    }

    /// The body an enemy's soul is out of, if we can see it (a Palemaster's hand; the server's
    /// `PaleSoul.cs`).
    pub fn soul_body(&self, o: &GameObj) -> Option<&GameObj> {
        self.objects.get(&soul_of(o)?)
    }

    /// What shots can hit this frame, in the order of `objects`: scenery, and what nothing hits
    /// (invincible, paused, in stasis, ghosts), left out. Nothing moves or changes its conditions
    /// while the shots are stepped; what dies is told by its `dead`.
    fn targets(&self, data: &GameData) -> Vec<Target> {
        self.objects
            .values()
            .filter_map(|go| {
                let gd = data.objects.get(&go.object_type)?;
                // a monster's shot stops on a Mechanic's turret too: the server works out the hit
                // (`TurretShots.cs`) and sends it as a Damage message
                let target = Target { id: go.id, flesh: soul_of(go).unwrap_or(go.id), x: go.x, y: go.y, z: go.z, enemy: gd.enemy, ours: gd.player || gd.turret_head.is_some() };
                if !(target.enemy || target.ours) {
                    return None;
                }
                // a soul is out of reach while its body is
                let c = self.soul_body(go).unwrap_or(go).conditions();
                let untouched = has(c, condition::INVINCIBLE) || has(c, condition::PAUSED) || has(c, condition::STASIS);
                // shots pass through ghosts, ours too
                (!untouched && !go.is_ghost() && !(self.ghost && Some(go.id) == self.me)).then_some(target)
            })
            .collect()
    }

    /// `Projectile.getHit`: us if we're in reach, otherwise the nearest target in reach.
    fn hit_target(&self, p: &Projectile, x: f64, y: f64, desc: &ProjectileDesc, targets: &[Target]) -> Option<i32> {
        let mut best: Option<(f64, i32)> = None;
        for t in targets {
            let (dx, dy) = ((t.x - x).abs(), (t.y - y).abs());
            if dx > HIT_RADIUS || dy > HIT_RADIUS || !(if p.damages_players { t.ours } else { t.enemy }) {
                continue;
            }
            if desc.multi_hit && p.hit.contains(&t.flesh) {
                continue;
            }
            // on another floor
            if (t.z - p.floor).abs() > LEVEL_REACH {
                continue;
            }
            if (p.damages_players && Some(t.id) == self.untouchable) || self.objects.get(&t.id).is_none_or(|o| o.dead) {
                continue;
            }
            if Some(t.id) == self.me {
                return Some(t.id);
            }
            let dist = (dx * dx + dy * dy).sqrt();
            if best.is_none_or(|(d, _)| dist < d) {
                best = Some((dist, t.id));
            }
        }
        best.map(|(_, id)| id)
    }

    /// What a monster's shot that hit us deals: `dmg`, unless it's stacked on one that hit us a
    /// moment ago, then only what it deals beyond that stack so far (and true).
    fn unstacked_damage(&mut self, p: &Projectile, desc: &ProjectileDesc, dmg: i32, time: i32, data: &GameData) -> (i32, bool) {
        self.recent_hits.retain(|(_, at, _)| time - *at <= STACK_HIT_WITHIN_MS && *at <= time);
        for i in 0..self.recent_hits.len() {
            let (earlier, _, dealt) = &self.recent_hits[i];
            let Some(earlier_desc) = self.projectile_desc(earlier, data) else { continue };
            if stacked_on(earlier, earlier_desc, p, desc, time) {
                let extra = (dmg - dealt).max(0);
                self.recent_hits[i].2 += extra;
                return (extra, true);
            }
        }
        self.recent_hits.push((p.clone(), time, dmg));
        (dmg, false)
    }

    /// `Player.update`'s ground damage: every 500 ms on damaging ground, unless invincible or
    /// protected by what stands there.
    fn ground_damage(&mut self, time: i32, data: &GameData, hits: &mut Vec<Hit>) {
        let Some(me) = self.player() else { return };
        if self.ghost {
            return;
        }
        let (x, y) = (me.x, me.y);
        let (sx, sy) = (x as i32, y as i32);
        let (tile, occupant) = self.square_at(sx, sy, me.z, data);
        let Some(ground) = tile.and_then(|t| data.grounds.get(&t)) else { return };
        if ground.max_damage <= 0 || has(me.conditions(), condition::INVINCIBLE) {
            return;
        }
        let protected = occupant
            .and_then(|o| data.objects.get(&o.object_type))
            .is_some_and(|d| d.xml.has("ProtectFromGroundDamage"));
        let last = self.last_ground_damage.get(&(sx, sy)).copied().unwrap_or(i32::MIN / 2);
        if protected || last + 500 >= time {
            return;
        }
        let damage = self.random.next_int_range(ground.min_damage as u32, ground.max_damage as u32) as i32;
        self.last_ground_damage.insert((sx, sy), time);
        hits.push(Hit::Ground { time, x, y, damage });
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn desc() -> ProjectileDesc {
        ProjectileDesc {
            bullet_type: 0,
            object_id: "Blade".into(),
            lifetime: 1000,
            speed: 100,
            size: -1,
            min_damage: 10,
            max_damage: 20,
            effects: vec![],
            multi_hit: false,
            passes_cover: false,
            armor_piercing: false,
            wavy: false,
            parametric: false,
            boomerang: false,
            amplitude: 0.0,
            frequency: 1.0,
            zigzag: false,
            magnitude: 3.0,
            turn_rate: 0.0,
            circle_angle: 0.0,
            circle_delay: 0.0,
            acceleration: 0.0,
            acceleration_delay: 0.0,
            speed_clamp: 0.0,
            trail: None,
            harmless: false,
        }
    }

    fn proj(bullet_id: i32, angle: f64) -> Projectile {
        Projectile::new(1, bullet_id, 0, 0, angle, 0, 10.0, 10.0, 1.0, 0, false)
    }

    fn shot(bullet_id: i32, x: f64, y: f64, degrees: f64, time: i32) -> Projectile {
        Projectile::new(7, bullet_id, 0, 0, degrees.to_radians(), time, x, y, 1.0, 120, true)
    }

    #[test]
    fn stacked_shots_hit_as_one() {
        let d = desc();
        // one monster's two Shoots of the same bullet on one tick
        assert!(stacked_on(&shot(1, 10.0, 10.0, 30.0, 1000), &d, &shot(2, 10.0, 10.0, 30.0, 1000), &d, 1500));
        // two monsters a fifth of a tile apart, aiming at us
        assert!(stacked_on(&shot(1, 10.0, 10.0, 0.0, 1000), &d, &shot(1, 10.1, 10.15, 1.0, 1002), &d, 1400));
        // a spread 8 degrees apart
        assert!(!stacked_on(&shot(1, 10.0, 10.0, 0.0, 1000), &d, &shot(2, 10.0, 10.0, 8.0, 1000), &d, 1300));
        // the next tick's shot, one behind the other
        assert!(!stacked_on(&shot(1, 10.0, 10.0, 0.0, 1000), &d, &shot(2, 10.0, 10.0, 0.0, 1100), &d, 1500));
        // shots that look different
        let other = ProjectileDesc { object_id: "Star".into(), ..desc() };
        assert!(!stacked_on(&shot(1, 10.0, 10.0, 0.0, 1000), &d, &shot(2, 10.0, 10.0, 0.0, 1000), &other, 1300));
        // from either side of us
        assert!(!stacked_on(&shot(1, 8.0, 10.0, 0.0, 1000), &d, &shot(1, 12.0, 10.0, 180.0, 1000), &d, 1200));
    }

    fn close(a: (f64, f64), b: (f64, f64)) -> bool {
        (a.0 - b.0).abs() < 1e-9 && (a.1 - b.1).abs() < 1e-9
    }

    #[test]
    fn straight_path() {
        // Speed 100 = 0.01 tiles/ms.
        assert!(close(proj(1, 0.0).position_at(&desc(), 500), (15.0, 10.0)));
        assert!(close(proj(1, PI / 2.0).position_at(&desc(), 1000), (10.0, 20.0)));
    }

    #[test]
    fn boomerang_comes_back() {
        let d = ProjectileDesc { boomerang: true, ..desc() };
        // Halfway is 5 tiles out (at 500 ms); at 750 ms it's back to 2.5.
        assert!(close(proj(1, 0.0).position_at(&d, 500), (15.0, 10.0)));
        assert!(close(proj(1, 0.0).position_at(&d, 750), (12.5, 10.0)));
    }

    #[test]
    fn wavy_and_parametric_alternate_by_bullet_id() {
        let w = ProjectileDesc { wavy: true, ..desc() };
        let even = proj(2, 0.0).position_at(&w, 100);
        let odd = proj(1, 0.0).position_at(&w, 100);
        assert!((even.1 - 10.0) * (odd.1 - 10.0) < 0.0, "opposite sides: {even:?} {odd:?}");
        let pm = ProjectileDesc { parametric: true, ..desc() };
        // At a quarter of its life: sin(π/2) = 1 forward (sign by id), sin(π) = 0 sideways.
        let p = proj(1, 0.0).position_at(&pm, 250);
        assert!(close(p, (13.0, 10.0)), "{p:?}");
        let p = proj(2, 0.0).position_at(&pm, 250);
        assert!(close(p, (7.0, 10.0)), "{p:?}");
    }

    #[test]
    fn amplitude_deflects_sideways() {
        let d = ProjectileDesc { amplitude: 1.0, frequency: 1.0, ..desc() };
        // At a quarter of the lifetime the sine peaks: one tile to the side.
        let p = proj(2, 0.0).position_at(&d, 250);
        assert!(close(p, (12.5, 11.0)), "{p:?}");
    }

    #[test]
    fn a_zigzag_sways_in_straight_strokes() {
        let d = ProjectileDesc { amplitude: 1.0, frequency: 1.0, zigzag: true, ..desc() };
        // the same peak as the sine, a quarter of the way, but straight on either side of it:
        // halfway up at an eighth (the sine would be at 0.71), down again by halfway
        assert!(close(proj(2, 0.0).position_at(&d, 250), (12.5, 11.0)));
        assert!(close(proj(2, 0.0).position_at(&d, 125), (11.25, 10.5)));
        assert!(close(proj(2, 0.0).position_at(&d, 500), (15.0, 10.0)));
        // the other of a pair sways the other way, so the two cross
        assert!(close(proj(1, 0.0).position_at(&d, 125), (11.25, 9.5)));
    }

    #[test]
    fn a_turning_shot_goes_round_a_circle() {
        // 0.01 tiles/ms turning 90 degrees a second: a quarter turn in 1000 ms, a circle of
        // radius 10 / (π/2) round (10, 10 + r); the whole turn in 4 s brings it back
        let d = ProjectileDesc { turn_rate: 90.0, lifetime: 4000, ..desc() };
        let r = 10.0 / (PI / 2.0);
        assert!(close(proj(1, 0.0).position_at(&d, 0), (10.0, 10.0)));
        let p = proj(1, 0.0).position_at(&d, 1000);
        assert!((p.0 - (10.0 + r)).abs() < 1e-9 && (p.1 - (10.0 + r)).abs() < 1e-9, "{p:?}");
        let p = proj(1, 0.0).position_at(&d, 2000);
        assert!((p.0 - 10.0).abs() < 1e-9 && (p.1 - (10.0 + 2.0 * r)).abs() < 1e-9, "{p:?}");
        let p = proj(1, 0.0).position_at(&d, 4000);
        assert!((p.0 - 10.0).abs() < 1e-9 && (p.1 - 10.0).abs() < 1e-9, "{p:?}");
        // turning the other way, the mirror image; and it points the way it's going
        let m = ProjectileDesc { turn_rate: -90.0, ..d.clone() };
        let p = proj(1, 0.0).position_at(&m, 1000);
        assert!((p.0 - (10.0 + r)).abs() < 1e-9 && (p.1 - (10.0 - r)).abs() < 1e-9, "{p:?}");
        assert!((proj(1, 0.0).heading_at(&d, 1000) - PI / 2.0).abs() < 1e-9);
        assert!((proj(1, 0.0).heading_at(&m, 1000) + PI / 2.0).abs() < 1e-9);
    }

    #[test]
    fn a_circling_shot_flies_out_then_round() {
        // 5 tiles out in 500 ms, then 45 degrees of the circle every 500 ms; the server's copy is
        // ShotPathTests.cs
        let d = ProjectileDesc { circle_angle: 45.0, circle_delay: 500.0, lifetime: 8000, ..desc() };
        assert!(close(proj(1, 0.0).position_at(&d, 250), (12.5, 10.0)));
        assert!(close(proj(1, 0.0).position_at(&d, 500), (15.0, 10.0)));
        assert!(close(proj(1, 0.0).position_at(&d, 1500), (10.0, 15.0)));
        assert!(close(proj(1, 0.0).position_at(&d, 4500), (15.0, 10.0)));
        // it points along the circle
        assert!((proj(1, 0.0).heading_at(&d, 1500).abs() - PI).abs() < 0.02, "{}", proj(1, 0.0).heading_at(&d, 1500));
    }

    #[test]
    fn a_shot_speeds_up_or_stops_after_its_delay() {
        // still for 200 ms, then 0 to 100 in 100 ms, then 100 on
        let d = ProjectileDesc { speed: 0, acceleration: 1000.0, acceleration_delay: 200.0, speed_clamp: 100.0, ..desc() };
        assert!(close(proj(1, 0.0).position_at(&d, 200), (10.0, 10.0)));
        assert!(close(proj(1, 0.0).position_at(&d, 300), (10.5, 10.0)));
        assert!(close(proj(1, 0.0).position_at(&d, 500), (12.5, 10.0)));
        assert_eq!(proj(1, 0.3).heading_at(&d, 0), 0.3);
        // and one that stops where it is
        let s = ProjectileDesc { acceleration: -10000.0, acceleration_delay: 500.0, ..desc() };
        assert!(close(proj(1, 0.0).position_at(&s, 500), (15.0, 10.0)));
        assert!(close(proj(1, 0.0).position_at(&s, 510), (15.05, 10.0)));
        assert!(close(proj(1, 0.0).position_at(&s, 900), (15.05, 10.0)));
    }

    #[test]
    fn a_bending_shot_points_the_way_it_moves() {
        // straight: its angle; weaving: at the start it swerves to the side, at the sine's peak it
        // runs straight on, and a boomerang points back on its way home
        assert_eq!(proj(2, 0.5).heading_at(&desc(), 300), 0.5);
        let d = ProjectileDesc { amplitude: 1.0, frequency: 1.0, ..desc() };
        let p = proj(2, 0.0);
        assert!(p.heading_at(&d, 0) > 0.5, "{}", p.heading_at(&d, 0));
        assert!(p.heading_at(&d, 254).abs() < 0.05, "{}", p.heading_at(&d, 254));
        let b = ProjectileDesc { boomerang: true, ..desc() };
        assert!((proj(1, 0.0).heading_at(&b, 750).abs() - PI).abs() < 1e-6);
    }

    #[test]
    fn defense_rules() {
        assert_eq!(damage_with_defense(100, 30, false, [0, 0], false), 70);
        // At least 10% gets through.
        assert_eq!(damage_with_defense(100, 95, false, [0, 0], false), 10);
        assert_eq!(damage_with_defense(100, 95, true, [0, 0], false), 100);
        // Armored: mobs keep defence x2; players get defence x1.5. Piercing doesn't go through it.
        assert_eq!(damage_with_defense(100, 30, false, [1 << (condition::ARMORED - 1), 0], false), 40);
        assert_eq!(damage_with_defense(100, 30, true, [1 << (condition::ARMORED - 1), 0], false), 40);
        assert_eq!(damage_with_defense(100, 30, false, [1 << (condition::ARMORED - 1), 0], true), 55);
        assert_eq!(damage_with_defense(100, 30, true, [1 << (condition::ARMORED - 1), 0], true), 55);
        // Curse: ×1.25.
        assert_eq!(damage_with_defense(100, 0, false, [0, 1 << (condition::CURSE - 32)], false), 125);
    }

    #[test]
    fn forcefield_rounds_as_the_server_does() {
        assert_eq!(shielded(100, 10), 90);
        assert_eq!(shielded(49, 2), 48);
        // under half a point off: nothing
        assert_eq!(shielded(20, 2), 20);
        assert_eq!(shielded(25, 2), 24);
        assert_eq!(shielded(0, 10), 0);
        assert_eq!(shielded(80, 0), 80);
    }

    #[test]
    fn forcefields_stack_at_half_each() {
        assert_eq!(stacked_shield([]), 0);
        assert_eq!(stacked_shield([30]), 30);
        assert_eq!(stacked_shield([20, 40]), 50);
        assert_eq!(stacked_shield([30, 30, 30]), 52);
        assert_eq!(stacked_shield([25, 25, 0]), 37);
        assert_eq!(stacked_shield([80, 80]), 90);
    }

    #[test]
    fn frontline_rounds_as_the_server_does() {
        // the server's FrontlineTests
        assert_eq!(frontline(100), 95);
        assert_eq!(frontline(160), 152);
        assert_eq!(frontline(10), 9);
        assert_eq!(frontline(1), 1);
        assert_eq!(frontline(0), 0);
    }
}

/// How much faster and further a player's shots fly: Inspired a quarter, more in a Bard's
/// Resonance (the server's `Player.Ballad.cs`), which the server sends us as `SpeedMult` (142).
pub fn inspired_speed(player: &crate::GameObj) -> f64 {
    if !has(player.conditions(), condition::INSPIRED) {
        return 1.0;
    }
    match player.stat_int(SPEED_MULT) {
        Some(m) if (125..=200).contains(&m) => m as f64 / 100.0,
        _ => 1.25,
    }
}

/// `StatDataType.SpeedMult`: a player's Inspired shot speed, in percent (sent to them alone).
pub const SPEED_MULT: u8 = 142;
