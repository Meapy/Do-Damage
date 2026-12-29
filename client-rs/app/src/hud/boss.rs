//! The quest's boss: its health, its arrow, who hit it, and the bosses before it.

use super::*;

/// How near the quest has to be (tiles) for the top left to show who hit it rather than the
/// realm's events.
pub const QUEST_NEAR: f64 = 100.0;

/// Whether we're within `QUEST_NEAR` of the quest.
pub fn quest_near(world: &World, quest: Option<i32>) -> bool {
    let (Some(q), Some(me)) = (quest.and_then(|id| world.objects.get(&id)), world.player()) else { return false };
    (q.x - me.x).hypot(q.y - me.y) <= QUEST_NEAR
}

/// `QuestArrow` and `BossHealthBar`: the quest at the top left (its picture, name and health),
/// and when we're near it the top five who hit it under that (with our share, `DamageCounter`).
/// And an arrow at the view's edge pointing to the quest when it's off screen. Returns how far
/// down it reaches: the realm's events, then the boss history and the keys go under it
/// (`draw_history_and_keys`).
#[allow(clippy::too_many_arguments)]
pub fn draw_quest(
    ui: &mut Ui,
    lay: &Layout,
    world: &World,
    camera: &crate::view::Camera,
    quest: Option<i32>,
    dealt: &HashMap<i32, i32>,
    top: Option<&crate::game::QuestDamage>,
) -> f32 {
    // only ever an enemy: an id from another world can name anything here
    let q = quest.and_then(|id| world.objects.get(&id));
    let desc = q.and_then(|q| ui.data.objects.get(&q.object_type)).filter(|d| d.enemy);
    let q = q.filter(|_| desc.is_some());
    let near = quest_near(world, quest);
    let below = match (q, desc) {
        (Some(q), Some(desc)) if boss_showing(world, quest) => {
            let (hp, max) = (q.stat_int(stat::HP).unwrap_or(0), q.stat_int(stat::MAX_HP).unwrap_or(0));
            let me = world.player().map(|p| (p, tr("You")));
            draw_boss(ui, lay, [lay.left(), lay.safe[1]], me, q, desc, hp, max, dealt, top.filter(|_| near), near) + GAP * lay.s
        }
        _ => 0.0,
    };
    draw_quest_arrow(ui, lay, camera, q, desc);
    below
}

/// The boss history's button (and list) from `y` down the top left, then the dungeon keys
/// (`KeysView`) under it. Returns where its button went, for the clicks (`HudState::history_y`).
pub fn draw_history_and_keys(ui: &mut Ui, lay: &Layout, y: f32, keys: &[u32], history: &[crate::game::BossFight], state: &HudState, mouse: (f64, f64)) -> f32 {
    let hl = history_layout(lay, history, state, y);
    draw_history(ui, lay, &hl, history, state, mouse);
    let r = hl.list.unwrap_or(hl.burger);
    draw_keys(ui, lay.s, lay.left(), keys, r[1] + r[3]);
    y
}

/// The dungeon keys we hold (`KeysView`), in a row from `y` down.
fn draw_keys(ui: &mut Ui, s: f32, left: f32, keys: &[u32], y: f32) {
    for (i, &c) in keys.iter().enumerate() {
        // A key: a ring and a shaft, in the key's colour.
        let (x, y) = (left + 12.0 * s + i as f32 * 26.0 * s, y + 12.0 * s);
        theme::fill(ui.renderer, [x - 3.0 * s, y - 3.0 * s, 24.0 * s, 24.0 * s], 6.0 * s, 0x000000, 0.45);
        theme::fill(ui.renderer, [x, y + 4.0 * s, 10.0 * s, 10.0 * s], 5.0 * s, c, 1.0);
        theme::fill(ui.renderer, [x + 8.0 * s, y + 7.0 * s, 10.0 * s, 4.0 * s], 1.0, c, 1.0);
        theme::fill(ui.renderer, [x + 14.0 * s, y + 11.0 * s, 3.0 * s, 4.0 * s], 1.0, c, 1.0);
    }
}

/// Whether the quest shows at the top left (it's in sight and has health).
pub fn boss_showing(world: &World, quest: Option<i32>) -> bool {
    quest.and_then(|id| world.objects.get(&id)).is_some_and(|q| q.stat_int(stat::MAX_HP).unwrap_or(0) > 0)
}

