use super::*;
use bsk_proto::{GroundTile, ObjectStatus, WorldPos};

const FLOOR: u16 = 1;
const WATER: u16 = 2;
const WALL: u16 = 0x10;
const PLAYER: u16 = 0x20;

fn data() -> GameData {
    let mut d = GameData::default();
    d.add_grounds(
        r#"<Grounds>
            <Ground type="0x01" id="Floor"><Texture><File>t</File><Index>0</Index></Texture></Ground>
            <Ground type="0x02" id="Water"><NoWalk/></Ground>
            <Ground type="0xff" id="Empty"><NoWalk/></Ground>
        </Grounds>"#,
    )
    .unwrap();
    d.add_objects(
        r#"<Objects>
            <Object type="0x10" id="Wall"><Class>Wall</Class><Static/><OccupySquare/><FullOccupy/></Object>
            <Object type="0x20" id="Hero"><Class>Player</Class><Player/></Object>
        </Objects>"#,
    )
    .unwrap();
    d
}

fn obj(id: i32, object_type: u16, x: f32, y: f32, speed: i32) -> bsk_proto::ObjectData {
    let stats = vec![StatData { id: 22, value: StatValue::Int(speed) }];
    ObjectData { object_type: object_type as i32, status: ObjectStatus { object_id: id, pos: WorldPos { x, y }, stats: stats.into() } }
}

#[test]
fn countdown_stats_track_server_updates() {
    let d = data();
    let mut hero = obj(2, PLAYER, 5.5, 5.5, 75);
    hero.status.stats = vec![
        StatData { id: stat::LIFETIME_MS, value: StatValue::Int(3_000) },
        StatData { id: stat::equipment_cooldown(1), value: StatValue::Int(2_500) },
        StatData { id: stat::condition_duration(condition::DAZED as u8), value: StatValue::Int(1_000) },
        StatData { id: stat::HEALTH, value: StatValue::Int(1_200) },
    ]
    .into();
    let update = Update { tiles: Default::default(), new_objs: vec![hero].into(), drops: Default::default() };
    let mut w = World::new(10, 10, "test", 1);
    w.apply_update(&update, &d, 100);

    let hero = &w.objects[&2];
    assert_eq!(hero.stat_int_remaining(stat::LIFETIME_MS, 900), Some(2_200));
    assert_eq!(hero.stat_int_remaining(stat::equipment_cooldown(1), 900), Some(1_700));
    assert_eq!(hero.stat_int_remaining(stat::condition_duration(condition::DAZED as u8), 900), Some(200));
    assert_eq!(hero.stat_int_remaining(stat::HEALTH, 900), Some(400));
    assert_eq!(hero.stat_int_remaining(stat::LIFETIME_MS, 3_500), Some(0));

    let status = ObjectStatus {
        object_id: 2,
        pos: WorldPos { x: 5.5, y: 5.5 },
        stats: vec![StatData { id: stat::condition_duration(condition::DAZED as u8), value: StatValue::Int(400) }].into(),
    };
    w.apply_new_tick(&NewTick { tick_id: 1, tick_time: 100, statuses: vec![status].into() }, 900);
    assert_eq!(w.objects[&2].stat_int_remaining(stat::condition_duration(condition::DAZED as u8), 1_150), Some(150));
}

/// A 10Ã—10 floor with a wall at (6, 5) and water at (5, 7); our player at (5.5, 5.5).
fn world(d: &GameData) -> World {
    let mut w = World::new(10, 10, "test", 1);
    let mut tiles = Vec::new();
    for y in 0..10 {
        for x in 0..10 {
            tiles.push(GroundTile { x, y, tile_type: if (x, y) == (5, 7) { WATER } else { FLOOR } as i32 });
        }
    }
    let update = Update {
        tiles: tiles.into(),
        new_objs: vec![obj(1, WALL, 6.5, 5.5, 0), obj(2, PLAYER, 5.5, 5.5, 75)].into(),
        drops: Default::default(),
    };
    w.apply_update(&update, d, 0);
    w.me = Some(2);
    w
}

fn walk(w: &mut World, d: &GameData, x: f64, y: f64, ms: i32) -> (f64, f64) {
    let input = MoveInput { x, y, camera_angle: 0.0 };
    for t in 0..ms / 10 {
        w.update(t * 10, 10, &input, d);
    }
    let p = w.player().unwrap();
    (p.x, p.y)
}

#[test]
fn speed_formula() {
    // 75 speed: the maximum, 0.0096 tiles/ms; 0 speed: 0.004.
    assert!((move_speed(75, [0, 0], 1.0) - 0.0096).abs() < 1e-12);
    assert!((move_speed(0, [0, 0], 1.0) - 0.004).abs() < 1e-12);
    // Slowed ignores the stat.
    assert!((move_speed(75, [1 << 3, 0], 0.5) - 0.002).abs() < 1e-12);
    // Speedy: Ã—1.35.
    assert!((move_speed(0, [1 << 14, 0], 1.0) - 0.0054).abs() < 1e-12);
    // Swift (a tome's Speedy): half the bonus, x1.175; Speedy wins over it.
    assert!((move_speed(0, [0, 1 << 29], 1.0) - 0.0047).abs() < 1e-12);
    assert!((move_speed(0, [1 << 14, 1 << 29], 1.0) - 0.0054).abs() < 1e-12);
}

#[test]
fn walking_east_stops_at_the_wall() {
    let d = data();
    let mut w = world(&d);
    let (x, y) = walk(&mut w, &d, 1.0, 0.0, 1000);
    // The wall in square 6 is FullOccupy, so isValidPosition refuses any x past the middle of
    // our square: we can't get closer than half a tile to it.
    assert_eq!((x, y), (5.5, 5.5));
    // From further away we walk up to that same point.
    let mut w = world(&d);
    w.apply_goto(2, 3.2, 5.5, 0, &d);
    let (x, _) = walk(&mut w, &d, 1.0, 0.0, 1000);
    assert_eq!(x, 5.5);
}

#[test]
fn a_ghost_drifts_through_walls_and_water() {
    let d = data();
    let mut w = world(&d);
    w.ghost = true;
    // east, through the wall at (6, 5): 300 ms at GHOST_SPEED
    let (x, y) = walk(&mut w, &d, 1.0, 0.0, 300);
    assert!((x - (5.5 + 300.0 * GHOST_SPEED)).abs() < 1e-9, "x = {x}");
    assert_eq!(y, 5.5);
    // south over the water at (5, 7), and no further than half a tile inside the map's edge
    let mut w = world(&d);
    w.ghost = true;
    let (_, y) = walk(&mut w, &d, 0.0, 1.0, 2000);
    assert_eq!(y, 9.5);
}

