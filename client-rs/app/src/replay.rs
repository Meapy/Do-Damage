//! Death replays: the last seconds a character saw before it died, as the world server recorded
//! them (`core/replay/ReplayRecorder.cs`, read by `bsk_net::replay`), played back from the death's
//! summary (the graveyard, the legends' Recent Deaths, and your own death).
//!
//! The recording is what the Scrying Glass shows of a player (`glass.rs`): a snapshot of what was
//! in sight, then the `Update`s, `NewTick`s, shots and effects their client got, so it plays as
//! a little world of its own, on its own clock, which pauses, runs slower or faster, and goes
//! back (built again from the snapshot and run to the moment). With it are the hits the player
//! took as the server counted them: each shows as a damage number on them as it lands, a mark on
//! the timeline and a line in the list beside the picture (what dealt it, its damage before and
//! after defense, the health left), so a death can be checked against what was seen.
//!
//! The server hears of the player late, so as recorded they'd trail the shots: `sync` moves them
//! along their recorded places a little early and shows each hit as its shot meets them.
//!
//! The keys the player held (as their client told the server, `Record::Keys`) show bottom left
//! of the picture: the four ways they walked, the mouse while they shot, the ability and the
//! Nexus key, lit while held, under the viewer's own key names. Older recordings have none.
//!
//! A death saved (an amulet that resurrects, a ring's Guardian Angel: Legends' Deaths Saved, the
//! Scrying Glass's Replays) ends in gold rather than red: what saved them, and the blow they
//! lived through.
//!
//! Beside the picture, two tabs: the hits taken, and what players have said about it
//! (`/fame/comments`), where a signed-in player can add their own (`/fame/comment`), asked of
//! the app (`Out`) as it holds the account.
//!
//! Its Download button saves the recording as a file (`bsk_net::replay::FILE_EXTENSION`): into
//! Downloads on the desktop, a download in a browser. Dropped on the window (or named with
//! `--replay <file>`), a saved one plays again, long after the server has let it go.

use crate::ground::Ground;
use crate::hud::{stat, Ui};
use crate::i18n::{tf, tn, tr};
use crate::theme::{self, color, Kind};
use crate::view::{self, Camera, Floater, Scene, Show};
use bsk_data::GameData;
use crate::screens::SAVED_GOLD;
use crate::textedit::LineEdit;
use bsk_net::replay::{flag, from, keys, Comment, Hurt, Record, Replay, ReplayId};
use bsk_proto::{ServerMessage, StatValue};
use bsk_world::{Impact, MoveInput, Projectile, World};
use winit::keyboard::KeyCode;

mod sync;

/// The picture's clock at the replay's start (the world's times are this plus ms into it).
const CLOCK: i32 = 100_000;
/// How far the world is moved at a time, ms (as a frame).
const STEP_MS: i32 = 16;
/// How many tiles the picture shows from top to bottom.
const TILES: f64 = 16.0;
/// The speeds it plays at.
const SPEEDS: [f64; 5] = [0.25, 0.5, 1.0, 2.0, 4.0];
const NORMAL_SPEED: usize = 2;
/// The arrow keys step this far, ms.
const STEP_KEY_MS: f64 = 1000.0;
/// A hit's line, clicked, plays from this long before it, ms.
const LEAD_MS: f64 = 1500.0;
/// The player is walking when their place moves this fast (tiles per ms), judged over this
/// long either side (ms).
const WALKING: f64 = 0.0005;
const WALK_JUDGE_MS: f64 = 50.0;
/// How quickly the camera catches up with the player (ms to close about two thirds of the gap),
/// and how far they must jump for it to cut straight there, tiles.
const CAMERA_EASE_MS: f64 = 110.0;
const CAMERA_JUMP: f64 = 4.0;

/// What happens when.
enum Event {
    Message(ServerMessage),
    /// One of `Viewer::hurts`.
    Hurt(usize),
    Death,
    /// A death saved: the light that carried them off.
    Saved,
    /// The keys they held from then on (`keys` bits).
    Keys(u8),
}

/// What shows beside the picture.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Panel {
    Hits,
    Comments,
}

/// The most a comment holds (the server's `ReplayComments.MaxLength`).
const COMMENT_MAX: usize = 140;

#[derive(Clone, Copy, Debug, PartialEq)]
enum Hit {
    Play,
    Speed,
    Download,
    Back,
    Timeline,
    Row(usize),
    Panel(Panel),
    Field,
    Post,
}

/// What the viewer asks of the app.
#[derive(Clone, Debug, PartialEq, Eq)]
pub enum Out {
    Back,
    /// Read the replay's comments.
    LoadComments(ReplayId),
    /// Say this under it.
    Comment(ReplayId, String),
}

pub struct Viewer {
    pub file: Replay,
    snapshot: Vec<ServerMessage>,
    events: Vec<(i32, Event)>,
    /// The hits, by when they show (as lined up by `sync`), and when the server counted each.
    hurts: Vec<(i32, Hurt)>,
    recorded: Vec<i32>,
    /// How the player and their hits are lined up with the shots (worked out at the first build).
    sync: Option<sync::Sync>,
    /// A hit shown before the server counted it: until then (ms), and the health it left, so a
    /// tick from before it doesn't put the health back.
    held_hp: Option<(i32, i32)>,
    /// Where the death is, ms from the start.
    end: i32,
    /// How far in we are, ms, and how far the world has been moved.
    t: f64,
    stepped: i32,
    /// The next event to happen.
    next: usize,
    playing: bool,
    speed: usize,
    world: Option<World>,
    ground: Ground,
    particles: crate::particles::Particles,
    floaters: Vec<Floater>,
    camera: Option<(f64, f64)>,
    hits: Vec<(Hit, [f32; 4])>,
    /// The timeline is held (dragging through it).
    scrubbing: bool,
    timeline: [f32; 4],
    /// Rows of the hit list scrolled up from its end.
    scroll: usize,
    out: Vec<Out>,
    pub clicked: bool,
    /// What the Download button did: where it was saved, or why it wasn't (an error).
    saved: Option<(String, bool)>,
    /// What saved them, for a death saved (its type and name).
    saved_by: Option<(u16, String)>,
    /// Which replay this is on the server (none for a file): what its comments are under.
    id: Option<ReplayId>,
    /// Whether the account may comment (signed in, not a guest).
    pub can_comment: bool,
    panel: Panel,
    /// Its comments, once read (or why not), the field typed in, whether it has the keys, and
    /// a comment being posted.
    comments: Option<Result<Vec<Comment>, String>>,
    input: LineEdit,
    typing: bool,
    posting: bool,
    /// Why the last comment wasn't posted.
    post_error: Option<String>,
    /// Comments scrolled up from the newest.
    comments_scroll: usize,
    /// The keys they hold now, whether the recording has them at all, and the viewer's own names
    /// for them (up, left, down, right, the ability, the Nexus: `set_key_names`).
    held: u8,
    has_keys: bool,
    key_names: [String; 6],
}