/// `QuestArrow`: an arrow at the view's edge pointing to the quest, when it's off screen.
fn draw_quest_arrow(ui: &mut Ui, lay: &Layout, camera: &crate::view::Camera, q: Option<&GameObj>, desc: Option<&ObjectDesc>) {
    if let (Some(q), Some(_)) = (q, desc) {
        edge_arrow(ui, lay, camera, (q.x, q.y, q.z), q.object_type, [0x5A1010, 0xF98441]);
    }
}

/// An arrow at the view's edge (its rim's colour and its own) pointing to a place that's off
/// screen, with an object's picture behind it.
pub fn edge_arrow(ui: &mut Ui, lay: &Layout, camera: &crate::view::Camera, at: (f64, f64, f64), object_type: u16, colors: [u32; 2]) {
    let s = lay.s;
    let vw = lay.view_w();
    let [px, py] = camera.to_screen(at.0, at.1, at.2);
    let margin = 26.0 * s;
    let (l, t, r, b) = (margin, margin + 60.0 * s, vw - margin, lay.h - margin);
    if px >= l && px <= r && py >= t && py <= b {
        return;
    }
    let (cx, cy) = (camera.cx as f32, camera.cy as f32);
    let (dx, dy) = (px - cx, py - cy);
    // Where the line from us to it leaves the inset view.
    let mut k = 1.0f32;
    if dx > 0.0 { k = k.min((r - cx) / dx); }
    if dx < 0.0 { k = k.min((l - cx) / dx); }
    if dy > 0.0 { k = k.min((b - cy) / dy); }
    if dy < 0.0 { k = k.min((t - cy) / dy); }
    let (ax, ay) = (cx + dx * k, cy + dy * k);
    let a = dy.atan2(dx);
    let (ca, sa) = (a.cos(), a.sin());
    let tri = |len: f32, wide: f32| -> [[f32; 2]; 3] {
        [[ax + ca * len, ay + sa * len], [ax - sa * wide, ay + ca * wide], [ax + sa * wide, ay - ca * wide]]
    };
    let white = ui.renderer.white();
    ui.renderer.triangle(white, tri(16.0 * s, 11.0 * s), [[0.5, 0.5]; 3], Tint::color(colors[0], 1.0));
    ui.renderer.triangle(white, tri(13.0 * s, 8.5 * s), [[0.5, 0.5]; 3], Tint::color(colors[1], 1.0));
    // its picture behind the arrow, as the boss box draws it, fitted to 34 pixels (a big sprite
    // drawn at its own size covered the corner)
    object_icon(ui, object_type, ax - ca * 30.0 * s, ay - sa * 30.0 * s, 34.0 * s);
}

/// The Scrying Glass's picture: the watched player's quest (`world`'s object `quest`), as their
/// own top left shows it, from `at`: its health and the five who did the most damage, and the
/// watched player's share under their name when they're not among them. Returns how far down it
/// reaches, or nothing when the quest isn't in sight.
pub fn draw_watched_boss(ui: &mut Ui, lay: &Layout, at: [f32; 2], world: &World, quest: Option<i32>, top: Option<&crate::game::QuestDamage>, watched: Option<&GameObj>) -> Option<f32> {
    let q = quest.and_then(|id| world.objects.get(&id)).filter(|_| boss_showing(world, quest))?;
    let desc = ui.data.objects.get(&q.object_type).filter(|d| d.enemy)?;
    let (hp, max) = (q.stat_int(stat::HP).unwrap_or(0), q.stat_int(stat::MAX_HP).unwrap_or(0));
    let me = watched.map(|p| (p, p.name().unwrap_or("")));
    Some(draw_boss(ui, lay, at, me, q, desc, hp, max, &HashMap::new(), top, true))
}

