//! Signs: small information cards that float over objects in the world while the player is
//! near, like a speech balloon that stays (and never goes to the chat). The Nexus's Arena
//! Leaderboard trophy shows the best run on one, the Crucible Leaderboard beside it the best solo
//! and group climbs, and the Arena's chests what they're for.
//!
//! A sign is a title and a few lines (`Sign`), drawn by `draw` over any object; to give
//! another object one, fetch what it should say into `Signs` and add it to `Signs::draw`.

use crate::hud::Ui;
use crate::i18n::{tf, tn, tr};
use crate::theme::{self, color};
use bsk_data::ObjectClass;
use bsk_net::account::{ArenaBoard, ArenaRun};
use bsk_world::{GameObj, World};

/// Signs show for objects at most this many tiles from the player.
pub const RANGE: f64 = 11.0;

/// The Arena Chest's sign shows this close (the Arena is small: farther, it would always show).
pub const CHEST_RANGE: f64 = 3.0;

/// How often a sign's contents are fetched again while one is in range, ms.
const REFRESH_MS: i32 = 60_000;

/// One line of a sign: wrapped to the card's width, centred.
pub struct Line {
    pub text: String,
    /// In world pixels at the normal zoom (the speech balloons' text is 14).
    pub size: f32,
    pub bold: bool,
    pub color: u32,
    /// At most this many lines once wrapped; the last is cut with an ellipsis.
    pub max_lines: usize,
}

impl Line {
    pub fn new(text: impl Into<String>, size: f32, bold: bool, color: u32) -> Self {
        Line { text: text.into(), size, bold, color, max_lines: 1 }
    }

    pub fn wrapped(mut self, max_lines: usize) -> Self {
        self.max_lines = max_lines;
        self
    }
}

/// A card's contents: a small title in the accent colour over a rule, then the lines.
pub struct Sign {
    pub title: String,
    pub accent: u32,
    pub lines: Vec<Line>,
}

/// The widest a card's text runs, in world pixels at the normal zoom.
const MAX_W: f32 = 210.0;

