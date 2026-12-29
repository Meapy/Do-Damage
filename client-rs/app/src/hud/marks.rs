//! An item's marks and tooltip lines: imprints, corruption, realm gear.

use super::*;

/// The marks of an item from its slot's data (`ItemData` JSON): its imprints, its corruption, and
/// whether it's Shiny.
pub(crate) fn draw_data_marks(ui: &mut Ui, item_data: &str, r: [f32; 4], s: f32) {
    let corrupted = bsk_data::imprint::corruption(item_data) != [0; 4];
    draw_item_marks(ui, bsk_data::imprint::parse(item_data), corrupted, r, s);
    crate::shiny::mark_data(ui, item_data, r, s);
    if bsk_data::realm::sealed(item_data) {
        draw_seal(ui, r, s);
    }
}

/// A Hard Mode seal (`bsk_data::realm::sealed`): a small red padlock in the slot's top right.
pub(crate) fn draw_seal(ui: &mut Ui, r: [f32; 4], s: f32) {
    let red = crate::screens::HARD_RED;
    let (w, h) = ((8.0 * s).round().max(6.0), (6.0 * s).round().max(5.0));
    let (x, y) = (r[0] + r[2] - w - 2.0 * s, r[1] + 2.0 * s + 4.0 * s);
    let bar = (1.5 * s).round().max(1.0);
    // the shackle: two posts and a bar over the body
    theme::fill(ui.renderer, [x + 1.5 * s, y - 4.0 * s, bar, 4.0 * s], 0.0, red, 1.0);
    theme::fill(ui.renderer, [x + w - 1.5 * s - bar, y - 4.0 * s, bar, 4.0 * s], 0.0, red, 1.0);
    theme::fill(ui.renderer, [x + 1.5 * s, y - 4.0 * s, w - 3.0 * s, bar], 0.0, red, 1.0);
    // the body and its keyhole
    theme::fill(ui.renderer, [x, y, w, h], 1.5 * s, red, 1.0);
    theme::fill(ui.renderer, [x + w / 2.0 - bar / 2.0, y + 1.5 * s, bar, h - 3.0 * s], 0.0, 0x1A0D0E, 1.0);
}

/// The purple of corruption (the Cosmic Anvil): its part of the slot's ring, its tooltip section
/// and the anvil's.
pub const CORRUPTED: u32 = 0xA040FF;

/// An item's imprints and corruption as a border round its slot `r`: a band at the slot's edge in
/// a colour for each it carries, a thin gold line inside it, in the order Offensive (red),
/// Defensive (green), Misc (orange), Apotheosis (light blue) and corruption (purple, good or bad),
/// so up to five. One goes all the way round; two share it half and half, left and right; three
/// take the top's two halves and the bottom; four a quarter each, red at the top left and the last
/// at the bottom right (`theme::part_of`); five a fifth each, clockwise from red at the upper left
/// to purple on the left side (`theme::FIVE_CUTS`). Gold lines part them. Nothing when it has none.
pub(crate) fn draw_item_marks(ui: &mut Ui, imprints: [u32; 4], corrupted: bool, r: [f32; 4], s: f32) {
    use bsk_data::imprint::Kind;
    let mut colours: Vec<(u32, f32)> = Kind::ALL.into_iter().filter(|&k| imprints[k as usize] != 0).map(|k| (k.color(), 1.0)).collect();
    if corrupted {
        colours.push((CORRUPTED, 1.0));
    }
    if colours.is_empty() {
        return;
    }
    let gold = s.round().max(1.0);
    let band = (2.0 * s).round().max(2.0);
    let all = band + gold;
    let r = [r[0].round(), r[1].round(), r[2].round(), r[3].round()];
    let radius = (5.0 * s).max(all);
    // the colours at the edge, a gold line inside them, gold between them
    theme::split_ring(ui.renderer, r, radius, band, &colours);
    theme::split_ring(ui.renderer, [r[0] + band, r[1] + band, r[2] - 2.0 * band, r[3] - 2.0 * band], radius - band, gold, &[(color::GOLD, 1.0)]);
    // a gold line across the band where two parts meet: upright on the top and bottom, flat on the sides
    let across = |(p, flat): ([f32; 2], bool)| {
        if flat {
            let y = if p[1] < r[1] + r[3] / 2.0 { r[1] } else { r[1] + r[3] - band };
            [(p[0] - gold / 2.0).round(), y, gold, band]
        } else {
            let x = if p[0] < r[0] + r[2] / 2.0 { r[0] } else { r[0] + r[2] - band };
            [x, (p[1] - gold / 2.0).round(), band, gold]
        }
    };
    let (top, bottom, left, right) = (
        across(([r[0] + r[2] / 2.0, r[1]], true)),
        across(([r[0] + r[2] / 2.0, r[1] + r[3]], true)),
        across(([r[0], r[1] + r[3] / 2.0], false)),
        across(([r[0] + r[2], r[1] + r[3] / 2.0], false)),
    );
    let lines: Vec<[f32; 4]> = match colours.len() {
        1 => vec![],
        2 => vec![top, bottom],
        3 => vec![top, left, right],
        4 => vec![top, bottom, left, right],
        _ => theme::five_cuts(r).into_iter().map(across).collect(),
    };
    for l in lines {
        theme::fill(ui.renderer, l, 0.0, color::GOLD, 1.0);
    }
}