impl Viewer {
    pub fn new(file: Replay) -> Self {
        let decode = |id: u8, body: &[u8]| match ServerMessage::decode(id, body) {
            Ok(m) => Some(m),
            Err(e) => {
                log::warn!("replay: message {id} didn't read: {e}");
                None
            }
        };
        let snapshot = file.snapshot.iter().filter_map(|(id, b)| decode(*id, b)).collect();
        let mut events = Vec::with_capacity(file.records.len());
        let mut hurts = Vec::new();
        let mut end = file.duration;
        let mut has_keys = false;
        for (at, r) in &file.records {
            match r {
                Record::Message(id, b) => {
                    if let Some(m) = decode(*id, b) {
                        events.push((*at, Event::Message(m)));
                    }
                }
                Record::Hurt(h) => {
                    events.push((*at, Event::Hurt(hurts.len())));
                    hurts.push((*at, h.clone()));
                }
                Record::Death(_) => {
                    end = *at;
                    events.push((*at, Event::Death));
                }
                Record::Saved { .. } => {
                    end = *at;
                    events.push((*at, Event::Saved));
                }
                Record::Keys(k) => {
                    has_keys = true;
                    events.push((*at, Event::Keys(*k)));
                }
            }
        }
        let saved_by = file.saved_by().map(|(t, n)| (t, n.to_owned()));
        // in time order (the recording is, but a message from another thread may be a ms out)
        events.sort_by_key(|e| e.0);
        log::info!("replay of {} ({} s, {} messages, {} hits)", file.name, end / 1000, events.len(), hurts.len());
        let recorded = hurts.iter().map(|h| h.0).collect();
        Viewer {
            file,
            snapshot,
            events,
            hurts,
            recorded,
            sync: None,
            held_hp: None,
            end: end.max(1),
            t: 0.0,
            stepped: 0,
            next: 0,
            playing: true,
            speed: NORMAL_SPEED,
            world: None,
            ground: Ground::default(),
            particles: Default::default(),
            floaters: Vec::new(),
            camera: None,
            hits: Vec::new(),
            scrubbing: false,
            timeline: [0.0; 4],
            scroll: 0,
            out: Vec::new(),
            clicked: false,
            saved: None,
            saved_by,
            id: None,
            can_comment: false,
            panel: Panel::Hits,
            comments: None,
            input: LineEdit::new("", COMMENT_MAX),
            typing: false,
            posting: false,
            post_error: None,
            comments_scroll: 0,
            held: 0,
            has_keys,
            key_names: Default::default(),
        }
    }

    /// The viewer's own names for the keys shown held (their Options' keys).
    pub fn set_key_names(&mut self, settings: &crate::options::Settings) {
        use crate::options::{key_label, Bind};
        let binds = [Bind::MoveUp, Bind::MoveLeft, Bind::MoveDown, Bind::MoveRight, Bind::Ability, Bind::Nexus];
        for (name, b) in self.key_names.iter_mut().zip(binds) {
            let label = key_label(settings.key(b));
            if *name != label {
                *name = label;
            }
        }
    }

    /// The replay as the server knows it: its comments are read.
    pub fn with_id(mut self, id: ReplayId) -> Self {
        self.id = Some(id);
        self.out.push(Out::LoadComments(id));
        self
    }

    /// Its comments, as read or as a comment's post answered.
    pub fn set_comments(&mut self, comments: Result<Vec<Comment>, String>, posted: bool) {
        if posted {
            self.posting = false;
            match comments {
                Ok(c) => {
                    self.comments = Some(Ok(c));
                    self.input = LineEdit::new("", COMMENT_MAX);
                    self.post_error = None;
                    self.comments_scroll = 0;
                }
                // what was typed stays, to try again
                Err(e) => self.post_error = Some(e),
            }
        } else {
            self.comments = Some(comments);
        }
    }

    /// Whether the comment field has the keys (pasting goes there).
    pub fn typing(&self) -> bool {
        self.typing && self.panel == Panel::Comments
    }

    pub fn paste(&mut self, text: &str) {
        if self.typing() {
            self.input.insert(text);
        }
    }

    fn post(&mut self) {
        let text = self.input.text.trim().to_owned();
        if let (Some(id), false, false, true) = (self.id, text.is_empty(), self.posting, self.can_comment) {
            self.posting = true;
            self.post_error = None;
            self.out.push(Out::Comment(id, text));
        }
    }

    pub fn take_out(&mut self) -> Vec<Out> {
        std::mem::take(&mut self.out)
    }

    /// Lines the player and their hits up with the shots (`sync`), once: each hit then happens
    /// when it shows.
    fn line_up(&mut self, data: &GameData) {
        let messages = self.snapshot.iter().map(|m| (0, m)).chain(self.events.iter().filter_map(|(at, e)| match e {
            Event::Message(m) => Some((*at, m)),
            _ => None,
        }));
        let s = sync::sync(self.file.target_id, messages, &self.hurts, self.end, data);
        let found = s.hurts.iter().filter(|h| h.1.is_some()).count();
        log::info!("replay lined up: the player {} ms early, {found} of {} hits with their shots", s.lead, self.hurts.len());
        for (at, e) in &mut self.events {
            if let Event::Hurt(i) = e {
                *at = s.hurts[*i].0;
            }
        }
        for (h, (at, _)) in self.hurts.iter_mut().zip(&s.hurts) {
            h.0 = *at;
        }
        // the keys come with the player's moves: as early as the player is shown
        for (at, e) in &mut self.events {
            if let Event::Keys(_) = e {
                *at = (*at - s.lead_at(*at).round() as i32).max(0);
            }
        }
        self.events.sort_by_key(|e| e.0);
        self.sync = Some(s);
    }

    /// The world as it was at the start.
    fn rebuild(&mut self, data: &GameData) {
        if self.sync.is_none() {
            self.line_up(data);
        }
        let size = (self.file.size as i32).max(1);
        let mut world = World::new(size, size, &self.file.world, 0);
        world.background = self.file.background;
        world.watched = Some(self.file.target_id);
        world.untouchable = Some(self.file.target_id);
        for m in &self.snapshot {
            apply(&mut world, &mut self.particles, &mut self.floaters, m, CLOCK, data, true);
        }
        self.world = Some(world);
        self.particles.clear();
        self.floaters.clear();
        self.camera = None;
        self.stepped = 0;
        self.next = 0;
        self.held_hp = None;
        self.held = 0;
    }