/// Draw `sign` over the object whose feet are at (px, py) on the screen, its tail pointing
/// down at it; `k` is the world's scale (1 at the normal zoom), `size_pct` the object's size.
pub fn draw(ui: &mut Ui, sign: &Sign, px: f32, py: f32, size_pct: f32, k: f32) {
    let pad = 12.0 * k;
    let title_size = (11.0 * k).round().max(8.0);
    let max_w = MAX_W * k;

    // Wrap every line first: the card is as wide as its widest line.
    let mut rows: Vec<(String, f32, bool, u32)> = Vec::new();
    for line in &sign.lines {
        let mut size = (line.size * k).round().max(8.0);
        // a one-line text too long for the card (some languages') is drawn smaller before it's cut
        let least = (size * 0.7).max(8.0);
        while line.max_lines == 1 && size - 1.0 >= least && ui.measure(&line.text, size, line.bold) > max_w {
            size -= 1.0;
        }
        let mut wrapped = wrap(ui, &line.text, size, line.bold, max_w);
        if wrapped.len() > line.max_lines {
            wrapped.truncate(line.max_lines);
            let last = wrapped.last_mut().unwrap();
            *last = fit(ui, &format!("{last} …"), size, line.bold, max_w);
        }
        rows.extend(wrapped.into_iter().map(|t| (t, size, line.bold, line.color)));
    }
    let title_w = ui.measure(&sign.title, title_size, true);
    let text_w = rows.iter().map(|(t, size, bold, _)| ui.measure(t, *size, *bold)).fold(title_w, f32::max);
    let gap = 3.0 * k;
    let body_h: f32 = rows.iter().map(|(_, size, _, _)| size * 1.25).sum::<f32>() + gap * rows.len().saturating_sub(1) as f32;
    let (w, h) = (text_w + 2.0 * pad, pad + title_size * 1.3 + 8.0 * k + body_h + pad * 0.8);

    // Above the object's picture, as the speech balloons sit.
    let bottom = py - 40.0 * size_pct * k - 2.0 * k - 18.0 * k;
    let r = [(px - w / 2.0).round(), (bottom - h).round(), w.round(), h.round()];
    let radius = 7.0 * k;
    theme::shadow(ui.renderer, r, radius, 10.0 * k, 0.45);
    theme::frame(ui.renderer, r, radius, k.max(1.0), (sign.accent, 0.85), ((color::PANEL_TOP, 0.95), (color::PANEL_BOTTOM, 0.97)));
    theme::fill(ui.renderer, [r[0] + radius, r[1] + k.max(1.0), r[2] - 2.0 * radius, 2.0 * k], 0.0, sign.accent, 0.55);
    // The tail, pointing down at the object.
    let white = ui.renderer.white();
    let tail = r[1] + r[3] - k;
    let tri = |c: u32, a: f32| bsk_render::Tint::color(c, a);
    ui.renderer.triangle(white, [[px - 8.0 * k, tail], [px + 8.0 * k, tail], [px, tail + 10.0 * k]], [[0.5, 0.5]; 3], tri(sign.accent, 0.85));
    ui.renderer.triangle(white, [[px - 6.5 * k, tail - k], [px + 6.5 * k, tail - k], [px, tail + 7.5 * k]], [[0.5, 0.5]; 3], tri(color::PANEL_BOTTOM, 1.0));

    let cx = r[0] + r[2] / 2.0;
    let mut y = r[1] + pad * 0.85;
    ui.label(&sign.title, cx - title_w / 2.0, y, title_size, true, sign.accent);
    y += title_size * 1.3 + 3.0 * k;
    theme::fill(ui.renderer, [r[0] + pad, y, r[2] - 2.0 * pad, k.max(1.0)], 0.0, color::BORDER_HI, 0.9);
    y += 5.0 * k;
    for (t, size, bold, c) in &rows {
        let tw = ui.measure(t, *size, *bold);
        ui.label(t, cx - tw / 2.0, y, *size, *bold, *c);
        y += size * 1.25 + gap;
    }
}

fn wrap(ui: &mut Ui, text: &str, size: f32, bold: bool, width: f32) -> Vec<String> {
    let mut lines = vec![String::new()];
    for (gap, word) in crate::text::words(text) {
        let line = lines.last_mut().unwrap();
        let candidate = if line.is_empty() { word.to_owned() } else { format!("{line}{gap}{word}") };
        if !line.is_empty() && ui.measure(&candidate, size, bold) > width {
            lines.push(word.to_owned());
        } else {
            *line = candidate;
        }
    }
    lines
}

fn fit(ui: &mut Ui, text: &str, size: f32, bold: bool, width: f32) -> String {
    let mut t = text.to_owned();
    while ui.measure(&t, size, bold) > width && t.chars().count() > 2 {
        let keep: String = t.chars().take(t.chars().count().saturating_sub(3)).collect();
        t = format!("{} …", keep.trim_end_matches(" …").trim_end());
    }
    t
}

/// The arena leaderboard's sign: the season's best run's wave and time, who took part, and the
/// Empowered bosses it slew (`season` 0: an older server, without seasons).
pub fn arena_sign(best: Option<&ArenaRun>, season: i32) -> Sign {
    const GOLD: u32 = 0xFFD24A;
    let lines = match best {
        None => vec![
            Line::new(tr("No runs yet"), 15.0, true, color::TEXT),
            Line::new(tr("Be the first: type /arena"), 12.0, false, color::TEXT_DIM),
        ],
        Some(run) => {
            let names = if run.players.is_empty() { tr("Unknown").to_owned() } else { run.players.join(", ") };
            let mut lines = vec![
                Line::new(tf!("Wave {wave}  ·  {time}", wave = run.wave, time = crate::npc::run_time(run.seconds)), 17.0, true, color::TEXT),
                Line::new(names, 13.0, true, GOLD).wrapped(2),
            ];
            if run.empowered > 0 {
                lines.push(Line::new(tn!(run.empowered, "{n} Empowered slain|{n} Empowered slain", n = run.empowered), 11.0, true, 0xFF4FD8));
            } else if season == 0 && !run.arena.is_empty() {
                lines.push(Line::new(run.arena.clone(), 11.0, false, color::TEXT_MUTED));
            }
            lines
        }
    };
    let title = if season > 0 { tf!("SEASON {n} RECORD", n = season) } else { tr("ARENA RECORD").to_owned() };
    Sign { title, accent: GOLD, lines }
}

