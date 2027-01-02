//! Wisdom in ability damage, as the server has it (`Player.WisDamage.cs`): a class's damaging
//! ability hits harder for its Wisdom, measured against the class's own Wisdom maximum: +30% at
//! the maximum, up to +37.5% for Wisdom past it (125% of the maximum). Ability shots the attack
//! multiplier also scales (`<Activate>Shoot</Activate>`) take half.

use crate::{GameData, ObjectDesc};

/// What Wisdom adds at the class's maximum.
pub const ABILITY_DAMAGE: f64 = 0.30;
/// How far past the maximum Wisdom still counts.
pub const PAST_MAX: f64 = 1.25;

/// The multiplier for `wis` Wisdom on a class whose maximum is `max_wis`; `half` for shots the
/// attack multiplier also scales.
pub fn ability_mult(wis: i32, max_wis: i32, half: bool) -> f64 {
    if wis <= 0 || max_wis <= 0 {
        return 1.0;
    }
    let share = (wis as f64 / max_wis as f64).min(PAST_MAX);
    1.0 + share * if half { ABILITY_DAMAGE / 2.0 } else { ABILITY_DAMAGE }
}

/// A class's Wisdom maximum (`<MpRegen max="60">`), 0 if it isn't a class.
pub fn class_max(class: Option<&ObjectDesc>) -> i32 {
    class.and_then(|c| c.xml.child("MpRegen")).and_then(|e| e.attr("max")).and_then(|m| m.parse().ok()).unwrap_or(0)
}

/// How Wisdom adds to an ability's `<Activate>` (`a`): `Some(false)` in full, `Some(true)` at
/// half (shots the attack multiplier also scales), `None` for one that deals no damage.
pub fn scaling(a: &crate::xml::Element) -> Option<bool> {
    let has = |k: &str| a.attr(k).and_then(|v| v.parse::<f64>().ok()).is_some_and(|v| v > 0.0);
    match a.text.trim() {
        "Shoot" => Some(true),
        "BulletNova" | "BulletCreate" | "PoisonGrenade" | "VampireBlast" | "Lightning" | "Trap" | "TomeDamage"
        | "SamuraiAbility" | "FlowStrike" | "Judgement" | "DrawGlyph" | "BladeArts" | "DeepMaw" | "RipSoul" | "RoyalDecree" | "Ballad" | "TidePearl"
        | "Summon" | "BuildTower" => Some(false),
        // the Trickster's decoy that bursts, the Father's Last Rite
        "Decoy" if has("numShots") => Some(false),
        "Ward" if has("totalDamage") => Some(false),
        _ => None,
    }
}

/// The multiplier for a player of `class` with `wis` Wisdom (boosts included).
pub fn ability_mult_for(data: &GameData, class: u16, wis: i32, half: bool) -> f64 {
    ability_mult(wis, class_max(data.objects.get(&class)), half)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn same_share_at_every_maximum() {
        assert_eq!(ability_mult(0, 60, false), 1.0);
        assert!((ability_mult(60, 60, false) - 1.30).abs() < 1e-9);
        assert!((ability_mult(40, 40, false) - 1.30).abs() < 1e-9);
        assert!((ability_mult(85, 85, true) - 1.15).abs() < 1e-9);
        assert!((ability_mult(30, 60, false) - 1.15).abs() < 1e-9);
        // past the maximum, up to a quarter more
        assert!((ability_mult(75, 60, false) - 1.375).abs() < 1e-9);
        assert!((ability_mult(200, 60, false) - 1.375).abs() < 1e-9);
    }
}