#[test]
fn a_ghost_follows_and_settles_behind() {
    let d = data();
    let mut w = world(&d);
    w.ghost = true;
    w.ghost_to = Some((1.5, 5.5));
    let (x, y) = walk(&mut w, &d, 0.0, 0.0, 3000);
    // it stops GHOST_TRAIL short of whom it follows
    assert!((x - 2.7).abs() < 0.05, "x = {x}");
    assert_eq!(y, 5.5);
    // a key held steers it instead
    let (x2, _) = walk(&mut w, &d, 1.0, 0.0, 100);
    assert!(x2 > x);
}

#[test]
fn ice_slides() {
    // a floor of ice (SlideAmount): we gather speed slowly, and carry on when the keys let go
    let mut d = data();
    d.add_grounds(r#"<Grounds><Ground type="0x01" id="Ice"><SlideAmount>0.85</SlideAmount><Slippery/></Ground></Grounds>"#).unwrap();
    let mut w = world(&d);
    let (x, _) = walk(&mut w, &d, -1.0, 0.0, 100);
    // slower to start than on plain floor (0.96 tiles in 100 ms)
    assert!(x > 5.5 - 0.96 + 0.2 && x < 5.5, "x = {x}");
    let (x2, _) = walk(&mut w, &d, 0.0, 0.0, 200);
    assert!(x2 < x - 0.3, "still sliding: {x} then {x2}");
    // and it comes to a stop
    let (x3, _) = walk(&mut w, &d, 0.0, 0.0, 3000);
    let (x4, _) = walk(&mut w, &d, 0.0, 0.0, 200);
    assert!(x3 > 0.5 && (x4 - x3).abs() < 1e-6, "x = {x3}, then {x4}");
}

#[test]
fn walking_west_is_free() {
    let d = data();
    let mut w = world(&d);
    let (x, _) = walk(&mut w, &d, -1.0, 0.0, 200);
    // 200 ms at 0.0096 tiles/ms.
    assert!((x - (5.5 - 1.92)).abs() < 1e-9, "x = {x}");
}

#[test]
fn water_blocks_walking_south() {
    let d = data();
    let mut w = world(&d);
    let (_, y) = walk(&mut w, &d, 0.0, 1.0, 1000);
    assert!((y - 6.99).abs() < 1e-9, "y = {y}");
}

#[test]
fn short_steps_into_water_never_back_off() {
    // 1 ms steps (a high frame rate), heading south and a little east: we slide along the
    // water's edge without being pushed back from it and creeping up again every frame.
    let d = data();
    let mut w = world(&d);
    w.apply_goto(2, 5.05, 6.7, 0, &d);
    let input = MoveInput { x: 0.3, y: 1.0, camera_angle: 0.0 };
    let mut last = w.player().unwrap().y;
    for t in 0..200 {
        w.update(t, 1, &input, &d);
        let y = w.player().unwrap().y;
        assert!(y >= last && y < 7.0, "y went from {last} to {y} at {t} ms");
        last = y;
    }
    assert!(last > 6.98, "y = {last}");
}

#[test]
fn our_walk_frames_keep_going_in_a_0_ms_frame() {
    let d = data();
    let mut w = world(&d);
    let input = MoveInput { x: -1.0, y: 0.0, camera_angle: 0.0 };
    w.update(0, 5, &input, &d);
    w.update(5, 0, &input, &d);
    assert!(w.player().unwrap().moving);
    w.update(5, 5, &MoveInput { x: 0.0, y: 0.0, camera_angle: 0.0 }, &d);
    assert!(!w.player().unwrap().moving);
}

#[test]
fn quick_shots_still_show_both_attack_frames() {
    let d = data();
    let mut w = world(&d);
    let me = w.me.unwrap();
    let o = w.objects.get_mut(&me).unwrap();
    // A shot every 60 ms, far quicker than a pass through the frames: sampled every 10 ms, the
    // second frame (past half way) still shows, and for at least half the quickest pass at a time.
    let (mut second, mut run, mut longest) = (0, 0, 0);
    for t in (1000..3000).step_by(10) {
        if t % 60 == 40 {
            o.note_attack(t, 0.0);
        }
        let p = o.attack_phase(t).expect("attacking");
        if p >= 0.5 {
            second += 1;
            run += 10;
        } else {
            longest = longest.max(run);
            run = 0;
        }
    }
    assert!(second > 50, "second frame shown {second} times");
    assert!(longest >= MIN_ANIM_CYCLE / 2, "longest second frame {longest} ms");
    // Shots slower than a pass start it over each time, as before.
    let o = w.objects.get_mut(&me).unwrap();
    o.note_attack(10_000, 0.0);
    o.note_attack(10_400, 0.0);
    assert_eq!(o.attack_phase(10_400), Some(0.0));
    assert!(o.attack_phase(10_400 + ATTACK_PERIOD).is_none());
}

#[test]
fn an_enemy_turns_to_its_shots_unless_it_says_not_to() {
    let mut d = data();
    d.add_objects(r#"<Objects><Object type="0x30" id="Turner"><Class>Character</Class></Object><Object type="0x31" id="Steady"><Class>Character</Class><DontFaceAttacks/></Object></Objects>"#).unwrap();
    let mut w = world(&d);
    w.apply_update(&Update { tiles: Default::default(), new_objs: vec![obj(8, 0x30, 3.5, 3.5, 0), obj(9, 0x31, 4.5, 3.5, 0)].into(), drops: Default::default() }, &d, 0);
    for id in [8, 9] {
        w.objects.get_mut(&id).unwrap().facing = 1.0;
        w.enemy_attacked(id, 1000, 3.0, &d);
        assert_eq!(w.objects[&id].attack_phase(1000), Some(0.0));
    }
    assert_eq!((w.objects[&8].facing, w.objects[&9].facing), (3.0, 1.0));
}

#[test]
fn others_glide_to_their_tick_position() {
    let d = data();
    let mut w = world(&d);
    let mut other = obj(3, PLAYER, 2.0, 2.0, 0);
    other.status.stats = Default::default();
    w.apply_update(&Update { new_objs: vec![other].into(), ..Default::default() }, &d, 0);
    let status = ObjectStatus { object_id: 3, pos: WorldPos { x: 3.0, y: 2.0 }, stats: Default::default() };
    w.apply_new_tick(&NewTick { tick_id: 1, tick_time: 200, statuses: vec![status].into() }, 1000);
    // The glide takes 1.3 ticks (260 ms).
    w.update(1130, 130, &MoveInput::default(), &d);
    let o = &w.objects[&3];
    assert!((o.x - 2.5).abs() < 1e-9 && o.moving, "halfway after half the glide: {}", o.x);
    w.update(1260, 130, &MoveInput::default(), &d);
    assert!((w.objects[&3].x - 3.0).abs() < 1e-9);
    // A late tick: it waits at the target instead of running past it.
    w.update(1400, 140, &MoveInput::default(), &d);
    let o = &w.objects[&3];
    assert!((o.x - 3.0).abs() < 1e-9 && !o.moving, "{}", o.x);
}

#[test]
fn walkers_keep_their_walk_frames_through_a_late_tick() {
    let d = data();
    let mut w = world(&d);
    let mut other = obj(3, PLAYER, 2.0, 2.0, 0);
    other.status.stats = Default::default();
    w.apply_update(&Update { new_objs: vec![other].into(), ..Default::default() }, &d, 0);
    let to = |x: f32| ObjectStatus { object_id: 3, pos: WorldPos { x, y: 2.0 }, stats: Default::default() };
    w.apply_new_tick(&NewTick { tick_id: 1, tick_time: 100, statuses: vec![to(2.5)].into() }, 1000);
    // Its glide ends at 1130 and the next tick is late: it waits at 2.5, still walking.
    w.update(1180, 50, &MoveInput::default(), &d);
    let o = &w.objects[&3];
    assert!((o.x - 2.5).abs() < 1e-9 && o.moving, "{} {}", o.x, o.moving);
    assert!((o.walk_speed - 0.005).abs() < 1e-9, "{}", o.walk_speed);
    // A tick that leaves it where it is: it stands at once.
    w.apply_new_tick(&NewTick { tick_id: 2, tick_time: 100, statuses: vec![to(2.5)].into() }, 1190);
    w.update(1191, 1, &MoveInput::default(), &d);
    assert!(!w.objects[&3].moving);
}

#[test]
fn a_new_tick_glides_on_from_where_it_is() {
    let d = data();
    let mut w = world(&d);
    let mut other = obj(3, PLAYER, 2.0, 2.0, 0);
    other.status.stats = Default::default();
    w.apply_update(&Update { new_objs: vec![other].into(), ..Default::default() }, &d, 0);
    let to = |x: f32| ObjectStatus { object_id: 3, pos: WorldPos { x, y: 2.0 }, stats: Default::default() };
    w.apply_new_tick(&NewTick { tick_id: 1, tick_time: 100, statuses: vec![to(3.0)].into() }, 1000);
    w.update(1065, 65, &MoveInput::default(), &d);
    let mid = w.objects[&3].x;
    // The next tick comes early, and another without this object: no jump either time.
    w.apply_new_tick(&NewTick { tick_id: 2, tick_time: 100, statuses: vec![to(4.0)].into() }, 1065);
    w.update(1066, 1, &MoveInput::default(), &d);
    assert!((w.objects[&3].x - mid).abs() < 0.02, "{mid} -> {}", w.objects[&3].x);
    w.apply_new_tick(&NewTick { tick_id: 3, tick_time: 100, statuses: vec![].into() }, 1100);
    w.update(1101, 35, &MoveInput::default(), &d);
    let x = w.objects[&3].x;
    assert!(x > mid && x < 4.0, "still gliding toward 4: {x}");
}

#[test]
fn our_own_status_moves_nothing() {
    let d = data();
    let mut w = world(&d);
    let status = ObjectStatus {
        object_id: 2,
        pos: WorldPos { x: 1.0, y: 1.0 },
        stats: vec![StatData { id: 22, value: StatValue::Int(10) }].into(),
    };
    w.apply_new_tick(&NewTick { tick_id: 1, tick_time: 200, statuses: vec![status].into() }, 100);
    let p = w.player().unwrap();
    assert_eq!((p.x, p.y), (5.5, 5.5));
    assert_eq!(p.stat_int(22), Some(10));
}

#[test]
fn dropped_objects_free_their_square() {
    let d = data();
    let mut w = world(&d);
    assert!(w.occupant(6, 5).is_some());
    w.apply_update(&Update { drops: vec![1].into(), ..Default::default() }, &d, 0);
    assert!(w.occupant(6, 5).is_none());
    let (x, _) = walk(&mut w, &d, 1.0, 0.0, 100);
    assert!(x > 6.0, "the wall is gone, so we cross into square 6: {x}");
}

#[test]
fn a_steady_walker_never_stops_or_backs_up_when_ticks_come_late() {
    let d = data();
    let mut w = world(&d);
    let mut other = obj(3, PLAYER, 2.0, 2.0, 0);
    other.status.stats = Default::default();
    w.apply_update(&Update { new_objs: vec![other].into(), ..Default::default() }, &d, 0);
    // The server moves it 0.4 tiles a 100 ms tick; each tick reaches us 0 to 25 ms late.
    let late = [0, 25, 5, 20, 0, 15, 25, 10, 0, 20];
    let mut next = 0;
    let mut last_x = 2.0;
    for frame in 0..60 {
        let now = 1000 + frame * 16;
        while next < late.len() && 1000 + next as i32 * 100 + late[next] <= now {
            let x = 2.4 + 0.4 * next as f32;
            let status = ObjectStatus { object_id: 3, pos: WorldPos { x, y: 2.0 }, stats: Default::default() };
            w.apply_new_tick(&NewTick { tick_id: next as i32 + 1, tick_time: 100, statuses: vec![status].into() }, now);
            next += 1;
        }
        w.update(now, 16, &MoveInput::default(), &d);
        let x = w.objects[&3].x;
        if frame > 0 && next < late.len() {
            assert!(x > last_x, "frame {frame}: stopped or went back ({last_x} -> {x})");
        }
        last_x = x;
    }
}

#[test]
fn a_kill_the_server_never_confirms_is_taken_back() {
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Pirate"><Class>Character</Class><Enemy/></Object>
            <Object type="0x40" id="Slasher"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>10</Damage></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    // A monster with 10 health two tiles north of us; a 10-damage shot looks like a kill.
    let mut pirate = obj(3, 0x30, 5.5, 3.5, 0);
    pirate.status.stats = vec![StatData { id: 1, value: StatValue::Int(10) }].into();
    w.apply_update(&Update { new_objs: vec![pirate].into(), ..Default::default() }, &d, 0);
    let shoot = |w: &mut World, id: i32, at: i32| {
        w.add_projectile(combat::Projectile::new(2, id, 0x40, 0, -std::f64::consts::FRAC_PI_2, at, 5.5, 5.5, 1.0, 10, false));
        let mut hits = Vec::new();
        for t in (at..at + 400).step_by(10) {
            hits.extend(w.update_projectiles(t, &d));
        }
        hits
    };
    let hits = shoot(&mut w, 1, 0);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 3, kill: true, .. }]), "{hits:?}");
    assert!(w.objects[&3].dead);
    // While we wait for the server to remove it, shots pass through it.
    assert!(shoot(&mut w, 2, 500).is_empty());
    // The server never removed it (it dealt less than we thought): it can be shot again.
    let hits = shoot(&mut w, 3, 1500);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 3, .. }]), "{hits:?}");
}