/// The Crucible Leaderboard's sign: the best solo climb and the best group climb, each what it
/// reached, its time and who lived to see it (`floors`: the Crucible's, for "Conquered").
pub fn crucible_sign(solo: Option<&ArenaRun>, group: Option<&ArenaRun>, floors: i32) -> Sign {
    const GOLD: u32 = 0xFFD24A;
    let mut lines = Vec::new();
    if solo.is_none() && group.is_none() {
        lines.push(Line::new(tr("No climbs yet"), 15.0, true, color::TEXT));
        lines.push(Line::new(tr("Be the first: type /crucible"), 12.0, false, color::TEXT_DIM));
    }
    for (is_group, run) in [(false, solo), (true, group)] {
        let Some(run) = run else { continue };
        let reached = crate::npc::best_reached(run.wave, Some(floors));
        let time = crate::npc::run_time(run.seconds);
        let line = if is_group { tf!("Group: {reached}  ·  {time}", reached, time) } else { tf!("Solo: {reached}  ·  {time}", reached, time) };
        lines.push(Line::new(line, 15.0, true, color::TEXT));
        let names = if run.players.is_empty() { tr("Unknown").to_owned() } else { run.players.join(", ") };
        lines.push(Line::new(names, 12.0, true, GOLD).wrapped(2));
    }
    Sign { title: tr("CRUCIBLE RECORDS").to_owned(), accent: GOLD, lines }
}

/// The Arena Chest's sign: shared, kept while the Arena is open, lost when it closes (its XML's
/// Description says the same).
pub fn arena_chest_sign() -> Sign {
    Sign {
        title: tr("ARENA CHEST").to_owned(),
        accent: color::ACCENT_HI,
        lines: vec![
            Line::new(tr("Shared with everyone in this Arena"), 13.0, true, color::TEXT),
            Line::new(tr("Items stay until someone takes them."), 11.0, false, color::TEXT_DIM),
            Line::new(tr("Anything left here is lost when everyone leaves the Arena."), 11.0, true, 0xFFB070).wrapped(2),
            Line::new(tr("No soulbound items"), 11.0, false, color::TEXT_MUTED),
        ],
    }
}

fn is_arena_chest(world_obj: &GameObj, data: &bsk_data::GameData) -> bool {
    data.objects.get(&world_obj.object_type).is_some_and(|d| d.id == "Arena Chest")
}

fn is_arena_board(world_obj: &GameObj, data: &bsk_data::GameData) -> bool {
    data.objects.get(&world_obj.object_type).is_some_and(|d| matches!(&d.class, ObjectClass::Other(c) if c == "ArenaLeaderboard"))
}

fn is_crucible_board(world_obj: &GameObj, data: &bsk_data::GameData) -> bool {
    data.objects.get(&world_obj.object_type).is_some_and(|d| matches!(&d.class, ObjectClass::Other(c) if c == "CrucibleLeaderboard"))
}