/// The Corruption section of an item's tooltip (the Cosmic Anvil): each value it moved, better in
/// green and worse in red, and a staff's reversed shots (the numbers above count it in). Nothing
/// when it's not corrupted.
pub fn corruption_lines(data: &GameData, item: i32, corruption: [i32; 4], reversed: bool) -> Vec<Line> {
    let mut lines = Vec::new();
    // any gear the anvil took (Enthroned, or untiered and Realmforged in December)
    if corruption == [0; 4] && !reversed || !data.objects.contains_key(&(item as u16)) {
        return lines;
    }
    lines.push(Line::gap());
    lines.push(Line { band: Some(CORRUPTED), ..Line::new(tr("Corruption"), 13.0, true, CORRUPTED) });
    let rows = [
        (tr("Damage"), corruption[0], "%"),
        (tr("Range"), corruption[1], "%"),
        (tr("Rate of Fire"), corruption[2] * 2, "%"),
        (tr("Stats"), corruption[3], ""),
    ];
    // already counted in the numbers above: here only what it moved
    let mut pieces = Vec::new();
    for (label, value, unit) in rows {
        if value != 0 {
            let colour = if value > 0 { color::GOOD } else { color::DANGER };
            if !pieces.is_empty() {
                pieces.push(("   ".to_owned(), ATTR));
            }
            pieces.push((format!("{label} "), ATTR));
            pieces.push((format!("{value:+}{unit}"), colour));
        }
    }
    if !pieces.is_empty() {
        lines.push(Line::of(pieces, 12.0, false));
    }
    if reversed {
        lines.push(Line::new(tr("Reversed: its shots fly from the end of their range back to you."), 11.0, true, CORRUPTED));
    }
    lines
}

/// A Realmforged item's colour in its tooltip: the realm's violet-gold.
pub const REALMFORGED: u32 = 0xE8B8FF;