    /// Moves the world to `to` ms in, everything that happened on the way happening in turn;
    /// `quiet` (going back) leaves out the sparks and numbers, which wouldn't be seen.
    fn run_to(&mut self, to: i32, data: &GameData, quiet: bool) {
        while let Some((at, _)) = self.events.get(self.next).filter(|e| e.0 <= to) {
            let at = *at;
            self.step_world(at, data, quiet);
            let Some(world) = self.world.as_mut() else { return };
            let now = CLOCK + at;
            match &self.events[self.next].1 {
                Event::Message(m) => {
                    apply(world, &mut self.particles, &mut self.floaters, m, now, data, quiet);
                    // a tick from before a hit already shown leaves the health it left
                    if let (ServerMessage::NewTick(_), Some((until, hp))) = (m, self.held_hp) {
                        if at < until {
                            if let Some(o) = world.objects.get_mut(&self.file.target_id) {
                                o.stats.insert(stat::HP, StatValue::Int(hp));
                            }
                        }
                    }
                }
                Event::Hurt(i) => {
                    let h = &self.hurts[*i].1;
                    let id = self.file.target_id;
                    // the health the server left them with: their bar shows it at once
                    if let Some(o) = world.objects.get_mut(&id) {
                        o.stats.insert(stat::HP, StatValue::Int(h.hp.max(0)));
                    }
                    self.held_hp = Some((self.recorded[*i], h.hp.max(0)));
                    // the shot that dealt it ends on them (one that pierces flies on)
                    let shot = self.sync.as_ref().and_then(|s| s.hurts[*i].1);
                    let struck = shot.and_then(|(owner, bullet)| {
                        let k = world.projectiles.iter().position(|p| p.damages_players && p.owner_id == owner && p.bullet_id == bullet)?;
                        let desc = world.projectile_desc(&world.projectiles[k], data)?;
                        let look = (desc.object_id.clone(), world.projectiles[k].angle, desc.speed);
                        if !desc.multi_hit {
                            world.projectiles.remove(k);
                        }
                        Some(look)
                    });
                    if !quiet && h.flags & flag::NO_HARM == 0 {
                        if h.flags & flag::DODGED != 0 {
                            self.floaters.push(Floater { object_id: id, text: tr("Lucky!").to_owned(), color: color::GOOD & 0xFF_FFFF, at: now, life: 1000, others: false });
                        } else {
                            self.floaters.push(Floater::hit(id, h.dealt, h.flags & flag::PIERCE != 0, now));
                            match (struck, world.objects.get(&id)) {
                                // sparks thrown the way the shot flew
                                (Some((look, angle, speed)), Some(o)) if h.hp > 0 => {
                                    world.impacts.push(Impact { x: o.x, y: o.y, target: Some(id), kill: false, look, angle, speed, pet_owner: None, others: false });
                                }
                                _ => self.particles.damaged(world, id, h.hp <= 0),
                            }
                        }
                    }
                }
                Event::Death => {
                    if let Some(o) = world.objects.get(&self.file.target_id) {
                        let (x, y) = (o.x, o.y);
                        if !quiet {
                            self.particles.damaged(world, o.id, true);
                            self.particles.aoe(x, y, 2.5, 0xE04040);
                        }
                    }
                }
                Event::Keys(k) => self.held = *k,
                Event::Saved => {
                    // rings of holy light where the blow would have killed them
                    if let Some(o) = world.objects.get(&self.file.target_id) {
                        let (x, y) = (o.x, o.y);
                        if !quiet {
                            self.particles.aoe(x, y, 1.2, 0xFFFFFF);
                            self.particles.aoe(x, y, 2.6, SAVED_GOLD);
                            self.particles.aoe(x, y, 4.2, 0xFFB43A);
                        }
                    }
                }
            }
            self.next += 1;
        }
        self.step_world(to, data, quiet);
    }

    fn step_world(&mut self, to: i32, data: &GameData, quiet: bool) {
        let Some(world) = self.world.as_mut() else { return };
        while self.stepped < to {
            let s = (self.stepped + STEP_MS).min(to);
            let (now, dt) = (CLOCK + s, s - self.stepped);
            world.update(now, dt, &MoveInput::default(), data);
            // the player along their recorded places, `lead` early (`sync`; none as the server's
            // own hits land)
            if let (Some(sync), Some(o)) = (self.sync.as_ref(), world.objects.get_mut(&self.file.target_id)) {
                let t = s as f64 + sync.lead_at(s);
                if let (Some((x, y)), Some((ax, ay)), Some((bx, by))) = (sync.track.at(t), sync.track.at(t - WALK_JUDGE_MS), sync.track.at(t + WALK_JUDGE_MS)) {
                    (o.x, o.y) = (x, y);
                    let speed = (bx - ax).hypot(by - ay) / (2.0 * WALK_JUDGE_MS);
                    o.moving = speed > WALKING;
                    if o.moving {
                        o.walk_speed = speed;
                        o.facing = (by - ay).atan2(bx - ax);
                    }
                }
            }
            world.update_projectiles(now, data);
            self.particles.impacts(world);
            if !quiet {
                self.particles.update(world, now, dt);
            }
            self.stepped = s;
        }
        if quiet {
            world.impacts.clear();
        }
    }

    /// Goes to `t` ms in: on from here, or built again from the start to go back.
    fn seek(&mut self, t: f64, data: &GameData) {
        let t = t.clamp(0.0, self.end as f64);
        if (t as i32) < self.stepped || self.world.is_none() {
            self.rebuild(data);
        }
        self.t = t;
        let quiet = true;
        self.run_to(t as i32, data, quiet);
        self.particles.clear();
        self.floaters.clear();
        self.camera = None;
    }

    /// Each frame: plays on by `dt` real ms.
    pub fn tick(&mut self, data: &GameData, dt: i32) {
        if self.world.is_none() {
            self.rebuild(data);
        }
        if self.playing && !self.scrubbing {
            self.t = (self.t + dt.max(0) as f64 * SPEEDS[self.speed]).min(self.end as f64);
            if self.t >= self.end as f64 {
                self.playing = false;
            }
        }
        let to = self.t as i32;
        self.run_to(to, data, false);
        let now = CLOCK + self.stepped;
        self.floaters.retain(|f| now - f.at < f.life);
        // the camera after the player
        let target = self.world.as_ref().and_then(|w| w.objects.get(&self.file.target_id)).map(|o| (o.x, o.y));
        if let Some((tx, ty)) = target {
            let dt = if self.playing { dt.max(0) as f64 * SPEEDS[self.speed] } else { 1e9 };
            self.camera = Some(match self.camera {
                Some((x, y)) if (tx - x).hypot(ty - y) < CAMERA_JUMP => {
                    let k = 1.0 - (-dt / CAMERA_EASE_MS).exp();
                    (x + (tx - x) * k, y + (ty - y) * k)
                }
                _ => (tx, ty),
            });
        }
    }

    fn toggle(&mut self, data: &GameData) {
        if !self.playing && self.t >= self.end as f64 {
            self.seek(0.0, data);
        }
        self.playing = !self.playing;
    }

    /// A key: into the comment field while it has them (Enter posts, Escape leaves it).
    pub fn key(&mut self, code: KeyCode, text: Option<&str>, ctrl: bool, shift: bool, data: &GameData) {
        if self.typing() {
            match code {
                KeyCode::Enter | KeyCode::NumpadEnter => self.post(),
                KeyCode::Escape => self.typing = false,
                _ => {
                    self.input.key(code, text, ctrl, shift);
                }
            }
            return;
        }
        match code {
            KeyCode::KeyC if self.id.is_some() => self.panel = if self.panel == Panel::Comments { Panel::Hits } else { Panel::Comments },
            KeyCode::Escape | KeyCode::Backspace => self.out.push(Out::Back),
            KeyCode::Space | KeyCode::KeyK => self.toggle(data),
            KeyCode::ArrowLeft | KeyCode::KeyJ => self.seek(self.t - STEP_KEY_MS, data),
            KeyCode::ArrowRight | KeyCode::KeyL => self.seek(self.t + STEP_KEY_MS, data),
            KeyCode::ArrowUp => self.speed = (self.speed + 1).min(SPEEDS.len() - 1),
            KeyCode::ArrowDown => self.speed = self.speed.saturating_sub(1),
            KeyCode::Home => self.seek(0.0, data),
            KeyCode::End => self.seek(self.end as f64, data),
            _ => {}
        }
    }

