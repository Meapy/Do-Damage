//! What the Crucible's champions sound like: which of `sfx/crucible/<name>_<sound>.mp3`
//! (`tools/crucible/boss_sound.py`) goes with each of their effects (`ShowEffect` 41: looks 132 to
//! 136 for the upper five, `particles/storm.rs`, `ink.rs`, `wyrm.rs`, `wager.rs`, `summit.rs`; look
//! 137, only heard, for the first five, `ChampionSounds.cs`), their phases (the cues to 28 and
//! from 64) and the lines they speak. Their music comes from the server (`CrucibleWorld`,
//! `SwitchMusic`).

use crate::particles::relic::look;

/// The sound of one of their effects, and how loud. `ms` is its duration: some kinds are told
/// again with none as they end.
pub fn effect(look: u8, kind: u16, told: i32, out: f64, ms: i32) -> Option<(&'static str, f32)> {
    Some(match (look, kind) {
        (look::HEARD, 10) => ("ferrogrim_slam", 0.9),
        (look::HEARD, 11) => ("ferrogrim_charge", 0.9),
        (look::HEARD, 12) => ("ferrogrim_wall", 0.7),
        (look::HEARD, 13) => ("ferrogrim_blades", 0.5),
        (look::HEARD, 14) => ("ferrogrim_gates", 1.0),
        (look::HEARD, 20) => ("nerissa_draw", 0.7),
        (look::HEARD, 21) => ("nerissa_wave", 0.8),
        (look::HEARD, 22) => ("nerissa_whirl", 0.55),
        (look::HEARD, 23) => ("nerissa_flood", 1.0),
        (look::HEARD, 30) => ("pyrrhax_meteor", 0.65),
        (look::HEARD, 31) => ("pyrrhax_crack", 0.8),
        (look::HEARD, 32) => ("pyrrhax_quake", 1.0),
        (look::HEARD, 33) => ("pyrrhax_pour", 0.9),
        (look::HEARD, 40) => ("chronarch_ticking", 0.7),
        (look::HEARD, 41) => ("chronarch_bell", 0.8),
        (look::HEARD, 42) => ("chronarch_blink", 0.9),
        (look::HEARD, 43) => ("chronarch_hands", 0.45),
        (look::HEARD, 50) => ("vaelith_judgment", 0.75),
        (look::HEARD, 51) => ("vaelith_flame", 0.5),
        (look::STORM, 0) => ("tavrex_bolt", 0.8),
        (look::STORM, 1) => ("tavrex_charge", 0.8),
        (look::STORM, 2) => ("tavrex_overload", 1.0),
        (look::STORM, 3) if ms > 1 => ("tavrex_plant", 0.7),
        (look::STORM, 4 | 5) => ("tavrex_arc", 0.55),
        (look::INK, 0) => ("nocthul_stroke", 0.8),
        (look::INK, 1) => ("nocthul_blot", 0.6),
        (look::INK, 2) => ("nocthul_unveiled", 1.0),
        (look::INK, 3) => ("nocthul_turn", 0.9),
        (look::INK, 4) => ("nocthul_wiped", 0.9),
        (look::INK, 5) => ("nocthul_burnt", 0.9),
        (look::INK, 6) => ("nocthul_spill", 0.7),
        (look::WYRM, 0) => ("ouroveth_burst", 0.9),
        (look::WYRM, 1) => ("ouroveth_bite", 1.0),
        (look::WYRM, 2) => ("ouroveth_crash", 1.0),
        (look::WYRM, 3) => ("ouroveth_beat", 0.9),
        (look::WYRM, 4) => ("ouroveth_crush", 1.0),
        (look::WYRM, 5) => ("ouroveth_bled", 0.9),
        (look::WYRM, 6) => ("ouroveth_grew", 0.5),
        (look::WAGER, 0) => ("mirabel_deal", 0.7),
        (look::WAGER, 1) => ("mirabel_taken", 0.9),
        (look::WAGER, 2) => ("mirabel_left", 0.5),
        (look::WAGER, 3) => ("mirabel_dice", 0.7),
        (look::WAGER, 4) => ("mirabel_ball", 0.9),
        (look::WAGER, 5) => ("mirabel_purse", if out >= 3.0 { 0.9 } else { 0.55 }),
        (look::WAGER, 6) => ("mirabel_suit", 0.5),
        (look::WAGER, 7) => ("mirabel_bluff", 0.9),
        (look::WAGER, 8) => ("mirabel_flutter", 0.7),
        (look::SUMMIT, 0) => (["caedryn_blade", "caedryn_bow", "caedryn_arcane", "caedryn_shadow", "caedryn_faith"][told.clamp(0, 4) as usize], 0.8),
        (look::SUMMIT, 2 | 4) => ("caedryn_slash", 0.7),
        (look::SUMMIT, 3) => ("caedryn_vanish", 0.8),
        (look::SUMMIT, 5) => ("caedryn_stumble", 1.0),
        (look::SUMMIT, 6) => ("caedryn_arrows", 0.8),
        (look::SUMMIT, 7) => ("caedryn_spell", 0.8),
        (look::SUMMIT, 8) if ms == 0 => ("caedryn_broken", 0.9),
        (look::SUMMIT, 10) => ("caedryn_verse", 0.9),
        (look::SUMMIT, 11) => ("caedryn_memory", 0.6),
        (look::SUMMIT, 12) => ("caedryn_light", 0.8),
        // (the Band's: only as its last step is reached)
        (look::SUMMIT, 13) if out > 0.5 => ("caedryn_light", 0.5),
        (look::SUMMIT, 14) => ("caedryn_noon", 0.7),
        _ => return None,
    })
}