/// The Realmforged section of an item's tooltip (`bsk_data::realm`): the form it was forged in
/// and what it does, its temper and whether it has awakened, the other form it can be re-formed
/// into, who forged it, its Chronicle and the Realm Bond. A line's UT gets a line on what the
/// Realmforge makes of it. `item_data` is its slot's data; `bond` whether we're in a realm.
pub fn realm_lines(data: &GameData, item: i32, item_data: &str, bond: bool) -> Vec<Line> {
    use bsk_data::realm;
    let mut lines = Vec::new();
    let Some(desc) = data.objects.get(&(item as u16)) else { return lines };
    let xml = &desc.xml;
    let Some((_, _, _, forged)) = realm::line(xml) else { return lines };
    if !xml.has("Realmforged") {
        lines.push(Line::gap());
        lines.push(Line::new(&tf!("The Realmforge makes it into the {item}.", item = forged), 12.0, false, REALMFORGED));
        return lines;
    }
    lines.push(Line::gap());
    lines.push(Line { band: Some(REALMFORGED), ..Line::new(tr("Realmforged"), 13.0, true, REALMFORGED) });
    let forms = realm::forms(xml);
    let chosen = realm::form(item_data);
    let temper = realm::temper(item_data);
    if let Some(&(name, what, awakened)) = forms.get(chosen) {
        let (name, what, awakened) = (crate::content::line(name), crate::content::line(what), crate::content::line(awakened));
        lines.push(Line::new(name, 13.0, true, color::GOLD));
        lines.push(Line::new(what, 12.0, false, DESCRIPTION));
        if realm::awakened(temper) {
            lines.push(Line::new(&tf!("Awakened: {what}", what = awakened), 12.0, false, color::GOOD));
        } else {
            lines.push(Line::new(&tf!("Awakens at rank III: {what}", what = awakened), 12.0, false, ATTR));
        }
    }
    let ranks = ["", "I", "II", "III", "IV", "V"];
    let rank = if temper > 0 { tf!("Tempered to rank {rank} of V", rank = ranks[temper as usize]) } else { tr("Not tempered yet").to_owned() };
    lines.push(Line::new(&rank, 12.0, false, if temper > 0 { VALUE } else { ATTR }));
    if let Some(&(other, _, _)) = forms.get(1 - chosen) {
        lines.push(Line::new(&tf!("Can be re-formed into {form} at the Realmforge.", form = other), 11.0, false, ATTR));
    }
    let [events, gods, realms] = realm::chronicle(item_data);
    let m = realm::milestone(events);
    if m > 0 {
        lines.push(Line::new(&tf!("{title}: {events} event bosses defeated", title = realm::MILESTONES[m - 1].1, events), 12.0, true, color::GOLD));
    }
    if events + gods + realms > 0 {
        lines.push(Line::new(&tf!("Chronicle: {events} event bosses, {gods} gods, {realms} realms closed", events, gods, realms), 11.0, false, ATTR));
    }
    if let Some(name) = realm::forger(item_data) {
        lines.push(Line::new(&tf!("Forged by {name}", name), 11.0, false, ATTR));
    }
    let weapon = desc.xml.has("Projectile") && !desc.xml.has("Activate");
    let bond_text = if weapon {
        tf!("Realm Bond: +{damage}% damage and +{power}% to its power in a realm", damage = realm::BOND_DAMAGE, power = realm::BOND_POWER)
    } else {
        tf!("Realm Bond: +{power}% to its power in a realm", power = realm::BOND_POWER)
    };
    lines.push(Line::new(&bond_text, 11.0, false, if bond { color::GOOD } else { ATTR }));
    lines
}

/// How far in from a slot's edge its contents start when it carries imprints (their border).
pub(crate) fn imprint_border(s: f32) -> f32 {
    (2.0 * s).round().max(2.0) + s.round().max(1.0)
}

/// An imprint's kind, for players.
pub(crate) fn imprint_kind(kind: bsk_data::imprint::Kind) -> &'static str {
    match kind {
        bsk_data::imprint::Kind::Offensive => tr("Offensive"),
        bsk_data::imprint::Kind::Defensive => tr("Defensive"),
        bsk_data::imprint::Kind::Misc => tr("imprint::Misc"),
        bsk_data::imprint::Kind::Apotheosis => tr("Apotheosis"),
    }
}

