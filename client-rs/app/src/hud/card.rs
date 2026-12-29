//! The character's card: bars, stats, pet, records, and the gold and fame at the top.

use super::*;

/// Experience (fame at level 20), HP and MP as bars in `r`: HP and MP with what items add,
/// gold when the base is at the class's maximum, orange past it and deep red as far past it as the
/// Infernal potions go (as the stats show it).
pub fn draw_bars(ui: &mut Ui, lay: &Layout, me: &GameObj, r: [f32; 4]) {
    let stat = |id: u8| me.stat_int(id).unwrap_or(0);
    let class_max = |tag: &str| {
        ui.data.objects.get(&me.object_type).and_then(|c| c.xml.child(tag)).and_then(|e| e.attr("max")).and_then(|m| m.parse::<i32>().ok())
    };
    let (hp_boost, mp_boost) = (stat(stat::MAX_HP_BOOST), stat(stat::MAX_MP_BOOST));
    let hp_maxed = stat_tone(me, 0).unwrap_or_else(|| max_tone(class_max("MaxHitPoints"), stat(stat::MAX_HP) - hp_boost));
    let mp_maxed = stat_tone(me, 1).unwrap_or_else(|| max_tone(class_max("MaxMagicPoints"), stat(stat::MAX_MP) - mp_boost));
    let bars = [
        if stat(stat::LEVEL) < 20 {
            (tr("XP"), stat(stat::EXP), stat(stat::NEXT_LEVEL_EXP), 0x6FAF2E, 0, None)
        } else {
            (tr("Fame"), stat(stat::CURR_FAME), stat(stat::NEXT_CLASS_QUEST_FAME), 0xF07A1E, 0, None)
        },
        (tr("HP"), stat(stat::HP), stat(stat::MAX_HP), 0xE0403E, hp_boost, hp_maxed),
        (tr("MP"), stat(stat::MP), stat(stat::MAX_MP), 0x4C7BE8, mp_boost, mp_maxed),
    ];
    for (i, (label, value, max, c, boost, maxed)) in bars.into_iter().enumerate() {
        let b = within(r, lay.s, 12.0, 6.0 + 22.0 * i as f32, 0.0, 0.0);
        // the Father's ward on the HP bar
        let ward = if i == 1 { stat(crate::ward::WARD) } else { 0 };
        status_bar(ui, lay, b[0], b[1], label, value, max, c, boost, maxed, ward);
    }
}

/// The character card (on the bar): the portrait, name, class and level, then three tabs (`tab`)
/// for the stats, the fame records or the pet out, the page filling the rest of its space.
pub fn draw_card(ui: &mut Ui, lay: &Layout, me: &GameObj, tab: usize, social: &Social, mouse: (f64, f64)) {
    let s = lay.s;
    let r = lay.card_box();
    draw_portrait(ui, lay, me, r[0] + 22.0 * s, r[1] + 24.0 * s);
    let name = me.name().unwrap_or("").to_owned();
    ui.label(&name, r[0] + 44.0 * s, r[1] + 6.0 * s, lay.font(17.0), true, color::TEXT);
    let level = me.stat_int(stat::LEVEL).unwrap_or(0);
    let class = ui.data.objects.get(&me.object_type).map_or("", |d| d.display_id.as_str()).to_owned();
    ui.label_fit(&tf!("{class}  ·  Level {level}", class, level), r[0] + 44.0 * s, r[1] + 26.0 * s, r[2] - 50.0 * s, lay.font(11.0), false, color::TEXT_DIM);
    for (i, label) in [tr("Stats"), tr("Records"), tr("Pet")].into_iter().enumerate() {
        let tr = lay.card_tab(i);
        let on = i == tab;
        let bg = if on { color::ACCENT } else if inside(tr, mouse) { color::SECONDARY } else { color::CHIP };
        theme::fill(ui.renderer, tr, tr[3] / 2.0, bg, 1.0);
        // a longer word (Statistiche) shrinks to fit its tab
        let mut size = lay.font(11.0);
        let mut w = ui.measure(label, size, true);
        let room = tr[2] - 8.0 * s;
        if w > room {
            size = (size * room / w).floor().max(8.0);
            w = ui.measure(label, size, true);
        }
        ui.label(label, tr[0] + (tr[2] - w) / 2.0, tr[1] + (tr[3] - size * 1.22) / 2.0, size, true, if on { color::ACCENT_TEXT } else { color::TEXT_DIM });
    }
    let body = lay.card_body();
    match tab {
        0 => draw_stats(ui, lay, me, body),
        1 => {
            // the records, and under them what a death would pay now
            let foot = lay.death_fame_button();
            draw_records(ui, lay, social.fame, [body[0], body[1], body[2], body[3] - foot[3] - 4.0 * s], mouse);
            let over = inside(foot, mouse);
            theme::fill(ui.renderer, foot, foot[3] / 2.0, if over { color::SECONDARY } else { color::CHIP }, 1.0);
            let label = match social.death_fame {
                Some(f) => tf!("Death fame: {n}", n = group_digits(f.total)),
                None => tr("Death fame").to_owned(),
            };
            let size = lay.font(10.5);
            let room = foot[2] - 12.0 * s;
            let w = ui.measure(&label, size, true).min(room);
            ui.label_fit(&label, foot[0] + (foot[2] - w) / 2.0, foot[1] + (foot[3] - size * 1.22) / 2.0, room, size, true, color::GOLD);
        }
        _ => draw_pet(ui, lay, social.pet, body),
    }
}