#[test]
fn a_shot_hits_the_nearest_it_can() {
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Pirate"><Class>Character</Class><Enemy/></Object>
            <Object type="0x31" id="Bush"><Class>GameObject</Class></Object>
            <Object type="0x40" id="Slasher"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>10</Damage></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    let hp = |id, x, y, conditions: i32| {
        let mut o = obj(id, 0x30, x, y, 0);
        o.status.stats = vec![StatData { id: 1, value: StatValue::Int(10) }, StatData { id: 29, value: StatValue::Int(conditions) }].into();
        o
    };
    // north of us: a bush and an invincible pirate, which shots pass, then two pirates, the nearer
    // a little to the side
    let invincible = 1 << (condition::INVINCIBLE as u32 - 1);
    let objs = vec![obj(6, 0x31, 5.5, 4.5, 0), hp(5, 5.5, 4.2, invincible), hp(3, 5.6, 3.0, 0), hp(4, 5.5, 2.95, 0)];
    w.apply_update(&Update { new_objs: objs.into(), ..Default::default() }, &d, 0);
    assert!(condition::has(w.objects[&5].conditions(), condition::INVINCIBLE));
    // two shots abreast in one frame: the first's kill is no target for the second
    for id in [1, 2] {
        w.add_projectile(combat::Projectile::new(2, id, 0x40, 0, -std::f64::consts::FRAC_PI_2, 0, 5.5, 5.5, 1.0, 10, false));
    }
    let mut hits = Vec::new();
    for t in (0..600).step_by(10) {
        hits.extend(w.update_projectiles(t, &d));
    }
    let mut killed: Vec<i32> = hits.iter().filter_map(|h| if let combat::Hit::Enemy { target_id, kill: true, .. } = h { Some(*target_id) } else { None }).collect();
    killed.sort();
    assert_eq!((hits.len(), killed), (2, vec![3, 4]), "{hits:?}");
}

