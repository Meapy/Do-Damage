//! An item's tooltip (`EquipmentToolTip`): the same parts in the same order for every item, any
//! it lacks left out.
//!
//! 1. Its name, then its tag and type ("T8 · Poison · Assassin", the class when only one uses it).
//! 2. What it does: its numbers with every bonus counted in (Attack for weapons and ability shots,
//!    Wisdom, imprints, corruption, a Realmforged temper; not Damaging, Berserk, the Realm Bond or
//!    an enemy's Armor Broken). Blue when something changed one, ▲ or ▼ beside one better or worse
//!    than what's worn.
//! 3. Keywords, one meaning each: Pierce, Ignores Defense, Stacks, Inflicts Dazed (4s).
//! 4. MP Cost, Cooldown, Fame Bonus.
//! 5. Its powers, each led by its trigger (`TRIGGERS`), then its chance, condition or cooldown.
//! 6. On Equip: its stats in the stat screen's order, four to a row.
//! 7. Its imprints, corruption and Realmforged bands, which say only what each one is.
//! 8. Details: what went into the numbers, all of it while Shift is held.
//! 9. Its flavour, then binding, who uses it, how to use it and who drew it.
//!
//! An item's own rows come from its `<ExtraTooltipData>` (written by hand, or by the content
//! scripts): an `<EffectInfo>` named for a trigger is a power, with `when` its chance, condition or
//! cooldown and `description` what it does; one named "Details" is a line in Details; any other is
//! a row of what it does, `name` then `description`, one with no name under a row going on in its
//! value column. A `<Keyword>` adds a keyword.

use crate::hud::{
    class_slot_types, corruption_lines, group_digits, imprint_lines, pet_size_name, realm_lines, slot_stat, slot_type_name,
    stat_name, Line, LineKind, PetStone, SlotKind, STAT_IDS,
};
use crate::i18n::{tf, tn, tr};
use crate::theme::{self, color};
use bsk_data::shiny::Shiny;
use bsk_data::xml::Element;
use bsk_data::{GameData, ObjectDesc};
use crate::hud::stat;
use bsk_world::GameObj;
use std::sync::atomic::{AtomicBool, Ordering};

/// An item's own number, nothing changed it.
pub(crate) const VALUE: u32 = 0xFFFF8F;
/// A number changed by the reader's stats, imprints, corruption or temper.
pub(crate) const MODIFIED: u32 = 0x7FD8FF;
/// Its flavour.
pub(crate) const DESCRIPTION: u32 = 0xA9A3C2;
/// Worse than what's worn (better is `color::GOOD`).
pub(crate) const WORSE: u32 = 0xFF7A8C;
/// Before a piece's text: a ▲ (better than what's worn) or ▼ (worse) drawn in its colour, as
/// the font has neither (`hud::draw_tooltip`).
pub(crate) const UP: char = '\u{E000}';
pub(crate) const DOWN: char = '\u{E001}';

/// The words a power may start with, in the order they're listed in the item notes; "Every 2nd
/// Shot" and the like are matched by form (`is_trigger`).
pub const TRIGGERS: [&str; 9] = ["On Use", "On Shoot", "On Hit", "When Hit", "On Kill", "On Ability Use", "While Held", "When Released", "Passive"];

/// Whether an `<EffectInfo>` name is a trigger: one of `TRIGGERS`, or "Every 2nd Shot".
pub fn is_trigger(name: &str) -> bool {
    TRIGGERS.contains(&name) || name.strip_prefix("Every ").and_then(|r| r.strip_suffix(" Shot")).is_some_and(|n| n.trim_start_matches(char::is_numeric).len() == 2)
}

/// Whether Shift is held: Details shows all of itself (set by the window's key handling).
static DETAILS_HELD: AtomicBool = AtomicBool::new(false);

pub fn set_details_held(held: bool) {
    DETAILS_HELD.store(held, Ordering::Relaxed);
}

fn details_held() -> bool {
    DETAILS_HELD.load(Ordering::Relaxed)
}

/// What an item in a slot carries beyond its type, all of it shown in its tooltip.
#[derive(Clone, Copy, Default)]
pub struct ItemState<'a> {
    pub imprints: [u32; 4],
    pub corruption: [i32; 4],
    /// A staff's reversed shots.
    pub reversed: bool,
    /// Its slot's data (a Realmforged item's form, temper and chronicle).
    pub data: &'a str,
    /// We're in a realm (the Realm Bond).
    pub bond: bool,
    pub pet: PetStone,
    /// The doses left, when the slot says.
    pub doses: Option<i32>,
    /// Whose it is, for the Apotheosis imprints' share of their stats.
    pub owner: Option<&'a GameObj>,
}

impl<'a> ItemState<'a> {
    /// All that an item's data (`ItemData` JSON) says, `owner` as `ItemState::owner` has it.
    pub fn of(data: &'a str, owner: Option<&'a GameObj>) -> Self {
        use bsk_data::imprint;
        ItemState { imprints: imprint::parse(data), corruption: imprint::corruption(data), reversed: imprint::reversed(data), data, owner, ..Default::default() }
    }
}

pub fn item_tooltip(data: &GameData, item: i32, me: Option<&GameObj>, kind: SlotKind) -> Vec<Line> {
    item_tooltip_with(data, item, me, kind, &ItemState::default())
}

/// `item_tooltip` for an item carrying these imprints (ours, when `me` is given).
pub fn item_tooltip_imprinted(data: &GameData, item: i32, me: Option<&GameObj>, kind: SlotKind, imprints: [u32; 4]) -> Vec<Line> {
    item_tooltip_with(data, item, me, kind, &ItemState { imprints, owner: me, ..Default::default() })
}

/// `item_tooltip` for a pet stone holding `xp` of food, its pet grown `grown` sizes and tuned
/// `tune` (`pet_xp`): its pet's size and level, and its damage and healing at that level and at its
/// last (`petlevels`), in green once it's grown.
pub fn item_tooltip_pet(data: &GameData, item: i32, me: Option<&GameObj>, kind: SlotKind, pet: PetStone) -> Vec<Line> {
    item_tooltip_with(data, item, me, kind, &ItemState { pet, ..Default::default() })
}

/// "Label  value", the label in its column: `value` its pieces.
fn row(label: &str, value: Vec<(String, u32)>) -> Line {
    let mut pieces = vec![(label.to_owned(), color::TEXT_DIM)];
    pieces.extend(value);
    Line { kind: LineKind::Column, ..Line::of(pieces, 13.0, false) }
}

/// A value's piece: blue when something changed it.
fn val(text: impl Into<String>, changed: bool) -> (String, u32) {
    (text.into(), if changed { MODIFIED } else { VALUE })
}

/// A number as players read it: its digits grouped, at most two decimals.
pub(crate) fn num(v: f64) -> String {
    let r = (v * 100.0).round() / 100.0;
    if r.fract() == 0.0 && r.abs() < 2e9 {
        group_digits(r as i32)
    } else {
        format!("{r}")
    }
}

/// A time: "4.5s", or "15 min" from two minutes on.
pub(crate) fn secs(v: f64) -> String {
    if v >= 120.0 && v % 60.0 == 0.0 {
        return tf!("{v} min", v = num(v / 60.0));
    }
    tf!("{v}s", v = num(v))
}

pub(crate) fn tiles(v: f64) -> String {
    if v == 1.0 {
        return tn!(1, "{n} tile|{n} tiles");
    }
    tf!("{v} tiles", v = num(v))
}

/// A damage roll's span, "400–500" (one number when they're the same).
fn span(lo: i32, hi: i32) -> String {
    if lo == hi {
        group_digits(lo)
    } else {
        format!("{}–{}", group_digits(lo), group_digits(hi))
    }
}

/// The ▲ or ▼ piece after a value compared with what's worn, with by how much (`unit` after it):
/// none when there's nothing to compare or they're the same.
fn arrow(mine: Option<f64>, worn: Option<f64>, higher_is_better: bool, unit: &str) -> Option<(String, u32)> {
    let (a, b) = (mine?, worn?);
    if (a - b).abs() < 1e-6 {
        return None;
    }
    let better = (a > b) == higher_is_better;
    let mark = if a > b { UP } else { DOWN };
    Some((format!(" {mark}{}{unit}", num((a - b).abs())), if better { color::GOOD } else { WORSE }))
}

/// What an item's tooltip compares with another's: its own numbers (a Shiny one's rolls among
/// them), before any bonus.
#[derive(Default)]
struct ItemNumbers {
    /// An item was there to compare with.
    present: bool,
    shots: Option<f64>,
    /// The mean of a shot's roll.
    damage: Option<f64>,
    range: Option<f64>,
    rate_of_fire: Option<f64>,
    mp_cost: Option<f64>,
    cooldown: Option<f64>,
    fame_bonus: Option<f64>,
    boosts: Vec<(i32, i32)>,
}

fn item_numbers(desc: &ObjectDesc, shiny: &Shiny) -> ItemNumbers {
    let xml = &desc.xml;
    let up = |v: f64, tenths: i32| v * (1000 + tenths) as f64 / 1000.0;
    let mut n = ItemNumbers { present: true, ..Default::default() };
    if let Some(p) = desc.projectiles.get(&0) {
        n.shots = Some(desc.num_projectiles() as f64);
        n.damage = Some(up((p.min_damage + p.max_damage) as f64 / 2.0, shiny.damage + shiny.power));
        n.range = Some(up(p.speed as f64 * p.lifetime as f64 / 10000.0, shiny.range));
        n.rate_of_fire = Some(up(desc.rate_of_fire(), shiny.rate));
    }
    if xml.has("Usable") {
        n.mp_cost = xml.text_of("MpCost").and_then(|c| c.trim().parse().ok()).map(|c: i32| bsk_data::shiny::mp_cost(c, shiny.mana) as f64);
        n.cooldown = Some(xml.number("Cooldown", 0.5));
    }
    n.fame_bonus = xml.text_of("FameBonus").and_then(|f| f.trim().parse().ok());
    n.boosts = xml
        .children_named("ActivateOnEquip")
        .filter(|a| a.text.trim() == "IncrementStat")
        .map(|b| (b.attr_int("stat", -1), b.attr_int("amount", 0)))
        .chain(shiny.stats.iter().copied())
        .collect();
    n
}

/// What this item is compared with: `None` when there's nothing to compare (it's the one worn,
/// the same item is worn, neither of them Shiny, or we can't wear it); otherwise the item worn in
/// the slot it would go in and its data, `Some(None)` for an empty slot.
fn worn_for<'a>(data: &GameData, item: i32, item_data: &str, me: Option<&'a GameObj>, kind: SlotKind) -> Option<Option<(i32, &'a str)>> {
    if matches!(kind, SlotKind::Equip(_)) {
        return None;
    }
    let me = me?;
    let slot_type = data.objects.get(&(item as u16))?.xml.int("SlotType", 0);
    let types = class_slot_types(data.objects.get(&me.object_type));
    let i = types.iter().take(4).position(|&t| t == slot_type && t != 0)?;
    match me.stat_int(slot_stat(i as u8)).filter(|&w| w > 0) {
        Some(w) => {
            let worn = me.stat_str(crate::hud::slot_data_stat(i as u8)).unwrap_or("");
            let shiny = bsk_data::shiny::is(item_data) || bsk_data::shiny::is(worn);
            (w != item || shiny).then_some(Some((w, worn)))
        }
        None => Some(None),
    }
}