/// What the signs say, fetched from the account server while their objects are near.
#[derive(Default)]
pub struct Signs {
    /// The arena's best run: `None` until fetched, `Some(None)` when there are no runs.
    pub arena: Option<Option<ArenaRun>>,
    /// The season it's of (0 from an older server).
    arena_season: i32,
    /// When the arena's sign may be fetched again.
    next_arena: i32,
    /// Whether an arena board was in range at the last frame drawn.
    arena_near: bool,
    pub request: Option<bsk_net::Pending<bsk_net::http::Response>>,
    /// The Crucible's best solo and group climbs and its floors: `None` until fetched.
    pub crucible: Option<(Option<ArenaRun>, Option<ArenaRun>, i32)>,
    next_crucible: i32,
    crucible_near: bool,
    pub crucible_request: Option<bsk_net::Pending<bsk_net::http::Response>>,
}

impl Signs {
    /// Whether to fetch the arena's best run now (a board was in range at the last frame and
    /// the last fetch is stale); marks it fetched.
    pub fn want_arena(&mut self, now: i32) -> bool {
        if self.request.is_some() || now < self.next_arena || !self.arena_near {
            return false;
        }
        self.next_arena = now + REFRESH_MS;
        true
    }

    /// Whether to fetch the Crucible's best climbs now, as `want_arena`.
    pub fn want_crucible(&mut self, now: i32) -> bool {
        if self.crucible_request.is_some() || now < self.next_crucible || !self.crucible_near {
            return false;
        }
        self.next_crucible = now + REFRESH_MS;
        true
    }

    /// Take the Crucible's climbs, best first: the first solo one and the first group one.
    pub fn set_crucible(&mut self, board: &ArenaBoard) {
        let solo = board.runs.iter().find(|r| !r.group).cloned();
        let group = board.runs.iter().find(|r| r.group).cloned();
        self.crucible = Some((solo, group, board.floors));
    }

    /// Take the leaderboard's runs (from the sign's own fetch or the leaderboard window's).
    pub fn set_arena(&mut self, runs: &[ArenaRun], season: i32) {
        self.arena = Some(runs.first().cloned());
        self.arena_season = season;
    }

    /// The signs over the objects in range (and note which are, for `want_arena`).
    pub fn draw(&mut self, ui: &mut Ui, world: &World, cam: &crate::view::Camera) {
        self.arena_near = false;
        self.crucible_near = false;
        let Some(me) = world.player() else { return };
        let k = (cam.scale / crate::view::TILE_PX) as f32;
        // the nearest Arena Chest's sign (they stand side by side: one sign, not two on top of each other)
        let dist = |o: &GameObj| (o.x - me.x).hypot(o.y - me.y);
        let chest = world
            .objects
            .values()
            .filter(|o| dist(o) <= CHEST_RANGE && is_arena_chest(o, ui.data) && world.on_my_floor(o))
            .min_by(|a, b| dist(a).total_cmp(&dist(b)));
        if let Some(o) = chest {
            let [px, py] = cam.to_screen(o.x, o.y, o.z);
            draw(ui, &arena_chest_sign(), px, py, o.stat_int(2).unwrap_or(100) as f32 / 100.0, k);
        }
        for o in world.objects.values() {
            if dist(o) > RANGE || !world.on_my_floor(o) {
                continue;
            }
            if is_crucible_board(o, ui.data) {
                self.crucible_near = true;
                if let Some((solo, group, floors)) = &self.crucible {
                    let [px, py] = cam.to_screen(o.x, o.y, o.z);
                    let size_pct = o.stat_int(2).unwrap_or(100) as f32 / 100.0;
                    draw(ui, &crucible_sign(solo.as_ref(), group.as_ref(), *floors), px, py, size_pct, k);
                }
                continue;
            }
            if !is_arena_board(o, ui.data) {
                continue;
            }
            self.arena_near = true;
            let Some(best) = &self.arena else { continue };
            // on stacked floors, up on its floor (`GameObj.z`, 0 on a flat map)
            let [px, py] = cam.to_screen(o.x, o.y, o.z);
            let size_pct = o.stat_int(2).unwrap_or(100) as f32 / 100.0;
            draw(ui, &arena_sign(best.as_ref(), self.arena_season), px, py, size_pct, k);
        }
    }
}