/// The pet out in a box `r`, as the Pen Keeper tells it (`Game::pet_out`, asked for while this
/// page shows, anywhere): its look, name, size and level, the food to its next level as a thin
/// bar, then what it does now (damage, healing) and the food in numbers. Values shorten as the
/// records' do, and a short page puts the rows in two columns.
pub fn draw_pet(ui: &mut Ui, lay: &Layout, pet: Option<&bsk_proto::PetPen>, r: [f32; 4]) {
    let s = lay.s;
    theme::frame(ui.renderer, r, 7.0 * s, s.max(1.0), (color::BORDER, 0.9), ((color::INSET_TOP, 0.9), (color::INSET_BOTTOM, 0.9)));
    let note = |ui: &mut Ui, t: &str| {
        let size = lay.font(11.0);
        let w = ui.measure(t, size, false).min(r[2] - 12.0 * s);
        ui.label_fit(t, r[0] + (r[2] - w) / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, r[2] - 12.0 * s, size, false, color::TEXT_DIM);
    };
    let Some(p) = pet else {
        note(ui, tr("Asking the Pen Keeper..."));
        return;
    };
    if p.pet == 0 {
        note(ui, tr("No pet out"));
        return;
    }
    let level = p.level;
    let growing = level.is_some_and(|l| l.max_level > 1 && l.level < l.max_level);
    // Its look on a faint gold disc, its name, then its size and level.
    let (icx, icy) = (r[0] + 19.0 * s, r[1] + 18.0 * s);
    theme::fill(ui.renderer, [icx - 13.0 * s, icy - 13.0 * s, 26.0 * s, 26.0 * s], 13.0 * s, color::GOLD, 0.1);
    object_icon(ui, p.pet, icx, icy, 24.0 * s);
    let tx = r[0] + 37.0 * s;
    let tw = r[0] + r[2] - 7.0 * s - tx;
    let name = ui.data.objects.get(&p.pet).map_or(String::new(), |d| d.display_id.clone());
    ui.label_fit(&name, tx, r[1] + 5.0 * s, tw, lay.font(12.0), true, color::TEXT);
    let size = p.grow.map(|g| g.pet_size as usize).filter(|&i| i < crate::petlevels::SIZES.len()).map_or("", |i| pet_size_name(crate::petlevels::SIZES[i]));
    let line = match level {
        Some(l) if l.max_level > 1 => tf!("{size} · Level {level} of {max}", size, level = l.level, max = l.max_level),
        _ => size.to_owned(),
    };
    ui.label_fit(&line, tx, r[1] + 20.0 * s, tw, lay.font(10.0), true, if growing { color::ACCENT } else { color::GOOD });
    let mut top = r[1] + 36.0 * s;
    let Some(l) = level else { return };
    // the food to its next level: gold while it grows, full and green at its last
    if l.max_level > 1 {
        let bar = [r[0] + 7.0 * s, top, r[2] - 14.0 * s, 3.0 * s];
        theme::fill(ui.renderer, bar, 1.5 * s, color::TRACK, 1.0);
        let span = (l.xp_next - l.xp_level).max(1);
        let part = if growing { ((l.xp - l.xp_level) as f32 / span as f32).clamp(0.0, 1.0) } else { 1.0 };
        if part > 0.0 {
            theme::fill(ui.renderer, [bar[0], bar[1], (bar[2] * part).max(bar[3]), bar[3]], 1.5 * s, if growing { color::GOLD } else { color::GOOD }, 0.9);
        }
        top += 5.0 * s;
    }
    // what it does now: each row's label (long, then short for two columns), its value and
    // shorter forms of it
    let heal = |amount: i16, ms: i16| {
        let secs = ms as f64 / 1000.0;
        // always with how often: "67/2.5s" when "67 every 2.5s" doesn't fit
        vec![tf!("{amount} every {secs}s", amount, secs), tf!("{amount}/{secs}s", amount, secs)]
    };
    let mut rows: Vec<(&str, &str, Vec<String>)> = vec![(tr("Damage"), tr("Damage"), vec![tf!("{dps} a second", dps = group_digits(l.dps)), group_digits(l.dps), compact_count(l.dps)])];
    if l.hp > 0 {
        rows.push((tr("Heals HP"), tr("HP"), heal(l.hp, l.hp_ms)));
    }
    if l.mp > 0 {
        rows.push((tr("Restores MP"), tr("MP"), heal(l.mp, l.mp_ms)));
    }
    if growing {
        let (have, need) = (l.xp - l.xp_level, l.xp_next - l.xp_level);
        rows.push((tr("Food"), tr("Food"), vec![format!("{} / {}", group_digits(have), group_digits(need)), format!("{} / {}", compact_count(have), compact_count(need))]));
    }
    // One column when there's room for rows 15 units apart, else two; centred in what's left.
    let room_h = r[1] + r[3] - 4.0 * s - top;
    let n = rows.len();
    let one_column = room_h >= n as f32 * 15.0 * s;
    let (cols, per_col) = if one_column { (1, n) } else { (2, n.div_ceil(2)) };
    let row_h = (room_h / per_col as f32).min(22.0 * s);
    let (label_size, value_size) = (lay.font(11.0), lay.font(12.0));
    let col_w = (r[2] - 12.0 * s) / cols as f32;
    let y0 = top + (room_h - per_col as f32 * row_h) / 2.0;
    for (i, (long, short, forms)) in rows.iter().enumerate() {
        let (col, row) = if one_column { (0, i) } else { (i % 2, i / 2) };
        let cx = r[0] + 6.0 * s + col as f32 * col_w;
        let ty = y0 + row as f32 * row_h + (row_h - value_size * 1.22) / 2.0;
        let label = if one_column { *long } else { *short };
        ui.label(label, cx + 2.0 * s, ty + (value_size - label_size) * 0.6, label_size, true, color::TEXT_MUTED);
        let room = col_w - 6.0 * s - (2.0 * s + ui.measure(label, label_size, true)) - 6.0 * s;
        let value = forms.iter().find(|v| ui.measure(v, value_size, true) <= room).unwrap_or(&forms[forms.len() - 1]);
        let vw = ui.measure(value, value_size, true);
        ui.label(value, cx + col_w - 6.0 * s - vw, ty, value_size, true, color::TEXT);
    }
}