/// The Imprints section of an item's tooltip: a bar with its title, each imprint's name in its
/// colour and what it does, then a bar with what they change beyond its shots' numbers (which the
/// tooltip counts them in). Imprints only work on Enthroned gear.
pub fn imprint_lines(data: &GameData, item: i32, imprints: [u32; 4], me: Option<&GameObj>) -> Vec<Line> {
    use bsk_data::imprint::{self, Kind};
    let mut lines = Vec::new();
    let Some(desc) = data.objects.get(&(item as u16)) else { return lines };
    let slot_type = desc.xml.int("SlotType", 0);
    let mut fitting = [0u32; 4];
    for kind in Kind::ALL {
        let value = imprints[kind as usize];
        let Some(imp) = imprint::get(value as i64) else { continue };
        if lines.is_empty() {
            lines.push(Line::gap());
            lines.push(Line { band: Some(color::GOLD), ..Line::new(tr("Imprints"), 13.0, true, color::GOLD) });
        }
        let works = imp.fits(slot_type) && desc.xml.has("Ascended");
        if works {
            fitting[kind as usize] = value;
        }
        let kind_name = imprint_kind(kind);
        let name = if works { format!("{} ({kind_name})", crate::content::line(imp.name)) } else { tf!("{imprint} ({kind}, does nothing here)", imprint = crate::content::line(imp.name), kind = kind_name) };
        lines.push(Line::new(&name, 12.0, true, if works { kind.color() } else { color::TEXT_MUTED }));
        lines.push(Line::new(crate::content::line(imp.description), 11.0, false, color::TEXT_DIM));
        // the Apotheosis of Balance's stats
        if let Some((up, [a, b])) = imp.picks().then(|| imprint::choice(value)).flatten() {
            let name = |i: u8| stat_name(STAT_IDS[i as usize]);
            lines.push(Line::new(&tf!("Raises {stat}; lowers {a} and {b}", stat = name(up), a = name(a), b = name(b)), 11.0, true, kind.color()));
        }
    }
    if lines.is_empty() {
        return lines;
    }
    // what they change beyond the shots' numbers (counted in above): the stats
    let mut diff: Vec<Line> = Vec::new();
    let shot = imprint::Shot::of(fitting, slot_type, desc.num_projectiles());
    if shot.no_pierce && desc.projectiles.contains_key(&0) {
        diff.push(Line::new(tr("Shots no longer pierce"), 12.0, false, color::DANGER));
    }
    // the stats they add, by stat id, in the order they're first added
    let mut added: Vec<(i32, i32)> = Vec::new();
    let mut add = |stat: i32, n: i32| match added.iter_mut().find(|(s, _)| *s == stat) {
        Some((_, v)) => *v += n,
        None => added.push((stat, n)),
    };
    let own = |stat: i32| desc.xml.children_named("ActivateOnEquip").filter(|e| e.attr_int("stat", -1) == stat).map(|e| e.attr_int("amount", 0)).sum::<i32>();
    let guarded = fitting.iter().any(|&v| imprint::id_of(v) == imprint::GUARDIAN_ANGEL);
    for &value in &fitting {
        match imprint::id_of(value) {
            imprint::VIGOR => add(0, 25),
            imprint::BULWARK => {
                add(21, 5);
                add(0, 15);
            }
            imprint::BATTLE_MAGE => add(21, imprint::BATTLE_MAGE_DEFENSE),
            // half again of the ring's own
            imprint::ASCENDANT_MIGHT if !guarded => [20, 22, 28].into_iter().for_each(|st| add(st, own(st).max(0) / 2)),
            imprint::ASCENDANT_WARD if !guarded => [21, 26, 27].into_iter().for_each(|st| add(st, own(st).max(0) / 2)),
            _ => {}
        }
    }
    for (stat, n) in added.into_iter().filter(|&(_, n)| n != 0) {
        diff.push(Line::new(&tf!("+{n} {stat}", n, stat = stat_name(stat)), 12.0, false, color::GOOD));
    }
    // the Apotheosis imprint's share of the player's stats, with their gear as it is now
    if let Some(change) = me.and_then(|me| apotheosis_change(data, me, item, fitting[Kind::Apotheosis as usize])) {
        diff.extend(stat_change_lines(change));
    }
    if guarded {
        diff.push(Line::new(tr("Its own stats become +20 Maximum HP and +1 to every other stat"), 12.0, false, color::DANGER));
    }
    if !diff.is_empty() {
        lines.push(Line { band: Some(color::ACCENT), ..Line::new(tr("With imprints"), 12.0, true, color::TEXT) });
        lines.extend(diff);
    }
    lines
}

