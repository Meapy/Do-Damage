//! The realm's signature lines' Realmforged items (the server's `Shared/resources/RealmLines.cs`,
//! the same numbers): what an item's data says of it (`"Form"`, `"Temper"`, `"Forger"`,
//! `"Chronicle"` in the JSON the server sends per slot), its forms (`<RealmForm>` in its XML), and
//! what tempering and the Realm Bond do to its shots.

use crate::imprint::Shot;
use crate::xml::Element;

pub const MAX_TEMPER: i32 = 5;
/// The rank that awakens a form's power.
pub const AWAKENED_AT: i32 = 3;
/// A weapon's damage a rank of temper, and in a realm, the Bond's, in percent.
pub const TEMPER_DAMAGE: i32 = 4;
pub const BOND_DAMAGE: i32 = 10;
/// A form's power's numbers in a realm, in percent more.
pub const BOND_POWER: i32 = 25;
/// What a rank adds to an ability's numbers, in percent (and a mana point less).
pub const TEMPER_ABILITY: i32 = 2;
/// The Chronicle's milestones: event bosses helped with, and the title each gives.
pub const MILESTONES: [(i32, &str); 4] = [(25, "Blooded"), (100, "Bane"), (500, "Storied"), (2000, "Legendary")];
/// Forging: the cores, Realmstone and fame a UT takes, a Realmforged item, and re-forming one.
pub const UT_COST: (i32, i32, i32) = (30, 120, 750);
pub const FORGED_COST: (i32, i32, i32) = (15, 75, 1500);
pub const REFORM_COST: (i32, i32, i32) = (15, 38, 0);
/// Tempering to each rank (1 to 5): Realmstone, cores and fame; ranks IV and V also an Infernal
/// and an Ascended shard of the item's kind.
pub const TEMPER_COSTS: [(i32, i32, i32); 5] = [(30, 5, 250), (45, 9, 500), (60, 14, 750), (90, 18, 1000), (120, 23, 1500)];

fn field<'a>(data: &'a str, key: &str) -> Option<&'a str> {
    let i = data.find(&format!("\"{key}\""))?;
    Some(data[i + key.len() + 2..].trim_start_matches([':', ' ']))
}

fn int_of(data: &str, key: &str) -> Option<i32> {
    let rest = field(data, key)?;
    let end = rest.find(|c: char| !(c.is_ascii_digit() || c == '-')).unwrap_or(rest.len());
    rest[..end].parse().ok()
}

/// Sealed in the vault by a Hard Mode character (the server's `ItemData.Sealed`): nobody else
/// takes it out until that character dies.
pub fn sealed(data: &str) -> bool {
    int_of(data, "Sealed").is_some()
}

/// Who sealed it (`ItemData.SealedBy`): the Hard Mode character's class, level and base fame, and
/// whether it lived when the vault last opened.
pub fn sealed_by(data: &str) -> Option<(u16, i32, i32, bool)> {
    let rest = field(data, "SealedBy")?.strip_prefix('[')?;
    let v: Vec<i32> = rest[..rest.find(']')?].split(',').filter_map(|n| n.trim().parse().ok()).collect();
    (v.len() >= 4).then(|| (v[0] as u16, v[1], v[2], v[3] != 0))
}

/// The form chosen at the Realmforge: 0 or 1.
pub fn form(data: &str) -> usize {
    usize::from(int_of(data, "Form") == Some(1))
}

/// Its temper rank, 0 to 5.
pub fn temper(data: &str) -> i32 {
    int_of(data, "Temper").unwrap_or(0).clamp(0, MAX_TEMPER)
}

pub fn awakened(temper: i32) -> bool {
    temper >= AWAKENED_AT
}

/// Who forged it.
pub fn forger(data: &str) -> Option<String> {
    let rest = field(data, "Forger")?.strip_prefix('"')?;
    let end = rest.find('"')?;
    Some(rest[..end].to_owned()).filter(|s| !s.is_empty())
}

/// Its Chronicle: event bosses, gods and realm closes it has helped with.
pub fn chronicle(data: &str) -> [i32; 3] {
    let mut out = [0; 3];
    let Some(rest) = field(data, "Chronicle") else { return out };
    let Some(open) = rest.find('[') else { return out };
    let Some(close) = rest[open..].find(']') else { return out };
    for (k, n) in rest[open + 1..open + close].split(',').take(3).enumerate() {
        out[k] = n.trim().parse().unwrap_or(0);
    }
    out
}

