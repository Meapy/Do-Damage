//! Shiny UTs: now and then an untiered item comes out Shiny, different from the plain one by
//! amounts rolled for that copy alone, better all in all though one may be worse (below 0). The client's side of the server's `Shared/resources/ShinyRolls.cs`,
//! whose rolls come in the item's data and are worked out the same way here:
//!
//! - `"Shiny":[version, damage, rate of fire, range, power, mana, quality]`, tenths of a percent
//! - `"ShinyStats":[stat, amount, ...]`, what it adds to the wearer's stats
//! - `"ShinyNo":n`, the how manieth Shiny of this item was found (0: not counted)
//! - `"ShinyBy":"name"`, who found it

/// A Shiny item's rolls. The percentages are in tenths: 85 is 8.5%.
#[derive(Clone, Debug, Default, PartialEq, Eq)]
pub struct Shiny {
    pub damage: i32,
    pub rate: i32,
    pub range: i32,
    pub power: i32,
    /// How much less mana it takes.
    pub mana: i32,
    /// How close its rolls came to the best they can be: 1000 is perfect.
    pub quality: i32,
    /// (stat id, amount), as `<ActivateOnEquip>` has them.
    pub stats: Vec<(i32, i32)>,
    pub number: i32,
    pub finder: String,
}

/// What comes after `"key":` in an item's data.
fn after<'a>(data: &'a str, key: &str) -> Option<&'a str> {
    let i = data.find(&format!("\"{key}\""))?;
    data[i + key.len() + 2..].trim_start().strip_prefix(':').map(str::trim_start)
}

fn list(data: &str, key: &str) -> Option<Vec<i32>> {
    let rest = after(data, key)?.strip_prefix('[')?;
    Some(rest[..rest.find(']')?].split(',').filter_map(|n| n.trim().parse().ok()).collect())
}

/// Whether the item with this data is Shiny.
pub fn is(data: &str) -> bool {
    list(data, "Shiny").is_some_and(|v| !v.is_empty())
}

/// A Shiny item's rolls from its data; none for a plain one.
pub fn parse(data: &str) -> Option<Shiny> {
    let rolls = list(data, "Shiny").filter(|v| !v.is_empty())?;
    let at = |i: usize| rolls.get(i).copied().unwrap_or(0);
    let number = after(data, "ShinyNo").map_or(0, |r| r[..r.find(|c: char| !c.is_ascii_digit()).unwrap_or(r.len())].parse().unwrap_or(0));
    Some(Shiny {
        damage: at(1),
        rate: at(2),
        range: at(3),
        power: at(4),
        mana: at(5),
        quality: at(6),
        stats: list(data, "ShinyStats").unwrap_or_default().chunks_exact(2).map(|p| (p[0], p[1])).collect(),
        number,
        // names are letters only
        finder: after(data, "ShinyBy").and_then(|r| r.strip_prefix('"')).and_then(|r| r.split('"').next()).unwrap_or("").to_owned(),
    })
}

/// `value` raised by so many tenths of a percent, as the server does it (`ShinyRolls.Raise`).
pub fn raise(value: i32, tenths: i32) -> i32 {
    (value as i64 * (1000 + tenths as i64) / 1000) as i32
}

/// An ability's mana cost, so many tenths of a percent less (`ShinyRolls.MpCost`).
pub fn mp_cost(cost: i32, tenths: i32) -> i32 {
    ((cost * (1000 - tenths) + 500) / 1000).max(0)
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::imprint::Shot;

    const DATA: &str = r#"{"ObjectId":"Dirk of Cronus","Stack":0,"MaxStack":0,"Corruption":[2,0,-1,3],"Shiny":[1,83,50,57,0,0,612],"ShinyStats":[0,38,28,2],"ShinyNo":14,"ShinyBy":"Finder"}"#;

    #[test]
    fn reads_the_servers_data() {
        let s = parse(DATA).unwrap();
        assert_eq!((s.damage, s.rate, s.range, s.power, s.mana, s.quality), (83, 50, 57, 0, 0, 612));
        assert_eq!(s.stats, [(0, 38), (28, 2)]);
        assert_eq!((s.number, s.finder.as_str()), (14, "Finder"));
        assert!(is(DATA));
    }

    #[test]
    fn a_plain_item_isnt_shiny() {
        for data in ["", "{}", r#"{"ObjectId":"Shiny","Stack":0}"#, r#"{"Shiny":[]}"#, r#"{"Shiny":null}"#, r#"{"ShinyNo":3}"#] {
            assert!(!is(data) && parse(data).is_none(), "{data}");
        }
        // cut short: whatever is there, and no panic
        assert_eq!(parse(r#"{"Shiny":[1,40],"ShinyStats":[0],"ShinyBy":"#).unwrap().damage, 40);
    }

    /// The same sums as the server's (`Tests/ShinyTests.cs`, AShinyShot and AShinyAbilitysMana):
    /// change both.
    #[test]
    fn the_same_sums_as_the_server() {
        for (roll, life, damage, range, hits, lives) in
            [(100, 1000, 40, 20, 104, 1020), (77, 433, 83, 57, 83, 457), (1999, 7999, 120, 80, 2238, 8638), (1, 1, 119, 79, 1, 1), (77, 433, -37, -57, 74, 408), (1999, 7999, -10, -80, 1979, 7359)]
        {
            let shot = Shot::default().shined(damage, 50, range);
            assert_eq!(shot.damage(roll), hits);
            assert_eq!(shot.lifetime(100, life), lives);
            assert!((shot.rate_mult - 1.05).abs() < 1e-9);
        }
        for (cost, mana, left) in [(100, 50, 95), (85, 123, 75), (1, 150, 1), (85, -73, 91), (0, 150, 0)] {
            assert_eq!(mp_cost(cost, mana), left);
        }
    }
}