/// The boss's box at the top left (or from `at`): its picture, its name and a health bar; under
/// it, a see-through box with the five who did the most damage (their class, damage and share)
/// and `me`'s (us, or the one the Scrying Glass shows: their object and how their row is
/// labelled). Returns how far down they reach.
#[allow(clippy::too_many_arguments)]
fn draw_boss(
    ui: &mut Ui,
    lay: &Layout,
    at: [f32; 2],
    me: Option<(&GameObj, &str)>,
    q: &GameObj,
    desc: &ObjectDesc,
    hp: i32,
    max: i32,
    dealt: &HashMap<i32, i32>,
    top: Option<&crate::game::QuestDamage>,
    near: bool,
) -> f32 {
    let s = lay.s;
    let r = [at[0], at[1], HISTORY_W * s, 52.0 * s];
    hud_box(ui, r, s);
    if at == [0.0, 0.0] {
        square_corner(ui, color::PANEL_TOP, s);
    }
    // The picture, in a slot at the left.
    let slot = within(r, s, 6.0, 6.0, 40.0, 40.0);
    ui.slot_box(slot, Some(color::DANGER), false, s);
    object_icon(ui, q.object_type, slot[0] + slot[2] / 2.0, slot[1] + slot[3] / 2.0, slot[2] - 2.0 * s);
    let _ = desc;
    // The name, and the health bar under it.
    let name = q.name().map_or_else(|| desc.display_id.clone(), crate::content::object_name);
    let ns = lay.font(13.0);
    let mut nx = r[0] + 52.0 * s;
    // A rare, epic or legendary enemy's rank before its name, in its glow colour (stat 115).
    let rank = match q.stat_int(115) {
        Some(0xD865A5) => Some((tr("Legendary "), 0xD865A5)),
        Some(0xC183AF) => Some((tr("Epic "), 0xC183AF)),
        Some(0x82D9BC) => Some((tr("Rare "), 0x82D9BC)),
        _ => None,
    };
    if let Some((rank, c)) = rank {
        ui.label(rank, nx, r[1] + 6.0 * s, ns, true, c);
        nx += ui.measure(rank, ns, true);
    }
    ui.label(&name, nx, r[1] + 6.0 * s, ns, true, color::ACCENT_HI);
    let bar = within(r, s, 52.0, 26.0, 190.0, 18.0);
    theme::frame(ui.renderer, bar, 5.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::TRACK, 1.0), (theme::shade(color::TRACK, 0.08), 1.0)));
    let frac = (hp as f32 / max as f32).clamp(0.0, 1.0);
    if frac > 0.0 {
        let c = if frac > 0.5 { 0x3FC04A } else if frac > 0.25 { 0xE0B030 } else { 0xE0403E };
        let inner = [bar[0] + s, bar[1] + s, (bar[2] - 2.0 * s) * frac, bar[3] - 2.0 * s];
        theme::rounded(ui.renderer, inner, 4.0 * s, (theme::shade(c, 0.25), 1.0), (theme::shade(c, -0.2), 1.0));
    }
    let size = lay.font(11.0);
    let t = format!("{} / {}", group_digits(hp), group_digits(max));
    ui.label_mid(bar, &t, size, true, color::TEXT);
    let mut bottom = r[1] + r[3];

    // Who did the most of it (the server's count, when it sends one), then how much we did
    // (BossHealthBar.setDamageInflicted), unless we're among them.
    let top = top.filter(|t| t.object_id == q.id);
    let (me, me_label) = (me.map(|m| m.0), me.map_or("", |m| m.1));
    let my_name = me.and_then(|p| p.name()).unwrap_or("");
    let shown: Vec<&crate::game::Hitter> = top.map(|t| t.hitters.iter().take(BOSS_TOP).collect()).unwrap_or_default();
    // our damage and assist credit
    let mine = top
        .map(|t| (t.mine, t.mine_assist))
        .filter(|&(d, a)| d > 0 || a > 0)
        .or_else(|| dealt.get(&q.id).copied().filter(|&d| d > 0 && near).map(|d| (d, 0)));
    let me_listed = shown.iter().any(|h| h.name == my_name);
    let rows = shown.len() + usize::from(mine.is_some() && !me_listed);
    if rows > 0 {
        let row_h = HITTER_ROW * s;
        let box_r = [r[0], bottom + GAP * s, r[2], row_h * rows as f32 + 8.0 * s];
        theme::fill(ui.renderer, box_r, 6.0 * s, 0x000000, 0.42);
        let mut y = box_r[1] + 4.0 * s;
        for (i, h) in shown.iter().enumerate() {
            let c = if h.name == my_name { color::ACCENT_HI } else { color::TEXT };
            hitter_row(ui, lay, [box_r[0] + 4.0 * s, y, box_r[2] - 8.0 * s, row_h], Some(i + 1), &h.name, h.class, (h.damage, h.assist), max, c);
            y += row_h;
        }
        if let (Some(d), false) = (mine, me_listed) {
            let class = me.map_or(0, |p| p.object_type);
            hitter_row(ui, lay, [box_r[0] + 4.0 * s, y, box_r[2] - 8.0 * s, row_h], None, me_label, class, d, max, color::ACCENT_HI);
        }
        bottom = box_r[1] + box_r[3];
    }
    bottom
}

/// How many of the quest's damage dealers show under it.
const BOSS_TOP: usize = 5;
/// The boss panel's and the history's width.
const HISTORY_W: f32 = 250.0;
/// A row of who hit a boss.
const HITTER_ROW: f32 = 17.0;
/// The most of who hit a boss the history lists.
const HISTORY_HITTERS: usize = 12;

