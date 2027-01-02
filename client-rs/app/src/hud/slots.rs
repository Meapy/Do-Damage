//! Item slots: which items they hold, the stats they're in, and how they're drawn.

use super::*;

/// Stat ids (`StatData`).
pub mod stat {
    pub const MAX_HP: u8 = 0;
    pub const HP: u8 = 1;
    /// What items add to the maximum HP and MP.
    pub const MAX_HP_BOOST: u8 = 46;
    pub const MAX_MP_BOOST: u8 = 47;
    pub const MAX_MP: u8 = 3;
    pub const MP: u8 = 4;
    pub const NEXT_LEVEL_EXP: u8 = 5;
    pub const EXP: u8 = 6;
    pub const LEVEL: u8 = 7;
    pub const INVENTORY_0: u8 = 8;
    pub const ATTACK: u8 = 20;
    pub const DEFENSE: u8 = 21;
    pub const SPEED: u8 = 22;
    pub const VITALITY: u8 = 26;
    pub const WISDOM: u8 = 27;
    pub const DEXTERITY: u8 = 28;
    pub const TEX1: u8 = 32;
    pub const TEX2: u8 = 33;
    pub const ATTACK_BOOST: u8 = 48;
    pub const DEFENSE_BOOST: u8 = 49;
    pub const SPEED_BOOST: u8 = 50;
    pub const VITALITY_BOOST: u8 = 51;
    pub const WISDOM_BOOST: u8 = 52;
    pub const DEXTERITY_BOOST: u8 = 53;
    pub const CURR_FAME: u8 = 57;
    pub const NEXT_CLASS_QUEST_FAME: u8 = 58;
    pub const HEALTH_POTION_STACK: u8 = 65;
    pub const MAGIC_POTION_STACK: u8 = 66;
    pub const BACKPACK_0: u8 = 67;
    pub const HAS_BACKPACK: u8 = 75;
    pub const TEXTURE: u8 = 76;
    /// The swap-out slots (slots 20-23).
    pub const SWAP_0: u8 = 144;
    /// How far each of a player's eight base stats is maxed, two bits a stat (HP first): 0 below
    /// the class's maximum, 1 at it, 2 past it, 3 all the Infernal potions' way past it. Anyone's,
    /// so the player card shows it; an older server doesn't send it.
    pub const STAT_TONES: u8 = 149;
    /// No stat (`StatDataType.None`).
    pub const NONE: u8 = 255;
}

/// The first swap-out slot: slots 20-23 hold an item ready for equipment slots 0-3.
pub const SWAP_FIRST: u8 = 20;

/// The stat holding inventory slot `slot` (0-11 the inventory, 12-19 the backpack, 20-23
/// the swap-out row).
pub fn slot_stat(slot: u8) -> u8 {
    match slot {
        0..=11 => stat::INVENTORY_0 + slot,
        12..=19 => stat::BACKPACK_0 + slot - 12,
        20..=23 => stat::SWAP_0 + slot - SWAP_FIRST,
        _ => stat::NONE,
    }
}

/// The stat holding inventory slot `slot`'s item data (its imprints): `INVDATA0`-`11`, then
/// `BACKPACKDATA0`-`7`. A bag's slots are 0-7.
pub fn slot_data_stat(slot: u8) -> u8 {
    match slot {
        0..=11 => 122 + slot,
        12..=19 => 134 + slot - 12,
        _ => stat::NONE,
    }
}

/// The imprints on the item in an object's slot.
/// The food in the pet stone in an object's slot (`petlevels::stone_xp`, from its slot's data).
/// With the sizes its pet was grown (`petlevels::stone_grown`) and how it's tuned
/// (`petlevels::stone_tune`).
pub fn pet_xp(data: &GameData, o: &GameObj, slot: u8, item: i32) -> PetStone {
    let json = o.stat_str(slot_data_stat(slot)).unwrap_or("");
    (crate::petlevels::stone_xp(data, item, json), crate::petlevels::stone_grown(json), crate::petlevels::stone_tune(json))
}

