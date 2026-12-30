//! The players near us: their cards, menus and what shows under the mouse.

use super::*;

/// Drawn over everything: the item being dragged, and the tooltip for what's under the mouse.
pub fn draw_overlay(ui: &mut Ui, lay: &Layout, world: &World, panel: &Panel, state: &HudState, mouse: (f64, f64)) {
    let (mx, my) = (mouse.0 as f32, mouse.1 as f32);
    if let Some(drag) = state.drag {
        ui.item_icon(drag.item, 80, mx, my, lay.s);
        return;
    }
    // The card kept open by a right-click, and the tooltip of the item under the mouse on it.
    if let Some((id, r)) = panel.pinned {
        if let Some(p) = world.objects.get(&id) {
            let pet = pet_of(world, id);
            let stone = draw_player_card(ui, lay, p, pet, r, Some(mouse));
            if inside(r, mouse) {
                let slots = player_card_slots(lay, p, r);
                let slot = (0..4u8).find(|&i| inside(slots[i as usize], mouse));
                let item = slot.map_or(-1, |i| p.stat_int(slot_stat(i)).unwrap_or(-1));
                if let (Some(i), true) = (slot, item > 0) {
                    // (another's imprints: no Apotheosis share of our stats)
                    let state = ItemState { owner: None, ..ItemState::of(p.stat_str(slot_data_stat(i)).unwrap_or(""), None) };
                    let lines = item_tooltip_with(ui.data, item, world.player(), SlotKind::Shop, &state);
                    draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
                } else if inside(player_card_pet_slot(lay, p, r), mouse) {
                    match stone {
                        Some(stone) => {
                            let lines = item_tooltip(ui.data, stone, world.player(), SlotKind::Shop);
                            draw_tooltip(ui, lay, &lines, Some(stone), crate::screens::tier_edge(ui.data, stone), mouse);
                        }
                        None if pet.is_none() => draw_key_hint(ui, lay, tr("No pet out"), "", mouse),
                        None => {}
                    }
                } else if let Some(k) = player_card_chips(lay, p, r).iter().position(|c| inside(*c, mouse)) {
                    // the stat's whole value, gear and all (from a server that sends it)
                    if let (label, Some(value)) = card_stats(p)[k] {
                        let line = tf!("{value} {stat}", value, stat = label);
                        let c = stat_tone(p, k + 2).flatten().unwrap_or(color::TEXT);
                        draw_tooltip(ui, lay, &[Line::new(&line, 14.0, true, c)], None, None, mouse);
                    }
                }
                return;
            }
        }
    }
    // A nearby player in the list: who they are, their health, magic and gear (PlayerToolTip).
    let member = panel.buttons.iter().find_map(|(b, r)| match b {
        Button::Member(id) if inside(*r, mouse) => Some(*id),
        _ => None,
    });
    let hovered = |id: i32| panel.pinned.is_none_or(|(p, _)| p != id);
    if let Some(p) = member.filter(|&id| hovered(id)).and_then(|id| world.objects.get(&id)) {
        draw_player_card(ui, lay, p, pet_of(world, p.id), player_card_rect(lay, p, mouse), None);
        return;
    }
    // Players under the mouse on the minimap (`PlayerGroupToolTip`): one is shown in full.
    let near = panel.minimap_players_at(mouse, lay.s);
    if let [(id, _, _)] = near.as_slice() {
        if let Some(p) = world.objects.get(id).filter(|_| hovered(*id)) {
            draw_player_card(ui, lay, p, pet_of(world, p.id), player_card_rect(lay, p, mouse), None);
            return;
        }
    }
    if !near.is_empty() {
        let mut lines = vec![Line::new(tr("Players"), 12.0, true, color::TEXT_DIM)];
        lines.extend(near.iter().map(|(_, name, _)| Line::new(name, 14.0, true, 0xFFFF00)));
        lines.push(Line::new(tr("Click for options"), 11.0, false, color::TEXT_MUTED));
        draw_tooltip(ui, lay, &lines, None, None, mouse);
        return;
    }
    let near = panel.minimap_company_at(mouse, lay.s);
    // (not over the menu a click there opened)
    if !near.is_empty() && panel.menu_rect.is_none() {
        let mut lines = vec![Line::new(tr("NPC adventurers"), 12.0, true, color::TEXT_DIM)];
        lines.extend(near.iter().map(|(_, name, _)| Line::new(name, 14.0, true, crate::view::COMPANY_COLOR)));
        lines.push(Line::new(tr("Click for options"), 11.0, false, color::TEXT_MUTED));
        draw_tooltip(ui, lay, &lines, None, None, mouse);
        return;
    }
    if let Some((r, item)) = panel.shop_icon {
        if item > 0 && inside(r, mouse) {
            let lines = item_tooltip(ui.data, item, world.player(), SlotKind::Shop);
            draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
            return;
        }
    }
    // The inventory and backpack tabs: which is which, and the key that switches, centred.
    // The Quests button, a picture now: what it is and its key.
    if let Some(Button::Quests) = panel.button_at(mouse) {
        draw_key_hint(ui, lay, tr("Quest log"), &state.quests_key, mouse);
        return;
    }
    if let Some(Button::Track) = panel.button_at(mouse) {
        draw_key_hint(ui, lay, tr("Track dungeons, monsters and lands"), &state.track_key, mouse);
        return;
    }
    if let (Some(Button::Pass), Some(p)) = (panel.button_at(mouse), state.pass) {
        let label = tf!("Realm Pass: tier {tier} of {tiers}", tier = p.tier, tiers = p.tiers);
        draw_key_hint(ui, lay, &label, &state.pass_key, mouse);
        return;
    }
    if let Some(Button::Page(p)) = panel.button_at(mouse) {
        if p == Page::Backpack && !panel.has_backpack {
            draw_key_hint(ui, lay, tr("No backpack yet"), "", mouse);
        } else {
            draw_key_hint(ui, lay, if p == Page::Inventory { tr("Inventory") } else { tr("Backpack") }, &state.tabs_key, mouse);
        }
        return;
    }
    let Some(slot) = panel.slot_at(mouse) else { return };
    let me = world.player();
    let lines = if slot.item > 0 {
        let mine = me.filter(|m| m.id == slot.owner);
        let state = ItemState {
            imprints: slot.imprints,
            corruption: slot.corruption,
            reversed: slot.reversed,
            data: world.objects.get(&slot.owner).and_then(|o| o.stat_str(slot_data_stat(slot.index))).unwrap_or(""),
            bond: world.realm_bond,
            pet: mine.map_or((0, 0, [0; 3]), |m| pet_xp(ui.data, m, slot.index, slot.item)),
            doses: slot.doses,
            owner: mine,
        };
        item_tooltip_with(ui.data, slot.item, me, slot.kind, &state)
    } else {
        let text = match slot.kind {
            SlotKind::Equip(t) => tf!("Empty {slot} Slot", slot = slot_type_name(t)),
            _ => tr("Empty item Slot").to_owned(),
        };
        vec![Line::new(&text, 14.0, false, 0x9B9B9B)]
    };
    let accent = if slot.item > 0 { crate::screens::tier_edge(ui.data, slot.item) } else { None };
    draw_tooltip(ui, lay, &lines, if slot.item > 0 { Some(slot.item) } else { None }, accent, mouse);
}