/// The Records' Death fame (`Social::death_fame`): what a death now would pay, summed as the
/// death screen will sum it. The total at the top, the character's fame, each bonus met with what
/// it adds, then those not yet met with what they ask; the mouse over a met bonus shows what it
/// asked. The rows shrink to fit the screen.
pub fn draw_death_fame(ui: &mut Ui, lay: &Layout, fame: Option<&bsk_proto::DeathFame>, mouse: (f64, f64)) {
    let s = lay.s;
    let r = lay.death_fame_panel();
    theme::panel(ui.renderer, r, s);
    let (x0, w) = (r[0] + 14.0 * s, r[2] - 28.0 * s);
    ui.label(tr("Death fame"), x0, r[1] + 10.0 * s, lay.font(16.0), true, color::TEXT);
    ui.label_fit(tr("What this character's death would give now"), x0, r[1] + 32.0 * s, w, lay.font(10.5), false, color::TEXT_MUTED);
    let Some(fame) = fame else {
        ui.label(tr("Loading…"), x0, r[1] + 58.0 * s, lay.font(12.0), false, color::TEXT_DIM);
        return;
    };
    let total = group_digits(fame.total);
    let ts = lay.font(18.0);
    let tw = ui.measure(&total, ts, true);
    ui.label(&total, r[0] + r[2] - 14.0 * s - tw, r[1] + 9.0 * s, ts, true, color::GOLD);
    let met: Vec<&bsk_proto::FameBonusLine> = fame.lines.iter().filter(|l| l.met).collect();
    let unmet: Vec<&bsk_proto::FameBonusLine> = fame.lines.iter().filter(|l| !l.met).collect();
    // the fame, the bonuses met, a heading, the rest
    let top = r[1] + 54.0 * s;
    let rows = 1 + met.len() + usize::from(!unmet.is_empty()) + unmet.len();
    let row_h = ((r[1] + r[3] - 10.0 * s - top) / rows.max(1) as f32).min(18.0 * s);
    let size = (row_h * 0.66).min(lay.font(12.0)).max(8.0);
    let mut y = top;
    let mut hover = None;
    let row = |ui: &mut Ui, name: &str, name_c: u32, right: &str, right_c: u32, y: f32| {
        let ty = y + (row_h - size * 1.22) / 2.0;
        let rw = ui.measure(right, size, true);
        ui.label_fit(name, x0, ty, w - rw - 10.0 * s, size, true, name_c);
        ui.label(right, x0 + w - rw, ty, size, true, right_c);
    };
    row(ui, tr("Your fame"), color::TEXT, &group_digits(fame.base_fame), color::TEXT, y);
    y += row_h;
    for l in &met {
        row(ui, &l.name, color::GOOD, &format!("+{}", group_digits(l.amount)), color::GOOD, y);
        if inside([x0, y, w, row_h], mouse) {
            hover = Some(*l);
        }
        y += row_h;
    }
    if !unmet.is_empty() {
        theme::fill(ui.renderer, [x0, y + row_h / 2.0, w, s.max(1.0)], 0.0, color::BORDER, 0.8);
        let head = tr("Not earned yet");
        let hw = ui.measure(head, size, true);
        theme::fill(ui.renderer, [x0 + (w - hw) / 2.0 - 6.0 * s, y, hw + 12.0 * s, row_h], 0.0, color::PANEL_BOTTOM, 1.0);
        ui.label(head, x0 + (w - hw) / 2.0, y + (row_h - size * 1.22) / 2.0, size, true, color::TEXT_MUTED);
        y += row_h;
    }
    for l in &unmet {
        // its name, and what it asks beside it (its first line: a second, the dungeons still to
        // clear, shows when hovered)
        let ty = y + (row_h - size * 1.22) / 2.0;
        let nw = ui.measure(&l.name, size, true).min(w * 0.45);
        ui.label_fit(&l.name, x0, ty, nw, size, true, color::TEXT_DIM);
        let asks = l.description.lines().next().unwrap_or("");
        ui.label_fit(asks, x0 + nw + 8.0 * s, ty, w - nw - 8.0 * s, size * 0.92, false, color::TEXT_MUTED);
        if inside([x0, y, w, row_h], mouse) {
            hover = Some(*l);
        }
        y += row_h;
    }
    if let Some(l) = hover {
        let mut lines = vec![Line::new(&l.name, 12.0, true, if l.met { color::GOOD } else { color::TEXT_DIM })];
        // what it asks, then (for a set of dungeons) the ones still to clear
        for (i, part) in l.description.lines().enumerate() {
            lines.push(Line::new(part, 11.0, false, if i == 0 { color::TEXT } else { color::TEXT_MUTED }));
        }
        draw_tooltip(ui, lay, &lines, None, None, mouse);
    }
}