#[test]
fn a_kings_tribute_adds_to_our_hits() {
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Pirate"><Class>Character</Class><Enemy/><Defense>20</Defense></Object>
            <Object type="0x40" id="Slasher"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>30</Damage></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    let mut pirate = obj(3, 0x30, 5.5, 3.5, 0);
    pirate.status.stats = vec![StatData { id: 1, value: StatValue::Int(1000) }].into();
    w.apply_update(&Update { new_objs: vec![pirate].into(), ..Default::default() }, &d, 0);
    let shoot = |w: &mut World, id: i32, at: i32| {
        w.add_projectile(combat::Projectile::new(2, id, 0x40, 0, -std::f64::consts::FRAC_PI_2, at, 5.5, 5.5, 1.0, 30, false));
        let mut hits = Vec::new();
        for t in (at..at + 400).step_by(10) {
            hits.extend(w.update_projectiles(t, &d));
        }
        hits
    };
    let hits = shoot(&mut w, 1, 0);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 10, .. }]), "{hits:?}");
    // three stacks: 10 more each, past its armour
    w.objects.get_mut(&2).unwrap().stats.insert(stat::TRIBUTE, StatValue::Int(3));
    let hits = shoot(&mut w, 2, 1000);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 40, .. }]), "{hits:?}");
    // the target Condemned by a decree too: 5% more before the tribute (10 after defense: 10.5, 10)
    w.objects.get_mut(&3).unwrap().stats.insert(stat::CONDEMNED, StatValue::Int(1));
    w.objects.get_mut(&2).unwrap().stats.insert(stat::TRIBUTE, StatValue::Int(0));
    let hits = shoot(&mut w, 3, 2000);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 10, .. }]), "{hits:?}");
}

/// A Palemaster's hand has a pirate's soul out (the server's `PaleSoul.cs`): our shots at the soul
/// wound the pirate against half its defense, and tear the soul once they've done enough.
#[test]
fn a_shot_at_a_soul_wounds_its_body() {
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Pirate"><Class>Character</Class><Enemy/><Defense>20</Defense></Object>
            <Object type="0x31" id="Pale Soul"><Class>Character</Class><Enemy/><PaleSoul/></Object>
            <Object type="0x40" id="Slasher"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>30</Damage></Projectile></Object>
            <Object type="0x41" id="Piercer"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>30</Damage><MultiHit/></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    let int = |id: u8, v: i32| StatData { id, value: StatValue::Int(v) };
    // the soul at (5.5, 3.5) stands between us and its body, a tile and a half behind it
    let mut pirate = obj(3, 0x30, 5.5, 2.0, 0);
    pirate.status.stats = vec![int(1, 1000)].into();
    let mut soul = obj(4, 0x31, 5.5, 3.5, 0);
    soul.status.stats = vec![int(1, 50), int(stat::SOUL_OF, 3), int(21, 7)].into();
    w.apply_update(&Update { new_objs: vec![pirate, soul].into(), ..Default::default() }, &d, 0);
    let shoot = |w: &mut World, id: i32, at: i32, weapon: u16| {
        w.add_projectile(combat::Projectile::new(2, id, weapon, 0, -std::f64::consts::FRAC_PI_2, at, 5.5, 5.5, 1.0, 30, false));
        let mut hits = Vec::new();
        for t in (at..at + 600).step_by(10) {
            hits.extend(w.update_projectiles(t, &d));
        }
        hits
    };
    // half the pirate's 20 defense, not the 7 the soul says for when the pirate's out of sight
    let hits = shoot(&mut w, 1, 0, 0x40);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 4, damage: 20, kill: false, .. }]), "{hits:?}");
    // a shot that pierces goes on through it, and past the body it has already wounded
    let hits = shoot(&mut w, 2, 1000, 0x41);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 4, damage: 20, .. }]), "{hits:?}");
    // its body invulnerable, nothing gets through; in stasis, shots pass both
    w.objects.get_mut(&3).unwrap().stats.insert(29, StatValue::Int(1 << (condition::INVULNERABLE - 1)));
    let hits = shoot(&mut w, 3, 2000, 0x40);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 4, damage: 0, kill: false, .. }]), "{hits:?}");
    w.objects.get_mut(&3).unwrap().stats.insert(29, StatValue::Int(1 << (condition::STASIS - 1)));
    assert!(shoot(&mut w, 4, 3000, 0x40).is_empty());
    w.objects.get_mut(&3).unwrap().stats.insert(29, StatValue::Int(0));
    // 20 left to tear it: it does, killing nobody, and the next shot goes on to the body
    w.objects.get_mut(&4).unwrap().stats.insert(1, StatValue::Int(20));
    let hits = shoot(&mut w, 5, 4000, 0x40);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 4, damage: 20, kill: false, .. }]), "{hits:?}");
    assert!(w.objects[&4].dead && !w.objects[&3].dead);
    let hits = shoot(&mut w, 6, 4600, 0x40);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 3, damage: 10, .. }]), "{hits:?}");
    // the body on its last legs, a shot at its soul kills it
    w.objects.get_mut(&4).unwrap().dead = false;
    w.objects.get_mut(&4).unwrap().stats.insert(1, StatValue::Int(50));
    w.objects.get_mut(&3).unwrap().stats.insert(1, StatValue::Int(15));
    let hits = shoot(&mut w, 7, 6000, 0x40);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 4, damage: 20, kill: true, .. }]), "{hits:?}");
    assert!(w.objects[&3].dead);
    // and with its body out of sight, by the defense the soul says
    w.objects.remove(&3);
    w.objects.get_mut(&4).unwrap().dead = false;
    w.objects.get_mut(&4).unwrap().stats.insert(1, StatValue::Int(10));
    let hits = shoot(&mut w, 8, 8000, 0x40);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 4, damage: 23, kill: false, .. }]), "{hits:?}");
}