/// A pet stone's pet: the food it has eaten, the sizes it was grown and how it's tuned.
pub type PetStone = (i32, i32, [i32; 3]);

/// A pet size's name, as players read it.
pub fn pet_size_name(size: &str) -> &str {
    match size {
        "Tiny" => tr("Tiny"),
        "Small" => tr("Small"),
        "Medium" => tr("Medium"),
        "Large" => tr("Large"),
        "Huge" => tr("Huge"),
        _ => size,
    }
}

pub fn slot_imprints(o: &GameObj, slot: u8) -> [u32; 4] {
    bsk_data::imprint::parse(o.stat_str(slot_data_stat(slot)).unwrap_or(""))
}

/// The corruption of the item in a slot (`bsk_data::imprint::corruption`).
pub fn slot_corruption(o: &GameObj, slot: u8) -> [i32; 4] {
    bsk_data::imprint::corruption(o.stat_str(slot_data_stat(slot)).unwrap_or(""))
}

/// Whether the staff in a slot shoots reversed (`bsk_data::imprint::reversed`).
pub fn slot_reversed(o: &GameObj, slot: u8) -> bool {
    bsk_data::imprint::reversed(o.stat_str(slot_data_stat(slot)).unwrap_or(""))
}

/// The doses left on the item in a slot, from its data (`ItemData.Doses`): only an item of many
/// doses with no next one (the super elixirs) counts them there, and only once it's been used.
pub fn slot_doses(o: &GameObj, slot: u8) -> Option<i32> {
    crate::petlevels::data_int(o.stat_str(slot_data_stat(slot)).unwrap_or(""), "Doses")
}

/// Whether the item in a slot is Shiny (`bsk_data::shiny`).
pub fn slot_shiny(o: &GameObj, slot: u8) -> bool {
    bsk_data::shiny::is(o.stat_str(slot_data_stat(slot)).unwrap_or(""))
}

/// The health and magic potions kept in stacks (`PotionInventoryModel`): item, slot id.
pub const POTIONS: [(i32, u8); 2] = [(2594, 254), (2595, 255)];

/// The most potions a stack holds.
pub const MAX_STACKED: i32 = 10;

/// What a slot holds.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum SlotKind {
    /// One of the four equipment slots, with the class's slot type.
    Equip(i32),
    /// Inventory or backpack, with its number key (1-8).
    Inventory(u8),
    /// A bag's.
    Container,
    /// A potion stack (F, V), holding `count`.
    Potion(i32),
    /// For sale (tooltips only): no hints about using it.
    Shop,
}

/// One slot on the panel.
#[derive(Clone, Copy, Debug)]
pub struct Slot {
    pub owner: i32,
    pub index: u8,
    pub item: i32,
    pub kind: SlotKind,
    /// The item's imprints (`bsk_data::imprint`), by kind: 0 for none.
    pub imprints: [u32; 4],
    /// Its corruption (damage, range, rate of fire, stats; `bsk_data::imprint::corruption`), and
    /// whether a staff's shots are reversed.
    pub corruption: [i32; 4],
    pub reversed: bool,
    /// The doses an item of many doses with no next one (the super elixirs) has left, from its
    /// data (`ItemData.Doses`); none while it's full or for any other item.
    pub doses: Option<i32>,
    /// A Shiny item (`crate::shiny`).
    pub shiny: bool,
    pub(super) rect: [f32; 4],
}

impl Slot {
    /// Where the slot is drawn.
    pub fn rect(&self) -> [f32; 4] {
        self.rect
    }

    pub fn is(&self, other: &Slot) -> bool {
        self.owner == other.owner && self.index == other.index
    }
}