/// The weapon slot types: their tooltips show a rate of fire and damage a second.
const WEAPON_SLOTS: [i32; 8] = [1, 2, 3, 8, 17, 24, 36, 200];

/// The item's tag: its tier ("T8"), "ST", "Enthroned" or "UT", in the tag's colour. None for
/// consumables and the like.
fn tier_tag(xml: &Element) -> Option<(String, u32)> {
    let hidden = ["Consumable", "NoTierTag", "Treasure", "PetFood"];
    if hidden.iter().any(|t| xml.has(t)) {
        return None;
    }
    let color = [("Admin", 0xFC65D0), ("Ethereal", 0xF61D1D), ("Ascended", 0xFF5A5F), ("Legendary", 0xFFC800)]
        .iter()
        .find(|(t, _)| xml.has(t))
        .map(|(_, c)| *c);
    if let Some(tier) = xml.text_of("Tier") {
        Some((format!("T{}", tier.trim()), color.unwrap_or(0xFFFFFF)))
    } else if xml.attr("setType").is_some() {
        Some(("ST".into(), color.unwrap_or(0xF2FF00)))
    } else if xml.has("Ascended") {
        Some((tr("Enthroned").to_owned(), 0xFF5A5F))
    } else {
        Some(("UT".into(), color.unwrap_or(0xE22BC9)))
    }
}

/// The short names of the stats (`STAT_IDS`'s order), as On Equip shows them.
fn short_stat(id: i32) -> &'static str {
    match id {
        0 => tr("HP"),
        3 => tr("MP"),
        20 => tr("ATT"),
        21 => tr("DEF"),
        22 => tr("SPD"),
        28 => tr("DEX"),
        26 => tr("VIT"),
        27 => tr("WIS"),
        _ => tr("Stat"),
    }
}

/// `Player.attackMultiplier` without conditions: what Attack multiplies a shot's damage by.
pub(crate) fn attack_mult(attack: i32) -> f64 {
    0.5 + attack as f64 / 75.0 * 1.5
}

/// `Player.attackFrequency` without conditions: a weapon's volleys a second at a rate of fire of
/// 100%.
pub(crate) fn volleys_a_second(dexterity: i32) -> f64 {
    (0.0015 + dexterity as f64 / 75.0 * 0.0065) * 1000.0
}

/// The server's `UseWisMod`: from 50 Wisdom on, a tome's `useWisMod` numbers grow by a third for
/// every 50 (`value * (1 + wis / 150)`), cut to a whole number (`places` 0) or a tenth.
fn use_wis_mod(value: f64, wis: i32, places: i32) -> f64 {
    if wis < 50 {
        return value;
    }
    let p = 100f64.powi(places);
    let n = ((value * wis as f64 / 150.0 + value) * p).floor() / p;
    if n - n.trunc() >= 1.0 / p {
        (n * 10.0).trunc() / 10.0
    } else {
        n.trunc()
    }
}

/// What a weapon's state does to its shots, as the server has it (`ImprintShot.Of`): imprints on
/// Enthroned gear only, corruption on any weapon but a Realmforged one, a Realmforged weapon's
/// temper (the Realm Bond left out, as it only counts in a realm).
fn item_shot(desc: &ObjectDesc, st: &ItemState) -> bsk_data::imprint::Shot {
    use bsk_data::{imprint, realm};
    let xml = &desc.xml;
    let ascended = xml.has("Ascended");
    if ascended || !xml.has("Realmforged") && (st.corruption != [0; 4] || st.reversed) {
        let set = if ascended { st.imprints } else { [0; 4] };
        imprint::Shot::of(set, xml.int("SlotType", 0), desc.num_projectiles()).corrupted(st.corruption)
    } else if xml.has("Realmforged") {
        let temper = realm::temper(st.data);
        let form = realm::form_name(xml, st.data);
        let reach = match (form, desc.projectiles.get(&0)) {
            (Some("Tesseract"), Some(p)) if realm::awakened(temper) => p.speed * p.lifetime / 1000 + 5,
            _ => 0,
        };
        imprint::Shot::realm(temper, false, reach, form == Some("Lion's Pounce"))
    } else {
        imprint::Shot::default()
    }
}

/// The tooltip's parts as they're built, put together in order by `assemble`.
#[derive(Default)]
struct Tip {
    head: Vec<Line>,
    numbers: Vec<Line>,
    keywords: Vec<String>,
    costs: Vec<Line>,
    effects: Vec<Line>,
    equip: Vec<Line>,
    bands: Vec<Line>,
    /// Each with whether it shows without Shift.
    details: Vec<(Line, bool)>,
    flavour: Vec<Line>,
    foot: Vec<Line>,
}

impl Tip {
    fn keyword(&mut self, k: String) {
        if !k.is_empty() && !self.keywords.contains(&k) {
            self.keywords.push(k);
        }
    }

    fn assemble(self) -> Vec<Line> {
        let mut out = self.head;
        let mut first = self.numbers;
        if !self.keywords.is_empty() {
            first.push(Line { kind: LineKind::Chips, ..Line::of(self.keywords.into_iter().map(|k| (k, color::GOLD)).collect(), 12.0, true) });
        }
        let full = details_held();
        let mut details: Vec<Line> = Vec::new();
        let hidden = self.details.iter().filter(|(_, short)| !short).count();
        if !self.details.is_empty() && (full || hidden < self.details.len()) {
            details.push(heading(tr("Details")));
            details.extend(self.details.into_iter().filter(|(_, short)| full || *short).map(|(l, _)| l));
        }
        if hidden > 0 && !full {
            details.push(Line::new(tr("Hold Shift for the details"), 11.0, false, color::TEXT_MUTED));
        }
        let mut foot = self.flavour;
        foot.extend(self.foot);
        let mut groups = vec![first, self.costs, self.effects, self.equip];
        let bands = self.bands;
        let rest = [details, foot];
        groups.retain(|g| !g.is_empty());
        for g in groups {
            out.push(Line::rule());
            out.extend(g);
        }
        // the bands bring their own bars
        out.extend(bands);
        for g in rest.into_iter().filter(|g| !g.is_empty()) {
            out.push(Line::rule());
            out.extend(g);
        }
        out
    }
}

/// A part's small heading ("ON EQUIP").
fn heading(text: &str) -> Line {
    Line::new(&text.to_uppercase(), 10.5, true, color::TEXT_MUTED)
}

/// A sentence with its numbers in the value colour.
fn sentence(text: &str, size: f32) -> Line {
    let pieces = crate::text::pieces(text)
        .into_iter()
        .map(|w| (w.to_owned(), if w.chars().any(|c| c.is_ascii_digit()) { VALUE } else { color::TEXT }))
        .collect();
    Line::of(pieces, size, false)
}

