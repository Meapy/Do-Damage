//! The Realmforge: the Divine Workbench's tab for the realm's signature lines (`bsk_data::realm`,
//! the server's `Realmforge.cs`). On the left the lines, one an event, each with its core's count
//! in the forge storage; on the right the line picked: its Realmforged item, the two forms it can
//! be forged in (what each does and what awakening at rank III adds), and what can be done now and
//! what it costs: forge the line's UT from cores and Realmstone, forge a UT the player carries into
//! the Realmforged item, and temper or re-form a Realmforged item they carry. The materials come
//! out of the forge storage, where the realm's events put them. The server checks and takes
//! everything (`RealmforgeHandler.cs`); a forging that worked flares round the item here, as the
//! forge does in the world.

use super::{inside, Act, Category, Forge, Hit};
use crate::hud::{Ui, REALMFORGED};
use crate::i18n::{tf, tr};
use crate::theme::{self, color, Kind as ButtonKind};
use bsk_data::{realm, GameData};

/// The actions, as the server numbers them.
pub const CRAFT_UT: u8 = 0;
pub const CRAFT_FORGED: u8 = 1;
pub const TEMPER: u8 = 2;
pub const REFORM: u8 = 3;

/// How long a forging's flare lasts, in ms.
const FLARE_MS: i32 = 1500;
/// How long to wait for the server before letting the buttons work again.
const NO_ANSWER: i32 = 8000;
const RANKS: [&str; 6] = ["", "I", "II", "III", "IV", "V"];
const STONE: &str = "Realmstone";
/// The most of one line's Realmforged items the tab lists.
const MAX_CARRIED: usize = 2;

/// One line: its event, core, UT, Realmforged item, and whether it's a weapon's (its tempering
/// takes weapon shards).
#[derive(Clone, Debug, PartialEq)]
pub(super) struct Line {
    event: String,
    core: u16,
    ut: u16,
    forged: u16,
    weapon: bool,
}

/// The lines, in the order their Realmforged items were made.
fn lines(data: &GameData, kinds: &std::collections::HashMap<i32, Category>) -> Vec<Line> {
    let mut out: Vec<Line> = data
        .objects
        .iter()
        .filter(|(_, d)| d.xml.has("Realmforged"))
        .filter_map(|(&t, d)| {
            let (event, core, ut, _) = realm::line(&d.xml)?;
            let slot = d.xml.int("SlotType", 0);
            Some(Line {
                event: event.to_owned(),
                core: *data.object_ids.get(core)?,
                ut: *data.object_ids.get(ut)?,
                forged: t,
                weapon: kinds.get(&slot) == Some(&Category::Weapons),
            })
        })
        .collect();
    out.sort_by_key(|l| l.forged);
    out
}

/// What an action takes: materials from the forge storage (item, how many) and fame.
#[derive(Clone, Debug, Default, PartialEq)]
struct Cost {
    items: Vec<(u16, i32)>,
    fame: i32,
}

fn name(data: &GameData, t: u16) -> String {
    data.objects.get(&t).map_or(String::new(), |d| d.display_id.clone())
}

impl Forge {
    /// What `action` costs on `line`; `rank` the rank a tempering reaches.
    fn rf_cost(&self, data: &GameData, line: &Line, action: u8, rank: i32) -> Cost {
        let stone = data.object_ids.get(STONE).copied();
        let (cores, stones, fame) = match action {
            CRAFT_UT => realm::UT_COST,
            CRAFT_FORGED => realm::FORGED_COST,
            REFORM => realm::REFORM_COST,
            _ => {
                let (s, c, f) = realm::TEMPER_COSTS[(rank.clamp(1, realm::MAX_TEMPER) - 1) as usize];
                (c, s, f)
            }
        };
        let mut items = vec![(line.core, cores)];
        items.extend(stone.map(|t| (t, stones)));
        if action == TEMPER && rank >= 4 {
            let shard = format!("{} {} Shard", if rank == 4 { "Infernal" } else { "Ascended" }, if line.weapon { "Weapon" } else { "Ability" });
            if let Some(&t) = data.object_ids.get(shard.as_str()) {
                items.push((t, 1));
            }
        }
        Cost { items: items.into_iter().filter(|&(_, n)| n > 0).collect(), fame }
    }