/// `Slot` types (`SlotType` in item XML).
pub fn slot_type_name(t: i32) -> &'static str {
    match t {
        0 => tr("Any"),
        1 => tr("Sword"),
        2 => tr("Dagger"),
        3 => tr("Bow"),
        4 => tr("Tome"),
        5 => tr("Shield"),
        6 => tr("Leather Armor"),
        7 => tr("Armor"),
        8 => tr("Wand"),
        9 => tr("Accessory"),
        10 => tr("Potion"),
        11 => tr("Spell"),
        12 => tr("Holy Seal"),
        13 => tr("Cloak"),
        14 => tr("Robe"),
        15 => tr("Quiver"),
        16 => tr("Helm"),
        17 => tr("Staff"),
        18 => tr("Poison"),
        19 => tr("Skull"),
        20 => tr("Trap"),
        21 => tr("Orb"),
        22 => tr("Prism"),
        23 => tr("Scepter"),
        24 => tr("Katana"),
        25 => tr("Shuriken"),
        // the newer classes' slots
        27 => tr("Wakizashi"),
        28 => tr("Lute"),
        30 => tr("Pearl"),
        32 => tr("Turret"),
        36 => tr("Dual Blades"),
        37 => tr("Jacket"),
        126 => tr("Halo"),
        128 => tr("Scroll"),
        130 => tr("Fountain"),
        132 => tr("Censer"),
        134 => tr("Scepter"),
        136 => tr("Wings"),
        138 => tr("Quill"),
        140 => tr("Graft"),
        200 => tr("Fists"),
        5000 => tr("Oceanic Spell"),
        5005 => tr("Cannon"),
        _ => tr("Item"),
    }
}

/// `Slot.drawBackground`: the silhouette an empty equipment slot shows.
fn slot_type_icon(t: i32) -> Option<(&'static str, u32)> {
    Some(match t {
        1 => ("lofiObj5", 48),
        2 => ("lofiObj5", 96),
        3 => ("lofiObj5", 80),
        4 => ("lofiObj6", 80),
        5 => ("lofiObj6", 112),
        6 => ("lofiObj5", 0),
        7 => ("lofiObj5", 32),
        8 => ("lofiObj5", 64),
        9 => ("lofiObj", 44),
        11 => ("lofiObj6", 64),
        12 => ("lofiObj6", 160),
        13 => ("lofiObj6", 32),
        14 => ("lofiObj5", 16),
        15 => ("lofiObj6", 48),
        16 => ("lofiObj6", 96),
        17 => ("lofiObj5", 112),
        18 => ("lofiObj6", 128),
        19 => ("lofiObj6", 0),
        20 => ("lofiObj6", 16),
        21 => ("lofiObj6", 144),
        22 => ("lofiObj6", 176),
        23 => ("lofiObj6", 192),
        _ => return None,
    })
}

/// The class's `<SlotTypes>` (the first four are the equipment slots).
pub fn class_slot_types(class: Option<&ObjectDesc>) -> Vec<i32> {
    class
        .and_then(|c| c.xml.text_of("SlotTypes"))
        .map(|s| s.split(',').map(|t| t.trim().parse().unwrap_or(0)).collect())
        .unwrap_or_default()
}

/// An item's `<SlotType>`.
pub fn item_slot_type(data: &GameData, item: i32) -> i32 {
    data.objects.get(&(item as u16)).map_or(0, |d| d.xml.int("SlotType", 0))
}

/// Whether a slot of kind `kind` can take `item` (`canHoldItem`): equipment only its type.
pub fn can_hold(data: &GameData, kind: SlotKind, item: i32) -> bool {
    match kind {
        _ if item <= 0 => true,
        SlotKind::Equip(t) => t == 0 || item_slot_type(data, item) == t,
        SlotKind::Potion(_) | SlotKind::Shop => false,
        _ => true,
    }
}