#[test]
fn a_condemned_enemy_takes_a_little_more() {
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Pirate"><Class>Character</Class><Enemy/></Object>
            <Object type="0x40" id="Slasher"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>200</Damage></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    let mut pirate = obj(3, 0x30, 5.5, 3.5, 0);
    pirate.status.stats = vec![StatData { id: 1, value: StatValue::Int(10_000) }, StatData { id: stat::CONDEMNED, value: StatValue::Int(1) }].into();
    w.apply_update(&Update { new_objs: vec![pirate].into(), ..Default::default() }, &d, 0);
    w.add_projectile(combat::Projectile::new(2, 1, 0x40, 0, -std::f64::consts::FRAC_PI_2, 0, 5.5, 5.5, 1.0, 200, false));
    let mut hits = Vec::new();
    for t in (0..400).step_by(10) {
        hits.extend(w.update_projectiles(t, &d));
    }
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 210, .. }]), "{hits:?}");
}

#[test]
fn hits_on_a_broken_armor_count_as_pierced() {
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Pirate"><Class>Character</Class><Enemy/><Defense>20</Defense></Object>
            <Object type="0x40" id="Slasher"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>30</Damage></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    let mut pirate = obj(3, 0x30, 5.5, 3.5, 0);
    pirate.status.stats = vec![StatData { id: 1, value: StatValue::Int(1000) }].into();
    w.apply_update(&Update { new_objs: vec![pirate].into(), ..Default::default() }, &d, 0);
    let shoot = |w: &mut World, id: i32, at: i32, effects: &[u32]| {
        let bits = effects.iter().fold(0, |b, e| b | 1i32 << (e - 1));
        w.objects.get_mut(&3).unwrap().stats.insert(29, StatValue::Int(bits));
        w.add_projectile(combat::Projectile::new(2, id, 0x40, 0, -std::f64::consts::FRAC_PI_2, at, 5.5, 5.5, 1.0, 30, false));
        let mut hits = Vec::new();
        for t in (at..at + 400).step_by(10) {
            hits.extend(w.update_projectiles(t, &d));
        }
        hits
    };
    let hits = shoot(&mut w, 1, 0, &[]);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 10, pierced: false, .. }]), "{hits:?}");
    let hits = shoot(&mut w, 2, 1000, &[condition::ARMOR_BROKEN]);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 30, pierced: true, .. }]), "{hits:?}");
    // Armored too: it keeps its defense, doubled
    let hits = shoot(&mut w, 3, 2000, &[condition::ARMOR_BROKEN, condition::ARMORED]);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 3, pierced: false, .. }]), "{hits:?}");
}

#[test]
fn a_sharklords_shots_hit_the_bloodied_harder() {
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Pirate"><Class>Character</Class><Enemy/></Object>
            <Object type="0x40" id="Slasher"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>30</Damage></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    let mut pirate = obj(3, 0x30, 5.5, 3.5, 0);
    pirate.status.stats = vec![StatData { id: 0, value: StatValue::Int(1000) }, StatData { id: 1, value: StatValue::Int(1000) }].into();
    w.apply_update(&Update { new_objs: vec![pirate].into(), ..Default::default() }, &d, 0);
    let shoot = |w: &mut World, id: i32, at: i32| {
        w.add_projectile(combat::Projectile::new(2, id, 0x40, 0, -std::f64::consts::FRAC_PI_2, at, 5.5, 5.5, 1.0, 30, false));
        let mut hits = Vec::new();
        for t in (at..at + 400).step_by(10) {
            hits.extend(w.update_projectiles(t, &d));
        }
        hits
    };
    // a Sharklord, the pirate at full health: as it is
    w.objects.get_mut(&2).unwrap().object_type = stat::SHARKLORD;
    let hits = shoot(&mut w, 1, 0);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 30, .. }]), "{hits:?}");
    // under half its health: a fifth more
    w.objects.get_mut(&3).unwrap().stats.insert(1, StatValue::Int(400));
    let hits = shoot(&mut w, 2, 1000);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 36, .. }]), "{hits:?}");
    // anyone else: as it is
    w.objects.get_mut(&2).unwrap().object_type = 0x40;
    let hits = shoot(&mut w, 3, 2000);
    assert!(matches!(hits[..], [combat::Hit::Enemy { damage: 30, .. }]), "{hits:?}");
}

#[test]
fn shots_fly_over_open_air_but_stop_at_the_void() {
    // the Crucible's floors float in open air: a shot carries on over a gap with no ground; anywhere
    // else no ground stops it
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Pirate"><Class>Character</Class><Enemy/></Object>
            <Object type="0x40" id="Slasher"><Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>10</Damage></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let fire = |background: u8| {
        let mut w = world(&d);
        w.background = background;
        // a gap of sky two squares deep between us and a monster to the north
        for y in 2..4 {
            for x in 0..10 {
                w.set_tile(x, y, NO_TILE);
            }
        }
        let mut pirate = obj(3, 0x30, 5.5, 0.5, 0);
        pirate.status.stats = vec![StatData { id: 1, value: StatValue::Int(1000) }].into();
        w.apply_update(&Update { new_objs: vec![pirate].into(), ..Default::default() }, &d, 0);
        w.add_projectile(combat::Projectile::new(2, 1, 0x40, 0, -std::f64::consts::FRAC_PI_2, 0, 5.5, 5.5, 1.0, 10, false));
        let mut hits = Vec::new();
        for t in (0..800).step_by(10) {
            hits.extend(w.update_projectiles(t, &d));
        }
        hits
    };
    assert!(fire(0).is_empty(), "stopped at the void");
    let hits = fire(BACKGROUND_OPEN_AIR);
    assert!(matches!(hits[..], [combat::Hit::Enemy { target_id: 3, .. }]), "{hits:?}");
}

#[test]
fn ground_gone_into_the_void_cant_be_walked_on() {
    // the Black Between's causeway in the fight: the server sends the empty tile for squares that
    // had ground, and the square is as if never sent (the sky shows there)
    let d = data();
    let mut w = world(&d);
    let logged = w.tile_log().len();
    for y in 0..5 {
        w.set_tile(5, y, NO_TILE);
    }
    assert_eq!(w.tile(5, 4), None);
    assert_eq!(w.tile_log().len(), logged + 5);
    // walking north stops at the edge of what's left
    let (_, y) = walk(&mut w, &d, 0.0, -1.0, 2000);
    assert!((5.0..5.6).contains(&y), "{y}");
    // and it comes back as ground
    w.set_tile(5, 4, FLOOR);
    assert_eq!(w.tile(5, 4), Some(FLOOR));
}