/// The fame records (`FameStats`, as the death screen counts them) in a box `r`: kills, god
/// and Oryx kills, quests, dungeons, accuracy, potions drunk and time played. A value too wide
/// for its row is shortened (10.6k, 31h), and the mouse over it shows it in full.
pub fn draw_records(ui: &mut Ui, lay: &Layout, fame: &HashMap<u8, i32>, r: [f32; 4], mouse: (f64, f64)) {
    let s = lay.s;
    theme::frame(ui.renderer, r, 7.0 * s, s.max(1.0), (color::BORDER, 0.9), ((color::INSET_TOP, 0.9), (color::INSET_BOTTOM, 0.9)));
    if fame.is_empty() {
        let size = lay.font(11.0);
        let t = tr("No records yet");
        ui.label_mid(r, t, size, false, color::TEXT_DIM);
        return;
    }
    let get = |id: u8| fame.get(&id).copied().unwrap_or(0);
    // Every dungeon cleared (25); an older server only counts the pirate cave to the manor.
    let dungeons: i32 = fame.get(&25).copied().unwrap_or_else(|| [13u8, 14, 15, 16, 17, 18, 21, 22, 23, 24].iter().map(|&id| get(id)).sum());
    let accuracy = if get(0) > 0 { format!("{}%", (get(1) as f64 / get(0) as f64 * 100.0).round() as i32) } else { "-".to_owned() };
    let played = get(20);
    let count = |n: i32| vec![group_digits(n), compact_count(n)];
    // each row's value, then shorter forms for when it doesn't fit
    let rows: [(&str, Vec<String>); 8] = [
        (tr("Kills"), count(get(6))),
        (tr("God kills"), count(get(8))),
        (tr("Oryx kills"), count(get(11))),
        (tr("Quests"), count(get(12))),
        (tr("Dungeons"), count(dungeons)),
        (tr("Accuracy"), vec![accuracy]),
        (tr("Potions"), count(get(5))),
        (tr("Played"), vec![tf!("{h}h {m}m", h = played / 60, m = played % 60), tf!("{h}h", h = played / 60), tf!("{d}d", d = played / 1440)]),
    ];
    // One column of eight when the page is tall enough for rows 16 units apart, else two
    // columns of four; the rows spread down the page (at most 24 units apart), centred in it.
    let one_column = r[3] >= (8.0 * 16.0 + 8.0) * s;
    let (cols, per_col) = if one_column { (1, 8) } else { (2, 4) };
    let row_h = ((r[3] - 8.0 * s) / per_col as f32).min(24.0 * s);
    let (label_size, value_size) = (lay.font(11.0), lay.font(12.0));
    let col_w = (r[2] - 12.0 * s) / cols as f32;
    let top = r[1] + (r[3] - per_col as f32 * row_h) / 2.0;
    let mut full = None;
    for (i, (label, forms)) in rows.iter().enumerate() {
        let (col, row) = if one_column { (0, i) } else { (i % 2, i / 2) };
        let cx = r[0] + 6.0 * s + col as f32 * col_w;
        let ty = top + row as f32 * row_h + (row_h - value_size * 1.22) / 2.0;
        ui.label(label, cx + 2.0 * s, ty + (value_size - label_size) * 0.6, label_size, true, color::TEXT_MUTED);
        // the room right of the label, a small gap between them
        let room = col_w - 6.0 * s - (2.0 * s + ui.measure(label, label_size, true)) - 6.0 * s;
        let value = forms.iter().find(|v| ui.measure(v, value_size, true) <= room).unwrap_or(&forms[forms.len() - 1]);
        let vw = ui.measure(value, value_size, true);
        ui.label(value, cx + col_w - 6.0 * s - vw, ty, value_size, true, color::TEXT);
        if *value != forms[0] && inside([cx, top + row as f32 * row_h, col_w, row_h], mouse) {
            full = Some((*label, forms[0].clone()));
        }
    }
    if let Some((label, value)) = full {
        let lines = [Line::new(label, 12.0, true, color::TEXT_DIM), Line::new(&value, 14.0, true, color::TEXT)];
        draw_tooltip(ui, lay, &lines, None, None, mouse);
    }
}