/// A phase begun.
pub fn cue(cue: u8) -> Option<&'static str> {
    Some(match cue {
        // (the gates are heard rising, the sea too)
        2 | 6 => return None,
        1 | 3 | 18 => "ferrogrim_cue",
        4 | 24 => "ferrogrim_tempest",
        5 | 7 | 19 => "nerissa_cue",
        8 | 25 => "nerissa_maelstrom",
        9..=11 | 20 => "pyrrhax_cue",
        12 | 26 => "pyrrhax_molten",
        13 | 15 | 21 => "chronarch_cue",
        14 => "chronarch_midnight",
        16 => "chronarch_reversal",
        27 => "chronarch_zero",
        17 => "vaelith_cue",
        22 => "vaelith_breaks",
        23 => "vaelith_unbound",
        28 => "vaelith_aria",
        // (told by an effect of their own)
        69 | 75 | 81 | 82 | 87 | 88 | 94 => return None,
        64..=68 => "tavrex_cue",
        70..=74 => "nocthul_cue",
        78 => "ouroveth_swallow",
        76..=80 => "ouroveth_cue",
        83..=86 => "mirabel_cue",
        93 => "caedryn_crown",
        89..=92 => "caedryn_cue",
        _ => return None,
    })
}

const WHO: [&str; 10] = ["Ferrogrim", "Nerissa", "Pyrrhax", "Chronarch", "Vaelith", "Tavrex", "Nocthul", "Ouroveth", "Mirabel", "Caedryn"];

/// One of them speaking (`tools/crucible/boss_voice.py`): the longer the line, the longer it takes.
pub fn voice(name: &str, line: &str) -> Option<String> {
    let who = WHO.into_iter().find(|w| name.trim_start_matches('#').starts_with(&format!("{w}, ")))?;
    let n = match line.chars().count() {
        0..=28 => 1,
        29..=48 => 2,
        49..=70 => 3,
        _ => 4,
    };
    Some(format!("{}_voice{n}", who.to_lowercase()))
}

/// Everything one of them (`tavrex`) can be heard doing, to have it in before the fight.
pub fn all(who: &str) -> std::collections::BTreeSet<String> {
    let mut named = std::collections::BTreeSet::new();
    for look in [look::HEARD, look::STORM, look::INK, look::WYRM, look::WAGER, look::SUMMIT] {
        for kind in 0..64 {
            for told in 0..5 {
                for ms in [0, 500] {
                    named.extend(effect(look, kind, told, 4.0, ms).map(|s| s.0.to_owned()));
                }
            }
        }
    }
    named.extend((0..=255).filter_map(cue).map(str::to_owned));
    named.extend(["hit", "death", "voice1", "voice2", "voice3", "voice4"].map(|s| format!("{who}_{s}")));
    // (Vaelith calls up the four before her, and they're heard again)
    let echoes = ["ferrogrim_cue", "ferrogrim_blades", "nerissa_cue", "nerissa_draw", "nerissa_wave", "pyrrhax_cue", "pyrrhax_crack", "chronarch_cue", "chronarch_hands"];
    named.retain(|s| s.starts_with(who) || who == "vaelith" && echoes.contains(&s.as_str()));
    named
}

#[cfg(test)]
mod tests {
    use super::*;

    /// every sound named here has its file, and every file its use
    #[test]
    fn every_sound_is_there() {
        let dir = concat!(env!("CARGO_MANIFEST_DIR"), "/../../source/Shared/resources/web/sfx/crucible");
        let named: std::collections::BTreeSet<String> = WHO.iter().flat_map(|who| all(&who.to_lowercase())).collect();
        let there: std::collections::BTreeSet<String> = std::fs::read_dir(dir)
            .unwrap()
            .filter_map(|f| f.ok()?.path().file_stem()?.to_str().map(str::to_owned))
            .collect();
        assert_eq!(named, there);
    }

    #[test]
    fn they_speak_in_their_own_voice() {
        assert_eq!(voice("#Mirabel, the Last Wager", "Ante up.").as_deref(), Some("mirabel_voice1"));
        assert_eq!(voice("#Caedryn, the First Climber", &"a".repeat(90)).as_deref(), Some("caedryn_voice4"));
        assert_eq!(voice("Mirabel", "hello"), None); // a player's name
        assert_eq!(voice("#Ferrogrim, the Iron Warden", "Stand aside!").as_deref(), Some("ferrogrim_voice1"));
        assert_eq!(voice("#Iron Sentinel, of the Bastion", "hello"), None);
    }
}