/// Whether a player's card has a line for their guild.
fn has_guild(p: &GameObj) -> bool {
    p.stat_str(62).is_some_and(|g| !g.is_empty())
}

/// Where a player's card sits, beside the mouse at `mouse`.
pub(super) fn player_card_rect(lay: &Layout, p: &GameObj, mouse: (f64, f64)) -> [f32; 4] {
    let s = lay.s;
    let (w, h) = (242.0 * s, if has_guild(p) { 189.0 } else { 174.0 } * s);
    let (mut x0, mut y0) = (mouse.0 as f32 + 16.0 * s, mouse.1 as f32 + 8.0 * s);
    if x0 + w > lay.w {
        x0 = mouse.0 as f32 - w - 8.0 * s;
    }
    if y0 + h > lay.h {
        y0 = (lay.h - h).max(0.0);
    }
    [x0.max(0.0), y0, w, h]
}

/// The four equipment slots on a player's card at `r`.
fn player_card_slots(lay: &Layout, p: &GameObj, r: [f32; 4]) -> [[f32; 4]; 4] {
    let s = lay.s;
    let sy = r[1] + if has_guild(p) { 121.0 } else { 106.0 } * s;
    std::array::from_fn(|i| [r[0] + 10.0 * s + i as f32 * 44.0 * s, sy, 40.0 * s, 40.0 * s])
}