/// A count in a few characters: 950, 10.6k, 1.2M.
fn compact_count(n: i32) -> String {
    let (v, unit) = match n.unsigned_abs() {
        a if a >= 1_000_000 => (n as f64 / 1_000_000.0, "M"),
        a if a >= 1_000 => (n as f64 / 1_000.0, "k"),
        _ => return n.to_string(),
    };
    if v.abs() >= 100.0 { format!("{v:.0}{unit}") } else { format!("{:.1}{unit}", (v * 10.0).floor() / 10.0) }
}

/// A base stat's colour against its class's maximum: gold at it, Do Damage's orange past it (the
/// Infernal potions), none below.
pub fn max_tone(max: Option<i32>, base: i32) -> Option<u32> {
    match max {
        Some(m) if base > m => Some(MAX_PAST),
        Some(m) if base >= m => Some(MAX_GOLD),
        _ => None,
    }
}

/// The colour of a player's stat `index` (HP, MP, Att, Def, Spd, Dex, Vit, Wis) by the server's
/// `STAT_TONES`: gold maxed, orange past it, a deep red once the Infernal potions take it as far as
/// they go; none below. `None` when the server doesn't send it.
pub fn stat_tone(o: &GameObj, index: usize) -> Option<Option<u32>> {
    let tones = o.stat_int(stat::STAT_TONES)?;
    Some(match (tones >> (2 * index)) & 3 {
        1 => Some(MAX_GOLD),
        2 => Some(MAX_PAST),
        3 => Some(MAX_INFERNAL),
        _ => None,
    })
}

/// A maxed stat's gold, a stat past its maximum's orange, and one the Infernal potions have taken
/// as far as they go: a red darker than the HP bar's, so it reads on it and beside it.
const MAX_GOLD: u32 = 0xFFD24A;
const MAX_PAST: u32 = 0xF07A1E;
const MAX_INFERNAL: u32 = 0xA8121C;