    fn affordable(&self, c: &Cost) -> bool {
        c.items.iter().all(|&(t, n)| self.stored(t) >= n) && self.fame >= c.fame
    }

    /// The inventory (and equipment) slot holding this line's UT.
    fn carried_ut(&self, line: &Line) -> Option<u8> {
        self.gear.iter().find(|g| g.1 == line.ut as i32).map(|g| g.0)
    }

    /// This line's Realmforged items the player carries: slot and item data.
    fn carried_forged(&self, line: &Line) -> Vec<(u8, String)> {
        self.gear
            .iter()
            .filter(|g| g.1 == line.forged as i32)
            .map(|g| (g.0, self.gear_data.iter().find(|d| d.0 == g.0).map_or(String::new(), |d| d.1.clone())))
            .take(MAX_CARRIED)
            .collect()
    }

    /// Asks the Realmforge for `action` on the line picked; `slot` the item it works on.
    pub(super) fn realmforge(&mut self, action: u8, slot: u8, data: &GameData) -> Option<Act> {
        if self.rf_pending.is_some() {
            return None;
        }
        let line = self.rf_lines.get(self.rf_pick)?.clone();
        let (item, rank) = match action {
            CRAFT_UT => (line.ut, 0),
            CRAFT_FORGED => {
                if self.carried_ut(&line).is_none() {
                    self.message = Some((tf!("Bring a {item} in your inventory: it's forged from one.", item = name(data, line.ut)), true));
                    return None;
                }
                (line.forged, 0)
            }
            _ => {
                let rank = self.carried_forged(&line).iter().find(|c| c.0 == slot).map_or(0, |c| realm::temper(&c.1)) + 1;
                if action == TEMPER && rank > realm::MAX_TEMPER {
                    self.message = Some((tr("It's tempered as far as it goes.").into(), true));
                    return None;
                }
                (line.forged, rank)
            }
        };
        let cost = self.rf_cost(data, &line, action, rank);
        if !cost.items.iter().all(|&(t, n)| self.stored(t) >= n) {
            self.message = Some((tr("Your forge storage hasn't enough for that yet.").into(), true));
            return None;
        }
        if self.fame < cost.fame {
            self.message = Some((tr("Not enough fame.").into(), true));
            return None;
        }
        let slot = if action == CRAFT_FORGED { self.carried_ut(&line).unwrap_or(0) } else { slot };
        self.rf_pending = Some(self.now);
        self.message = None;
        Some(Act::Realmforge(action, item, slot, self.rf_form as u8))
    }

    /// The server's answer to a Realmforge action.
    pub(super) fn realmforge_done(&mut self, success: bool, action: u8, item: u16, message: String, data: &GameData) {
        self.rf_pending = None;
        if !success {
            self.message = Some((message, true));
            return;
        }
        self.rf_flash = Some((self.now, item, action));
        let item_name = name(data, item);
        self.message = Some((
            match action {
                CRAFT_UT => tf!("Forged the {item}.", item = item_name),
                CRAFT_FORGED => tf!("The {item} is yours.", item = item_name),
                TEMPER => tr("Tempered.").to_owned(),
                _ => tr("Re-formed.").to_owned(),
            },
            false,
        ));
    }