pub fn item_tooltip_with(data: &GameData, item: i32, me: Option<&GameObj>, kind: SlotKind, st: &ItemState) -> Vec<Line> {
    let Some(desc) = data.objects.get(&(item as u16)) else { return vec![Line::new(tr("Unknown item"), 14.0, true, 0xFFFFFF)] };
    let xml = &desc.xml;
    let slot_type = xml.int("SlotType", 0);
    let gear = slot_type > 0 && slot_type != 10;
    let class = me.and_then(|m| data.objects.get(&m.object_type));
    let class_slots = class_slot_types(class);
    // the character reading it, when they could wear it: its numbers count in their stats
    let wearer = me.filter(|_| gear && class_slots.iter().take(4).any(|&s| s == slot_type));
    let ability = wearer.is_some() && class_slots.get(1) == Some(&slot_type);
    let mut t = Tip::default();

    // Compared with what's worn in its slot.
    let shiny = bsk_data::shiny::parse(st.data);
    let rolls = shiny.clone().unwrap_or_default();
    let mine = item_numbers(desc, &rolls);
    let worn = match worn_for(data, item, st.data, me, kind) {
        None => ItemNumbers::default(),
        Some(None) => ItemNumbers { present: true, ..Default::default() },
        Some(Some((w, worn))) => data.objects.get(&(w as u16)).map(|d| item_numbers(d, &bsk_data::shiny::parse(worn).unwrap_or_default())).unwrap_or_default(),
    };

    // Who can wear it: the classes with its slot type among their four equipment slots.
    let users: Vec<&ObjectDesc> = if gear {
        data.classes.iter().filter_map(|t| data.objects.get(t)).filter(|c| class_slot_types(Some(c)).iter().take(4).any(|&s| s == slot_type)).collect()
    } else {
        Vec::new()
    };
    let one_class = (users.len() == 1 && data.classes.len() > 1).then(|| users[0].display_id.as_str());

    // 1. Name and tag.
    let title_color = [("Admin", 0xFF8BDE), ("Ethereal", 0xFF5A5A), ("Ascended", 0xFF8A8E), ("Legendary", 0xFFE066)]
        .iter()
        .find(|(t, _)| xml.has(t))
        .map_or(0xFFFFFF, |(_, c)| *c);
    if shiny.is_some() {
        t.head.push(Line::new(&tf!("Shiny {item}", item = desc.display_id), 16.0, true, crate::shiny::COLOR));
    } else {
        t.head.push(Line::new(&desc.display_id, 16.0, true, title_color));
    }
    // trades and guides go by the English name
    if desc.display_id != desc.english {
        t.head.push(Line::new(&desc.english, 11.0, false, color::TEXT_MUTED));
    }
    let mut tag: Vec<(String, u32)> = Vec::new();
    if shiny.is_some() {
        tag.push((tr("Shiny UT").to_owned(), crate::shiny::COLOR));
    } else if let Some((text, c)) = tier_tag(xml) {
        tag.push((text, c));
    }
    if gear {
        for part in [Some(slot_type_name(slot_type)), one_class].into_iter().flatten() {
            let sep = if tag.is_empty() { "" } else { " · " };
            tag.push((format!("{sep}{part}"), color::TEXT_DIM));
        }
    }
    if !tag.is_empty() {
        let mut line = Line::of(tag, 13.0, false);
        line.lead_bold = true;
        t.head.push(line);
    }

    // 2 and 3. What it does, and its keywords: the item's own rows first.
    let mut last_was_row = false;
    if let Some(extra) = xml.child("ExtraTooltipData") {
        for info in &extra.children {
            if info.name == "Keyword" {
                t.keyword(crate::content::line(info.text.trim()).to_owned());
                continue;
            }
            if info.name != "EffectInfo" {
                continue;
            }
            let name = info.attr("name").unwrap_or("").trim();
            let text = crate::content::line(info.attr("description").unwrap_or("").trim());
            let when = crate::content::line(info.attr("when").unwrap_or("").trim());
            if is_trigger(name) {
                let mut lead = Line::of(vec![(crate::content::line(name).to_owned(), color::TEXT)], 13.0, false);
                lead.lead_bold = true;
                if !when.is_empty() {
                    lead.pieces.push((format!("  {when}"), color::TEXT_MUTED));
                }
                if !t.effects.is_empty() {
                    t.effects.push(Line::gap());
                }
                t.effects.push(lead);
                if !text.is_empty() {
                    t.effects.push(sentence(text, 12.5));
                }
                continue;
            }
            if name == "Details" {
                t.details.push((sentence(text, 12.0), true));
                continue;
            }
            let name = crate::content::line(name);
            match (name.is_empty(), text.is_empty()) {
                (false, false) => {
                    t.numbers.push(row(name, vec![val(text, false)]));
                    last_was_row = true;
                }
                (true, false) if last_was_row => t.numbers.push(row("", vec![val(text, false)])),
                (true, false) => t.numbers.push(sentence(text, 13.0)),
                (false, true) => {
                    t.numbers.push(Line::new(name, 13.0, true, color::TEXT));
                    last_was_row = false;
                }
                (true, true) => {}
            }
        }
    }

    // A weapon's or an ability's shots.
    let wis_of = |m: &GameObj| m.stat_int(stat::WISDOM).unwrap_or(0);
    let wis_max = bsk_data::wisdom::class_max(class);
    let shoots = xml.children_named("Activate").find(|a| matches!(a.text.trim(), "Shoot" | "BulletNova" | "BulletCreate"));
    if let Some(p) = desc.projectiles.get(&0) {
        let weapon = WEAPON_SLOTS.contains(&slot_type);
        let shot = item_shot(desc, st).shined(if weapon { rolls.damage } else { rolls.power }, rolls.rate, rolls.range);
        // Attack: a weapon's shots and an ability's Shoot; Wisdom: an ability's shots, half
        // when Attack raises them too
        let shoot = shoots.is_some_and(|a| a.text.trim() == "Shoot");
        let att = wearer.filter(|_| weapon || shoot && ability).map(|m| m.stat_int(stat::ATTACK).unwrap_or(0));
        let att_mult = att.map_or(1.0, attack_mult);
        let wis = wearer.filter(|_| ability && shoots.is_some()).map(wis_of);
        let wis_mult = wis.map_or(1.0, |w| bsk_data::wisdom::ability_mult(w, wis_max, shoot));
        let mult = att_mult * wis_mult;
        let roll = |d: i32| (shot.damage(d) as f64 * mult) as i32;
        let (lo, hi) = (roll(p.min_damage), roll(p.max_damage));
        let changed = lo != p.min_damage || hi != p.max_damage;
        let mean = (lo + hi) as f64 / 2.0;
        let mut value = vec![val(span(lo, hi), changed)];
        value.extend(arrow(Some(mean), worn.damage.map(|d| d * mult), true, ""));
        t.numbers.push(row(tr("Damage"), value));
        // a spell's ring, a star's shots
        let own = match shoots.map(|a| a.text.trim()) {
            Some("BulletNova") => shoots.map_or(20, |a| a.attr_int("numShots", 20)),
            Some("BulletCreate") => shoots.map_or(1, |a| a.attr_int("numShots", 1)),
            _ => desc.num_projectiles(),
        };
        let shots = shot.num_projectiles(own);
        let mut value = vec![val(group_digits(shots), shots != own)];
        value.extend(arrow(Some(shots as f64), worn.shots, true, ""));
        t.numbers.push(row(tr("Shots"), value));
        let life = shot.lifetime(p.speed, p.lifetime);
        let range = p.speed as f64 * life as f64 / 10000.0;
        let mut value = vec![val(tiles(range), life != p.lifetime)];
        value.extend(arrow(Some(range), worn.range, true, ""));
        t.numbers.push(row(tr("Range"), value));
        let rof = desc.rate_of_fire() * shot.rate_mult;
        if weapon {
            let mut value = vec![val(format!("{:.0}%", rof * 100.0), shot.rate_mult != 1.0)];
            value.extend(arrow(Some((rof * 100.0).round()), worn.rate_of_fire.map(|r| (r * 100.0).round()), true, "%"));
            t.numbers.push(row(tr("Rate of Fire"), value));
            // damage a second, every shot hitting something with no Defense
            if let Some(m) = wearer {
                let per_sec = volleys_a_second(m.stat_int(stat::DEXTERITY).unwrap_or(0));
                let dps = |mean: f64, shots: f64, rof: f64| mean * shots * rof * per_sec;
                let now = dps(mean, shots as f64, rof);
                let mut value = vec![val(group_digits(now.round() as i32), true)];
                if let (Some(d), Some(n), Some(r)) = (worn.damage, worn.shots, worn.rate_of_fire) {
                    value.extend(arrow(Some(now.round()), Some(dps(d * mult, n, r).round()), true, ""));
                }
                t.numbers.push(row(tr("DPS"), value));
                t.details.push((row(&tf!("Attack {n}", n = att.unwrap_or(0)), vec![val(tf!("×{m} damage", m = num(att_mult)), true)]), true));
                t.details.push((row(&tf!("Dexterity {n}", n = m.stat_int(stat::DEXTERITY).unwrap_or(0)), vec![val(tf!("{n} volleys a second", n = num(per_sec * rof)), true)]), false));
            }
        } else if let Some(a) = att.filter(|_| shoot) {
            t.details.push((row(&tf!("Attack {n}", n = a), vec![val(tf!("×{m} damage", m = num(att_mult)), true)]), true));
        }
        if let Some(w) = wis {
            let pct = (wis_mult - 1.0) * 100.0;
            t.details.push((row(&tf!("Wisdom {n}/{max}", n = w, max = wis_max), vec![val(tf!("+{pct}% damage", pct = num(pct)), true)]), true));
        }
        if changed {
            t.details.push((row(tr("Base"), vec![val(span(p.min_damage, p.max_damage), false)]), true));
            // how it's worked out: the roll, then each bonus
            let mut factors: Vec<String> = shot.damage_percents.iter().map(|p| format!("×{}", num(*p as f64 / 100.0))).collect();
            if shot.shiny_damage != 0 {
                factors.push(format!("×{}", num(1.0 + shot.shiny_damage as f64 / 1000.0)));
            }
            if att_mult != 1.0 {
                factors.push(format!("×{}", num(att_mult)));
            }
            if wis_mult != 1.0 {
                factors.push(format!("×{}", num(wis_mult)));
            }
            t.details.push((row(tr("Damage"), vec![val(format!("{} {}", span(p.min_damage, p.max_damage), factors.join(" ")), false)]), false));
        }
        if life != p.lifetime {
            let base = p.speed as f64 * p.lifetime as f64 / 10000.0;
            t.details.push((row(tr("Range"), vec![val(tf!("{base} at first", base = tiles(base)), false)]), false));
        }
        if weapon && shot.rate_mult != 1.0 {
            t.details.push((row(tr("Rate of Fire"), vec![val(format!("{:.0}% ×{}", desc.rate_of_fire() * 100.0, num(shot.rate_mult)), false)]), false));
        }
        if weapon && wearer.is_some() {
            t.details.push((row(tr("Not counted"), vec![val(tr("Damaging, Berserk, the Realm Bond, Armor Broken"), false)]), false));
        }
        // keywords
        if p.multi_hit && !shot.no_pierce {
            t.keyword(tr("Pierce").to_owned());
        }
        if p.armor_piercing {
            t.keyword(tr("Ignores Defense").to_owned());
        }
        if let Some(px) = xml.children_named("Projectile").find(|e| e.attr_int("id", 0) == 0) {
            // a bleed each hit leaves (<Bleed duration="3">360</Bleed>: 360 over 3s)
            if let Some(b) = px.child("Bleed") {
                let total = b.text.trim().parse::<f64>().unwrap_or(0.0);
                if total > 0.0 {
                    t.numbers.push(row(tr("Bleed"), vec![val(tf!("{damage} over {time}", damage = group_digits(total as i32), time = secs(b.attr_number("duration", 3.0))), false)]));
                }
            }
            for c in px.children_named("ConditionEffect") {
                t.keyword(inflicts(c.text.trim(), c.attr_number("duration", 0.0)));
            }
        }
    }

    // 2. What using it does.
    let share = tome_share_range(xml);
    let mut bases: Vec<String> = Vec::new();
    let mut wis_scaled: Option<f64> = None;
    let mut wis_modded = false;
    // a Blademaster's jacket: what follows its cuts comes only with Thousand Cuts (`Player.BladeArts.cs`)
    let mut cuts = false;
    for a in xml.children_named("Activate") {
        let effect = a.text.trim();
        if std::mem::take(&mut cuts) {
            t.numbers.push(sentence(tr("And with Thousand Cuts:"), 13.0));
        }
        cuts = effect == "BladeArts";
        if effect == "PermaPet" {
            pet_rows(&mut t, a, st.pet);
            continue;
        }
        // Bullet and shot activations some items mark as not for the tooltip; the shots above.
        if a.attr("ignoreOnTooltip") == Some("true") || matches!(effect, "Shoot" | "BulletNova" | "BulletCreate") && desc.projectiles.contains_key(&0) {
            continue;
        }
        // A helper it throws or summons says nothing when the item's own notes tell what it does.
        if matches!(effect, "ObjectToss" | "Pet" | "Create") && xml.child("ExtraTooltipData").is_some() {
            continue;
        }
        let dmg = match (wearer.filter(|_| ability), bsk_data::wisdom::scaling(a)) {
            (Some(m), Some(half)) => bsk_data::wisdom::ability_mult(wis_of(m), wis_max, half),
            _ => 1.0,
        };
        if dmg != 1.0 {
            wis_scaled = Some(dmg);
        }
        let wis = wearer.map(wis_of).filter(|_| a.attr("useWisMod") == Some("true"));
        if wis.is_some_and(|w| w >= 50) {
            wis_modded = true;
        }
        let (mut rows, keywords) = activate_rows(a, share, dmg, wis);
        // a Shiny's power raises what it does
        if rolls.power != 0 {
            let plain = rows;
            rows = activate_rows(&powered(a, rolls.power), share, dmg, wis).0;
            for (r, p) in rows.iter_mut().zip(&plain).filter(|(r, p)| r.value != p.value) {
                r.changed = true;
                r.base = if p.base.is_empty() { p.value.clone() } else { p.base.clone() };
            }
        }
        for r in rows {
            if r.changed && !r.base.is_empty() {
                bases.push(r.base.clone());
            }
            let line = if r.label.is_empty() { sentence(&r.value, 13.0) } else { row(&r.label, vec![val(r.value, r.changed)]) };
            // a tome's heal and aura often reach the same way: once is enough
            if !t.numbers.iter().any(|l| l.pieces == line.pieces) {
                t.numbers.push(line);
            }
        }
        for k in keywords {
            t.keyword(k);
        }
    }
    if let (Some(m), Some(mult)) = (wearer, wis_scaled) {
        let pct = (mult - 1.0) * 100.0;
        t.details.push((row(&tf!("Wisdom {n}/{max}", n = wis_of(m), max = wis_max), vec![val(tf!("+{pct}% damage", pct = num(pct)), true)]), true));
    }
    if let (Some(m), true) = (wearer, wis_modded) {
        let pct = wis_of(m) as f64 / 150.0 * 100.0;
        t.details.push((row(&tf!("Wisdom {n}", n = wis_of(m)), vec![val(tf!("+{pct}% to its heal, reach and time", pct = num(pct.floor())), true)]), true));
    }
    if !bases.is_empty() {
        t.details.push((row(tr("Base"), vec![val(bases.join(" · "), false)]), true));
    }

    // 4. Cost and fame.
    if xml.has("Usable") {
        if let Some(cost) = mine.mp_cost {
            let mut value = vec![val(num(cost), rolls.mana != 0)];
            value.extend(arrow(Some(cost), worn.mp_cost, false, ""));
            t.costs.push(row(tr("MP Cost"), value));
        }
        let cd = xml.number("Cooldown", 0.5);
        let mut value = vec![val(secs(cd), false)];
        value.extend(arrow(Some(cd), worn.cooldown, false, "s"));
        t.costs.push(row(tr("Cooldown"), value));
    }
    if let Some(doses) = xml.text_of("Doses") {
        let left = st.doses.map_or_else(|| doses.trim().to_owned(), |n| n.to_string());
        t.costs.push(row(tr("Doses"), vec![val(left, false)]));
    }
    if let Some(fame) = mine.fame_bonus {
        let mut value = vec![val(format!("{}%", num(fame)), false)];
        value.extend(arrow(Some(fame), worn.present.then(|| worn.fame_bonus.unwrap_or(0.0)), true, "%"));
        t.costs.push(row(tr("Fame Bonus"), value));
    }

    // 6. On Equip, four to a row, each with how it compares beneath.
    let comparing = worn.present;
    let total = |boosts: &[(i32, i32)], stat: i32| boosts.iter().filter(|b| b.0 == stat).map(|b| b.1).sum::<i32>();
    let stats: Vec<i32> = STAT_IDS
        .iter()
        .copied()
        .chain(mine.boosts.iter().map(|b| b.0))
        .filter(|&s| total(&mine.boosts, s) != 0 || comparing && total(&worn.boosts, s) != 0)
        .fold(Vec::new(), |mut v, s| {
            if !v.contains(&s) {
                v.push(s);
            }
            v
        });
    if !stats.is_empty() {
        t.equip.push(heading(tr("On Equip")));
        for four in stats.chunks(4) {
            let mut values = Vec::new();
            let mut marks = Vec::new();
            for &s in four {
                let (amount, other) = (total(&mine.boosts, s), total(&worn.boosts, s));
                let name = if STAT_IDS.contains(&s) { short_stat(s) } else { stat_name(s) };
                values.push((format!("{amount:+} {name}"), if amount == 0 { color::TEXT_MUTED } else if rolls.stats.iter().any(|r| r.0 == s) { MODIFIED } else { VALUE }));
                let mark = if comparing { arrow(Some(amount as f64), Some(other as f64), true, "") } else { None };
                marks.push(mark.map_or((String::new(), 0), |(text, c)| (text.trim_start().to_owned(), c)));
            }
            t.equip.push(Line { kind: LineKind::Cells, ..Line::of(values, 13.0, false) });
            if marks.iter().any(|m| !m.0.is_empty()) {
                t.equip.push(Line { kind: LineKind::Cells, ..Line::of(marks, 11.0, false) });
            }
        }
    }

    // 7. Its Shiny rolls, imprints, corruption and Realmforged bands.
    if let Some(s) = &shiny {
        t.bands.extend(crate::shiny::lines(s));
    }
    t.bands.extend(imprint_lines(data, item, st.imprints, st.owner));
    t.bands.extend(corruption_lines(data, item, st.corruption, st.reversed));
    t.bands.extend(realm_lines(data, item, st.data, st.bond));
    // Sealed by a Hard Mode character
    if bsk_data::realm::sealed(st.data) {
        t.bands.push(Line::gap());
        let by = bsk_data::realm::sealed_by(st.data).and_then(|b| Some((data.objects.get(&b.0)?.display_id.as_str(), b.1, b.2, b.3)));
        let (text, tint) = match by {
            Some((class, _, _, false)) => (tf!("Put here by your Hard Mode {class}, who has died: it's free to take.", class), color::GOOD),
            Some((class, level, fame, true)) => {
                let fame = crate::npc::thousands(fame as i64);
                (tf!("Locked by your Hard Mode {class} (level {level}, {fame} fame): only that character can take it out, until it dies.", class, level, fame), crate::screens::HARD_RED)
            }
            None => (tr("Sealed: only the Hard Mode character that put it there can take it out, until it dies.").to_owned(), crate::screens::HARD_RED),
        };
        t.bands.push(Line::new(&text, 12.0, false, tint));
    }

    // 9. Flavour, then binding, who uses it and how.
    if let Some(d) = xml.lines_of("Description") {
        for l in crate::content::line(&d).lines() {
            t.flavour.push(Line::new(l.trim(), if l.trim().is_empty() { 6.0 } else { 12.5 }, false, DESCRIPTION));
        }
    }
    let mut notes: Vec<String> = Vec::new();
    // Soulbound only marks its loot bag as yours (it still trades); an untradeable one says so
    if xml.has("Soulbound") {
        notes.push(tr("Soulbound").to_owned());
    }
    if desc.untradeable() {
        notes.push(tr("Untradeable").to_owned());
    }
    if !users.is_empty() && one_class.is_none() {
        let full = details_held();
        let yours = me.is_some_and(|m| users.iter().any(|c| c.object_type == m.object_type));
        notes.push(if users.len() == data.classes.len() {
            tr("Usable by every class").to_owned()
        } else if users.len() <= 3 || full {
            tf!("Usable by {classes}", classes = users.iter().map(|c| c.display_id.as_str()).collect::<Vec<_>>().join(", "))
        } else if yours {
            tn!(users.len(), "Usable by {n} classes, yours among them|Usable by {n} classes, yours among them")
        } else {
            tn!(users.len(), "Usable by {n} classes|Usable by {n} classes")
        });
    }
    if xml.has("Consumable") {
        notes.push(tr("Consumed with use").to_owned());
    }
    if kind == SlotKind::Shop {
        // Nothing to do with it until it's bought.
    } else if xml.has("Usable") && matches!(kind, SlotKind::Equip(_)) {
        notes.push(tr("Press [Space] to use").to_owned());
    } else if xml.has("Consumable") || xml.has("InvUse") {
        notes.push(tr("Double-click or shift-click to use").to_owned());
    } else if kind == SlotKind::Container {
        notes.push(tr("Double-click to take").to_owned());
    } else if !matches!(kind, SlotKind::Equip(_)) && gear {
        notes.push(tr("Double-click to equip").to_owned());
    }
    if !notes.is_empty() {
        t.foot.push(Line::new(&notes.join(" · "), 12.0, false, color::TEXT_DIM));
    }
    // taken out of the game's drops (<Unobtainable/> in the item XML)
    if xml.has("Unobtainable") {
        t.foot.push(Line::new(tr("Unobtainable: nothing drops it any more"), 12.0, false, color::TEXT_DIM));
    }
    if let Some(me) = me {
        // (an admin-only class, which holds anything, isn't listed)
        if !users.is_empty() && data.classes.contains(&me.object_type) && !users.iter().any(|c| c.object_type == me.object_type) {
            let class = data.objects.get(&me.object_type).map_or(tr("you"), |c| c.display_id.as_str());
            t.foot.push(Line::new(&tf!("Not usable by {class}", class), 12.0, false, 0xFC8642));
        }
    }
    // A sprite a player drew in the Sprite Editor: who to thank (tools/community_sprites.py)
    if let Some(by) = xml.text_of("SpriteBy").map(str::trim).filter(|b| !b.is_empty()) {
        t.foot.push(Line::new(&tf!("Sprite by {name}", name = by), 12.0, false, theme::color::GOLD));
    }
    t.assemble()
}