    pub fn click(&mut self, pos: (f64, f64), data: &GameData) {
        let Some(&(hit, _)) = self.hits.iter().find(|(_, r)| inside(*r, pos)) else {
            self.typing = false;
            return;
        };
        self.clicked = true;
        self.typing = matches!(hit, Hit::Field);
        match hit {
            Hit::Panel(p) => {
                self.panel = p;
                self.typing = p == Panel::Comments && self.can_comment;
            }
            Hit::Field => {}
            Hit::Post => self.post(),
            Hit::Play => self.toggle(data),
            Hit::Speed => self.speed = (self.speed + 1) % SPEEDS.len(),
            Hit::Back => self.out.push(Out::Back),
            Hit::Download => {
                self.saved = Some(match save(&self.file) {
                    Ok(path) => (tf!("Saved to {path}", path), false),
                    Err(e) => (tf!("The replay couldn't be saved ({e}).", e), true),
                });
            }
            Hit::Timeline => {
                self.scrubbing = true;
                self.scrub(pos, data);
            }
            Hit::Row(i) => {
                let at = self.hurts[i].0 as f64;
                self.seek(at - LEAD_MS, data);
                self.playing = true;
            }
        }
    }

    pub fn release(&mut self) {
        self.scrubbing = false;
    }

    /// The mouse is at `pos`: while the timeline is held, it goes there.
    pub fn drag(&mut self, pos: (f64, f64), data: &GameData) {
        if self.scrubbing {
            self.scrub(pos, data);
        }
    }

    fn scrub(&mut self, pos: (f64, f64), data: &GameData) {
        let r = self.timeline;
        if r[2] <= 0.0 {
            return;
        }
        let k = ((pos.0 as f32 - r[0]) / r[2]).clamp(0.0, 1.0) as f64;
        let t = k * self.end as f64;
        if (t - self.t).abs() >= 1.0 {
            self.seek(t, data);
        }
    }

    pub fn wheel(&mut self, notches: i32) {
        if self.panel == Panel::Comments {
            let n = self.comments.as_ref().and_then(|c| c.as_ref().ok()).map_or(0, Vec::len);
            self.comments_scroll = (self.comments_scroll as i32 + notches).clamp(0, n as i32) as usize;
            return;
        }
        self.scroll = (self.scroll as i32 + notches).clamp(0, self.hurts.len() as i32) as usize;
    }

    /// Fills the window: the picture, the hits beside it, the controls under it.
    pub fn draw(&mut self, ui: &mut Ui, show: Show, w: f32, h: f32, mouse: (f64, f64)) {
        self.hits.clear();
        let s = crate::screens::scale(w, h);
        let pad = (14.0 * s).round();
        ui.rect(0.0, 0.0, w, h, color::BACKGROUND, 1.0);

        // who, and how they died
        let class = ui.data.objects.get(&self.file.object_type).map(|d| d.display_id.clone()).unwrap_or_default();
        let ts = (22.0 * s).round();
        let (title, sub) = match &self.saved_by {
            Some((_, item)) => {
                let item = if item.is_empty() { tr("an amulet") } else { item.as_str() };
                (tr("Death saved"), tf!("{name} ({class}), saved from {killer} in {world} by {item}", name = self.file.name, class = class, killer = self.file.killer, world = self.file.world, item))
            }
            None => (tr("Death replay"), tf!("{name} ({class}), killed by {killer} in {world}", name = self.file.name, class = class, killer = self.file.killer, world = self.file.world)),
        };
        ui.label_fit(title, pad, pad, w * 0.5, ts, true, if self.saved_by.is_some() { SAVED_GOLD } else { color::TEXT });
        ui.label_fit(&sub, pad, pad + ts * 1.25, w - 2.0 * pad, 14.0 * s, false, color::TEXT_DIM);
        let top = pad + ts * 1.25 + 24.0 * s;

        let controls_h = (52.0 * s).round();
        let bottom = h - pad - controls_h - 10.0 * s;
        let pw = (310.0 * s).min(w * 0.34).round();
        let list = [w - pad - pw, top, pw, bottom - top];
        let pic = [pad, top, list[0] - pad - 10.0 * s, bottom - top];

        self.draw_picture(ui, show, pic, s);
        self.draw_side(ui, list, s, mouse);
        self.draw_controls(ui, [pad, h - pad - controls_h, w - 2.0 * pad, controls_h], s, mouse);
    }

    fn draw_picture(&mut self, ui: &mut Ui, show: Show, r: [f32; 4], s: f32) {
        ui.rect(r[0], r[1], r[2], r[3], 0x05030A, 1.0);
        let now = CLOCK + self.stepped;
        let data = ui.data;
        if let (Some(world), Some((x, y))) = (self.world.as_ref(), self.camera) {
            let scale = r[3] as f64 / TILES;
            let (cx, cy) = ((r[0] + r[2] / 2.0) as f64, (r[1] + r[3] * 0.56) as f64);
            let z = world.objects.get(&self.file.target_id).filter(|_| world.levels.is_some()).map_or(0.0, |t| view::height_of(world, data, t));
            let camera = Camera::new(x, y, 0.0, scale, cx, cy).at_height(z).snapped();
            let roof = view::roof(world, data, &camera);
            let scene = Scene {
                sprites: ui.sprites,
                data,
                world,
                camera,
                time: now,
                floaters: &self.floaters,
                bubbles: &[],
                particles: &self.particles,
                show: Show { others_shots: 1.0, player_alpha: 1.0, damage_numbers: true, others_damage: true, ..show },
                hallucinating: false,
                roof,
                me_alpha: 1.0,
                inset: Some(r),
                glass: None,
                ignored: None,
            };
            view::draw(&scene, ui.renderer, ui.redrawer, &mut self.ground, ui.fonts, ui.text);
        }
        self.draw_keys(ui, r, s);
        // their health, top left
        let target = self.world.as_ref().and_then(|w| w.objects.get(&self.file.target_id));
        let (hp, max) = target.map_or((0, 0), |o| (o.stat_int(stat::HP).unwrap_or(0), o.stat_int(stat::MAX_HP).unwrap_or(0)));
        let dead = self.t >= self.end as f64;
        let saved = self.saved_by.is_some();
        let hp = if dead { 0 } else { hp.max(0) };
        let bw = (220.0 * s).min(r[2] - 20.0 * s);
        let b = [r[0] + 10.0 * s, r[1] + 10.0 * s, bw, 20.0 * s];
        theme::fill(ui.renderer, [b[0] - 3.0 * s, b[1] - 3.0 * s, b[2] + 6.0 * s, b[3] + 6.0 * s], 6.0 * s, 0x000000, 0.55);
        theme::fill(ui.renderer, b, 4.0 * s, color::TRACK, 1.0);
        if dead && saved {
            // carried off whole: the bar full, in gold
            theme::fill(ui.renderer, b, 4.0 * s, SAVED_GOLD, 1.0);
        } else if max > 0 {
            let k = (hp as f32 / max as f32).clamp(0.0, 1.0);
            theme::fill(ui.renderer, [b[0], b[1], b[2] * k, b[3]], 4.0 * s, 0xE03434, 1.0);
        }
        let line = if dead && saved { tr("Saved!").to_owned() } else { tf!("{hp} / {max} HP", hp, max) };
        let size = 12.0 * s;
        let lw = ui.measure(&line, size, true);
        ui.label(&line, b[0] + (b[2] - lw) / 2.0, b[1] + (b[3] - size * 1.22) / 2.0, size, true, if dead && saved { 0x2A1A00 } else { color::TEXT });
        // the end of a death saved: a holy light, what saved them, and from whom
        if let (true, Some((item_type, item))) = (dead, &self.saved_by) {
            let pulse = 0.5 + 0.5 * (crate::screens::ui_time() as f32 / 420.0).sin();
            ui.rect(r[0], r[1], r[2], r[3], 0xFFE9A8, 0.12 + 0.06 * pulse);
            let cx = r[0] + r[2] / 2.0;
            let top = r[1] + r[3] * 0.14;
            let side = (64.0 * s).round();
            let glow = side * (1.5 + 0.12 * pulse);
            theme::fill(ui.renderer, [cx - glow / 2.0, top - (glow - side) / 2.0, glow, glow], glow / 2.0, SAVED_GOLD, 0.22 + 0.12 * pulse);
            theme::fill(ui.renderer, [cx - side / 2.0, top, side, side], side / 2.0, 0x2A1A00, 0.7);
            if *item_type > 0 {
                ui.item_icon(*item_type as i32, 80, cx, top + side / 2.0, s * 1.35);
            }
            let size = (26.0 * s).round();
            let item = if item.is_empty() { tr("an amulet") } else { item.as_str() };
            let line = tf!("Saved by {item}", item);
            let lw = ui.measure(&line, size, true).min(r[2] - 20.0 * s);
            let ly = top + side + 14.0 * s;
            let under = tf!("{by}'s blow would have killed them", by = self.file.killer);
            let us = (14.0 * s).round();
            let uw = ui.measure(&under, us, false).min(r[2] - 20.0 * s);
            let bw = lw.max(uw);
            ui.rect(cx - bw / 2.0 - 14.0 * s, ly - 8.0 * s, bw + 28.0 * s, size * 1.3 + us * 1.4 + 20.0 * s, 0x000000, 0.6);
            ui.label_fit(&line, cx - lw / 2.0, ly, lw, size, true, SAVED_GOLD);
            ui.label_fit(&under, cx - uw / 2.0, ly + size * 1.3 + 4.0 * s, uw, us, false, color::TEXT_DIM);
        } else if dead {
            ui.rect(r[0], r[1], r[2], r[3], 0x400000, 0.35);
            let size = (26.0 * s).round();
            let line = tf!("Killed by {by}", by = self.file.killer);
            let lw = ui.measure(&line, size, true).min(r[2] - 20.0 * s);
            ui.rect(r[0] + (r[2] - lw) / 2.0 - 14.0 * s, r[1] + r[3] * 0.2 - 8.0 * s, lw + 28.0 * s, size * 1.3 + 16.0 * s, 0x000000, 0.6);
            ui.label_fit(&line, r[0] + (r[2] - lw) / 2.0, r[1] + r[3] * 0.2, lw, size, true, color::DANGER);
        }
    }