/// The milestone reached at `events` event bosses: 0 for none, 1 to 4.
pub fn milestone(events: i32) -> usize {
    MILESTONES.iter().filter(|m| events >= m.0).count()
}

/// A Realmforged item's two forms, as players know them: (name, what it does, what awakening adds).
pub fn forms(xml: &Element) -> Vec<(&str, &str, &str)> {
    xml.children_named("RealmForm").map(|f| (f.attr("name").unwrap_or(""), f.text.as_str(), f.attr("awakened").unwrap_or(""))).collect()
}

/// The name of the form an item is in, if it's Realmforged.
pub fn form_name<'a>(xml: &'a Element, data: &str) -> Option<&'a str> {
    xml.children_named("RealmForm").nth(form(data)).and_then(|f| f.attr("name"))
}

/// What the line it belongs to is: the event, its core, its UT and its Realmforged item.
pub fn line(xml: &Element) -> Option<(&str, &str, &str, &str)> {
    let l = xml.child("RealmLine")?;
    Some((l.attr("event")?, l.attr("core")?, l.attr("ut")?, l.attr("forged")?))
}

/// An ability's numbers after tempering, in percent.
pub fn ability_percent(temper: i32) -> i32 {
    100 + TEMPER_ABILITY * temper.clamp(0, MAX_TEMPER)
}

/// Its mana cost after tempering.
pub fn mp_cost(cost: i32, temper: i32) -> i32 {
    (cost - temper.clamp(0, MAX_TEMPER)).max(0)
}

impl Shot {
    /// A Realmforged weapon's shots (`ImprintShot.Realm`): its temper's damage, then the Realm
    /// Bond's in a realm; `range_tenths` its range when the form reaches further (0 for its own),
    /// and `no_pierce` when the form trades its piercing away (the Lion's Pounce).
    pub fn realm(temper: i32, bond: bool, range_tenths: i32, no_pierce: bool) -> Shot {
        let mut s = Shot::default();
        if temper > 0 {
            s.damage_percents.push(100 + TEMPER_DAMAGE * temper.clamp(0, MAX_TEMPER));
        }
        if bond {
            s.damage_percents.push(100 + BOND_DAMAGE);
        }
        s.range_tenths = range_tenths;
        s.no_pierce = no_pierce;
        s
    }

    /// An ability's own shots at `percent` of their damage (`ImprintShot.Percent`).
    pub fn percent(percent: i32) -> Shot {
        let mut s = Shot::default();
        if percent != 100 {
            s.damage_percents.push(percent);
        }
        s
    }
}

/// What a form's power takes off its ability's own shots, in percent (`FormShotPercent`).
pub fn form_shot_percent(form: &str) -> i32 {
    match form {
        "Ghost Crew" => 95,
        "Dragon's Breath" => 94,
        _ => 100,
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn reads_the_servers_item_data() {
        let d = r#"{"ObjectId":"Realmforged Dirk of Cronus","Stack":0,"MaxStack":0,"Form":1,"Temper":3,"Forger":"Meapy","Chronicle":[30,2,7]}"#;
        assert_eq!((form(d), temper(d), forger(d).as_deref(), chronicle(d)), (1, 3, Some("Meapy"), [30, 2, 7]));
        let bare = r#"{"ObjectId":"Realmforged Dirk of Cronus","Stack":0,"MaxStack":0}"#;
        assert_eq!((form(bare), temper(bare), forger(bare), chronicle(bare)), (0, 0, None, [0; 3]));
        assert_eq!(temper(r#"{"Temper":9}"#), MAX_TEMPER);
        let held = r#"{"ObjectId":"Dirk","Sealed":7,"SealedBy":[782,20,1234,1]}"#;
        assert_eq!((sealed(held), sealed_by(held)), (true, Some((782, 20, 1234, true))));
        assert_eq!((sealed(r#"{"Sealed":7}"#), sealed_by(r#"{"Sealed":7}"#), sealed(bare)), (true, None, false));
    }

    #[test]
    fn tempers_and_bonds_as_the_server_does() {
        // rank 5 in a realm: 120%, then 110%, on the roll
        assert_eq!(Shot::realm(5, true, 0, false).damage(100), 132);
        assert_eq!(Shot::realm(0, false, 0, false).damage(77), 77);
        assert_eq!(Shot::percent(110).damage(1000), 1100);
        assert_eq!((ability_percent(5), mp_cost(100, 3), milestone(99), milestone(100)), (110, 97, 1, 2));
    }
}