/// An `<Activate>` with a Shiny's power in it, `power` tenths of a percent: its damage and its heals
/// or shields, as the server's `ActivateEffect.ScaledTenths`, and its allies' shots.
fn powered(a: &Element, power: i32) -> Element {
    const SCALED: [&str; 7] = ["impactDamage", "totalDamage", "pulseDamage", "pulseHeal", "lanceDamage", "noteDamage", "lineDamage"];
    const AMOUNTS: [&str; 8] = ["Ward", "Forcefield", "FlowStrike", "TidePearl", "Ballad", "DrawGlyph", "Heal", "HealNova"];
    let heals = AMOUNTS.contains(&a.text.trim());
    let mut a = a.clone();
    for (k, v) in &mut a.attrs {
        if SCALED.contains(&k.as_str()) || k == "allyDamage" || k == "amount" && heals {
            let up = |n: &str| n.trim().parse::<i32>().map_or_else(|_| n.to_owned(), |n| bsk_data::shiny::raise(n, power).to_string());
            *v = v.split('-').map(up).collect::<Vec<_>>().join("-");
        }
    }
    a
}

/// "Inflicts Dazed (4s)".
fn inflicts(effect: &str, duration: f64) -> String {
    // a trap or blast that only hurts ("Nothing") inflicts nothing to say
    if effect.is_empty() || effect == "Nothing" {
        return String::new();
    }
    if duration > 0.0 {
        tf!("Inflicts {effect} ({time})", effect = spaced(effect), time = secs(duration))
    } else {
        tf!("Inflicts {effect}", effect = spaced(effect))
    }
}

/// A condition's name with its words apart ("ArmorBroken" as "Armor Broken").
fn spaced(name: &str) -> String {
    let mut out = String::new();
    for (i, c) in name.chars().enumerate() {
        if i > 0 && c.is_uppercase() && !out.ends_with(' ') {
            out.push(' ');
        }
        out.push(c);
    }
    crate::content::line(&out).to_owned()
}