    /// The keys they hold, bottom left of the picture: the four ways (as the viewer's keys), the
    /// mouse's left button while they shoot, the ability and the Nexus key, each lit and pressed
    /// down while held.
    fn draw_keys(&self, ui: &mut Ui, r: [f32; 4], s: f32) {
        if !self.has_keys {
            return;
        }
        let k = (26.0 * s).round();
        let gap = (4.0 * s).round();
        let wide = (k * 2.6).round();
        let mouse_w = (k * 1.15).round();
        let apart = 3.0 * gap;
        let w = 3.0 * k + 2.0 * gap + apart + mouse_w + apart + wide + gap + k;
        let h = 2.0 * k + gap;
        let x0 = r[0] + 14.0 * s;
        let y0 = r[1] + r[3] - 14.0 * s - h;
        if w + 28.0 * s > r[2] || h + 28.0 * s > r[3] {
            return;
        }
        let pad = 7.0 * s;
        theme::fill(ui.renderer, [x0 - pad, y0 - pad, w + 2.0 * pad, h + 2.0 * pad], 8.0 * s, 0x000000, 0.6);
        let on = |bit: u8| self.held & bit != 0;
        let low = y0 + k + gap;
        let n = &self.key_names;
        key_cap(ui, [x0 + k + gap, y0, k, k], &n[0], on(keys::UP), s);
        key_cap(ui, [x0, low, k, k], &n[1], on(keys::LEFT), s);
        key_cap(ui, [x0 + k + gap, low, k, k], &n[2], on(keys::DOWN), s);
        key_cap(ui, [x0 + 2.0 * (k + gap), low, k, k], &n[3], on(keys::RIGHT), s);
        // the mouse, its left button lit while they shoot
        let mx = x0 + 3.0 * k + 2.0 * gap + apart;
        let body = [mx, y0, mouse_w, h];
        theme::fill(ui.renderer, body, mouse_w * 0.45, color::CHIP, 0.95);
        let line = (1.5 * s).max(1.0);
        let button = [mx, y0, mouse_w / 2.0 - line / 2.0, h * 0.42];
        if on(keys::SHOOT) {
            theme::fill(ui.renderer, button, mouse_w * 0.45, color::ACCENT, 1.0);
            ui.rect(mx, y0 + button[3] * 0.5, button[2], button[3] * 0.5, color::ACCENT, 1.0);
        }
        ui.rect(mx + mouse_w / 2.0 - line / 2.0, y0, line, h * 0.42, 0x000000, 0.6);
        ui.rect(mx, y0 + h * 0.42, mouse_w, line, 0x000000, 0.6);
        // the ability, then the Nexus key, on the lower row
        let ax = mx + mouse_w + apart;
        key_cap(ui, [ax, low, wide, k], &n[4], on(keys::ABILITY), s);
        key_cap(ui, [ax + wide + gap, low, k, k], &n[5], on(keys::NEXUS), s);
    }

    /// Where a hit came from, in words.
    fn source(&self, data: &GameData, h: &Hurt) -> String {
        let object = || data.objects.get(&h.source_type).map(|d| if d.display_id.is_empty() { d.id.clone() } else { d.display_id.clone() }).unwrap_or_default();
        match h.from {
            from::SHOT => tf!("Shot by {name}", name = object()),
            from::HIT => tf!("Hit by {name}", name = object()),
            from::GROUND => {
                let ground = data.grounds.get(&h.source_type).map(|g| if g.display_id.is_empty() { g.id.clone() } else { g.display_id.clone() }).unwrap_or_default();
                tf!("Hurt by {ground}", ground)
            }
            from::AIR => tr("Ran out of air").to_owned(),
            _ => tr("Something unknown").to_owned(),
        }
    }