#[test]
fn ground_falling_away_round_us_never_leaves_us_stuck() {
    // standing in the north-west corner of our square, the squares west, north and north-west of
    // it fall into the sky (a Crucible floor reshaping): each step south or east was refused, as
    // the squares beside our corner stop us there, and only an exact diagonal got out
    let d = data();
    let mut w = world(&d);
    w.apply_goto(2, 5.2, 5.2, 0, &d);
    for (x, y) in [(4, 5), (5, 4), (4, 4)] {
        w.set_tile(x, y, NO_TILE);
    }
    let (_, y) = walk(&mut w, &d, 0.0, 1.0, 300);
    assert!(y > 5.5, "walked south out of the corner: {y}");
    // but never off our square into the sky: north and west stop at its edges
    let (x, y) = walk(&mut w, &d, -1.0, -1.0, 1000);
    assert!(x >= 5.0 && y >= 5.0, "({x}, {y})");
    assert_eq!((w.tile(x as i32, y as i32)), Some(FLOOR));
}

#[test]
fn a_monsters_multi_hit_shot_goes_on_through_another_player() {
    // as the Black Between's shots: a player standing in front doesn't take the hit for us
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x40" id="Stopper"><Projectile id="0"><ObjectId>Bolt</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>10</Damage></Projectile></Object>
            <Object type="0x41" id="Piercer"><Projectile id="0"><ObjectId>Bolt</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>10</Damage><MultiHit/></Projectile></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    // another player two tiles north of us, between us and the monster's shot
    w.apply_update(&Update { new_objs: vec![obj(3, PLAYER, 5.5, 3.5, 75)].into(), ..Default::default() }, &d, 0);
    let fire = |w: &mut World, id: i32, container: u16| {
        w.add_projectile(combat::Projectile::new(7, id, container, 0, std::f64::consts::FRAC_PI_2, 0, 5.5, 1.5, 1.0, 10, true));
        let mut hits = Vec::new();
        for t in (0..600).step_by(10) {
            hits.extend(w.update_projectiles(t, &d));
        }
        hits
    };
    let hits = fire(&mut w, 1, 0x40);
    assert!(matches!(hits[..], [combat::Hit::Other { target_id: 3, .. }]), "{hits:?}");
    let hits = fire(&mut w, 2, 0x41);
    assert!(matches!(hits[..], [combat::Hit::Player { bullet_id: 2, .. }]), "{hits:?}");
}