/// A permanent pet's numbers: its size and level, its damage and healing now and at its last
/// level, and what else it does.
fn pet_rows(t: &mut Tip, a: &Element, (xp, grown, tune): PetStone) {
    t.numbers.push(Line::new(tr("Permanent pet"), 13.0, true, color::TEXT));
    // its level (sized pets only): what it does now, and at its last level
    let size = crate::petlevels::grown_size(a.attr("petSize"), grown);
    let max = crate::petlevels::max_level(size);
    // its stone's own last level: a grown pet stays at 100% until it's Oryx-sized
    let base_max = crate::petlevels::max_level(a.attr("petSize"));
    let level = crate::petlevels::level_for(xp, max);
    // its tuning counts only once it's Huge and at its last level (and would at its last)
    let tuned = |level: i32, stat: usize| if crate::petlevels::can_tune(size, level) { crate::petlevels::tune_scale(tune, stat) } else { 1.0 };
    let up_to = |now: String, last: String| if level < max { tf!("{now}, up to {last}", now, last) } else { now };
    if let Some(size) = size {
        t.numbers.push(row(tr("Size"), vec![(pet_size_name(size).to_owned(), if grown > 0 { color::GOOD } else { VALUE })]));
    }
    let grown = if level > 1 { color::GOOD } else { VALUE };
    if max > 1 {
        let text = if level < max { tf!("{level} of {max}", level, max) } else { tf!("{level}, its last", level) };
        t.numbers.push(row(tr("Level"), vec![(text, grown)]));
    }
    if let Some(dps) = a.attr("petDps") {
        let text = match dps.parse::<i32>() {
            Ok(d) => {
                // what it really does (every pet 90% of its level's; an Oryx's or a boss's kit at
                // least `HUGE_FLOOR`), as tuned
                let kit = d as f32 * crate::petlevels::floor(a.attr("petSize"), d);
                let at = |level: i32| crate::petlevels::effective_dps(kit * tuned(level, 0), level, max, base_max);
                let (now, last) = (at(level), at(max));
                up_to(tf!("{dps} per second", dps = group_digits(now)), group_digits(last))
            }
            Err(_) => tf!("{dps} per second", dps),
        };
        t.numbers.push(row(tr("Damage"), vec![(text, grown)]));
    }
    for (stat, key, verb, what) in [(1, "petHp", tr("Heals"), tr("HP")), (2, "petMp", tr("Restores"), tr("MP"))] {
        let Some(amount) = a.attr(key).and_then(|v| v.parse::<i32>().ok()).filter(|&v| v > 0) else { continue };
        let every = a.attr_number(&format!("{key}Ms"), 0.0) / 1000.0;
        let heal = |level| crate::petlevels::effective(crate::petlevels::heal(amount, level, max, base_max, tuned(level, stat)));
        let text = tf!("{amount} {what} every {secs}s", amount = heal(level), what, secs = num(every));
        t.numbers.push(row(verb, vec![(up_to(text, heal(max).to_string()), grown)]));
    }
    // What else it does (its abilities, and what its hits do), "; " between.
    if let Some(effects) = a.attr("petEffects") {
        for effect in effects.split("; ").filter(|e| !e.is_empty()) {
            // a bleed ("Bleeds 83 over 3s") as the pet really does it
            let effect = match effect.strip_prefix("Bleeds ").and_then(|rest| rest.split_once(' ')) {
                Some((n, rest)) => match n.parse::<i32>() {
                    Ok(n) => format!("Bleeds {} {rest}", crate::petlevels::effective(n)),
                    Err(_) => effect.to_string(),
                },
                None => effect.to_string(),
            };
            let effect = crate::content::said(&effect);
            t.numbers.push(row(tr("Also"), vec![(effect, VALUE)]));
        }
    }
}

/// One row of what using an item does: its label (none for a sentence), its value, whether a
/// bonus changed it, and its value before that (for Details).
#[derive(Debug, Clone)]
pub(crate) struct Row {
    pub label: String,
    pub value: String,
    pub changed: bool,
    pub base: String,
}

/// The bad conditions (the server's `Player.NegativeEffs`): a tome keeps these on its user.
const NEGATIVE_EFFECTS: [&str; 16] = [
    "Slowed", "Paralyzed", "Weak", "Stunned", "Confused", "Blind", "Quiet", "ArmorBroken", "Bleeding", "Dazed", "Sick", "Drunk",
    "Hallucinating", "Hexed", "Curse", "Unstable",
];

/// How far a tome's own buffs (ConditionEffectSelf, StatBoostSelf) reach the players around its
/// user: its widest heal or aura, as the server's `TomeShareRange`. 0 for anything but a tome.
pub(crate) fn tome_share_range(xml: &Element) -> f64 {
    if xml.int("SlotType", 0) != 4 {
        return 0.0;
    }
    xml.children_named("Activate")
        .filter(|a| matches!(a.text.trim(), "HealNova" | "ConditionEffectAura" | "ClearConditionEffectAura" | "RemoveNegativeConditions"))
        .map(|a| a.attr_number("range", 0.0))
        .fold(0.0, f64::max)
}

/// How many summons a Summoner keeps out at once (the server's `Player.MaxSummons`).
const MAX_SUMMONS: u32 = 6;

/// How near a Mechanic overclocks their turret, and how much more often it fires then (the
/// server's `Turret.LINK_RANGE` and `OVERCLOCK_PERCENT`).
const TURRET_LINK_RANGE: f64 = 7.0;
const TURRET_OVERCLOCK_PERCENT: f64 = 150.0;

/// A Druid's pearl: its splash's reach, how often its pool pulses, and how much more it heals
/// for each enemy it struck coming home (the server's `PearlSplashRadius`, `TidePearl.PULSE_MS`
/// and `PearlStruckPercent`).
const PEARL_SPLASH: f64 = 2.0;
const PEARL_PULSE_SECS: f64 = 0.5;
const PEARL_STRUCK_PERCENT: i32 = 20;

/// How much more a Monk's burst does and heals for each Chi spent (the server's `ChiPercent`).
const CHI_PERCENT: i32 = 20;

/// A Mechanic's turret's health, its blueprint's `hp` (the server's `Turret.DEFAULT_HP` without).
fn turret_hp(a: &Element) -> f64 {
    a.attr_number("hp", 600.0)
}

/// A summon's or turret's shots, which the port writes on the item's activate (allyDamage a shot,
/// "min-max" if it varies; allyShots a volley; allyMs between volleys): the damage of a shot and
/// how often, then on one enemy a second, before its defense.
fn ally_shot_rows(a: &Element) -> Option<Vec<Row>> {
    let damage = a.attr("allyDamage")?;
    let shots = a.attr_number("allyShots", 1.0);
    let ms = a.attr_number("allyMs", 0.0);
    if ms <= 0.0 {
        return None;
    }
    let mean = match damage.split_once('-') {
        Some((lo, hi)) => (lo.trim().parse::<f64>().ok()? + hi.trim().parse::<f64>().ok()?) / 2.0,
        None => damage.trim().parse::<f64>().ok()?,
    };
    let damage = damage.replace('-', "–");
    let volley = if shots > 1.0 { format!("{damage} ×{shots}") } else { damage };
    Some(vec![
        plain(tr("Damage"), tf!("{volley} every {n}", volley, n = secs(ms / 1000.0))),
        plain(tr("Per second"), num((mean * shots * 1000.0 / ms).round())),
    ])
}

fn plain(label: &str, value: String) -> Row {
    Row { label: label.to_owned(), value, changed: false, base: String::new() }
}