    /// The panel beside the picture: its tabs (the hits, and the comments when the replay is
    /// the server's), then the one picked.
    fn draw_side(&mut self, ui: &mut Ui, r: [f32; 4], s: f32, mouse: (f64, f64)) {
        theme::panel(ui.renderer, r, s);
        let pad = 12.0 * s;
        let th = (28.0 * s).round();
        let ts = (13.0 * s).round();
        let n_comments = self.comments.as_ref().and_then(|c| c.as_ref().ok()).map(Vec::len);
        let comments_label = match n_comments {
            Some(n) if n > 0 => tf!("Comments ({n})", n),
            _ => tr("Comments").to_owned(),
        };
        let mut tabs = vec![(Panel::Hits, tr("Hits taken").to_owned())];
        if self.id.is_some() {
            tabs.push((Panel::Comments, comments_label));
        }
        let gap = 6.0 * s;
        let tw = (r[2] - 2.0 * pad - gap * (tabs.len() - 1) as f32) / tabs.len() as f32;
        for (k, (panel, label)) in tabs.iter().enumerate() {
            let tr_ = [r[0] + pad + k as f32 * (tw + gap), r[1] + pad, tw, th];
            let on = *panel == self.panel;
            let over = inside(tr_, mouse);
            theme::fill(ui.renderer, tr_, th / 2.0, if on { color::ACCENT } else if over { color::SECONDARY } else { color::CHIP }, 0.95);
            let lw = ui.measure(label, ts, true).min(tw - 12.0 * s);
            ui.label_fit(label, tr_[0] + (tw - lw) / 2.0, tr_[1] + (th - ts * 1.22) / 2.0, lw, ts, true, if on { color::ACCENT_TEXT } else { color::TEXT_DIM });
            if tabs.len() > 1 {
                self.hits.push((Hit::Panel(*panel), tr_));
            }
        }
        let body = [r[0], r[1] + th + 6.0 * s, r[2], r[3] - th - 6.0 * s];
        match self.panel {
            Panel::Comments if self.id.is_some() => self.draw_comments(ui, body, s, mouse),
            _ => self.draw_hits(ui, body, s, mouse),
        }
    }

    /// What players said about it, oldest at the top and the newest at the foot (scrolled up by
    /// the wheel), and under them the field to add one.
    fn draw_comments(&mut self, ui: &mut Ui, r: [f32; 4], s: f32, mouse: (f64, f64)) {
        let pad = 12.0 * s;
        let size = (13.0 * s).round();
        let width = r[2] - 2.0 * pad;
        // the field and Post at the foot, or why there's none
        let fh = (32.0 * s).round();
        let field_y = r[1] + r[3] - pad - fh;
        let mut foot = field_y;
        if self.can_comment {
            let post_w = 64.0 * s;
            let field = [r[0] + pad, field_y, width - post_w - 6.0 * s, fh];
            ui.field_box(field, self.typing(), s);
            let inner = [field[0] + 8.0 * s, field[1], field[2] - 16.0 * s, field[3]];
            crate::hud::draw_line_edit(ui, &self.input, inner, size, tr("Say something about it…"), if self.typing() { crate::screens::ui_time() } else { 530 });
            crate::textedit::boxes::shown(field, &self.input.text, false, self.typing());
            self.hits.push((Hit::Field, field));
            let post = [field[0] + field[2] + 6.0 * s, field_y, post_w, fh];
            let ready = !self.input.text.trim().is_empty() && !self.posting;
            ui.button(post, if self.posting { "…" } else { tr("Post") }, if ready { Kind::Primary } else { Kind::Secondary }, ready && inside(post, mouse), s);
            self.hits.push((Hit::Post, post));
            if let Some(e) = &self.post_error {
                let es = (11.0 * s).round();
                foot -= es * 1.4;
                ui.label_fit(e, r[0] + pad, foot, width, es, false, color::DANGER);
            }
        } else {
            let line = tr("Sign in to an account to comment.");
            ui.label_fit(line, r[0] + pad, field_y + (fh - size * 1.22) / 2.0, width, size, false, color::TEXT_MUTED);
        }
        let top = r[1] + 6.0 * s;
        let bottom = foot - 8.0 * s;
        let comments = match &self.comments {
            None => {
                ui.label_fit(tr("Reading the comments…"), r[0] + pad, top, width, size, false, color::TEXT_MUTED);
                return;
            }
            Some(Err(e)) => {
                let e = e.clone();
                ui.label_fit(&e, r[0] + pad, top, width, size, false, color::DANGER);
                return;
            }
            Some(Ok(c)) if c.is_empty() => {
                let t = if self.saved_by.is_some() { tr("No comments yet. Was it skill or luck?") } else { tr("No comments yet. Pay your respects.") };
                ui.label_fit(t, r[0] + pad, top, width, size, false, color::TEXT_MUTED);
                return;
            }
            Some(Ok(c)) => c.clone(),
        };
        // newest first from the foot up, each its name and when, then its lines
        let line_h = (size * 1.3).round();
        let mut y = bottom;
        self.comments_scroll = self.comments_scroll.min(comments.len().saturating_sub(1));
        for c in comments.iter().rev().skip(self.comments_scroll) {
            let lines = wrap_words(ui, &c.text, size, width - 10.0 * s);
            let h = line_h * (lines.len() as f32 + 1.0) + 10.0 * s;
            if y - h < top {
                break;
            }
            y -= h;
            theme::fill(ui.renderer, [r[0] + pad * 0.5, y, r[2] - pad, h - 4.0 * s], 5.0 * s, color::CHIP, 0.85);
            let ns = (12.0 * s).round();
            ui.label_fit(&c.name, r[0] + pad, y + 4.0 * s, width * 0.6, ns, true, crate::hud::GLASS_COLOUR);
            let when = crate::screens::time_ago(c.ago);
            let ww = ui.measure(&when, 11.0 * s, false);
            ui.label(&when, r[0] + r[2] - pad - ww, y + 5.0 * s, 11.0 * s, false, color::TEXT_MUTED);
            for (k, l) in lines.iter().enumerate() {
                ui.label(l, r[0] + pad + 4.0 * s, y + 4.0 * s + line_h * (k as f32 + 1.0), size, false, color::TEXT);
            }
        }
    }