/// A number with its thousands apart: 61,520.
pub fn group_digits(n: i32) -> String {
    let digits = n.unsigned_abs().to_string();
    let mut out = String::new();
    let sep = crate::i18n::current().thousands;
    for (i, c) in digits.chars().enumerate() {
        if i > 0 && (digits.len() - i) % 3 == 0 {
            out.push_str(sep);
        }
        out.push(c);
    }
    if n < 0 { format!("-{out}") } else { out }
}

/// One row of who hit a boss, in `r`: their class's picture, their place and name, then their
/// damage, their assist credit (healing and buffing, in green, when they have some) and the share
/// of the boss's health the two make.
#[allow(clippy::too_many_arguments)]
fn hitter_row(ui: &mut Ui, lay: &Layout, r: [f32; 4], place: Option<usize>, name: &str, class: u16, (damage, assist): (i32, i32), max: i32, c: u32) {
    let s = lay.s;
    let ds = lay.font(11.0);
    let ty = r[1] + (r[3] - ds * 1.22) / 2.0;
    if class != 0 {
        object_icon(ui, class, r[0] + 8.0 * s, r[1] + r[3] / 2.0, r[3]);
    }
    let label = place.map_or_else(|| name.to_owned(), |k| format!("{k}. {name}"));
    ui.label(&label, r[0] + 20.0 * s, ty, ds, true, c);
    let pct = if max > 0 { ((damage + assist).clamp(0, max) as f32 / max as f32 * 100.0).floor() as i32 } else { 0 };
    let share = format!("{pct}%");
    let sw = ui.measure(&share, ds, true);
    let right = r[0] + r[2] - 4.0 * s;
    ui.label(&share, right - sw, ty, ds, true, c);
    // a helper who never hit it shows only their assist
    let mut x = right - 40.0 * s;
    if damage > 0 || assist <= 0 {
        let dmg = group_digits(damage);
        x -= ui.measure(&dmg, ds, false);
        ui.label(&dmg, x, ty, ds, false, color::TEXT_DIM);
        x -= 6.0 * s;
    }
    if assist > 0 {
        let a = format!("+{}", group_digits(assist));
        x -= ui.measure(&a, ds, false);
        ui.label(&a, x, ty, ds, false, color::GOOD);
    }
}

/// Where the boss history goes at the top left: its button, and when open the list.
pub struct HistoryLayout {
    pub burger: [f32; 4],
    pub list: Option<[f32; 4]>,
    pub buttons: Vec<(Button, [f32; 4])>,
    rows: Vec<HistoryRow>,
}

enum HistoryRow {
    Title([f32; 4]),
    Empty([f32; 4]),
    Boss(usize, [f32; 4]),
    Hitter(usize, usize, [f32; 4]),
    More(usize, [f32; 4]),
    /// Behind a boss's list of who hit it.
    Backing([f32; 4]),
}

impl HistoryLayout {
    /// What the mouse can't fire through.
    pub fn areas(&self) -> Vec<[f32; 4]> {
        std::iter::once(self.burger).chain(self.list).collect()
    }
}

/// The boss history's layout: the button in the corner; open, the last bosses under it, and
/// under the one picked everyone who hit it.
pub fn history_layout(lay: &Layout, history: &[crate::game::BossFight], state: &HudState, y0: f32) -> HistoryLayout {
    let s = lay.s;
    let burger = [lay.left(), y0, BURGER * s, BURGER * s];
    let mut hl = HistoryLayout { burger, list: None, buttons: vec![(Button::History, burger)], rows: Vec::new() };
    if !state.history_open {
        return hl;
    }
    let top = burger[1] + burger[3];
    let (x, w) = (lay.left() + 4.0 * s, (HISTORY_W - 8.0) * s);
    let mut y = top + 6.0 * s;
    hl.rows.push(HistoryRow::Title([x, y, w, 16.0 * s]));
    y += 18.0 * s;
    if history.is_empty() {
        hl.rows.push(HistoryRow::Empty([x, y, w, 18.0 * s]));
        y += 18.0 * s;
    }
    for (i, fight) in history.iter().enumerate() {
        let r = [x, y, w, 26.0 * s];
        hl.buttons.push((Button::HistoryBoss(i), r));
        hl.rows.push(HistoryRow::Boss(i, r));
        y += r[3];
        if state.history_pick == Some(i) {
            // A little space under the boss, then who hit it on a lighter backing.
            y += 4.0 * s;
            let backing = hl.rows.len();
            let start = y;
            y += 3.0 * s;
            for k in 0..fight.hitters.len().min(HISTORY_HITTERS) {
                hl.rows.push(HistoryRow::Hitter(i, k, [x, y, w, HITTER_ROW * s]));
                y += HITTER_ROW * s;
            }
            if fight.hitters.len() > HISTORY_HITTERS {
                hl.rows.push(HistoryRow::More(i, [x, y, w, 16.0 * s]));
                y += 16.0 * s;
            }
            y += 3.0 * s;
            hl.rows.insert(backing, HistoryRow::Backing([x, start, w, y - start]));
            y += 4.0 * s;
        }
    }
    hl.list = Some([0.0, top, HISTORY_W * s, y + 6.0 * s - top]);
    hl
}