/// The six stats in a box `r`, two columns of three: gold at the class maximum, orange past it,
/// deep red all the Infernal potions' way past it, the boost beside in green.
pub fn draw_stats(ui: &mut Ui, lay: &Layout, me: &GameObj, r: [f32; 4]) {
    let s = lay.s;
    theme::frame(ui.renderer, r, 7.0 * s, s.max(1.0), (color::BORDER, 0.9), ((color::INSET_TOP, 0.9), (color::INSET_BOTTOM, 0.9)));
    let stat = |id: u8| me.stat_int(id).unwrap_or(0);
    let class_desc = ui.data.objects.get(&me.object_type);
    let max_of = |tag: &str| class_desc.and_then(|c| c.xml.child(tag)).and_then(|e| e.attr("max")).and_then(|m| m.parse::<i32>().ok());
    let stats = [
        (tr("ATT"), stat::ATTACK, stat::ATTACK_BOOST, "Attack", 2),
        (tr("DEF"), stat::DEFENSE, stat::DEFENSE_BOOST, "Defense", 3),
        (tr("SPD"), stat::SPEED, stat::SPEED_BOOST, "Speed", 4),
        (tr("DEX"), stat::DEXTERITY, stat::DEXTERITY_BOOST, "Dexterity", 5),
        (tr("VIT"), stat::VITALITY, stat::VITALITY_BOOST, "HpRegen", 6),
        (tr("WIS"), stat::WISDOM, stat::WISDOM_BOOST, "MpRegen", 7),
    ];
    for (i, (label, id, boost_id, tag, index)) in stats.into_iter().enumerate() {
        let (value, boost) = (stat(id), stat(boost_id));
        // Three rows spread down the page (at most 28 units apart), centred in it.
        let row_h = ((r[3] - 10.0 * s) / 3.0).min(28.0 * s);
        let top = r[1] + (r[3] - 3.0 * row_h) / 2.0 + (row_h - 17.0 * s) / 2.0;
        let (tx, ty) = (r[0] + (8.0 + 90.0 * (i % 2) as f32) * s, top + row_h * (i / 2) as f32);
        let size = lay.font(12.0);
        ui.label(label, tx, ty, size, true, color::TEXT_MUTED);
        let c = stat_tone(me, index).unwrap_or_else(|| max_tone(max_of(tag), value - boost)).unwrap_or(color::TEXT);
        let room = 50.0 * s;
        let value_s = value.to_string();
        let boost_s = if boost != 0 { format!(" {boost:+}") } else { String::new() };
        let mut vs = lay.font(13.0);
        let mut bs = lay.font(10.0);
        let full = ui.measure(&value_s, vs, true) + ui.measure(&boost_s, bs, true);
        if full > room {
            let k = room / full;
            vs = (vs * k).floor().max(8.0);
            bs = (bs * k).floor().max(7.0);
        }
        let vx = tx + 30.0 * s;
        ui.label(&value_s, vx, ty + (size - vs) * 0.6, vs, true, c);
        if boost != 0 {
            let bx = vx + ui.measure(&value_s, vs, true);
            ui.label(&boost_s, bx, ty + (size - bs) * 0.9, bs, true, if boost > 0 { color::GOOD } else { color::DANGER });
        }
    }
}

/// The player's portrait (`Player.getPortrait`): the class (or skin) standing, dyed.
fn draw_portrait(ui: &mut Ui, lay: &Layout, me: &GameObj, cx: f32, cy: f32) {
    draw_character(ui, me, cx, cy, ((60.0 * lay.s * 0.8).round() as i32).max(1));
}

/// A player's character small enough for a list row (the 8-pixel sprite at about twice size).
pub fn draw_mini_portrait(ui: &mut Ui, p: &GameObj, cx: f32, cy: f32, s: f32) {
    draw_character(ui, p, cx, cy, (((40.0 * s) / 5.0).round() as i32 * 5).max(5));
}

/// `p`'s class (or skin) standing, dyed, centred on (cx, cy), redrawn at `size` (100 = ×5).
pub(super) fn draw_character(ui: &mut Ui, me: &GameObj, cx: f32, cy: f32, size: i32) {
    let skin = me.stat_int(stat::TEXTURE).filter(|&t| t != 0).and_then(|t| ui.data.objects.get(&(t as u16)));
    let Some(desc) = skin.or_else(|| ui.data.objects.get(&me.object_type)) else { return };
    let TextureRef::Animated { set, index } = &desc.texture.pick(0).main else { return };
    let Some(src) = ui.sprites.char_src(set, *index, 0, 0) else { return };
    let dye = ui.sprites.char_mask_src(set, *index, 0, 0).map(|mask| Dye {
        mask,
        tex1: me.stat_int(stat::TEX1).unwrap_or(0),
        tex2: me.stat_int(stat::TEX2).unwrap_or(0),
    });
    // Redrawn at the size it shows, centred on the sprite (see `item_icon`).
    let size = crate::redraw::fit_char(size, src);
    let Some(icon) = ui.redrawer.get(ui.sprites, ui.renderer, src, false, size, dye) else { return };
    let (w, h) = (icon.w as f32, icon.h as f32);
    let lift = (crate::redraw::PAD as f32 - 1.0) / 2.0;
    ui.renderer.sprite(icon.rect, Quad::rect((cx - w / 2.0).round(), (cy - h / 2.0 - lift).round(), w, h), Tint::NONE);
}