/// A player holding `weapon` with these imprints in its item data, in the test world.
fn armed(d: &GameData, weapon: u16, imprints: &str) -> World {
    let mut w = world(d);
    let stats = vec![
        StatData { id: 8, value: StatValue::Int(weapon as i32) },
        StatData { id: 122, value: StatValue::Str(format!(r#"{{"ObjectId":null,"Stack":0,"MaxStack":0,"Imprints":{imprints}}}"#)) },
    ];
    w.apply_update(
        &Update {
            tiles: Default::default(),
            new_objs: vec![ObjectData { object_type: PLAYER as i32, status: ObjectStatus { object_id: 2, pos: WorldPos { x: 5.5, y: 5.5 }, stats: stats.into() } }]
                .into(),
            drops: Default::default(),
        },
        d,
        0,
    );
    w
}

#[test]
fn alternating_weapons_take_turns_and_imprints_change_their_shots() {
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x30" id="Turn Staff"><Class>Equipment</Class><Item/><SlotType>17</SlotType><Ascended/><AlternateProjectiles/>
                <Projectile id="0"><ObjectId>A</ObjectId><Speed>100</Speed><MinDamage>100</MinDamage><MaxDamage>100</MaxDamage><LifetimeMS>500</LifetimeMS></Projectile>
                <Projectile id="1"><ObjectId>B</ObjectId><Speed>100</Speed><MinDamage>50</MinDamage><MaxDamage>50</MaxDamage><LifetimeMS>500</LifetimeMS><MultiHit/></Projectile>
                <NumProjectiles>2</NumProjectiles></Object>
            <Object type="0x31" id="Three Bow"><Class>Equipment</Class><Item/><SlotType>3</SlotType><Ascended/>
                <Projectile><ObjectId>A</ObjectId><Speed>100</Speed><MinDamage>10</MinDamage><MaxDamage>10</MaxDamage><LifetimeMS>500</LifetimeMS></Projectile>
                <NumProjectiles>3</NumProjectiles></Object>
        </Objects>"#,
    )
    .unwrap();
    // Keen Edge: 105% of the roll, then the attack multiplier (0.5 at no attack)
    let mut w = armed(&d, 0x30, "[1,0,0]");
    let first = w.shoot(1000, 0.0, 1000, &d);
    let second = w.shoot(5000, 0.0, 5000, &d);
    let third = w.shoot(9000, 0.0, 9000, &d);
    assert_eq!(first.iter().map(|p| (p.bullet_type, p.damage)).collect::<Vec<_>>(), vec![(0, 52), (0, 52)]);
    assert_eq!(second.iter().map(|p| (p.bullet_type, p.damage)).collect::<Vec<_>>(), vec![(1, 26), (1, 26)]);
    assert_eq!(third[0].bullet_type, 0);
    // Gathered Shot: one arrow with all three's damage; Close Quarters on top: 75% of the flight
    let mut w = armed(&d, 0x31, "[3,0,23]");
    let shots = w.shoot(1000, 0.0, 1000, &d);
    assert_eq!(shots.len(), 1);
    assert_eq!(shots[0].damage, 10 * 110 / 100 * 300 / 100 / 2);
    assert_eq!(shots[0].life, Some(375));
}

#[test]
fn a_volley_gives_each_shot_its_projectile() {
    // the Elysian Staff's <VolleyProjectiles>: two weaving bolts, then a straight one
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x32" id="Volley Staff"><Class>Equipment</Class><Item/><SlotType>17</SlotType>
                <Projectile><ObjectId>A</ObjectId><Speed>100</Speed><MinDamage>200</MinDamage><MaxDamage>200</MaxDamage><LifetimeMS>500</LifetimeMS><Amplitude>0.5</Amplitude><Frequency>2</Frequency></Projectile>
                <Projectile id="1"><ObjectId>B</ObjectId><Speed>100</Speed><MinDamage>200</MinDamage><MaxDamage>200</MaxDamage><LifetimeMS>500</LifetimeMS></Projectile>
                <NumProjectiles>3</NumProjectiles><VolleyProjectiles>0,0,1</VolleyProjectiles><ArcGap>0</ArcGap></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = armed(&d, 0x32, "{}");
    let shots = w.shoot(1000, 0.0, 1000, &d);
    assert_eq!(shots.iter().map(|p| p.bullet_type).collect::<Vec<_>>(), vec![0, 0, 1]);
    // an imprinted shot of the Gathered kind looks like the Sigil when the game has it
    assert!(shots.iter().all(|p| p.look.is_none()));
}

/// Stacked floors, 10×10: the map's floor (rows 6 to 9) with three steps up the middle (x 4 and
/// 5, rows 5 to 3, half a tile each), and a floor 2 tiles above it: rows 0 to 2, and columns 7 to
/// 9 down to row 7, over the map's floor there. Our player at (x, y), `z` up.
fn stacked(d: &mut GameData, x: f32, y: f32, z: f64) -> World {
    d.add_grounds(
        r#"<Grounds>
            <Ground type="0x03" id="Step 1"><Lift>0.5</Lift></Ground>
            <Ground type="0x04" id="Step 2"><Lift>1</Lift></Ground>
            <Ground type="0x05" id="Step 3"><Lift>1.5</Lift></Ground>
        </Grounds>"#,
    )
    .unwrap();
    let mut w = World::new(10, 10, "test", 1);
    let mut tiles = Vec::new();
    for y in 0..10 {
        for x in 0..10 {
            let step = (x == 4 || x == 5) && (3..=5).contains(&y);
            if y >= 6 || step {
                tiles.push(GroundTile { x, y, tile_type: if step { 3 + (5 - y) as i32 } else { FLOOR as i32 } });
            }
        }
    }
    let update = Update { tiles: tiles.into(), new_objs: vec![obj(2, PLAYER, x, y, 75)].into(), drops: Default::default() };
    w.apply_update(&update, d, 0);
    w.me = Some(2);
    let mut upper = Vec::new();
    for y in 0..10i16 {
        for x in 0..10i16 {
            if y <= 2 || (x >= 7 && y <= 7) {
                upper.push(LayerTile { level: 1, x, y, tile_type: FLOOR });
            }
        }
    }
    w.set_layers(2.0, &upper);
    let level = if z > 1.0 { 1 } else { 0 };
    let me = w.objects.get_mut(&2).unwrap();
    (me.z, me.level) = (z, level);
    w
}

#[test]
fn stacked_floors_up_the_steps() {
    let mut d = data();
    let mut w = stacked(&mut d, 4.5, 8.5, 0.0);
    let (_, y) = walk(&mut w, &d, 0.0, -1.0, 1500);
    let me = w.player().unwrap();
    assert!(y < 3.0, "climbed onto the floor above: {y}");
    assert_eq!((me.z, me.level), (2.0, 1));
    // and down again
    let (_, y) = walk(&mut w, &d, 0.0, 1.0, 1500);
    assert!(y > 6.0, "{y}");
    assert_eq!(w.player().unwrap().z, 0.0);
}

#[test]
fn floors_patched_while_here() {
    // FloorTiles: a square of the floor above gone, one built where there was none, one of the
    // map changed; each logged once, with what it was
    let mut d = data();
    let mut w = stacked(&mut d, 4.5, 8.5, 0.0);
    let (log, floors) = (w.tile_log().len(), w.floor_log().len());
    w.patch_floors(&[
        LayerTile { level: 1, x: 1, y: 1, tile_type: crate::NO_TILE },
        LayerTile { level: 1, x: 2, y: 5, tile_type: FLOOR },
        LayerTile { level: 0, x: 3, y: 8, tile_type: 7 },
        LayerTile { level: 1, x: 8, y: 1, tile_type: FLOOR },
    ]);
    assert_eq!(w.level_tile(1, 1, 1), None);
    assert_eq!(w.level_tile(1, 2, 5), Some(FLOOR));
    assert_eq!(w.tile(3, 8), Some(7));
    assert_eq!(w.tile_log().len(), log + 4);
    let changes = &w.floor_log()[floors..];
    assert_eq!(changes.len(), 3, "the square already that ground isn't a change: {changes:?}");
    assert_eq!((changes[0].level, changes[0].was, changes[0].now), (1, FLOOR, crate::NO_TILE));
    assert_eq!((changes[1].was, changes[1].now), (crate::NO_TILE, FLOOR));
    assert_eq!((changes[2].level, changes[2].was, changes[2].now), (0, FLOOR, 7));
}

#[test]
fn stacked_floors_edge_is_a_drop() {
    // up on the floor over the map's floor: its south edge stops us
    let mut d = data();
    let mut w = stacked(&mut d, 8.5, 4.5, 2.0);
    let (_, y) = walk(&mut w, &d, 0.0, 1.0, 1500);
    assert!(y < 8.0 && y > 7.0, "stopped at the edge: {y}");
    assert_eq!(w.player().unwrap().z, 2.0);
}

#[test]
fn stacked_floors_under_the_floor_above() {
    // below, we walk under the floor above as far as our own floor goes
    let mut d = data();
    let mut w = stacked(&mut d, 8.5, 9.5, 0.0);
    let (_, y) = walk(&mut w, &d, 0.0, -1.0, 1500);
    assert!(y >= 6.0 && y < 7.0, "under the floor above, to our floor's end: {y}");
    assert_eq!(w.player().unwrap().z, 0.0);
    // the floor above's square isn't ours
    assert_eq!(w.level_at(8, 5, 0.0, &d), None);
    assert_eq!(w.level_at(8, 6, 0.0, &d), Some(0));
    assert_eq!(w.level_at(8, 6, 2.0, &d), Some(1));
}

#[test]
fn stacked_floors_goto_lands_on_the_ground_there() {
    // up on the floor above, put back by the server onto the map's floor where there is nothing
    // above it: we stand on that floor's ground, not in the air at our old height
    let mut d = data();
    let mut w = stacked(&mut d, 8.5, 4.5, 2.0);
    w.apply_goto(2, 2.5, 8.5, 0, &d);
    let me = w.player().unwrap();
    assert_eq!((me.z, me.level), (0.0, 0));
    // and can walk on from there
    let (x, _) = walk(&mut w, &d, 1.0, 0.0, 300);
    assert!(x > 3.0, "{x}");
}

/// The Nexus islands' tower stair, 10×10: a ring two squares wide round a core (x and y 4 to 5)
/// from (2, 2) to (7, 7), each square a step of its sector (a twelfth of the way round, a quarter
/// of a tile up each), on the map and again on the floor 3 tiles above; the core a wall below.
/// Our player at (x, y), `z` up, walking with the camera turned `angle` as the scripted walker.
fn spiral(d: &mut GameData, x: f32, y: f32, z: f64) -> World {
    let mut grounds = String::from("<Grounds>");
    for k in 0..12 {
        grounds += &format!(r#"<Ground type="{}" id="Spiral {k}"><Lift>{}</Lift></Ground>"#, 0x40 + k, k as f64 * 0.25);
    }
    grounds += "</Grounds>";
    d.add_grounds(&grounds).unwrap();
    let sector = |x: i32, y: i32| -> Option<u16> {
        if !(2..8).contains(&x) || !(2..8).contains(&y) || ((4..6).contains(&x) && (4..6).contains(&y)) {
            return None;
        }
        let a = (y as f64 + 0.5 - 5.0).atan2(x as f64 + 0.5 - 5.0).to_degrees();
        Some(((a - 120.0).rem_euclid(360.0) / 30.0) as u16)
    };
    let mut w = World::new(10, 10, "test", 1);
    let mut tiles = Vec::new();
    let mut upper = Vec::new();
    for y in 0..10 {
        for x in 0..10 {
            let t = sector(x, y).map_or(WALL, |k| 0x40 + k);
            tiles.push(GroundTile { x: x as i16, y: y as i16, tile_type: t as i32 });
            if let Some(k) = sector(x, y) {
                upper.push(LayerTile { level: 1, x: x as i16, y: y as i16, tile_type: 0x40 + k });
            }
        }
    }
    let update = Update { tiles: tiles.into(), new_objs: vec![obj(2, PLAYER, x, y, 75)].into(), drops: Default::default() };
    w.apply_update(&update, d, 0);
    w.me = Some(2);
    w.set_layers(3.0, &upper);
    let me = w.objects.get_mut(&2).unwrap();
    (me.z, me.level) = (z, if z >= 2.9 { 1 } else { 0 });
    w
}

/// `walk`, heading for world point (tx, ty) with the camera turned as the scripted walker's.
fn walk_toward(w: &mut World, d: &GameData, tx: f64, ty: f64, angle: f64, ms: i32) -> (f64, f64) {
    for t in 0..ms / 10 {
        let me = w.player().unwrap();
        let rel = (ty - me.y).atan2(tx - me.x) - angle;
        if (tx - me.x).hypot(ty - me.y) < 0.05 {
            break;
        }
        let input = MoveInput { x: rel.cos(), y: rel.sin(), camera_angle: angle };
        w.update(t * 10, 10, &input, d);
    }
    let me = w.player().unwrap();
    (me.x, me.y)
}

#[test]
fn spiral_inner_lane_up_the_second_turn() {
    // on the second turn's first step, on the lane by the core, walking on up beside it
    let mut d = data();
    // in the core's half of the square: its corner (no floor at our height there, nor beside us
    // outside the tower) mustn't catch us, as a wall's would
    for x0 in [3.5f32, 3.52, 2.48] {
        let mut w = spiral(&mut d, x0, 6.5, 3.0);
        let (x, y) = walk_toward(&mut w, &d, x0 as f64, 3.5, 5.497787143782138, 2000);
        assert!(y < 4.0, "up beside the core from x {x0}: ({x}, {y})");
    }
}

/// A ledge (x 5 and up) 0.65 up, a step down we could take (`STEP`) but for its railing, and the
/// same ledge without one (y 5 and up, x 5 and up: `Plain Ledge`). On stacked floors (none above).
fn ledges(d: &mut GameData, x: f32, y: f32) -> World {
    d.add_grounds(
        r#"<Grounds>
            <Ground type="0x50" id="Railed Ledge"><Lift>0.65</Lift><Rail>0xFF0000</Rail></Ground>
            <Ground type="0x51" id="Plain Ledge"><Lift>0.65</Lift></Ground>
        </Grounds>"#,
    )
    .unwrap();
    let mut w = World::new(10, 10, "test", 1);
    let mut tiles = Vec::new();
    for ty in 0..10i16 {
        for tx in 0..10i16 {
            let t = if tx < 5 { FLOOR } else if ty < 5 { 0x50 } else { 0x51 };
            tiles.push(GroundTile { x: tx, y: ty, tile_type: t as i32 });
        }
    }
    let update = Update { tiles: tiles.into(), new_objs: vec![obj(2, PLAYER, x, y, 75)].into(), drops: Default::default() };
    w.apply_update(&update, d, 0);
    w.me = Some(2);
    w.set_layers(3.0, &[]);
    let me = w.objects.get_mut(&2).unwrap();
    (me.z, me.level) = (0.65, 0);
    w
}

#[test]
fn a_railing_stops_us_at_a_drop_we_could_step() {
    let mut d = data();
    let mut w = ledges(&mut d, 7.5, 2.5);
    assert!(w.railed(0, 5, 2, -1, 0, &d), "the railed ledge's edge is railed");
    let (x, _) = walk(&mut w, &d, -1.0, 0.0, 1500);
    assert!(x >= 5.0, "stopped at the railing: {x}");
    // without a railing the same step down is taken
    let mut w = ledges(&mut d, 7.5, 7.5);
    let (x, _) = walk(&mut w, &d, -1.0, 0.0, 1500);
    assert!(x < 4.0, "stepped down: {x}");
    assert_eq!(w.player().unwrap().z, 0.0);
}

#[test]
fn a_turrets_shot_weakens_over_its_reach() {
    use crate::combat::turret_falloff;
    // in full up close
    assert_eq!(turret_falloff(100, 0.5, 10.88), 100);
    assert_eq!(turret_falloff(100, 3.0, 10.88), 100);
    // half at the end of its reach, and no less past it
    assert_eq!(turret_falloff(100, 10.88, 10.88), 50);
    assert_eq!(turret_falloff(100, 12.0, 10.88), 50);
    // between, in a line
    assert_eq!(turret_falloff(1000, 7.0, 11.0), 750);
}

#[test]
fn a_monsters_shot_stops_on_a_turret() {
    // the server works out the turret's hit (TurretShots.cs); here the shot only ends on it, and
    // doesn't fly on to us behind it
    let mut d = data();
    d.add_objects(
        r#"<Objects>
            <Object type="0x40" id="Stopper"><Projectile id="0"><ObjectId>Bolt</ObjectId><Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Damage>10</Damage></Projectile></Object>
            <Object type="0x42" id="Tower"><Class>Character</Class><TurretHead>0x14</TurretHead></Object>
        </Objects>"#,
    )
    .unwrap();
    let mut w = world(&d);
    w.apply_update(&Update { new_objs: vec![obj(3, 0x42, 5.5, 3.5, 0)].into(), ..Default::default() }, &d, 0);
    w.add_projectile(combat::Projectile::new(7, 1, 0x40, 0, std::f64::consts::FRAC_PI_2, 0, 5.5, 1.5, 1.0, 10, true));
    let mut hits = Vec::new();
    for t in (0..600).step_by(10) {
        hits.extend(w.update_projectiles(t, &d));
    }
    assert!(matches!(hits[..], [combat::Hit::Other { target_id: 3, .. }]), "{hits:?}");
}