/// What an `<Activate>` does: its rows (damage first) and keywords. `dmg`: what Wisdom multiplies
/// its damage by (1 for none); `wis`: the wearer's Wisdom, for a tome's `useWisMod` numbers;
/// `share`: how far a tome's own buffs reach (`tome_share_range`).
pub(crate) fn activate_rows(a: &Element, share: f64, dmg: f64, wis: Option<i32>) -> (Vec<Row>, Vec<String>) {
    let effect = a.text.trim();
    let num_of = |k: &str| a.attr_number(k, 0.0);
    let has = |k: &str| a.attr(k).is_some();
    let text = |k: &str| a.attr(k).unwrap_or("").to_owned();
    let area = || if has("radius") { num_of("radius") } else { num_of("range") };
    // its damage, with Wisdom: (shown, changed, base)
    let hurt = |k: &str| {
        let base = num_of(k);
        let now = (base * dmg).floor();
        (num(now), now != base, num(base))
    };
    // a tome's number Wisdom raises (`useWisMod`): whole numbers (0 places) or tenths
    let modded = |k: &str, places: i32| {
        let base = num_of(k);
        match wis.filter(|_| a.attr("useWisMod") == Some("true")) {
            Some(w) => (use_wis_mod(base, w, places), use_wis_mod(base, w, places) != base, base),
            None => (base, false, base),
        }
    };
    let row = |l: &str, v: String| plain(l, v);
    let hurt_row = |l: &str, k: &str| {
        let (v, changed, base) = hurt(k);
        Row { label: l.to_owned(), value: v, changed, base }
    };
    let mut keywords: Vec<String> = Vec::new();
    let mut rows: Vec<Row> = match effect {
        // Poison ignores defense and stacks (the server's `PoisonEnemy`).
        "PoisonGrenade" => {
            let mut r = Vec::new();
            if num_of("impactDamage") > 0.0 {
                r.push(hurt_row(tr("Splash"), "impactDamage"));
            }
            if num_of("totalDamage") > 0.0 {
                let (v, changed, base) = hurt("totalDamage");
                let time = secs(num_of("duration"));
                r.push(Row { label: tr("Poison").to_owned(), value: tf!("{damage} over {time}", damage = v, time = time.clone()), changed, base: tf!("{damage} over {time}", damage = base, time) });
            }
            r.push(row(tr("Radius"), tiles(num_of("radius"))));
            keywords.push(tr("Poison ignores Defense").to_owned());
            keywords.push(tr("Stacks").to_owned());
            r
        }
        "VampireBlast" => vec![hurt_row(tr("Damage"), "totalDamage"), row(tr("Radius"), tiles(num_of("radius"))), row("", tr("Heals you and allies nearby").into())],
        "Trap" => {
            keywords.push(inflicts(a.attr("condEffect").unwrap_or("Slowed"), if has("condDuration") { num_of("condDuration") } else { 5.0 }));
            // a trap that only lays its condition (a healing snare) has no damage to show
            let mut r = if num_of("totalDamage") > 0.0 { vec![hurt_row(tr("Damage"), "totalDamage")] } else { Vec::new() };
            r.push(row(tr("Radius"), tiles(num_of("radius"))));
            r
        }
        "Lightning" => {
            let mut r = vec![hurt_row(tr("Damage"), "totalDamage"), row(tr("Targets"), tf!("up to {n}", n = num_of("maxTargets")))];
            if num_of("decrDamage") > 0.0 {
                r.push(row(tr("Each next target"), tf!("{n} less", n = num_of("decrDamage"))));
            }
            r
        }
        "SamuraiAbility" | "DazeBlast" | "TomeDamage" => vec![hurt_row(tr("Damage"), "totalDamage"), row(tr("Radius"), tiles(area()))],
        // a Mechanic's turret (the server's `Turret.cs`: it has allyMs) or an ally of its own
        "BuildTower" => {
            let mut r = ally_shot_rows(a).unwrap_or_default();
            if num_of("allyMs") > 0.0 {
                let every = (num_of("allyMs") * 100.0 / TURRET_OVERCLOCK_PERCENT / 10.0).round() / 100.0;
                r.push(row(tr("Overclocked"), tf!("every {n} within {range} of you", n = secs(every), range = tiles(TURRET_LINK_RANGE))));
                if num_of("totalDamage") > 0.0 {
                    let (v, changed, base) = hurt("totalDamage");
                    r.push(Row { label: tr("Self-destructs").to_owned(), value: tf!("{n} damage within {range}", n = v, range = tiles(num_of("radius"))), changed, base });
                }
                r.push(row(tr("Falloff"), tf!("full damage within {near}, half at its farthest", near = tiles(bsk_world::combat::TURRET_FALLOFF_NEAR))));
                r.push(row(tr("Built"), tf!("where you aim, up to {range} away", range = tiles(if has("range") { num_of("range") } else { 8.0 }))));
                // its health wears down over its duration (the server's `Turret.cs`)
                r.push(row(tr("HP"), tf!("{n}, wearing down over {time}", n = num(turret_hp(a)), time = secs(num_of("duration")))));
                r.push(row("", tr("Allies' heals and buffs reach it").to_owned()));
                r.push(row("", tf!("Up to {n} out at once", n = if has("amount") { num_of("amount") } else { 3.0 })));
            } else {
                r.push(row(tr("Builds"), tf!("{effect} for {time}", effect = crate::content::name(&text("objectId")), time = secs(num_of("duration")))));
            }
            r
        }
        // a Druid's pearl (the server's `TidePearl.cs`, `Player.TidePearls.cs`)
        "TidePearl" => {
            let (splash, c1, b1) = hurt("impactDamage");
            let (pulse, c2, b2) = hurt("pulseDamage");
            let (home, c3, b3) = hurt("totalDamage");
            let mut r = vec![
                row(tr("Thrown"), tf!("where you aim, up to {range} away", range = tiles(if has("range") { num_of("range") } else { 8.0 }))),
                Row { label: tr("Splash").to_owned(), value: tf!("{n} damage within {range}", n = splash, range = tiles(PEARL_SPLASH)), changed: c1, base: b1 },
                row(tr("Pool"), tf!("{range} for {time}", range = tiles(num_of("radius")), time = secs(num_of("duration")))),
                Row { label: tr("Each pulse").to_owned(), value: tf!("{n} damage, slowing, every {time}", n = pulse, time = secs(PEARL_PULSE_SECS)), changed: c2, base: b2 },
            ];
            keywords.push(tr("Ignores Defense").to_owned());
            if num_of("pulseHeal") > 0.0 {
                r.push(row(tr("Mends allies"), tf!("{n} HP each pulse", n = num_of("pulseHeal"))));
            }
            r.push(Row { label: tr("Recalled").to_owned(), value: tf!("{n} damage to each enemy on its way home", n = home), changed: c3, base: b3 });
            r.push(row(tr("Heals"), tf!("{n} HP when it's back, +{p}% for each enemy it struck (up to double)", n = num_of("amount"), p = PEARL_STRUCK_PERCENT)));
            r.push(row("", tf!("Up to {n} out at once", n = if has("pearls") { num_of("pearls") } else { 1.0 })));
            r.push(row("", tr("One more thrown calls the oldest home").to_owned()));
            r
        }
        // a Monk's fountain (the server's `Player.Flow.cs`)
        "FlowStrike" => {
            let (way, c1, b1) = hurt("totalDamage");
            let (burst, c2, b2) = hurt("impactDamage");
            vec![
                row(tr("Flows"), tf!("where you aim, up to {range} away", range = tiles(num_of("maxDistance")))),
                Row { label: tr("On the way").to_owned(), value: tf!("{n} damage to each enemy you pass", n = way), changed: c1, base: b1 },
                Row { label: tr("Burst").to_owned(), value: tf!("{n} damage within {range}", n = burst, range = tiles(num_of("radius"))), changed: c2, base: b2 },
                row(tr("Heals"), tf!("{n} HP to you and allies within {range}", n = num_of("amount"), range = tiles(num_of("range")))),
                row(tr("Chi"), tf!("+{p}% burst and heal for each Chi spent", p = CHI_PERCENT)),
                row("", tr("Every third punch that lands builds a Chi, up to five").to_owned()),
                row("", tr("All five spent: enemies Armor Broken, you Berserk").to_owned()),
                // (the server's `FlowGuardMs` and `ChiEcho`)
                row("", tr("Untouchable while you flow").to_owned()),
                row("", tr("Each enemy you pass gives back a Chi, up to two").to_owned()),
            ]
        }
        // a King's scepter (the server's `Player.Decree.cs`: `TributeMax`, `TributeHoldMs`,
        // `TributeMpKills`)
        "RoyalDecree" => {
            let (burst, c, b) = hurt("impactDamage");
            vec![
                row(tr("Seal"), tf!("where you aim, up to {range} away", range = tiles(num_of("maxDistance")))),
                Row { label: tr("Burst").to_owned(), value: tf!("{n} damage within {range}", n = burst, range = tiles(num_of("radius"))), changed: c, base: b },
                row(tr("Condemned"), tf!("{time}, taking 5% more damage from everyone", time = secs(num_of("duration")))),
                row(tr("Tribute"), tf!("+{n} damage a shot, ignoring defense, to all who bring one down", n = bsk_proto::stat::TRIBUTE_DAMAGE)),
                row("", tf!("Stacks up to {n}, fading {time} after the last", n = 10, time = secs(10.0))),
                row(tr("Mana"), tf!("{n} MP from each of the first {k} to fall", n = num_of("tributeMp"), k = 3)),
            ]
        }
        // a Vaelith's wings (the server's `Player.Judgement.cs`: the blows caught thrown back)
        "Judgement" => {
            let (lance, c1, b1) = hurt("lanceDamage");
            let (burst, c2, b2) = hurt("impactDamage");
            vec![
                row(tr("Guard"), tf!("{time} folded in your wings: nothing hurts you for {first}, then every hit takes {p}% less", time = secs(num_of("duration")), first = secs(num_of("invuln")), p = a.attr_int("guardPercent", 0))),
                Row { label: tr("Lances").to_owned(), value: tf!("{n} lances, {damage} damage each, up to {range}", n = a.attr_int("blades", 3), damage = lance, range = tiles(num_of("maxDistance"))), changed: c1, base: b1 },
                row(tr("Thrown back"), tf!("Every shot your wings catch flies back at whoever fired it, {p}% of its damage", p = a.attr_int("reflectPercent", 0))),
                Row { label: tr("Burst").to_owned(), value: tf!("{n} damage within {range}", n = burst, range = tiles(num_of("radius"))), changed: c2, base: b2 },
            ]
        }
        // a Blademaster's jacket (the server's `Player.BladeArts.cs`)
        "BladeArts" => {
            use crate::particles::blades::{LINKS, MOMENT_MS, PARTING_RADIUS, STILL_PERCENT, WHIRL_RADIUS};
            keywords.push(tr("Ignores Defense").to_owned());
            let (cut, c1, b1) = hurt("impactDamage");
            let still = num(((num_of("impactDamage") * dmg).floor() * STILL_PERCENT as f64 / 100.0).floor());
            let (storm, c2, b2) = hurt("totalDamage");
            let moment = secs(MOMENT_MS as f64 / 1000.0);
            let reach = tiles(num_of("maxDistance"));
            let mut r = vec![
                Row { label: tr("Gale Cut").to_owned(), value: tf!("Walking toward your aim: {n} damage to everything on its way, {range} far", n = cut.clone(), range = reach), changed: c1, base: b1 },
                row(tr("Whirl Cut"), tf!("Walking sideways: {n} damage within {range} of you, and you're Armored for {time}", n = cut.clone(), range = tiles(WHIRL_RADIUS), time = moment.clone())),
                row(tr("Parting Cut"), tf!("Walking away: {n} damage within {range} of your aim, and you're Speedy for {time}", n = cut, range = tiles(PARTING_RADIUS), time = moment)),
                row(tr("Still Cut"), tf!("Standing still: {n} damage to the enemy nearest your aim", n = still)),
                Row { label: tr("Thousand Cuts").to_owned(), value: tf!("{k} different cuts in a row: {n} more damage within {range} of your aim", k = LINKS, n = storm, range = tiles(num_of("radius"))), changed: c2, base: b2 },
            ];
            if a.attr("carry") == Some("true") {
                r.push(row("", tr("Thousand Cuts take you to where you aim").to_owned()));
            }
            r
        }
        // an Adept's quill (the server's `Player.Glyph.cs`)
        "DrawGlyph" => {
            // (an untiered one's own power is told in its ExtraTooltipData)
            use crate::particles::glyph::{KNOT_PERCENT, MOST, STEP_PERCENT};
            let (glyph, c, b) = hurt("impactDamage");
            vec![
                row(tr("Draws"), tf!("a line of light where you run for {time}, its last {range}; you're Speedy", time = secs(num_of("duration")), range = tiles(num_of("maxDistance")))),
                Row { label: tr("Glyph").to_owned(), value: tf!("Cross your line to close it: {n} damage to every enemy inside, Slowed", n = glyph), changed: c, base: b },
                row("", tf!("Up to {n} in one line, each hitting {p}% harder than the first", n = a.attr_int("glyphs", MOST), p = a.attr_int("step", STEP_PERCENT))),
                row(tr("Grand Glyph"), tr("The last of them leaves its enemies Armor Broken").to_owned()),
                row("", tf!("With no glyph closed in time, the line ties itself off for {p}% damage", p = KNOT_PERCENT)),
            ]
        }
        // a Bard's lute (the server's `Player.Ballad.cs`: `BeatMs`, `NoteMp`, `CrescendoMax`)
        "Ballad" => {
            let beats = (num_of("duration") * 1000.0 / crate::particles::ballad::BEAT_MS as f64).floor().max(1.0) as i32;
            let (pulse, c1, b1) = hurt("pulseDamage");
            let (note, c2, b2) = hurt("noteDamage");
            let (finale, c3, b3) = hurt("impactDamage");
            // a finale of no damage (Vaelith's Final Aria) is the item's own power, told in its
            // ExtraTooltipData; the heal and the fury still come
            let finale = if num_of("impactDamage") > 0.0 {
                Row { label: tr("Finale").to_owned(), value: tf!("In time at the top: {n} damage within {range}; allies healed {heal}, Berserk and at full reach for {time}", n = finale, range = tiles(num_of("radius") * 1.6), heal = num_of("amount"), time = secs(num_of("condDuration"))), changed: c3, base: b3 }
            } else {
                row(tr("Finale"), tf!("In time at the top: allies healed {heal}, Berserk and at full reach for {time}", heal = num_of("amount"), time = secs(num_of("condDuration"))))
            };
            vec![
                Row { label: tr("Song").to_owned(), value: tf!("{n} beats: allies within {party} Inspired, their shots flying {p}% further; a pulse of {damage} damage within {range} on each", n = beats, party = tiles(num_of("range")), p = 25, damage = pulse, range = tiles(num_of("radius"))), changed: c1, base: b1 },
                Row { label: tr("Notes").to_owned(), value: tf!("Use it again on the beat ({mp} MP): {damage} damage where you aim, up to {range}", mp = crate::particles::ballad::NOTE_MP, damage = note, range = tiles(num_of("maxDistance"))), changed: c2, base: b2 },
                row(tr("Crescendo"), tf!("Each note in time a step, up to {max}: allies' shots fly {p}% further a step, and +{n} Attack and Dexterity; a miss loses one", max = crate::particles::ballad::CRESCENDO_MAX, p = 5, n = a.attr_int("harmony", 1))),
                finale,
            ]
        }
        // a Sharklord's oceanic spell (the server's `Player.Maw.cs`: `FrenzyMax`, `FrenzySpeed`,
        // `FrenzyBloodHits`, `MegalodonPercent`)
        "DeepMaw" => {
            let (way, c1, b1) = hurt("totalDamage");
            let (bite, c2, b2) = hurt("impactDamage");
            vec![
                row(tr("Fin"), tf!("where you aim, up to {range} away", range = tiles(num_of("maxDistance")))),
                Row { label: tr("On the way").to_owned(), value: tf!("{n} damage to each enemy in its way", n = way), changed: c1, base: b1 },
                Row { label: tr("Bite").to_owned(), value: tf!("{n} damage within {range}", n = bite, range = tiles(num_of("radius"))), changed: c2, base: b2 },
                row("", tr("Twice as much to the Bloodied (under half health)").to_owned()),
                row(tr("Frenzy"), tf!("+{n} Speed and Dexterity a stack, up to {k}", n = 4, k = crate::particles::maw::FRENZY_MAX)),
                row("", tr("Bites, kills and every fourth shot on the Bloodied add stacks").to_owned()),
                row("", tr("At full Frenzy it's a Megalodon: half again as big, and its bite bleeds").to_owned()),
                row("", tf!("Your shots do {p}% more to the Bloodied", p = bsk_proto::stat::BLOODIED_PERCENT)),
            ]
        }
        // a Palemaster's graft (the server's `Player.PaleHand.cs` and `PaleSoul.cs`)
        "RipSoul" => {
            let (strike, c1, b1) = hurt("impactDamage");
            let (burst, c2, b2) = hurt("totalDamage");
            let mut r = vec![
                Row { label: tr("Hand").to_owned(), value: tf!("{n} damage to an enemy up to {range} away", n = strike, range = tiles(num_of("maxDistance"))), changed: c1, base: b1 },
                row(tr("Its soul"), tf!("dragged out {range} towards you for {time}", range = tiles(num_of("pull")), time = secs(num_of("duration")))),
                row("", tr("Anyone's shots at it hurt the body, against half its defense").to_owned()),
                Row { label: tr("Tears").to_owned(), value: tf!("after {k} damage: {n} within {range} of the body, ignoring defense", k = num(num_of("brim")), n = burst, range = tiles(num_of("radius"))), changed: c2, base: b2 },
                row("", tr("Use it on them again to drag the soul to you and start its time over").to_owned()),
                row(tr("Moves on"), tf!("when the body dies, to the nearest enemy's soul, up to {n} times", n = num(num_of("hops")))),
            ];
            if num_of("tearMp") > 0.0 {
                r.push(row(tr("Restores"), tf!("{n} MP for each soul torn", n = num(num_of("tearMp")))));
            }
            r
        }
        "Summon" => {
            let mut r = vec![row(tr("Summons"), tf!("{effect} for {time}", effect = crate::content::name(&text("objectId")), time = secs(num_of("duration"))))];
            r.extend(ally_shot_rows(a).unwrap_or_default());
            r.push(row("", tf!("Up to {n} out at once", n = MAX_SUMMONS)));
            r
        }
        "Heal" => vec![row(tr("Heals"), tf!("{n} HP", n = num_of("amount")))],
        "Magic" => vec![row(tr("Restores"), tf!("{n} MP", n = num_of("amount")))],
        "HealNova" | "MagicNova" => {
            let (amount, c1, b1) = modded("amount", 0);
            let (range, c2, b2) = modded("range", 1);
            let (label, value, base) = if effect == "HealNova" {
                (tr("Heals"), tf!("{n} HP", n = num(amount)), tf!("{n} HP", n = num(b1)))
            } else {
                (tr("Restores"), tf!("{n} MP", n = num(amount)), tf!("{n} MP", n = num(b1)))
            };
            vec![Row { label: label.to_owned(), value, changed: c1, base }, Row { label: tr("Radius").to_owned(), value: tiles(range), changed: c2, base: tiles(b2) }]
        }
        "Ward" => {
            let (amount, c, b) = modded("amount", 0);
            let mut rows = vec![
                Row { label: tr("Ward").to_owned(), value: tf!("{effect} for {time}", effect = tf!("{n} HP", n = num(amount)), time = secs(num_of("duration"))), changed: c, base: tf!("{n} HP", n = num(b)) },
                row(tr("Radius"), tiles(num_of("range"))),
            ];
            if has("totalDamage") {
                let (v, changed, base) = hurt("totalDamage");
                rows.push(Row { label: tr("When broken").to_owned(), value: tf!("{n} damage within {range}", n = v, range = tiles(num_of("radius"))), changed, base });
            }
            rows
        }
        "Forcefield" => vec![
            row(tr("Damage taken"), tf!("{effect} for {time}", effect = tf!("-{n}%", n = num_of("amount")), time = secs(num_of("duration")))),
            row(tr("Radius"), tiles(num_of("range"))),
        ],
        "StasisBlast" => vec![row(tr("Stasis"), secs(num_of("duration"))), row(tr("Radius"), tiles(if has("radius") { num_of("radius") } else { 3.0 }))],
        "ArmorShred" => vec![
            row(tr("Armor"), tf!("{effect} for {time}", effect = tf!("-{n}% to enemies", n = num_of("amount")), time = secs(num_of("duration")))),
            row(tr("Radius"), tiles(if has("radius") { num_of("radius") } else { 3.0 })),
        ],
        "StatBoostSelf" | "StatBoostAura" => {
            let (amount, c1, b1) = modded("amount", 0);
            let (time, c2, b2) = modded("duration", 1);
            let boost = |n: f64| format!("{:+} {}", n, stat_name(a.attr_int("stat", -1)));
            let mut r = vec![Row {
                label: tr("Grants").to_owned(),
                value: tf!("{effect} for {time}", effect = boost(amount), time = secs(time)),
                changed: c1 || c2,
                base: tf!("{effect} for {time}", effect = boost(b1), time = secs(b2)),
            }];
            if effect == "StatBoostAura" {
                let (range, c, b) = modded("range", 1);
                r.push(Row { label: tr("Radius").to_owned(), value: tiles(range), changed: c, base: tiles(b) });
            } else if share > 0.0 && num_of("amount") > 0.0 {
                r.push(row(tr("Radius"), tiles(share)));
            }
            r
        }
        "ConditionEffectSelf" | "ConditionEffectAura" => {
            // A tome's Speedy is Swift (the server's `SelfCondition`): half Speedy's speed boost.
            let swift = effect == "ConditionEffectSelf" && share > 0.0 && a.attr("effect") == Some("Speedy");
            let name = if swift { crate::content::line("Swift").to_owned() } else { spaced(&text("effect")) };
            let (time, c, b) = modded("duration", 1);
            let mut r = vec![Row {
                label: tr("Grants").to_owned(),
                value: tf!("{effect} for {time}", effect = name.clone(), time = secs(time)),
                changed: c,
                base: tf!("{effect} for {time}", effect = name, time = secs(b)),
            }];
            if effect == "ConditionEffectAura" {
                let (range, c, b) = modded("range", 1);
                r.push(Row { label: tr("Radius").to_owned(), value: tiles(range), changed: c, base: tiles(b) });
            } else if share > 0.0 && !NEGATIVE_EFFECTS.contains(&a.attr("effect").unwrap_or("")) {
                r.push(row(tr("Radius"), tiles(share)));
            }
            if swift {
                r.push(row("", tr("Swift: half the speed boost of Speedy").into()));
            }
            r
        }
        "GenericActivate" => {
            let (time, c1, b1) = modded("duration", 1);
            let (range, c2, b2) = modded("range", 1);
            let mut r = Vec::new();
            if a.attr("target") == Some("enemy") {
                keywords.push(inflicts(&text("effect"), time));
            } else {
                let name = spaced(&text("effect"));
                r.push(Row { label: tr("Grants").to_owned(), value: tf!("{effect} for {time}", effect = name.clone(), time = secs(time)), changed: c1, base: tf!("{effect} for {time}", effect = name, time = secs(b1)) });
            }
            r.push(Row { label: tr("Radius").to_owned(), value: tiles(range), changed: c2, base: tiles(b2) });
            r
        }
        "Teleport" => vec![row(tr("Distance"), tf!("up to {n}", n = tiles(num_of("maxDistance"))))],
        "Decoy" | "MultiDecoy" => vec![row(tr("Decoy"), secs(num_of("duration")))],
        _ => vec![row("", activate_detail(a))],
    };
    if let (Some(cond), false) = (a.attr("condEffect"), effect == "Trap") {
        keywords.push(inflicts(cond, num_of("condDuration")));
    }
    rows.retain(|r| !r.value.is_empty());
    (rows, keywords)
}