/// A status bar: a rounded dark track, a shaded fill, the label at the left and the numbers at
/// the right.
/// `boost` is what items add to the maximum, shown after it in dark green (red if negative);
/// `maxed` colours the numbers (`max_tone`).
#[allow(clippy::too_many_arguments)]
fn status_bar(ui: &mut Ui, lay: &Layout, x: f32, y: f32, label: &str, value: i32, max: i32, c: u32, boost: i32, maxed: Option<u32>, ward: i32) {
    let s = lay.s;
    let (w, h) = (176.0 * s, 18.0 * s);
    let r = [x, y, w, h];
    theme::frame(ui.renderer, r, 5.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::TRACK, 1.0), (theme::shade(color::TRACK, 0.08), 1.0)));
    // no goal left (fame once the class's stars are all earned, the server's next goal 0): full,
    // and only the count
    let goal = max > 0;
    let frac = if goal { (value as f32 / max as f32).clamp(0.0, 1.0) } else { 1.0 };
    let inner = [x + s, y + s, (w - 2.0 * s) * frac, h - 2.0 * s];
    if inner[2] > 1.0 {
        theme::rounded(ui.renderer, inner, 4.0 * s, (theme::shade(c, 0.25), 1.0), (theme::shade(c, -0.2), 1.0));
        theme::fill(ui.renderer, [inner[0] + 2.0 * s, inner[1] + s, (inner[2] - 4.0 * s).max(0.0), inner[3] * 0.35], 2.0 * s, 0xFFFFFF, 0.14);
    }
    // the Father's ward: a grey layer over the top of the health (`ward.rs`)
    if let Some(cover) = crate::ward::cover(max, ward) {
        let wr = [x + s, y + s, (w - 2.0 * s) * cover, (h - 2.0 * s) * crate::ward::LAYER];
        if wr[2] > 1.0 {
            theme::rounded(ui.renderer, wr, 4.0 * s, (crate::ward::BAR_LIGHT, 1.0), (theme::shade(crate::ward::BAR, -0.25), 1.0));
            theme::fill(ui.renderer, [wr[0] + s, wr[1] + s, (wr[2] - 2.0 * s).max(0.0), wr[3] * 0.35], 2.0 * s, 0xFFFFFF, 0.3);
        }
    }
    let size = lay.font(11.0);
    let ty = y + (h - size * 1.22) / 2.0;
    ui.label(label, x + 6.0 * s, ty, size, true, color::TEXT);
    if ward > 0 {
        let lw = ui.measure(label, size, true);
        ui.label(&format!("+{ward}"), x + 10.0 * s + lw, ty, size, true, crate::ward::BAR_LIGHT);
    }
    let (v, m) = if goal { (format!("{value} / "), max.to_string()) } else { (value.to_string(), String::new()) };
    let b = if boost != 0 { format!(" {boost:+}") } else { String::new() };
    let small = lay.font(9.5);
    let (vw, mw, bw) = (ui.measure(&v, size, true), ui.measure(&m, size, true), ui.measure(&b, small, true));
    let mut tx = x + w - vw - mw - bw - 6.0 * s;
    ui.label(&v, tx, ty, size, true, maxed.unwrap_or(color::TEXT));
    tx += vw;
    ui.label(&m, tx, ty, size, true, maxed.unwrap_or(color::TEXT));
    tx += mw;
    if boost != 0 {
        // Dark, so it reads over the bar's colour.
        ui.label(&b, tx, y + (h - small * 1.22) / 2.0, small, true, if boost > 0 { 0x0F5A22 } else { 0x6A0F0F });
    }
}

/// `MiniMap.draw` at its first zoom (4 units a tile), north up, the player's arrow turned with
/// the camera. Static objects that fill their square show their colour over the ground.
/// `c` taken `k` of the way toward `to` (both 0xRRGGBB).
pub(super) fn fade_toward(c: u32, to: u32, k: f32) -> u32 {
    let ch = |v: u32, s: u32| -> u32 {
        let (a, b) = (((v >> s) & 0xFF) as f32, ((to >> s) & 0xFF) as f32);
        ((a + (b - a) * k).round() as u32) << s
    };
    ch(c, 16) | ch(c, 8) | ch(c, 0)
}