/// Their pet's slot on the card, a little apart after the equipment.
fn player_card_pet_slot(lay: &Layout, p: &GameObj, r: [f32; 4]) -> [f32; 4] {
    let s = lay.s;
    let last = player_card_slots(lay, p, r)[3];
    [last[0] + last[2] + 10.0 * s, last[1], 40.0 * s, 40.0 * s]
}

/// The six stats' chips on the card (ATT, DEF, SPD, DEX, VIT, WIS).
fn player_card_chips(lay: &Layout, p: &GameObj, r: [f32; 4]) -> [[f32; 4]; 6] {
    let s = lay.s;
    let pad = 10.0 * s;
    let cw = (r[2] - 2.0 * pad - 5.0 * 4.0 * s) / 6.0;
    let cy = r[1] + pad + if has_guild(p) { 89.0 } else { 74.0 } * s;
    std::array::from_fn(|k| [r[0] + pad + k as f32 * (cw + 4.0 * s), cy, cw, 15.0 * s])
}

/// The six stats' labels and whole values (gear and all), in the chips' order; a value is
/// `None` from a server that doesn't send other players' stats.
fn card_stats(p: &GameObj) -> [(&'static str, Option<i32>); 6] {
    [
        (tr("ATT"), p.stat_int(stat::ATTACK)),
        (tr("DEF"), p.stat_int(stat::DEFENSE)),
        (tr("SPD"), p.stat_int(stat::SPEED)),
        (tr("DEX"), p.stat_int(stat::DEXTERITY)),
        (tr("VIT"), p.stat_int(stat::VITALITY)),
        (tr("WIS"), p.stat_int(stat::WISDOM)),
    ]
}

/// The pet following the player `owner` in `world`, if they have one out.
pub fn pet_of(world: &World, owner: i32) -> Option<&GameObj> {
    world.objects.values().find(|o| o.pet_owner() == Some(owner) && !o.dead)
}

thread_local! {
    /// Each pet's stone (the item whose PermaPet gives it), once looked for; 0 for none.
    static PET_STONES: std::cell::RefCell<HashMap<u16, i32>> = std::cell::RefCell::new(HashMap::new());
}

/// The stone of the pet `pet` (an object type): the item whose PermaPet gives it.
pub fn pet_stone(data: &GameData, pet: u16) -> Option<i32> {
    let stone = PET_STONES.with(|c| {
        *c.borrow_mut().entry(pet).or_insert_with(|| {
            let Some(id) = data.objects.get(&pet).map(|d| d.id.as_str()) else { return 0 };
            data.objects
                .iter()
                .filter(|(_, d)| d.xml.children_named("Activate").any(|a| a.text.trim() == "PermaPet" && a.attr("objectId") == Some(id)))
                .map(|(&t, _)| t as i32)
                .min()
                .unwrap_or(0)
        })
    });
    (stone > 0).then_some(stone)
}

/// A pet's slot at `sr`: the pet itself in it (or empty), lit under the mouse. Its stone, for
/// the tooltip, when the mouse is `over` it.
pub fn draw_pet_slot(ui: &mut Ui, pet: Option<&GameObj>, sr: [f32; 4], over: bool, s: f32) -> Option<i32> {
    let stone = pet.and_then(|p| pet_stone(ui.data, p.object_type));
    ui.slot_box(sr, stone.and_then(|t| crate::screens::tier_edge(ui.data, t)), over && pet.is_some(), s);
    match pet {
        Some(p) => object_icon(ui, p.object_type, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, sr[3] * 0.62),
        None => {}
    }
    stone.filter(|_| over)
}

/// `PlayerToolTip`: a player's character (their skin) beside their name, guild, level and
/// class, health and magic, how far their stats are maxed (gold, orange past it, deep red at the
/// Infernal potions' end), the four items they wear and their pet, in a box at `r`. `mouse` when
/// a right-click keeps it open (the stat under it lit). Their pet's stone, for its tooltip.
fn draw_player_card(ui: &mut Ui, lay: &Layout, p: &GameObj, pet: Option<&GameObj>, r: [f32; 4], mouse: Option<(f64, f64)>) -> Option<i32> {
    let s = lay.s;
    let pinned = mouse.is_some();
    let (w, pad) = (r[2], 10.0 * s);
    theme::shadow(ui.renderer, r, 8.0 * s, 12.0 * s, 0.5);
    theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::BORDER_HI, 0.9), ((color::PANEL_TOP, 0.97), (color::PANEL_BOTTOM, 0.98)));
    let (x0, y) = (r[0] + pad, r[1] + pad);
    // their character as they look (skin and dyes), the same size whatever the skin's sprite,
    // left of the name and level
    let portrait = 30.0 * s;
    theme::fill(ui.renderer, [x0, y, portrait, portrait + 2.0 * s], 6.0 * s, color::CHIP, 1.0);
    draw_character(ui, p, x0 + portrait / 2.0, y + portrait / 2.0 + 3.0 * s, (((50.0 * s) / 5.0).round() as i32 * 5).max(5));
    let x = x0 + portrait + 6.0 * s;
    let stat = |id: u8| p.stat_int(id).unwrap_or(0);
    let name = p.name().unwrap_or("?");
    let chosen = stat(56) != 0;
    // (room left for their rank at the top right)
    ui.label_fit(name, x, y, r[0] + w - pad - 44.0 * s - x, lay.font(15.0), true, if chosen { 0xFCDF00 } else { 0xFFFFFF });
    // Their rank (`RankText`), at the top right.
    let stars = stat(30);
    if stars >= 0 {
        let t = stars.to_string();
        let size = lay.font(13.0);
        let tw = ui.measure(&t, size, true);
        let sx = r[0] + w - pad - 8.0 * s;
        let classes = crate::stars::class_count(ui.data);
        let hard = crate::stars::HardLook::from_stat(p.stat_int(bsk_proto::stat::HARD_MODE).unwrap_or(0), classes);
        crate::stars::icon_hard(ui.renderer, sx, y + 9.0 * s, s, crate::stars::color(stars, classes), hard);
        ui.label(&t, sx - 12.0 * s - tw, y + 1.0 * s, size, true, crate::stars::GREY);
    }
    let class = ui.data.objects.get(&p.object_type).map_or("", |d| d.display_id.as_str()).to_owned();
    // a Hard Mode character says so, in Hard Mode's red
    let hard = crate::stars::hard_parts(stat(bsk_proto::stat::HARD_MODE)).0;
    let info = if hard {
        tf!("Level {level} Hard Mode {class}", level = stat(stat::LEVEL), class)
    } else {
        tf!("Level {level} {class}", level = stat(stat::LEVEL), class)
    };
    ui.label_fit(&info, x, y + 20.0 * s, r[0] + w - pad - x, lay.font(11.5), false, if hard { crate::screens::HARD_RED } else { color::TEXT_DIM });
    let mut by = y + 36.0 * s;
    let x = x0;
    if let Some(guild) = p.stat_str(62).filter(|_| has_guild(p)) {
        let guild_rank = stat(crate::npc::stat::GUILD_RANK);
        ui.tile_icon("lofiInterfaceBig", crate::npc::rank_icon(guild_rank), 26, x + 7.0 * s, by + 6.5 * s, s);
        ui.label(guild, x + 17.0 * s, by, lay.font(11.0), true, 0xA6FF5D);
        by += 15.0 * s;
    }
    let bar = |ui: &mut Ui, y: f32, label: &str, value: i32, max: i32, c: u32, tone: Option<u32>, ward: i32| {
        let br = [x, y, w - 2.0 * pad, 14.0 * s];
        theme::fill(ui.renderer, br, 4.0 * s, color::TRACK, 1.0);
        let frac = if max > 0 { (value as f32 / max as f32).clamp(0.0, 1.0) } else { 0.0 };
        if frac > 0.0 {
            theme::fill(ui.renderer, [br[0], br[1], br[2] * frac, br[3]], 4.0 * s, c, 1.0);
        }
        // the Father's ward (`ward.rs`)
        if let Some(cover) = crate::ward::cover(max, ward) {
            theme::fill(ui.renderer, [br[0], br[1], br[2] * cover, br[3] * crate::ward::LAYER], 4.0 * s, crate::ward::BAR, 1.0);
        }
        let size = lay.font(10.0);
        let ty = y + (br[3] - size * 1.22) / 2.0;
        ui.label(label, br[0] + 5.0 * s, ty, size, true, color::TEXT);
        let t = format!("{value} / {max}");
        let tw = ui.measure(&t, size, true);
        ui.label(&t, br[0] + br[2] - tw - 5.0 * s, ty, size, true, tone.unwrap_or(color::TEXT));
    };
    let tone = |i: usize| stat_tone(p, i).flatten();
    bar(ui, by, tr("HP"), stat(stat::HP), stat(stat::MAX_HP), 0xE03434, tone(0), stat(crate::ward::WARD));
    bar(ui, by + 18.0 * s, tr("MP"), stat(stat::MP), stat(stat::MAX_MP), 0x3A6FE0, tone(1), 0);
    // the six other stats, each lit in its tone (dim below its maximum); on a card kept open,
    // the one under the mouse shows its value (`draw_overlay`)
    let chips = player_card_chips(lay, p, r);
    let cw = chips[0][2];
    for (k, (label, value)) in card_stats(p).into_iter().enumerate() {
        let cr = chips[k];
        let t = tone(k + 2);
        let lit = value.is_some() && mouse.is_some_and(|m| inside(cr, m));
        theme::fill(ui.renderer, cr, 4.0 * s, t.unwrap_or(color::CHIP), if lit { 0.5 } else if t.is_some() { 0.22 } else { 1.0 });
        let size = lay.font(9.5);
        let lw = ui.measure(label, size, true);
        ui.label(label, cr[0] + (cw - lw) / 2.0, cr[1] + (cr[3] - size * 1.22) / 2.0, size, true, t.unwrap_or(color::TEXT_MUTED));
    }
    // The equipment, in slots.
    let slots = player_card_slots(lay, p, r);
    for i in 0..4u8 {
        let sr = slots[i as usize];
        let item = p.stat_int(slot_stat(i)).unwrap_or(-1);
        ui.slot_box(sr, if item > 0 { crate::screens::tier_edge(ui.data, item) } else { None }, false, s);
        if item > 0 {
            ui.item_icon(item, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s);
            draw_item_marks(ui, slot_imprints(p, i), slot_corruption(p, i) != [0; 4], sr, s);
            crate::shiny::mark_data(ui, p.stat_str(slot_data_stat(i)).unwrap_or(""), sr, s);
        }
    }
    let pet_slot = player_card_pet_slot(lay, p, r);
    draw_pet_slot(ui, pet, pet_slot, mouse.is_some_and(|m| inside(pet_slot, m)), s);
    let stone = pet.and_then(|p| pet_stone(ui.data, p.object_type));
    let hint = if pinned { tr("Hover an item to see it, right-click to close") } else { tr("Right-click to keep open") };
    ui.label(hint, x, slots[0][1] + 44.0 * s, lay.font(10.0), false, color::TEXT_MUTED);
    stone
}