    pub(super) fn draw_realmforge(&mut self, ui: &mut Ui, body: [f32; 4], s: f32, mouse: (f64, f64), now: i32) {
        let font = |size: f32| (size * s).round().max(9.0);
        if self.kinds.is_empty() {
            self.kinds = super::slot_categories(ui.data);
        }
        if self.rf_lines.is_empty() {
            self.rf_lines = lines(ui.data, &self.kinds);
        }
        if self.rf_pending.is_some_and(|t| now - t > NO_ANSWER) {
            self.rf_pending = None;
            self.message = Some((tr("The forge didn't answer. Check your inventory.").into(), true));
        }
        if self.rf_lines.is_empty() {
            ui.label(tr("This server has no Realmforge yet."), body[0], body[1] + 10.0 * s, font(13.0), false, color::TEXT_MUTED);
            return;
        }
        self.rf_pick = self.rf_pick.min(self.rf_lines.len() - 1);
        let left = [body[0], body[1], 250.0 * s, body[3]];
        let right = [left[0] + left[2] + 18.0 * s, body[1], body[2] - left[2] - 18.0 * s, body[3]];

        // The lines: the Realmforged item, the event, its core's count.
        ui.label(tr("The realm's events"), left[0], left[1], font(13.0), true, color::TEXT_DIM);
        let top = left[1] + 22.0 * s;
        let pitch = ((left[3] - 22.0 * s) / self.rf_lines.len() as f32).min(32.0 * s);
        for (i, line) in self.rf_lines.clone().iter().enumerate() {
            let rr = [left[0], top + i as f32 * pitch, left[2], pitch - 3.0 * s];
            let picked = i == self.rf_pick;
            let over = inside(rr, mouse);
            if picked {
                theme::fill(ui.renderer, rr, 6.0 * s, REALMFORGED, 0.16);
                theme::fill(ui.renderer, [rr[0], rr[1] + 4.0 * s, 3.0 * s, rr[3] - 8.0 * s], 1.5 * s, REALMFORGED, 0.9);
            } else if over {
                theme::fill(ui.renderer, rr, 6.0 * s, color::CHIP_HI, 0.5);
            } else {
                theme::fill(ui.renderer, rr, 6.0 * s, color::CHIP, 0.6);
            }
            let cy = rr[1] + rr[3] / 2.0;
            ui.item_icon(line.forged as i32, 80, rr[0] + 18.0 * s, cy, s * 0.6);
            let fs = font(12.0);
            let have = self.stored(line.core);
            let count = crate::hud::group_digits(have);
            let cw = ui.measure(&count, fs, true);
            ui.label(&count, rr[0] + rr[2] - cw - 8.0 * s, cy - fs * 0.62, fs, true, if have > 0 { color::TEXT } else { color::TEXT_MUTED });
            ui.item_icon(line.core as i32, 80, rr[0] + rr[2] - cw - 22.0 * s, cy, s * 0.45);
            ui.label_fit(&line.event, rr[0] + 36.0 * s, cy - fs * 0.62, rr[2] - cw - 72.0 * s, fs, picked, if picked { color::TEXT } else { color::TEXT_DIM });
            if over {
                self.hover_item = Some(line.forged as i32);
            }
            self.hits.push((Hit::RfLine(i), rr));
        }

        theme::frame(ui.renderer, right, 8.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::WARM_TOP, 0.95), (color::WARM_BOTTOM, 0.95)));
        let line = self.rf_lines[self.rf_pick].clone();
        let pad = 16.0 * s;
        let (x0, mut y) = (right[0] + pad, right[1] + pad);
        let inner_w = right[2] - 2.0 * pad;

        // The Realmforged item, glowing, and what the forge storage holds for it.
        let ib = [x0, y, 56.0 * s, 56.0 * s];
        let (icx, icy) = (ib[0] + ib[2] / 2.0, ib[1] + ib[3] / 2.0);
        let pulse = 0.5 + 0.5 * ((now as f32) / 650.0).sin();
        for k in 0..3 {
            let rad = (34.0 + 6.0 * k as f32 + 3.0 * pulse) * s;
            theme::fill(ui.renderer, [icx - rad, icy - rad, rad * 2.0, rad * 2.0], rad, REALMFORGED, 0.05 + 0.025 * pulse);
        }
        ui.slot_box(ib, Some(REALMFORGED), inside(ib, mouse), s);
        ui.item_icon(line.forged as i32, 80, icx, icy, s);
        if inside(ib, mouse) {
            self.hover_item = Some(line.forged as i32);
        }
        let tx = ib[0] + ib[2] + 14.0 * s;
        ui.label_fit(&name(ui.data, line.forged), tx, y + 4.0 * s, right[0] + right[2] - pad - tx, font(17.0), true, REALMFORGED);
        let stone = ui.data.object_ids.get(STONE).copied();
        let mut mx = tx;
        let my = y + 32.0 * s;
        for t in [Some(line.core), stone].into_iter().flatten() {
            ui.item_icon(t as i32, 80, mx + 9.0 * s, my + 8.0 * s, s * 0.45);
            let text = format!("{}  {}", name(ui.data, t), crate::hud::group_digits(self.stored(t)));
            ui.label(&text, mx + 22.0 * s, my, font(12.0), false, color::TEXT_DIM);
            let w = ui.measure(&text, font(12.0), false);
            if inside([mx, my - 2.0 * s, w + 22.0 * s, 20.0 * s], mouse) {
                self.hover_item = Some(t as i32);
            }
            mx += w + 40.0 * s;
        }
        y += 68.0 * s;

        // The two forms: pick the one to forge it in.
        let forms: Vec<(String, String, String)> = ui
            .data
            .objects
            .get(&line.forged)
            .map(|d| realm::forms(&d.xml).into_iter().map(|(a, b, c)| (crate::content::line(a).to_owned(), crate::content::line(b).to_owned(), crate::content::line(c).to_owned())).collect())
            .unwrap_or_default();
        let carried = self.carried_forged(&line);
        let card_w = (inner_w - 10.0 * s) / 2.0;
        let card_h = 132.0 * s;
        for (k, (form, what, awakened)) in forms.iter().enumerate().take(2) {
            let cr = [x0 + k as f32 * (card_w + 10.0 * s), y, card_w, card_h];
            let picked = self.rf_form == k;
            let over = inside(cr, mouse);
            let edge = if picked { REALMFORGED } else if over { color::BORDER_HI } else { color::BORDER };
            theme::frame(ui.renderer, cr, 7.0 * s, (if picked { 2.0 } else { 1.0 } * s).max(1.0), (edge, 1.0), ((color::INSET_TOP, 0.95), (color::INSET_BOTTOM, 0.95)));
            if picked {
                theme::fill(ui.renderer, cr, 7.0 * s, REALMFORGED, 0.07);
            }
            let cx = cr[0] + 10.0 * s;
            let mut cy = cr[1] + 8.0 * s;
            ui.label(form, cx, cy, font(14.0), true, color::GOLD);
            // which form the carried item is in
            if carried.iter().any(|c| realm::form(&c.1) == k) {
                let tag = tr("Yours");
                let tw = ui.measure(tag, font(10.5), true);
                let tagr = [cr[0] + cr[2] - tw - 20.0 * s, cy, tw + 12.0 * s, 17.0 * s];
                theme::fill(ui.renderer, tagr, 8.5 * s, REALMFORGED, 0.85);
                ui.label(tag, tagr[0] + 6.0 * s, tagr[1] + 1.5 * s, font(10.5), true, color::ACCENT_TEXT);
            }
            cy += 21.0 * s;
            let ws = font(11.5);
            for l in crate::npc::wrap(ui, what, ws, cr[2] - 20.0 * s).iter().take(4) {
                ui.label(l, cx, cy, ws, false, color::TEXT_DIM);
                cy += 15.0 * s;
            }
            cy += 3.0 * s;
            let aw = tf!("At rank III: {what}", what = awakened.as_str());
            for l in crate::npc::wrap(ui, &aw, font(11.0), cr[2] - 20.0 * s).iter().take(2) {
                ui.label(l, cx, cy, font(11.0), false, color::GOOD);
                cy += 14.0 * s;
            }
            self.hits.push((Hit::RfForm(k), cr));
        }
        y += card_h + 12.0 * s;

        // What can be done: forge the UT, Realmforge it, and temper or re-form one carried.
        let row_w = inner_w;
        let bw = 112.0 * s;
        let waiting = self.rf_pending.is_some();
        let ut_name = name(ui.data, line.ut);
        let form_name = forms.get(self.rf_form).map_or(String::new(), |f| f.0.clone());
        let rows: [(u8, String, i32); 2] = [
            (CRAFT_UT, tf!("Forge a {item}", item = ut_name.as_str()), 0),
            (
                CRAFT_FORGED,
                if self.carried_ut(&line).is_some() {
                    tf!("Realmforge your {item} in {form}", item = ut_name.as_str(), form = form_name.as_str())
                } else {
                    tf!("Bring a {item} to Realmforge it in {form}", item = ut_name.as_str(), form = form_name.as_str())
                },
                0,
            ),
        ];
        for (action, title, rank) in rows {
            let cost = self.rf_cost(ui.data, &line, action, rank);
            let ready = self.affordable(&cost) && (action != CRAFT_FORGED || self.carried_ut(&line).is_some());
            ui.label_fit(&title, x0, y + 2.0 * s, row_w - bw - 12.0 * s, font(13.0), true, if ready { color::TEXT } else { color::TEXT_DIM });
            self.draw_cost(ui, x0, y + 22.0 * s, &cost, s, mouse);
            let br = [x0 + row_w - bw, y + 4.0 * s, bw, 30.0 * s];
            let label = if waiting { "..." } else if action == CRAFT_UT { tr("Forge") } else { tr("Realmforge") };
            ui.button(br, label, if ready { ButtonKind::Primary } else { ButtonKind::Secondary }, inside(br, mouse), s * 0.85);
            self.hits.push((Hit::RfAct(action, 0), br));
            y += 46.0 * s;
        }
        for (slot, data) in carried {
            let temper = realm::temper(&data);
            let form = forms.get(realm::form(&data)).map_or(String::new(), |f| f.0.clone());
            // the item, its rank's pips under it
            let sb = [x0, y + 2.0 * s, 34.0 * s, 34.0 * s];
            ui.slot_box(sb, Some(REALMFORGED), false, s);
            ui.item_icon(line.forged as i32, 80, sb[0] + sb[2] / 2.0, sb[1] + sb[3] / 2.0, s * 0.65);
            for p in 0..realm::MAX_TEMPER {
                let pr = [sb[0] + 1.0 * s + p as f32 * 7.0 * s, sb[1] + sb[3] + 4.0 * s, 5.0 * s, 5.0 * s];
                let on = p < temper;
                let c = if !on { color::TRACK } else if p + 1 >= realm::AWAKENED_AT { color::GOLD } else { REALMFORGED };
                theme::fill(ui.renderer, pr, 1.5 * s, c, 1.0);
            }
            let tx = sb[0] + sb[2] + 10.0 * s;
            let where_ = if slot < 4 { tr("equipped") } else { tr("in your inventory") };
            let title = if temper > 0 {
                tf!("Your {form}, rank {rank} of V, {where_}", form = form.as_str(), rank = RANKS[temper as usize], where_)
            } else {
                tf!("Your {form}, not tempered yet, {where_}", form = form.as_str(), where_)
            };
            ui.label_fit(&title, tx, y, row_w - (tx - x0) - bw - 12.0 * s, font(12.5), true, color::TEXT);
            let tb = [x0 + row_w - bw, y, bw, 26.0 * s];
            if temper < realm::MAX_TEMPER {
                let cost = self.rf_cost(ui.data, &line, TEMPER, temper + 1);
                let lead = tf!("To rank {rank}:", rank = RANKS[(temper + 1) as usize]);
                ui.label(&lead, tx, y + 19.0 * s, font(11.0), false, color::TEXT_MUTED);
                let lw = ui.measure(&lead, font(11.0), false);
                self.draw_cost(ui, tx + lw + 6.0 * s, y + 18.0 * s, &cost, s, mouse);
                let kind = if self.affordable(&cost) { ButtonKind::Primary } else { ButtonKind::Secondary };
                ui.button(tb, if waiting { "..." } else { tr("Temper") }, kind, inside(tb, mouse), s * 0.8);
                self.hits.push((Hit::RfAct(TEMPER, slot), tb));
            } else {
                ui.label(tr("Tempered as far as it goes."), tx, y + 19.0 * s, font(11.0), false, color::GOLD);
            }
            let cost = self.rf_cost(ui.data, &line, REFORM, 0);
            let lead = tr("Re-form:");
            ui.label(lead, tx, y + 37.0 * s, font(11.0), false, color::TEXT_MUTED);
            let lw = ui.measure(lead, font(11.0), false);
            self.draw_cost(ui, tx + lw + 6.0 * s, y + 36.0 * s, &cost, s, mouse);
            let rb = [x0 + row_w - bw, y + 30.0 * s, bw, 26.0 * s];
            ui.button(rb, if waiting { "..." } else { tr("Re-form") }, ButtonKind::Secondary, inside(rb, mouse), s * 0.8);
            self.hits.push((Hit::RfAct(REFORM, slot), rb));
            y += 62.0 * s;
        }
        let foot = tr("The realm's events drop their cores and Realmstone into your forge storage.");
        ui.label_fit(foot, x0, right[1] + right[3] - 24.0 * s, inner_w, font(11.0), false, color::TEXT_MUTED);

        // A forging that worked: rings and sparks burst from the item.
        if let Some((since, item, action)) = self.rf_flash {
            let t = (now - since) as f32 / FLARE_MS as f32;
            if t >= 1.0 || self.rf_lines.iter().position(|l| l.ut == item || l.forged == item) != Some(self.rf_pick) {
                self.rf_flash = None;
            } else {
                let tint = if action == CRAFT_UT { color::GOLD } else { REALMFORGED };
                for k in 0..3 {
                    let tk = t - k as f32 * 0.14;
                    if !(0.0..1.0).contains(&tk) {
                        continue;
                    }
                    let rad = (28.0 + 90.0 * tk) * s;
                    let a = 0.35 * (1.0 - tk);
                    theme::fill(ui.renderer, [icx - rad, icy - rad, rad * 2.0, rad * 2.0], rad, tint, a);
                }
                for k in 0..14 {
                    let ang = k as f32 / 14.0 * std::f32::consts::TAU + t * 1.3;
                    let d = (24.0 + 110.0 * t * (0.7 + 0.3 * ((k * 7) % 5) as f32 / 4.0)) * s;
                    let sz = (4.0 * (1.0 - t) + 1.5) * s;
                    let c = if k % 2 == 0 { tint } else { color::TEXT };
                    theme::fill(ui.renderer, [icx + ang.cos() * d - sz / 2.0, icy + ang.sin() * d - sz / 2.0, sz, sz], sz / 2.0, c, 1.0 - t);
                }
                // the item, brighter, over the flash
                ui.item_icon(item as i32, 80, icx, icy, s * (1.0 + 0.25 * (1.0 - t)));
            }
        }
    }

    /// A cost as icons with what the forge storage holds of each over what it takes, red when
    /// short, then the fame. Returns the x after it.
    fn draw_cost(&mut self, ui: &mut Ui, x: f32, y: f32, cost: &Cost, s: f32, mouse: (f64, f64)) -> f32 {
        let fs = (11.0 * s).round().max(9.0);
        let mut x = x;
        for &(t, n) in &cost.items {
            let have = self.stored(t);
            ui.item_icon(t as i32, 80, x + 8.0 * s, y + 7.0 * s, s * 0.4);
            let text = format!("{}/{}", crate::hud::group_digits(have.min(9999)), n);
            ui.label(&text, x + 18.0 * s, y, fs, true, if have >= n { color::TEXT_DIM } else { color::DANGER });
            let w = ui.measure(&text, fs, true) + 18.0 * s;
            if inside([x, y - 2.0 * s, w, 18.0 * s], mouse) {
                self.hover_item = Some(t as i32);
            }
            x += w + 10.0 * s;
        }
        if cost.fame > 0 {
            let ft = crate::hud::group_digits(cost.fame);
            x = super::fame_text(ui, &ft, x, y, fs, if self.fame >= cost.fame { color::TEXT_DIM } else { color::DANGER }, s) + 6.0 * s;
        }
        x
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn costs_follow_the_servers_numbers() {
        let line = Line { event: "Cube God".into(), core: 1, ut: 2, forged: 3, weapon: true };
        let f = Forge { shards: vec![(1, 30), (9, 120)], fame: 750, ..Default::default() };
        let data = GameData::default();
        // with no Realmstone in the data, only the core is counted
        let c = f.rf_cost(&data, &line, CRAFT_UT, 0);
        assert_eq!(c, Cost { items: vec![(1, 30)], fame: 750 });
        assert!(f.affordable(&c));
        let t = f.rf_cost(&data, &line, TEMPER, 5);
        assert_eq!(t, Cost { items: vec![(1, 23)], fame: 1500 });
        assert!(!f.affordable(&t));
    }
}