/// The boost stat ids by stat index (as [`STAT_IDS`]).
const BOOST_IDS: [u8; 8] = [
    stat::MAX_HP_BOOST,
    stat::MAX_MP_BOOST,
    stat::ATTACK_BOOST,
    stat::DEFENSE_BOOST,
    stat::SPEED_BOOST,
    stat::DEXTERITY_BOOST,
    stat::VITALITY_BOOST,
    stat::WISDOM_BOOST,
];

/// What an item adds to a stat (its `ActivateOnEquip` IncrementStat, by stat id).
fn own_stat(data: &GameData, item: i32, stat: i32) -> i32 {
    data.objects.get(&(item as u16)).map_or(0, |d| {
        d.xml
            .children_named("ActivateOnEquip")
            .filter(|a| a.text.trim() == "IncrementStat" && a.attr_int("stat", -1) == stat)
            .map(|a| a.attr_int("amount", 0))
            .sum()
    })
}

/// What an Apotheosis imprint (a stored value) on an item does to the player's stats, by stat
/// index: worn, with the rest of their gear and boosts as they are now (an item not worn taking the
/// place of the one worn in its slot). None when it's no Apotheosis imprint or doesn't work there.
/// The server scales the boosts last (`BoostStatManager.ApplyImprintScaling`), so what gear adds
/// before that is worked back from the stats shown.
pub fn apotheosis_change(data: &GameData, me: &GameObj, item: i32, value: u32) -> Option<[i32; 8]> {
    use bsk_data::imprint::{self, Kind, Scaling};
    let imp = imprint::get(value as i64).filter(|i| i.kind == Kind::Apotheosis)?;
    let slot = match imp.id {
        imprint::APOTHEOSIS_OF_MIGHT => 0,
        imprint::APOTHEOSIS_OF_WARD => 2,
        _ => 3,
    };
    let works = |item: i32, value: u32| {
        data.objects.get(&(item as u16)).is_some_and(|d| d.xml.has("Ascended") && imprint::get(value as i64).is_some_and(|i| i.fits(d.xml.int("SlotType", 0))))
    };
    if !works(item, value) {
        return None;
    }
    let worn = |s: u8| me.stat_int(slot_stat(s)).filter(|&t| t > 0);
    // the scaling the stats show now, and without the slot's
    let (mut now, mut others) = (Scaling::default(), Scaling::default());
    for s in 0..4u8 {
        let Some(t) = worn(s) else { continue };
        for v in slot_imprints(me, s) {
            if imprint::get(v as i64).is_some_and(|i| i.kind == Kind::Apotheosis) && works(t, v) {
                now.add(v);
                if s != slot {
                    others.add(v);
                }
            }
        }
    }
    let mut with = others;
    with.add(value);
    let swapped = worn(slot) != Some(item);
    let mut out = [0; 8];
    for (i, o) in out.iter_mut().enumerate() {
        let shown = me.stat_int(BOOST_IDS[i]).unwrap_or(0);
        let base = me.stat_int(STAT_IDS[i] as u8).unwrap_or(0) - shown;
        let mut added = now.unboost(i, base, shown);
        if swapped {
            added += own_stat(data, item, STAT_IDS[i]) - worn(slot).map_or(0, |t| own_stat(data, t, STAT_IDS[i]));
        }
        *o = with.boost(i, base, added) - others.boost(i, base, added);
    }
    Some(out)
}

/// A line for each stat a change raises (green) or lowers (red).
fn stat_change_lines(change: [i32; 8]) -> Vec<Line> {
    let mut lines = Vec::new();
    for (i, n) in change.into_iter().enumerate().filter(|&(_, n)| n != 0) {
        let stat = stat_name(STAT_IDS[i]);
        lines.push(if n > 0 {
            Line::new(&tf!("+{n} {stat}", n, stat), 12.0, false, color::GOOD)
        } else {
            Line::new(&tf!("-{n} {stat}", n = -n, stat), 12.0, false, color::DANGER)
        });
    }
    lines
}