pub(super) fn draw_slot(ui: &mut Ui, lay: &Layout, slot: &Slot, dragged: bool, target: bool, hover: bool, potion_keys: &[String; 2], cooldown: Option<(i32, i32)>) {
    let s = lay.s;
    let [x, y, w, h] = slot.rect;
    let empty = slot.item <= 0 || dragged || matches!(slot.kind, SlotKind::Potion(0));
    let edge = if target {
        Some(color::ACCENT)
    } else if !empty && !matches!(slot.kind, SlotKind::Potion(_)) {
        crate::screens::tier_edge(ui.data, slot.item)
    } else {
        None
    };
    ui.slot_box(slot.rect, edge, hover, s);
    if empty {
        if let SlotKind::Equip(t) = slot.kind {
            if let Some((set, index)) = slot_type_icon(t) {
                ui.silhouette(set, index, x + 6.0 * s, y + 6.0 * s, 28.0 * s, color::SILHOUETTE);
            }
        }
    }
    if !empty {
        ui.item_icon(slot.item, 80, x + w / 2.0, y + h / 2.0, s);
    } else if let SlotKind::Potion(_) = slot.kind {
        // An empty stack shows its potion as a shadow.
        if let Some(src) = ui.data.objects.get(&(slot.item as u16)).and_then(|d| ui.src(&d.texture)) {
            if let Some(rect) = ui.sprites.atlas(src) {
                let add = bsk_render::rgb_f32(color::SILHOUETTE);
                ui.renderer.sprite(rect, Quad::rect(x + 6.0 * s, y + 6.0 * s, 28.0 * s, 28.0 * s), Tint { mul: [0.0, 0.0, 0.0, 1.0], add });
            }
        }
    }
    let small = lay.font(10.0);
    match slot.kind {
        // The number key, small in the corner (inside the imprints' border)
        SlotKind::Inventory(key) => {
            let inset = if (slot.imprints != [0; 4] || slot.corruption != [0; 4]) && !empty { imprint_border(s) } else { 0.0 };
            ui.label(&key.to_string(), x + 4.0 * s + inset * 0.5, y + 2.0 * s + inset * 0.5, small, true, color::TEXT_MUTED)
        }
        SlotKind::Potion(count) => {
            let key = &potion_keys[if slot.index == POTIONS[0].1 { 0 } else { 1 }];
            ui.label(key, x + 4.0 * s, y + 2.0 * s, small, true, color::TEXT_MUTED);
            let c = count.to_string();
            let bw = ui.measure(&c, small, true) + 8.0 * s;
            let bg = if count > 0 { color::ACCENT } else { color::SECONDARY };
            let fg = if count > 0 { color::ACCENT_TEXT } else { color::TEXT_DIM };
            theme::fill(ui.renderer, [x + w - bw - 2.0 * s, y + h - small * 1.3 - 2.0 * s, bw, small * 1.3], small * 0.65, bg, 0.95);
            ui.label(&c, x + w - bw + 2.0 * s, y + h - small * 1.3 - 2.0 * s, small, true, fg);
        }
        _ => {}
    }
    if !empty {
        draw_item_marks(ui, slot.imprints, slot.corruption != [0; 4], slot.rect, s);
        if slot.shiny {
            crate::shiny::mark(ui, slot.rect, s);
        }
    }
    if !empty && !matches!(slot.kind, SlotKind::Potion(_)) {
        let doses = slot.doses.map(|n| n.to_string()).or_else(|| ui.data.objects.get(&(slot.item as u16)).and_then(|d| d.xml.text_of("Doses").or(d.xml.text_of("Quantity")).map(str::to_owned)));
        if let Some(n) = doses {
            let nw = ui.measure(&n, small, true);
            ui.label(&n, x + w - nw - 4.0 * s, y + h - small * 1.3, small, true, color::TEXT);
        }
    }
    if let Some((remaining, total)) = cooldown {
        draw_slot_cooldown(ui, slot.rect, remaining, total, s);
    }
}

