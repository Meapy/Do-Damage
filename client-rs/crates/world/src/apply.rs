//! What the server's messages do to a world: the same for the game being played, a watched player's
//! (the Scrying Glass), a replay and a bot's. What only one of them does with a message (sounds,
//! numbers, a player's own item swaps) stays with it.

use crate::{Projectile, World};
use bsk_data::GameData;
use bsk_proto::{AllyShoot, EnemyShoot, ServerMessage, ServerPlayerShoot};

/// How high a Mechanic's turret's head turns over the ground, tiles: the base's turntable at size 80
/// (row 8 of its 16, `draw_turrets.py`); its shots are drawn at this height, out of the barrel.
pub const TURRET_HEAD_Z: f64 = 0.64;

impl World {
    /// Takes one of the messages about the map and what's on it; any other does nothing.
    pub fn apply(&mut self, msg: &ServerMessage, now: i32, data: &GameData) {
        match msg {
            ServerMessage::Update(u) => self.apply_update(u, data, now),
            ServerMessage::NewTick(t) => self.apply_new_tick(t, now),
            ServerMessage::Goto(g) => self.apply_goto(g.object_id, g.pos.x as f64, g.pos.y as f64, now, data),
            ServerMessage::Layers(l) => self.set_layers(l.height as f64, &l.tiles),
            ServerMessage::FloorTiles(f) => self.patch_floors(&f.tiles),
            ServerMessage::EnemyShoot(e) => self.enemy_shoot(e, now, data),
            ServerMessage::ServerPlayerShoot(s) => {
                self.server_player_shoot(s, now, data);
            }
            ServerMessage::AllyShoot(a) => self.ally_shoot(a, now),
            _ => {}
        }
    }

    /// An enemy's shots, fanned out by its spread; it turns to the middle one. None from an enemy
    /// we don't know, or that died.
    fn enemy_shoot(&mut self, e: &EnemyShoot, now: i32, data: &GameData) {
        let Some(owner) = self.objects.get(&e.owner_id).filter(|o| !o.dead) else { return };
        let container = owner.object_type;
        let (num, inc) = e.spread.map_or((1, 0.0), |s| (s.num_shots as i32, s.angle_inc as f64));
        let (x, y) = (e.starting_pos.x as f64, e.starting_pos.y as f64);
        for i in 0..num {
            let angle = e.angle as f64 + inc * i as f64;
            self.add_projectile(Projectile::new(e.owner_id, e.bullet_id + i, container, e.bullet_type as i32, angle, now, x, y, 1.0, e.damage, true));
        }
        self.enemy_attacked(e.owner_id, now, e.angle as f64 + inc * (num - 1) as f64 / 2.0, data);
    }

    /// A shot the server fires for a player (an ability's, a turret's). Whether it was fired: not
    /// when its owner is unknown or dead.
    pub fn server_player_shoot(&mut self, s: &ServerPlayerShoot, now: i32, data: &GameData) -> bool {
        if self.objects.get(&s.owner_id).is_none_or(|o| o.dead) {
            return false;
        }
        let (x, y) = (s.starting_pos.x as f64, s.starting_pos.y as f64);
        let mut p = Projectile::new(s.owner_id, s.bullet_id, s.container_type as u16, s.bullet_type.unwrap_or(0) as i32, s.angle as f64, now, x, y, 1.0, s.damage, false);
        if data.objects.get(&p.container_type).is_some_and(|d| d.turret_head.is_some()) {
            p.z = TURRET_HEAD_Z;
        }
        self.add_projectile(p);
        true
    }

    /// Another player's shot, from where they stand, to be seen only: its hits are told apart.
    fn ally_shoot(&mut self, a: &AllyShoot, now: i32) {
        let Some(owner) = self.objects.get_mut(&a.owner_id).filter(|o| !o.dead) else { return };
        owner.note_attack(now, a.angle as f64);
        let (x, y) = (owner.x, owner.y);
        self.add_projectile(Projectile::new(a.owner_id, a.bullet_id, a.container_type as u16, 0, a.angle as f64, now, x, y, 1.0, 0, false));
    }
}