/// The boss history: its button (on a tab of the list when open), the last bosses we hit,
/// with our share, and everyone who hit the one picked.
pub fn draw_history(ui: &mut Ui, lay: &Layout, hl: &HistoryLayout, history: &[crate::game::BossFight], state: &HudState, mouse: (f64, f64)) {
    let s = lay.s;
    let radius = 6.0 * s;
    match hl.list {
        Some(list) => group_shaped(ui, &[([hl.burger[0], hl.burger[1], hl.burger[2], hl.burger[3] + radius], true), (list, false)], s),
        None => group_shaped(ui, &[(hl.burger, true)], s),
    }
    if hl.burger[1] <= 0.0 {
        square_corner(ui, GROUP_FILL, s);
    }
    burger_button(ui, hl.burger, state.history_open, inside(hl.burger, mouse), s);
    let ds = lay.font(11.0);
    for row in &hl.rows {
        match *row {
            HistoryRow::Backing(r) => theme::fill(ui.renderer, r, 4.0 * s, 0xFFFFFF, 0.04),
            HistoryRow::Title(r) => ui.label(tr("Recent bosses"), r[0] + 6.0 * s, r[1], ds, true, color::TEXT_MUTED),
            HistoryRow::Empty(r) => ui.label(tr("Empty"), r[0] + 6.0 * s, r[1], ds, false, color::TEXT_DIM),
            HistoryRow::Boss(i, r) => {
                let fight = &history[i];
                let open = state.history_pick == Some(i);
                if open || inside(r, mouse) {
                    theme::fill(ui.renderer, r, 4.0 * s, if open { color::SECONDARY } else { 0xFFFFFF }, if open { 0.9 } else { 0.06 });
                }
                object_icon(ui, fight.object_type, r[0] + 13.0 * s, r[1] + r[3] / 2.0, r[3] - 2.0 * s);
                let ns = lay.font(12.0);
                ui.label(&fight.name, r[0] + 28.0 * s, r[1] + (r[3] - ns * 1.22) / 2.0, ns, true, color::ACCENT_HI);
                let pct = if fight.max_hp > 0 { ((fight.mine + fight.mine_assist).clamp(0, fight.max_hp) as f32 / fight.max_hp as f32 * 100.0).floor() as i32 } else { 0 };
                // Our share, then a small arrow: down when open, right when closed.
                let t = tf!("You {pct}%", pct);
                let tw = ui.measure(&t, ds, true);
                let (ax, ay, k) = (r[0] + r[2] - 10.0 * s, r[1] + r[3] / 2.0, 3.5 * s);
                ui.label(&t, ax - k - 6.0 * s - tw, r[1] + (r[3] - ds * 1.22) / 2.0, ds, true, color::TEXT_DIM);
                let tri = if open { [[ax - k, ay - k * 0.6], [ax + k, ay - k * 0.6], [ax, ay + k * 0.8]] } else { [[ax - k * 0.6, ay - k], [ax - k * 0.6, ay + k], [ax + k * 0.8, ay]] };
                let white = ui.renderer.white();
                ui.renderer.triangle(white, tri, [[0.5, 0.5]; 3], Tint::color(color::TEXT_DIM, 1.0));
            }
            HistoryRow::Hitter(i, k, r) => {
                let fight = &history[i];
                let h = &fight.hitters[k];
                let me = h.name == fight.me;
                hitter_row(ui, lay, r, Some(k + 1), &h.name, h.class, (h.damage, h.assist), fight.max_hp, if me { color::ACCENT_HI } else { color::TEXT });
            }
            HistoryRow::More(i, r) => {
                let more = history[i].hitters.len() - HISTORY_HITTERS;
                ui.label(&tf!("and {n} more", n = more), r[0] + 20.0 * s, r[1], ds, false, color::TEXT_MUTED);
            }
        }
    }
}