/// `CreditDisplay`: your gold and fame, each before its icon, beside the minimap (no box),
/// under your rank and its star (`GameSprite.rankText_`) in maps that show it, and the frame
/// rate (`fps`) at the foot when it's on. Each count is centred on its icon by the middle of
/// its digits. A small gold "+" before the gold opens the Gold Store on the website; returns
/// where it is, for clicks.
pub fn draw_credits(ui: &mut Ui, lay: &Layout, me: &GameObj, show_rank: bool, fps: Option<&str>, mouse: (f64, f64)) -> [f32; 4] {
    let s = lay.s;
    let size = lay.font(16.0);
    let fps_size = lay.font(12.0);
    let row_h = 24.0 * s;
    let pad = 8.0 * s;
    let rank = me.stat_int(30).filter(|&n| n >= 0 && show_rank);
    // CREDITS_STAT and FAME_STAT (the account's fame).
    let (gold, fame) = (me.stat_int(35).unwrap_or(0), me.stat_int(39).unwrap_or(0));
    // As wide as the widest line, at least wide enough for a few digits.
    let mut inner = 72.0 * s;
    for v in [rank.unwrap_or(0), gold, fame] {
        inner = inner.max(ui.measure(&v.to_string(), size, true) + 24.0 * s);
    }
    // the gold's row also holds the "+"
    let plus = (17.0 * s).round();
    inner = inner.max(ui.measure(&gold.to_string(), size, true) + 24.0 * s + plus + 6.0 * s);
    if let Some(t) = fps {
        inner = inner.max(ui.measure(t, fps_size, true));
    }
    let right_edge = lay.credits_right();
    let w = inner + 2.0 * pad;
    let r = [right_edge - w, lay.minimap_box()[1], w, 0.0];
    // over the world beside the compact bar: on a dark backing, readable on snow and sand
    if lay.compact {
        let rows = 2 + rank.is_some() as usize + fps.is_some() as usize;
        let back = [r[0], r[1], w, 8.0 * s + row_h * rows as f32];
        theme::fill(ui.renderer, back, 8.0 * s, 0x05030A, 0.6);
    }
    let right = right_edge - pad;
    let icon_x = right - 12.0 * s;
    let text_mid = ui.digit_middle(size, true);
    let count = |ui: &mut Ui, value: i32, cy: f32, color: u32| {
        let t = value.to_string();
        let tw = ui.measure(&t, size, true);
        ui.label(&t, right - 24.0 * s - tw, (cy - text_mid).round(), size, true, color);
    };
    let mut cy = r[1] + 4.0 * s + row_h / 2.0;
    // NUM_STARS_STAT, with the star in its rank's colour.
    if let Some(stars) = rank {
        let classes = crate::stars::class_count(ui.data);
        // A star reaches `outer` above its centre but only 0.81 of that below, so it's drawn a
        // little low to look centred.
        let outer = 8.5 * s;
        theme::star(ui.renderer, icon_x, cy + outer * 0.095, outer, crate::stars::color(stars, classes));
        count(ui, stars, cy, crate::stars::GREY);
        cy += row_h;
    }
    // lofiObj3's coin and fame icons.
    let mut buy = [0.0; 4];
    for (value, icon) in [(gold, 225), (fame, 224)] {
        ui.tile_icon("lofiObj3", icon, 40, icon_x, cy, s);
        count(ui, value, cy, 0xFFFFFF);
        if icon == 225 {
            let tw = ui.measure(&value.to_string(), size, true);
            buy = [(right - 24.0 * s - tw - 6.0 * s - plus).round(), (cy - plus / 2.0).round(), plus, plus];
        }
        cy += row_h;
    }
    if let Some(t) = fps {
        let tw = ui.measure(t, fps_size, true);
        ui.label(t, right - tw, cy - row_h / 2.0, fps_size, true, 0xB0FFB0);
    }
    draw_buy_gold(ui, buy, s, inside(buy, mouse));
    buy
}

/// The HUD's Buy gold button: a gold chip with a dark "+", brighter under the mouse, which then
/// says what it does to its left. Also the character list's, beside the gold there.
pub(crate) fn draw_buy_gold(ui: &mut Ui, r: [f32; 4], s: f32, hover: bool) {
    let radius = 4.0 * s;
    let base = if hover { theme::shade(color::GOLD, 0.18) } else { color::GOLD };
    if hover {
        theme::fill(ui.renderer, [r[0] - 2.0 * s, r[1] - 2.0 * s, r[2] + 4.0 * s, r[3] + 4.0 * s], radius + 2.0 * s, color::GOLD, 0.25);
    }
    theme::shadow(ui.renderer, r, radius, 2.0 * s, 0.4);
    theme::rounded(ui.renderer, r, radius, (theme::shade(base, 0.2), 1.0), (theme::shade(base, -0.22), 1.0));
    theme::fill(ui.renderer, [r[0] + radius * 0.6, r[1] + s.max(1.0), r[2] - radius * 1.2, s.max(1.0)], 0.0, 0xFFFFFF, 0.35);
    // the "+", drawn so it sits exactly in the middle
    let (cx, cy) = (r[0] + r[2] / 2.0, r[1] + r[3] / 2.0);
    let (arm, thick) = ((r[2] * 0.3).round(), (2.0 * s).round().max(2.0));
    ui.rect((cx - arm).round(), (cy - thick / 2.0).round(), 2.0 * arm, thick, color::ACCENT_TEXT, 1.0);
    ui.rect((cx - thick / 2.0).round(), (cy - arm).round(), thick, 2.0 * arm, color::ACCENT_TEXT, 1.0);
    if hover {
        let label = tr("Buy gold");
        let ts = (13.0 * s).round().max(9.0);
        let (tw, pad) = (ui.measure(label, ts, true), 6.0 * s);
        let tip = [(r[0] - 6.0 * s - tw - 2.0 * pad).round(), (cy - (ts * 1.22 + 6.0 * s) / 2.0).round(), (tw + 2.0 * pad).round(), (ts * 1.22 + 6.0 * s).round()];
        theme::frame(ui.renderer, tip, 4.0 * s, s.max(1.0), (color::GOLD, 0.8), ((color::PANEL_TOP, 0.96), (color::PANEL_BOTTOM, 0.96)));
        ui.label(label, tip[0] + pad, tip[1] + 3.0 * s, ts, true, color::GOLD);
    }
}