/// What an `<Activate>` without rows of its own does, in words, with its numbers
/// (`EquipmentToolTip`'s effect lines); anything else says nothing, its item's rows and flavour
/// telling what it does (a dye, a transform, a star's throw).
fn activate_detail(a: &Element) -> String {
    let effect = a.text.trim();
    let num_of = |k: &str| a.attr_number(k, 0.0);
    let has = |k: &str| a.attr(k).is_some();
    let text = |k: &str| a.attr(k).unwrap_or("").to_owned();
    match effect {
        "IncrementStat" => {
            let mut s = tf!("Permanently +{n} {stat}", n = a.attr_int("amount", 0), stat = stat_name(a.attr_int("stat", -1)));
            // what it stores when the stat is already maxed, when that isn't the whole amount
            // Life and Mana count storeAmount in HP/MP: the server stores a fifth of it as potions
            let store = a.attr_int("storeAmount", 0);
            let store = if matches!(a.attr_int("stat", -1), 0 | 3) { store / 5 } else { store };
            if store > 0 {
                s += &tf!(" (+{store} to potion storage when maxed)", store);
            }
            s
        }
        "OvercapStat" => tf!("+{n} {stat} past its maximum, once maxed (up to 5 of these)", n = a.attr_int("amount", 0), stat = stat_name(a.attr_int("stat", -1))),
        "BulletNova" => tf!("Fires a ring of {n} shots", n = if has("numShots") { num_of("numShots") } else { 20.0 }),
        "BulletCreate" => tf!("Fires {n} shots", n = num_of("numShots")),
        "Shoot" => tr("Fires its shots").to_owned(),
        "ObjectToss" => tf!("Throws a {object}", object = crate::content::name(&text("objectId"))),
        "MonsterToss" => tf!("Throws a {object} to fight for you", object = crate::content::name(&text("objectId"))),
        "Pet" => tf!("Summons the pet {object}", object = crate::content::name(&text("objectId"))),
        "RemoveNegativeConditions" => tf!("Removes negative conditions from allies within {range}", range = tiles(num_of("range"))),
        "RemoveNegativeConditionsSelf" => tr("Removes your negative conditions").to_owned(),
        "ClearConditionEffectAura" => tf!("Removes {effect} from allies within {range}", effect = spaced(&text("effect")), range = tiles(num_of("range"))),
        "ClearConditionEffectSelf" => tf!("Removes {effect}", effect = spaced(&text("effect"))),
        "Fame" => tf!("+{n} fame", n = num_of("amount")),
        "Gold" => tf!("+{n} gold", n = num_of("amount")),
        "CreatePortal" | "Create" => tf!("Opens {object}", object = crate::content::name(&text("id"))),
        "Exchange" => tf!("Gives you a {object}", object = crate::content::name(&text("id"))),
        "MysteryDyes" => tr("Gives you one of the items listed").to_owned(),
        "Backpack" => tr("Gives you a backpack").to_owned(),
        "UnlockSkin" => tr("Unlocks a skin").to_owned(),
        "UnlockPetSkin" => tr("Unlocks a pet skin").to_owned(),
        _ => String::new(),
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::hud::SlotKind;

    fn text(lines: &[Line]) -> Vec<String> {
        lines.iter().map(|l| l.pieces.iter().map(|p| p.0.as_str()).collect()).collect()
    }

    /// The worn ability's numbers with a Shiny's power in them, as the server scales them.
    #[test]
    fn a_shinys_power_raises_damage_and_heals_only() {
        let act = |name: &str, attrs: &[(&str, &str)]| Element {
            name: "Activate".into(),
            attrs: attrs.iter().map(|(k, v)| (k.to_string(), v.to_string())).collect(),
            text: name.into(),
            children: Vec::new(),
        };
        let a = powered(&act("HealNova", &[("range", "5"), ("amount", "150"), ("allyDamage", "100-200")]), 100);
        assert_eq!((a.attr("range"), a.attr("amount"), a.attr("allyDamage")), (Some("5"), Some("165"), Some("110-220")));
        // a stat's boost isn't power
        assert_eq!(powered(&act("StatBoostSelf", &[("amount", "10")]), 100).attr("amount"), Some("10"));
        assert_eq!(powered(&act("VampireBlast", &[("totalDamage", "433"), ("radius", "3")]), 83).attr("totalDamage"), Some("468"));
    }

    /// Every item's tooltip as text, for reading a change to the item XML through:
    /// `BSK_TIPS=<out file> cargo test -p bsk-client dumps_item_tooltips -- --ignored`, with
    /// `BSK_TIPS_ONLY=<id>;<id>` for a few. Columns are split by " | ", keywords by " [ ] ".
    #[cfg(not(target_arch = "wasm32"))]
    #[test]
    #[ignore]
    fn dumps_item_tooltips() {
        let out = std::env::var("BSK_TIPS").expect("BSK_TIPS=<out file>");
        let only: Vec<String> = std::env::var("BSK_TIPS_ONLY").map(|s| s.split(';').map(str::to_owned).collect()).unwrap_or_default();
        let source = bsk_assets::AssetSource::locate().unwrap();
        let manifest = pollster::block_on(source.manifest()).unwrap();
        let data = pollster::block_on(GameData::load(&source, &manifest)).unwrap();
        let mut items: Vec<(&u16, &ObjectDesc)> = data.objects.iter().filter(|(_, d)| d.xml.has("Item")).collect();
        items.sort_by_key(|(t, _)| **t);
        let mut text = String::new();
        for (&t, d) in items {
            if !only.is_empty() && !only.contains(&d.id) {
                continue;
            }
            text.push_str(&format!("## 0x{t:x} {}\n", d.id));
            for l in item_tooltip(&data, t as i32, None, SlotKind::Inventory(0)) {
                let sep = match l.kind {
                    LineKind::Chips => " [ ] ",
                    LineKind::Rule => "----",
                    _ => " | ",
                };
                let parts: Vec<&str> = l.pieces.iter().map(|p| p.0.as_str()).collect();
                text.push_str(&format!("  {}\n", if matches!(l.kind, LineKind::Column | LineKind::Chips | LineKind::Cells) { parts.join(sep) } else if l.kind == LineKind::Rule { sep.to_owned() } else { parts.concat() }));
            }
        }
        std::fs::write(out, text).unwrap();
    }

    fn data(xml: &str) -> GameData {
        let mut data = GameData::default();
        data.add_objects(xml).unwrap();
        data
    }

    #[test]
    fn triggers_are_a_fixed_list() {
        for t in TRIGGERS {
            assert!(is_trigger(t));
        }
        assert!(is_trigger("Every 2nd Shot"));
        assert!(is_trigger("Every 3rd Shot"));
        assert!(is_trigger("Every 10th Shot"));
        assert!(!is_trigger("Every Shot"));
        assert!(!is_trigger("On Taking Damage"));
        assert!(!is_trigger("Cooldown"));
    }

    #[test]
    fn tome_numbers_grow_with_wisdom() {
        // the server's `UseWisMod`: nothing under 50, then a third more for every 50
        assert_eq!(use_wis_mod(160.0, 49, 0), 160.0);
        assert_eq!(use_wis_mod(160.0, 75, 0), 240.0);
        assert_eq!(use_wis_mod(5.5, 75, 1), 8.2);
        assert_eq!(use_wis_mod(4.0, 75, 1), 6.0);
    }

    #[test]
    fn a_poison_reads_the_standard_way() {
        let data = data(
            r#"<Objects>
                <Object type="0x7001" id="Test Poison"><Class>Equipment</Class><Item/><SlotType>18</SlotType><Tier>8</Tier><Usable/>
                    <Activate impactDamage="540" totalDamage="2600" duration="5" radius="7.5">PoisonGrenade</Activate>
                    <MpCost>120</MpCost><FameBonus>6</FameBonus>
                    <ActivateOnEquip stat="27" amount="4">IncrementStat</ActivateOnEquip>
                    <ActivateOnEquip stat="0" amount="60">IncrementStat</ActivateOnEquip>
                    <Description>Toxins.</Description></Object>
            </Objects>"#,
        );
        let lines = item_tooltip(&data, 0x7001, None, SlotKind::Shop);
        let t = text(&lines);
        assert_eq!(t[0], "Test Poison");
        assert!(t[1].starts_with("T8 · Poison"), "{t:?}");
        assert!(t.contains(&"Splash540".to_owned()), "{t:?}");
        assert!(t.contains(&"Poison2,600 over 5s".to_owned()), "{t:?}");
        assert!(t.contains(&"Radius7.5 tiles".to_owned()), "{t:?}");
        assert!(t.contains(&"Poison ignores DefenseStacks".to_owned()), "{t:?}");
        assert!(t.contains(&"Cooldown0.5s".to_owned()), "{t:?}");
        // On Equip in the stat screen's order, HP first
        assert!(t.contains(&"+60 HP+4 WIS".to_owned()), "{t:?}");
        assert!(!t.iter().any(|l| l.contains("sqrs") || l.contains("secs") || l.contains("Impact damage")), "{t:?}");
    }

    #[test]
    fn a_power_leads_with_its_trigger() {
        let data = data(
            r#"<Objects>
                <Object type="0x7002" id="Test Ring"><Class>Equipment</Class><Item/><SlotType>9</SlotType>
                    <ExtraTooltipData>
                        <EffectInfo name="When Hit" when="below 300 HP · 60s cooldown" description="Heals 150 HP."/>
                        <EffectInfo name="Stack limit" description="1"/>
                        <EffectInfo name="Details" description="Counts once."/>
                        <Keyword>Stacks</Keyword>
                    </ExtraTooltipData></Object>
            </Objects>"#,
        );
        let t = text(&item_tooltip(&data, 0x7002, None, SlotKind::Shop));
        assert!(t.contains(&"When Hit  below 300 HP · 60s cooldown".to_owned()), "{t:?}");
        assert!(t.contains(&"Heals 150 HP.".to_owned()), "{t:?}");
        assert!(t.contains(&"Stack limit1".to_owned()), "{t:?}");
        assert!(t.contains(&"Stacks".to_owned()), "{t:?}");
        assert!(t.contains(&"Counts once.".to_owned()), "{t:?}");
    }

    #[test]
    fn a_weapon_says_it_pierces() {
        let data = data(
            r#"<Objects>
                <Object type="0x7003" id="Test Staff"><Class>Equipment</Class><Item/><SlotType>17</SlotType><NumProjectiles>2</NumProjectiles>
                    <Projectile id="0"><ObjectId>Blade</ObjectId><Speed>100</Speed><LifetimeMS>500</LifetimeMS><MinDamage>200</MinDamage><MaxDamage>250</MaxDamage>
                        <MultiHit/><ArmorPiercing/><ConditionEffect duration="4">Dazed</ConditionEffect></Projectile></Object>
            </Objects>"#,
        );
        let t = text(&item_tooltip(&data, 0x7003, None, SlotKind::Shop));
        assert!(t.contains(&"Damage200–250".to_owned()), "{t:?}");
        assert!(t.contains(&"Range5 tiles".to_owned()), "{t:?}");
        assert!(t.contains(&"PierceIgnores DefenseInflicts Dazed (4s)".to_owned()), "{t:?}");
    }

    #[test]
    fn tome_buffs_show_their_reach() {
        let el = |name: &str, text: &str, attrs: &[(&str, &str)], children: Vec<Element>| Element {
            name: name.into(),
            attrs: attrs.iter().map(|(k, v)| (k.to_string(), v.to_string())).collect(),
            text: text.into(),
            children,
        };
        let act = |text: &str, attrs: &[(&str, &str)]| el("Activate", text, attrs, vec![]);
        let tome = |slot: &str| {
            el(
                "Object",
                "",
                &[],
                vec![
                    el("SlotType", slot, &[], vec![]),
                    act("HealNova", &[("amount", "200"), ("range", "5")]),
                    act("ConditionEffectAura", &[("effect", "Healing"), ("range", "6"), ("duration", "6")]),
                ],
            )
        };
        assert_eq!(tome_share_range(&tome("4")), 6.0);
        assert_eq!(tome_share_range(&tome("11")), 0.0);
        let has_radius = |a: &Element, share: f64| activate_rows(a, share, 1.0, None).0.iter().any(|r| r.label == tr("Radius"));
        assert!(has_radius(&act("ConditionEffectSelf", &[("effect", "Speedy"), ("duration", "1.5")]), 6.0));
        assert!(has_radius(&act("StatBoostSelf", &[("stat", "20"), ("amount", "2"), ("duration", "4")]), 6.0));
        assert!(!has_radius(&act("ConditionEffectSelf", &[("effect", "Curse"), ("duration", "4")]), 6.0));
        assert!(!has_radius(&act("StatBoostSelf", &[("stat", "21"), ("amount", "-5"), ("duration", "3")]), 6.0));
        assert!(!has_radius(&act("ConditionEffectSelf", &[("effect", "Speedy"), ("duration", "1.5")]), 0.0));
        // A tome's Speedy is Swift; anything else's stays Speedy.
        let grants = |share: f64| activate_rows(&act("ConditionEffectSelf", &[("effect", "Speedy"), ("duration", "1.5")]), share, 1.0, None).0[0].value.clone();
        assert_eq!(grants(6.0), "Swift for 1.5s");
        assert_eq!(grants(0.0), "Speedy for 1.5s");
    }

    #[test]
    fn rows_say_grants_and_radius() {
        let el = |text: &str, attrs: &[(&str, &str)]| Element {
            name: "Activate".into(),
            attrs: attrs.iter().map(|(k, v)| (k.to_string(), v.to_string())).collect(),
            text: text.into(),
            children: vec![],
        };
        let (rows, _) = activate_rows(&el("ConditionEffectAura", &[("effect", "Healing"), ("range", "5.5"), ("duration", "4"), ("useWisMod", "true")]), 5.5, 1.0, Some(75));
        assert_eq!((rows[0].label.as_str(), rows[0].value.as_str(), rows[0].changed), ("Grants", "Healing for 6s", true));
        assert_eq!((rows[1].label.as_str(), rows[1].value.as_str()), ("Radius", "8.2 tiles"));
        let (rows, keywords) = activate_rows(&el("PoisonGrenade", &[("impactDamage", "100"), ("totalDamage", "1000"), ("duration", "4"), ("radius", "3")]), 0.0, 1.3, None);
        assert_eq!((rows[0].value.as_str(), rows[0].base.as_str()), ("130", "100"));
        assert_eq!(keywords, vec!["Poison ignores Defense".to_owned(), "Stacks".to_owned()]);
    }
}