pub(super) fn equipment_cooldown(me: &GameObj, data: &GameData, slot: &Slot, now: i32, ability_ms: i32) -> Option<(i32, i32)> {
    let SlotKind::Equip(_) = slot.kind else { return None };
    let id = bsk_proto::stat::equipment_cooldown(slot.index);
    let mut remaining = me.stat_int_remaining(id, now).unwrap_or(0);
    let mut total = me.stat_int(id).unwrap_or(0).max(0);
    if slot.index == 1 && ability_ms > remaining {
        remaining = ability_ms;
        total = data.objects.get(&(slot.item as u16)).map_or(ability_ms, |item| (item.xml.number("Cooldown", 0.5) * 1000.0) as i32).max(ability_ms);
    }
    (remaining > 0).then_some((remaining, total.max(remaining)))
}

fn draw_slot_cooldown(ui: &mut Ui, r: [f32; 4], remaining: i32, total: i32, s: f32) {
    let [x, y, w, h] = r;
    let side = w.min(h);
    let cx = x + w / 2.0;
    let cy = y + h / 2.0;
    let ratio = (remaining as f32 / total.max(1) as f32).clamp(0.0, 1.0);
    theme::fill(ui.renderer, [x + s, y + s, w - 2.0 * s, h - 2.0 * s], 5.0 * s, color::BACKGROUND, 0.72);
    draw_cooldown_ring(ui.renderer, cx, cy, side * 0.39, 2.2 * s, 1.0, color::BORDER_HI, 0.72);
    let ring_color = if remaining <= 1_000 { color::GOLD } else { color::ACCENT_HI };
    draw_cooldown_ring(ui.renderer, cx, cy, side * 0.39, 2.2 * s, ratio, ring_color, 1.0);

    let label = cooldown_label(remaining);
    let label_size = ui.fit_size(&label, side * 0.62, (14.0 * s).max(8.0), true);
    let label_w = ui.measure(&label, label_size, true);
    let badge = [cx - side * 0.34, cy - 8.5 * s, side * 0.68, 17.0 * s];
    theme::fill(ui.renderer, badge, 7.0 * s, color::BACKGROUND, 0.93);
    ui.label(&label, cx - label_w / 2.0, cy - label_size * 0.58, label_size, true, color::TEXT);
}

pub(super) fn cooldown_label(remaining: i32) -> String {
    if remaining < 1_000 {
        let tenths = (remaining.max(1).saturating_add(99) / 100).min(9);
        format!("0.{tenths}")
    } else {
        (remaining.saturating_add(999) / 1_000).to_string()
    }
}

fn draw_cooldown_ring(renderer: &mut Renderer, cx: f32, cy: f32, radius: f32, width: f32, fraction: f32, rgb: u32, alpha: f32) {
    let fraction = fraction.clamp(0.0, 1.0);
    if fraction <= 0.0 || radius <= width / 2.0 {
        return;
    }
    const SEGMENTS: usize = 48;
    let count = (SEGMENTS as f32 * fraction).ceil() as usize;
    let sweep = std::f32::consts::TAU * fraction;
    let step = sweep / count as f32;
    let inner = radius - width;
    let c = bsk_render::rgb_f32(rgb);
    let color = [c[0], c[1], c[2], alpha];
    let white = renderer.white();
    for i in 0..count {
        let a0 = -std::f32::consts::FRAC_PI_2 + i as f32 * step;
        let a1 = a0 + step;
        let (sin0, cos0, sin1, cos1) = (a0.sin(), a0.cos(), a1.sin(), a1.cos());
        let points = [
            [cx + cos0 * radius, cy + sin0 * radius],
            [cx + cos1 * radius, cy + sin1 * radius],
            [cx + cos1 * inner, cy + sin1 * inner],
            [cx + cos0 * inner, cy + sin0 * inner],
        ];
        renderer.triangle_colors(white, [points[0], points[1], points[2]], [[0.5, 0.5]; 3], [color; 3]);
        renderer.triangle_colors(white, [points[0], points[2], points[3]], [[0.5, 0.5]; 3], [color; 3]);
    }
}