    fn draw_hits(&mut self, ui: &mut Ui, r: [f32; 4], s: f32, mouse: (f64, f64)) {
        let pad = 12.0 * s;
        let total: i32 = self.hurts.iter().map(|(_, h)| h.dealt).sum();
        let count = tn!(self.hurts.len(), "{n} hit|{n} hits");
        let sum = tf!("{count}, {damage} damage", count, damage = total);
        let ss = 12.0 * s;
        ui.label_fit(&sum, r[0] + pad, r[1] + 4.0 * s, r[2] - 2.0 * pad, ss, false, color::TEXT_DIM);
        let y0 = r[1] + 4.0 * s + ss * 1.6;
        let row_h = (46.0 * s).round();
        let fit = (((r[1] + r[3] - pad - y0) / row_h).floor() as usize).max(1);
        if self.hurts.is_empty() {
            ui.label_fit(tr("No hits were recorded."), r[0] + pad, y0, r[2] - 2.0 * pad, 13.0 * s, false, color::TEXT_MUTED);
            return;
        }
        // the newest at the foot, scrolled up by the wheel
        let n = self.hurts.len();
        self.scroll = self.scroll.min(n.saturating_sub(fit));
        let last = n - self.scroll;
        let first = last.saturating_sub(fit);
        let data = ui.data;
        // the hit last landed, by the playhead
        let current = self.hurts.iter().rposition(|(at, _)| *at as f64 <= self.t);
        for (row, i) in (first..last).enumerate() {
            let (at, h) = &self.hurts[i];
            let y = y0 + row as f32 * row_h;
            let rr = [r[0] + pad * 0.5, y, r[2] - pad, row_h - 4.0 * s];
            let killing = i == n - 1 && h.hp <= 0;
            let saved = killing && self.saved_by.is_some();
            let edge = if saved { SAVED_GOLD } else { color::DANGER };
            let future = (*at as f64) > self.t;
            let over = inside(rr, mouse);
            let bg = if Some(i) == current { color::CHIP_HI } else if over { color::SECONDARY } else { color::CHIP };
            // the killing blow framed in red, its inside as the others'
            let fill = theme::shade(bg, -0.35);
            if killing {
                theme::frame(ui.renderer, rr, 5.0 * s, (1.5 * s).max(1.0), (edge, 1.0), ((bg, 1.0), (fill, 1.0)));
            } else {
                theme::fill(ui.renderer, rr, 5.0 * s, bg, if future { 0.5 } else { 0.95 });
            }
            let alpha = if future { 0.5 } else { 1.0 };
            let x = rr[0] + 8.0 * s;
            let ls = 13.0 * s;
            let when = tf!("{s} s", s = format!("{:.1}", (*at - self.end) as f64 / 1000.0));
            ui.label_alpha(&when, x, rr[1] + 5.0 * s, 11.0 * s, false, color::TEXT_MUTED, alpha);
            let ww = 46.0 * s;
            // the damage, right
            let (num, num_color) = if h.flags & flag::DODGED != 0 {
                (tr("Missed").to_owned(), color::GOOD)
            } else if h.flags & flag::NO_HARM != 0 {
                ("0".to_owned(), color::TEXT_DIM)
            } else {
                (format!("-{}", h.dealt), if h.flags & flag::PIERCE != 0 { view::PIERCED_COLOR } else { color::DANGER })
            };
            let nw = ui.measure(&num, 15.0 * s, true);
            ui.label_alpha(&num, rr[0] + rr[2] - 8.0 * s - nw, rr[1] + 5.0 * s, 15.0 * s, true, num_color, alpha);
            let src = self.source(data, h);
            let tw = rr[2] - 16.0 * s - ww - nw - 14.0 * s;
            ui.label_fit(&src, x + ww, rr[1] + 4.0 * s, tw, ls, true, if killing { edge } else { color::TEXT });
            // the details under it
            let mut detail = vec![tf!("{hp} / {max} HP left", hp = h.hp.max(0), max = h.max_hp)];
            if saved {
                detail.insert(0, tr("would have killed them").to_owned());
            } else if killing {
                detail.insert(0, tr("killing blow").to_owned());
            }
            if h.from != from::AIR && h.raw != h.dealt && h.flags & (flag::DODGED | flag::NO_HARM) == 0 {
                detail.push(tf!("{raw} before defense", raw = h.raw));
            }
            if h.flags & flag::PIERCE != 0 {
                detail.push(tr("ignores defense").to_owned());
            }
            if h.flags & flag::STACKED != 0 {
                detail.push(tr("stacked on the hit before").to_owned());
            }
            if h.flags & flag::NO_HARM != 0 {
                detail.push(tr("invulnerable").to_owned());
            }
            ui.label_fit(&detail.join(" · "), x + ww, rr[1] + 4.0 * s + ls * 1.3, rr[2] - 16.0 * s - ww, 11.0 * s, false, color::TEXT_DIM);
            self.hits.push((Hit::Row(i), rr));
        }
    }

    fn draw_controls(&mut self, ui: &mut Ui, r: [f32; 4], s: f32, mouse: (f64, f64)) {
        let gap = 10.0 * s;
        let bh = (40.0 * s).round();
        let y = r[1] + (r[3] - bh) / 2.0;
        let mut x = r[0];
        let play = [x, y, 104.0 * s, bh];
        let label = if self.playing { tr("Pause") } else if self.t >= self.end as f64 { tr("Again") } else { tr("Resume") };
        ui.button(play, label, Kind::Primary, inside(play, mouse), s);
        self.hits.push((Hit::Play, play));
        x += play[2] + gap;
        let speed = [x, y, 64.0 * s, bh];
        let sl = match SPEEDS[self.speed] {
            v if v < 1.0 => format!("{v}×"),
            v => format!("{}×", v as i32),
        };
        ui.button(speed, &sl, Kind::Secondary, inside(speed, mouse), s);
        self.hits.push((Hit::Speed, speed));
        x += speed[2] + gap;
        let back = [r[0] + r[2] - 104.0 * s, y, 104.0 * s, bh];
        ui.button(back, tr("Back"), Kind::Secondary, inside(back, mouse), s);
        self.hits.push((Hit::Back, back));
        let download = [back[0] - gap - 120.0 * s, y, 120.0 * s, bh];
        ui.button(download, tr("Download"), Kind::Secondary, inside(download, mouse), s);
        self.hits.push((Hit::Download, download));
        let back = download;
        // the time, before the death
        let ts = 13.0 * s;
        let time = tf!("{s} s", s = format!("{:.1}", (self.t - self.end as f64) / 1000.0));
        let tw = 64.0 * s;
        let twm = ui.measure(&time, ts, true);
        ui.label(&time, back[0] - gap - twm, y + (bh - ts * 1.22) / 2.0, ts, true, color::TEXT);
        // the timeline
        let line = [x + 6.0 * s, y, back[0] - gap - tw - x - 12.0 * s, bh];
        self.timeline = line;
        self.hits.push((Hit::Timeline, line));
        let mid = line[1] + line[3] / 2.0;
        let th = 6.0 * s;
        theme::fill(ui.renderer, [line[0], mid - th / 2.0, line[2], th], th / 2.0, color::TRACK, 1.0);
        let k = (self.t / self.end as f64).clamp(0.0, 1.0) as f32;
        theme::fill(ui.renderer, [line[0], mid - th / 2.0, line[2] * k, th], th / 2.0, color::ACCENT, 1.0);
        // a mark for each hit, taller the more it took
        for (at, h) in &self.hurts {
            let hx = line[0] + line[2] * (*at as f32 / self.end as f32).clamp(0.0, 1.0);
            let part = if h.max_hp > 0 { (h.dealt as f32 / h.max_hp as f32).clamp(0.0, 1.0) } else { 0.0 };
            let mh = line[3] * (0.3 + 0.7 * (part * 3.0).min(1.0)) / 2.0;
            ui.rect((hx - s).round(), mid - mh, (2.0 * s).max(1.0), 2.0 * mh, if h.flags & flag::PIERCE != 0 { view::PIERCED_COLOR } else { color::DANGER }, 0.9);
        }
        // the death (or the save) at the end, the playhead
        ui.rect(line[0] + line[2] - 2.0 * s, line[1], 3.0 * s, line[3], if self.saved_by.is_some() { SAVED_GOLD } else { color::DANGER }, 1.0);
        let px = line[0] + line[2] * k;
        let hot = self.scrubbing || inside(line, mouse);
        let rad = if hot { 8.0 * s } else { 6.5 * s };
        theme::fill(ui.renderer, [px - rad, mid - rad, 2.0 * rad, 2.0 * rad], rad, color::TEXT, 1.0);
        // the keys, under the timeline
        // under it, the keys, or what Download did
        let (note, c) = match &self.saved {
            Some((t, err)) => (t.as_str(), if *err { color::DANGER } else { color::GOOD }),
            None if self.id.is_some() => (tr("Space: play or pause · Arrows: step and speed · Click a hit to see it · C: comments"), color::TEXT_MUTED),
            None => (tr("Space: play or pause · Arrows: step and speed · Click a hit to see it"), color::TEXT_MUTED),
        };
        ui.label_fit(note, line[0], line[1] + line[3] + 1.0 * s, line[2], 10.5 * s, false, c);
    }
}

/// A comment's text in lines that fit `width`, broken between words (a word too long for a line
/// broken where it must).
fn wrap_words(ui: &mut Ui, text: &str, size: f32, width: f32) -> Vec<String> {
    let mut lines = Vec::new();
    let mut line = String::new();
    let text = text.split_whitespace().collect::<Vec<_>>().join(" ");
    for (gap, word) in crate::text::words(&text) {
        let tried = if line.is_empty() { word.to_owned() } else { format!("{line}{gap}{word}") };
        if ui.measure(&tried, size, false) <= width {
            line = tried;
            continue;
        }
        if !line.is_empty() {
            lines.push(std::mem::take(&mut line));
        }
        // a word wider than the line, a piece at a time
        let mut piece = String::new();
        for ch in word.chars() {
            piece.push(ch);
            if ui.measure(&piece, size, false) > width && piece.chars().count() > 1 {
                piece.pop();
                lines.push(std::mem::take(&mut piece));
                piece.push(ch);
            }
        }
        line = piece;
    }
    if !line.is_empty() {
        lines.push(line);
    }
    lines
}

/// Saves the replay's file: into the Downloads folder (or the home folder), returning where.
#[cfg(not(target_arch = "wasm32"))]
fn save(file: &Replay) -> Result<String, String> {
    use std::path::PathBuf;
    let home = std::env::var_os(if cfg!(windows) { "USERPROFILE" } else { "HOME" }).map(PathBuf::from);
    let dir = home.as_ref().map(|h| h.join("Downloads")).filter(|d| d.is_dir()).or(home).unwrap_or_else(|| PathBuf::from("."));
    let path = dir.join(file.file_name());
    std::fs::write(&path, &file.zipped).map_err(|e| e.to_string())?;
    log::info!("replay saved to {}", path.display());
    Ok(path.display().to_string())
}

/// In a browser: the file as a download, which the browser puts where it puts downloads.
#[cfg(target_arch = "wasm32")]
fn save(file: &Replay) -> Result<String, String> {
    use wasm_bindgen::JsCast;
    let err = |e: wasm_bindgen::JsValue| format!("{e:?}");
    let name = file.file_name();
    let bytes = js_sys::Uint8Array::from(&file.zipped[..]);
    let blob = web_sys::Blob::new_with_u8_array_sequence(&js_sys::Array::of1(&bytes)).map_err(err)?;
    let url = web_sys::Url::create_object_url_with_blob(&blob).map_err(err)?;
    let document = web_sys::window().and_then(|w| w.document()).ok_or("no page")?;
    let a: web_sys::HtmlAnchorElement = document.create_element("a").map_err(err)?.dyn_into().map_err(|_| "no link".to_owned())?;
    a.set_href(&url);
    a.set_download(&name);
    a.click();
    let _ = web_sys::Url::revoke_object_url(&url);
    Ok(name)
}

/// A key of the keys shown held: lit and pressed down while `on`.
fn key_cap(ui: &mut Ui, b: [f32; 4], name: &str, on: bool, s: f32) {
    let depth = (3.0 * s).round();
    let radius = 4.0 * s;
    let face = if on { color::ACCENT } else { color::CHIP };
    // its side under it, and its face up (or pressed down onto the side)
    theme::fill(ui.renderer, [b[0], b[1] + depth, b[2], b[3] - depth], radius, theme::shade(face, -0.45), 1.0);
    let top = if on { [b[0], b[1] + depth, b[2], b[3] - depth] } else { [b[0], b[1], b[2], b[3] - depth] };
    theme::fill(ui.renderer, top, radius, face, if on { 1.0 } else { 0.95 });
    let size = (11.0 * s).round();
    let w = ui.measure(name, size, true).min(b[2] - 6.0 * s);
    ui.label_fit(name, top[0] + (top[2] - w) / 2.0, top[1] + (top[3] - size * 1.22) / 2.0, w, size, true, if on { color::ACCENT_TEXT } else { color::TEXT_DIM });
}

fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

/// One of the recorded messages, as the Scrying Glass's picture takes them (`glass::Picture`),
/// with damage numbers and words over others.
fn apply(world: &mut World, particles: &mut crate::particles::Particles, floaters: &mut Vec<Floater>, msg: &ServerMessage, now: i32, data: &GameData, quiet: bool) {
    match msg {
        ServerMessage::Update(u) => world.apply_update(u, data, now),
        ServerMessage::NewTick(t) => world.apply_new_tick(t, now),
        ServerMessage::Layers(l) => world.set_layers(l.height as f64, &l.tiles),
        ServerMessage::FloorTiles(f) => world.patch_floors(&f.tiles),
        ServerMessage::Goto(g) => world.apply_goto(g.object_id, g.pos.x as f64, g.pos.y as f64, now, data),
        ServerMessage::EnemyShoot(e) => {
            let Some(owner) = world.objects.get(&e.owner_id).filter(|o| !o.dead) else { return };
            let container = owner.object_type;
            let (num, inc) = e.spread.map_or((1, 0.0), |s| (s.num_shots as i32, s.angle_inc as f64));
            for i in 0..num {
                let angle = e.angle as f64 + inc * i as f64;
                let (x, y) = (e.starting_pos.x as f64, e.starting_pos.y as f64);
                world.add_projectile(Projectile::new(e.owner_id, e.bullet_id + i, container, e.bullet_type as i32, angle, now, x, y, 1.0, e.damage, true));
            }
            world.enemy_attacked(e.owner_id, now, e.angle as f64 + inc * (num - 1) as f64 / 2.0, data);
        }
        ServerMessage::ServerPlayerShoot(s) => {
            if world.objects.get(&s.owner_id).is_some_and(|o| !o.dead) {
                let (x, y) = (s.starting_pos.x as f64, s.starting_pos.y as f64);
                let mut p = Projectile::new(s.owner_id, s.bullet_id, s.container_type as u16, s.bullet_type.unwrap_or(0) as i32, s.angle as f64, now, x, y, 1.0, s.damage, false);
                if data.objects.get(&(s.container_type as u16)).is_some_and(|d| d.xml.has("TurretHead")) {
                    p.z = crate::particles::turret::HEAD_Z;
                }
                world.add_projectile(p);
            }
        }
        ServerMessage::AllyShoot(a) => {
            let Some(owner) = world.objects.get_mut(&a.owner_id).filter(|o| !o.dead) else { return };
            owner.note_attack(now, a.angle as f64);
            let (x, y) = (owner.x, owner.y);
            world.add_projectile(Projectile::new(a.owner_id, a.bullet_id, a.container_type as u16, 0, a.angle as f64, now, x, y, 1.0, 0, false));
        }
        ServerMessage::ShowEffect(e) if !quiet => particles.show_effect(e, world, now),
        ServerMessage::Aoe(a) if !quiet => particles.aoe(a.pos.x as f64, a.pos.y as f64, a.radius as f64, a.color),
        ServerMessage::Damage(d) if !quiet => {
            particles.damaged(world, d.target_id, d.kill);
            if d.damage_amount > 0 {
                floaters.push(Floater { others: true, ..Floater::hit(d.target_id, d.damage_amount, d.pierce, now) });
            }
        }
        ServerMessage::Notification(n) if !quiet => {
            let text = if n.text == "Lucky!" { tr("Lucky!").to_owned() } else { crate::particles::cache::callout(&n.text).map_or_else(|| n.text.clone(), str::to_owned) };
            floaters.push(Floater { object_id: n.object_id, text, color: n.color & 0xFF_FFFF, at: now, life: 2000, others: false });
        }
        _ => {}
    }
}
