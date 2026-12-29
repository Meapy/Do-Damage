//! The Crucible's climb on screen (`Crucible` messages, the server's `CrucibleWorld`): the floor
//! tracker at the top (the floors as diamonds joined by a line, the climb's clock, the
//! Threshold's and the rests' countdowns), and its moments, each animated over the world:
//!
//! - the way up (`kind::WAY`): the tracker names the floor it leads to, the sky blending into its
//!   colours as the climb walks it;
//! - an admin's jump: a rush of light streaking down past us as we rise, the screen washed in the
//!   next floor's colour at its height (when the server moves us), its numeral in the middle;
//! - a floor's title card: letterbox bars slide in, the numeral and the floor's name with a line
//!   drawn out under it, its champion's portrait and name;
//! - a phase: a slash of the floor's colour sweeping across, the champion's name over the phase's;
//! - a floor cleared, and the victory: rays turning behind the words, sparks thrown out.
//!
//! The sky (`cruciblesky.rs`) takes the floor and the ascent from here (`sky_state`).
//!
//! The same banners show other fights outside the Crucible, as encounters of their own: a
//! "floor" from `ENCOUNTER` on (the Ice Tomb's Frozen Court, the Duat) has no climb tracker, its
//! own kicker on the title card and its own colour. The Duat adds its strike counter
//! (`kind::TRIALS`): the keepers' trials failed, as boxes crossed out, at the bottom right of
//! the world beside the interact area.

use crate::hud::{object_icon, Layout, Ui};
use crate::i18n::{mark, tf, tr};
use crate::theme::{self, color};
use bsk_proto::Crucible;
use std::f32::consts::TAU;

/// `Crucible.kind`.
pub mod kind {
    pub const LOBBY: u8 = 0;
    pub const ASCEND: u8 = 1;
    pub const FLOOR: u8 = 2;
    pub const CUE: u8 = 3;
    pub const CLEARED: u8 = 4;
    pub const REST: u8 = 5;
    pub const VICTORY: u8 = 6;
    pub const STATUS: u8 = 7;
    pub const WAY: u8 = 8;
    /// The Duat's trials (`CrucibleMessage.Trials`): `cue` how many failed, `seconds` how many
    /// end the run, `champion` how much pets do there (percent, Pet Impairment).
    pub const TRIALS: u8 = 9;
    /// How much of Nocthul's canvas is light (`CrucibleMessage.CanvasLit`): `seconds` in percent
    /// (-1 puts the bar away), `cue` how much unveils him.
    pub const CANVAS: u8 = 10;
    /// Mirabel's cards (`wager.rs`): the three on the table, what's in play, and how many stand on
    /// each.
    pub const DEAL: u8 = 11;
    pub const HAND: u8 = 12;
    pub const VOTES: u8 = 13;
}

/// The floors of the tower (`CrucibleRules.Floors`), as its steps count them (`step`).
pub const FLOORS: u8 = 10;
/// The portal in the Nexus (`CrucibleRules.PortalName`), which asks before it lets anyone in.
pub const PORTAL: &str = "Crucible Portal";
/// How long each moment shows (ms).
pub const ASCEND_MS: i32 = 2800;
const TITLE_MS: i32 = 5200;
const CUE_MS: i32 = 3000;
const CLEARED_MS: i32 = 4500;
const VICTORY_MS: i32 = 9000;

/// Each floor's colour (0 the Threshold): its banners, its diamond, its sky's embers.
pub const FLOOR_COLOR: [u32; 11] = [0xD8B06A, 0xFF9A2A, 0x46C2B4, 0xFF6A14, 0x4AF0FF, 0xFFD04A, 0xA890FF, 0xF0E4FF, 0x6EE4BC, 0xFF8A7A, 0xFFE8B8];

/// The floors' names, as the server's `CrucibleRules` has them.
const FLOOR_NAMES: [&str; 11] = [
    mark("The Threshold"),
    mark("The Iron Bastion"),
    mark("The Drowned Sanctum"),
    mark("The Ember Foundry"),
    mark("The Clockwork Orrery"),
    mark("The Apex"),
    mark("The Stormspire"),
    mark("The Lightless Gallery"),
    mark("The Wyrmcoil"),
    mark("The Gilded Table"),
    mark("The Summit"),
];

/// The tenth floor's number in the messages (`CrucibleRules.WireFloor`): 10 and up were taken by
/// the encounters below before the tower grew past five floors.
const TENTH: u8 = 20;

/// A message's floor as a step of the climb (0 the Threshold, 1 to `FLOORS`), or `None` for an
/// encounter outside the Crucible.
fn step(floor: u8) -> Option<u8> {
    match floor {
        TENTH => Some(10),
        f if f < ENCOUNTER => Some(f),
        _ => None,
    }
}

/// The phases that change what the player sees (`CrucibleCues`): Tavrex's Blackout and Nocthul's
/// Lights Out darken the floor (`Climb::darkness`).
const BLACKOUT: u8 = 65;
const LIGHTS_OUT: u8 = 74;
const OVERLOAD: u8 = 69;
/// Ouroveth's jaws shut over everything (`draw_jaws`), and inside him the sky is his throat until he
/// spits everyone out again.
const SWALLOWED: u8 = 78;
const SPAT_OUT: u8 = 79;
/// His jaws: how long they take to shut, stay shut and open (ms), swallowing and spitting out.
const JAWS_IN: (i32, i32, i32) = (820, 900, 700);
const JAWS_OUT: (i32, i32, i32) = (380, 800, 620);

/// The first "floor" that is an encounter outside the Crucible (`CrucibleCues.IceTombFloor`).
pub const ENCOUNTER: u8 = 10;
/// Each encounter's name (its title card), kicker and colour, from `ENCOUNTER` on (the server's
/// `CrucibleCues.IceTombFloor`, `DuatFloor`, `ElderIceTombFloor`).
const ENCOUNTERS: [(&str, &str, u32); 3] = [
    (mark("The Frozen Court"), mark("THE ICE TOMB"), 0x9FE8FF),
    (mark("The Duat"), mark("THE BLACK BETWEEN · PART II"), 0xF2C14E),
    (mark("The Elder Court"), mark("THE ELDER ICE TOMB"), 0x6E9CFF),
];

fn encounter(floor: u8) -> Option<&'static (&'static str, &'static str, u32)> {
    floor.checked_sub(ENCOUNTER).and_then(|i| ENCOUNTERS.get(i as usize))
}

/// The champions' phases (`CrucibleCues` on the server): never renumbered.
const CUES: [&str; 99] = [
    "",
    mark("Hammerfall"),
    mark("Lockdown"),
    mark("Grinding Blades"),
    mark("Iron Tempest"),
    mark("Tidal Lanes"),
    mark("Rising Tide"),
    mark("Whirlpool"),
    mark("Maelstrom"),
    mark("Lava Veins"),
    mark("Meteor Storm"),
    mark("The Crucible Pours"),
    mark("Molten Core"),
    mark("Hour Hands"),
    mark("Midnight Chime"),
    mark("Time Fracture"),
    mark("Reversal"),
    mark("Sovereign's Decree"),
    mark("Echo of Iron"),
    mark("Echo of the Tide"),
    mark("Echo of the Forge"),
    mark("Echo of the Hours"),
    mark("The Crucible Breaks"),
    mark("Unbound"),
    mark("Last Bastion"),
    mark("Tsunami"),
    mark("Molten Sea"),
    mark("Zero Hour"),
    mark("Final Aria"),
    // the Ice Tomb's Frozen Court
    mark("The Frozen Court Wakes"),
    mark("Avalanche"),
    mark("Glacial Bulwark"),
    mark("Aurora Veil"),
    mark("Blizzard"),
    mark("Frost Fissures"),
    mark("Hailstorm"),
    mark("Aurora's Grace"),
    mark("Reaver's Frenzy"),
    mark("Permafrost"),
    mark("Polar Night"),
    mark("Shattered Lake"),
    mark("The Court Mourns"),
    mark("The Court Falls"),
    mark("The Way Opens"),
    mark("Calving Glacier"),
    mark("Frozen Hours"),
    mark("Wolf Moon"),
    // the Duat: Kheperu's boss phases, his veil falling, and each keeper's trial
    mark("The Veil"),
    mark("The Two Lights"),
    mark("Twin Spiral"),
    mark("The Two Flames"),
    mark("Djet, the Stillness"),
    mark("All My Shadows"),
    mark("The Many Forms"),
    mark("Unbound at Last"),
    mark("The Veil Falls"),
    mark("Break the Wardstones"),
    mark("Carry the Feather and the Heart"),
    mark("Break the Mirror"),
    mark("Before the Hours Run Out"),
    mark("Keep Three Castings"),
    mark("The Narrow Way"),
    mark("Rebirth"),
    mark("Dawn"),
    // VI. Tavrex
    mark("Lightning Rods"),
    mark("Blackout"),
    mark("Live Wires"),
    mark("Thunderhead"),
    mark("Grounded"),
    mark("Overload"),
    // VII. Nocthul
    mark("First Stroke"),
    mark("The Unfinished Portrait"),
    mark("Negative"),
    mark("Blot"),
    mark("Lights Out"),
    mark("Unveiled"),
    // VIII. Ouroveth
    mark("Sky-Eater"),
    mark("Constrict"),
    mark("Swallowed"),
    mark("Thrash"),
    mark("Ouroboros"),
    mark("Coil Broken"),
    mark("Heart Stopped"),
    // IX. Mirabel
    mark("Opening Bets"),
    mark("The Wheel"),
    mark("High Stakes"),
    mark("All In"),
    mark("Bluff Called"),
    mark("House Broken"),
    // X. Caedryn
    mark("The Duel"),
    mark("Five Relics"),
    mark("The Tower Remembers"),
    mark("The Last Ascent"),
    mark("The Crown"),
    mark("Off Balance"),
    // the Elder Ice Tomb's Court
    mark("Avalanche Siege"),
    mark("Stolen Dawn"),
    mark("The Great Hunt"),
    mark("The Long Night"),
];

/// How far the sun is up over the Summit in each of its phases, from the first of `CUES`' (`Climb::dawn`).
const SUMMIT_CUES: u8 = 89;
const DAWN: [f32; 5] = [0.22, 0.38, 0.55, 0.78, 1.0];

pub fn floor_name(floor: u8) -> &'static str {
    if let Some((name, _, _)) = encounter(floor) {
        return tr(name);
    }
    step(floor).and_then(|f| FLOOR_NAMES.get(f as usize)).map(|n| tr(n)).unwrap_or("")
}

/// A phase's name in the player's language, else the server's English.
pub fn cue_name(cue: u8, english: &str) -> String {
    match CUES.get(cue as usize) {
        Some(n) if !n.is_empty() => tr(n).to_owned(),
        _ => english.to_owned(),
    }
}

/// A step's numeral.
fn numeral(step: u8) -> &'static str {
    ["", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X"].get(step as usize).copied().unwrap_or("")
}

fn roman(floor: u8) -> &'static str {
    numeral(step(floor).unwrap_or(0))
}

/// A step's colour.
fn step_color(step: u8) -> u32 {
    FLOOR_COLOR[(step as usize).min(FLOOR_COLOR.len() - 1)]
}

pub fn floor_color(floor: u8) -> u32 {
    if let Some((_, _, c)) = encounter(floor) {
        return *c;
    }
    step_color(step(floor).unwrap_or(0))
}

/// The climb as we know it, and its moments (each with when it began, our clock).
#[derive(Default)]
pub struct Climb {
    pub floor: u8,
    pub cleared: u8,
    /// When the climb began, on our clock.
    started: Option<i32>,
    /// The Threshold's or a rest's countdown: seconds left as of `at`, and which.
    countdown: Option<(i32, i32, u8)>,
    ascend: Option<(u8, u8, i32)>,
    /// The way up: from, to, how far along it the leader is (0 to 1), and how far the sky has got
    /// (easing after it), with when it last moved.
    way: Option<(u8, u8, f32, std::cell::Cell<(f32, i32)>)>,
    title: Option<(u8, u16, i32)>,
    cue: Option<(u8, u8, u16, String, i32)>,
    cleared_banner: Option<(u8, i32, i32)>,
    victory: Option<(i32, i32)>,
    /// When the climb's clock stopped (the victory), its seconds.
    stopped: Option<i32>,
    /// The Duat's strike counter: trials failed, how many end the run, pets' percent, and when
    /// the last one failed (its box crossed out then).
    trials: Option<Trials>,
    /// Nocthul's canvas: how much is light, how much unveils him (percent), since when, and how
    /// much shows (easing after it, with when it last moved).
    canvas: Option<(i32, i32, i32, std::cell::Cell<(f32, i32)>)>,
    /// A Blackout or Lights Out: when the light went, and when it came back.
    blackout: Option<(i32, Option<i32>)>,
    /// Down Ouroveth's throat: when he swallowed us, and when he spat us out.
    swallowed: Option<(i32, Option<i32>)>,
    /// How far the sun is up over the Summit: where it's going, how far it is, and when that was.
    sunrise: std::cell::Cell<(f32, f32, i32)>,
    /// Mirabel's cards.
    pub wager: crate::wager::Wager,
}

#[derive(Clone, Copy)]
struct Trials {
    failed: u8,
    limit: u8,
    pets: u8,
    at: i32,
}

impl Climb {
    pub fn on_message(&mut self, m: &Crucible, now: i32) {
        match m.kind {
            kind::LOBBY => {
                self.floor = 0;
                self.countdown = (m.seconds > 0).then_some((m.seconds, now, kind::LOBBY));
            }
            kind::ASCEND => {
                self.countdown = None;
                if self.started.is_none() {
                    self.started = Some(now);
                }
                self.ascend = Some((self.floor, m.floor, now));
            }
            kind::WAY => {
                self.countdown = None;
                if self.started.is_none() {
                    self.started = Some(now);
                }
                let t = (m.seconds as f32 / 100.0).clamp(0.0, 1.0);
                match &mut self.way {
                    Some((_, to, target, _)) if *to == m.floor => *target = t,
                    _ => self.way = Some((step(m.floor).unwrap_or(0).saturating_sub(1), m.floor, t, std::cell::Cell::new((0.0, now)))),
                }
            }
            kind::FLOOR => {
                self.way = None;
                self.floor = m.floor;
                self.started = Some(now - m.seconds * 1000);
                self.title = Some((m.floor, m.champion, now));
            }
            kind::CUE => {
                // an encounter's first word may be a cue: it is that encounter from then on (no
                // climb tracker)
                if encounter(m.floor).is_some() {
                    self.floor = m.floor;
                }
                self.cue = Some((m.cue, m.floor, m.champion, m.text.clone(), now));
                if let Some(up) = m.cue.checked_sub(SUMMIT_CUES).and_then(|i| DAWN.get(i as usize)) {
                    self.sunrise.set((*up, self.sunrise.get().1, now));
                }
                match (m.cue, &mut self.swallowed) {
                    (SWALLOWED, _) => self.swallowed = Some((now, None)),
                    (SPAT_OUT, Some((_, end))) => *end = Some(now),
                    _ => {}
                }
                match (m.cue, &mut self.blackout) {
                    (BLACKOUT | LIGHTS_OUT, _) => self.blackout = Some((now, None)),
                    // (his rods' discharge is what he does in the dark, not the end of it)
                    (c, Some((_, end))) if c != OVERLOAD => *end = Some(end.unwrap_or(now)),
                    _ => {}
                }
            }
            kind::CLEARED => {
                self.cleared = self.cleared.max(step(m.floor).unwrap_or(0));
                if let Some((_, end)) = &mut self.blackout {
                    *end = Some(end.unwrap_or(now));
                }
                if let Some((_, end)) = &mut self.swallowed {
                    *end = Some(end.unwrap_or(now));
                }
                self.cleared_banner = Some((m.floor, m.seconds, now));
                self.cue = None;
            }
            kind::REST => self.countdown = (m.seconds > 0).then_some((m.seconds, now, kind::REST)),
            kind::VICTORY => {
                self.cleared = FLOORS;
                self.victory = Some((m.seconds, now));
                self.stopped = Some(m.seconds);
                self.cleared_banner = None;
                self.countdown = None;
            }
            kind::TRIALS => {
                if encounter(m.floor).is_some() {
                    self.floor = m.floor;
                }
                // a new failure crosses its box out now; arriving, the ones already failed are
                // simply there
                let at = match self.trials {
                    Some(t) if m.cue > t.failed => now,
                    Some(t) => t.at,
                    None => i32::MIN / 2,
                };
                self.trials = Some(Trials { failed: m.cue, limit: m.seconds.clamp(1, 9) as u8, pets: m.champion.min(255) as u8, at });
            }
            kind::CANVAS => {
                self.canvas = match self.canvas.take() {
                    _ if m.seconds < 0 => None,
                    Some((_, _, at, shown)) => Some((m.seconds, m.cue as i32, at, shown)),
                    None => Some((m.seconds, m.cue as i32, now, std::cell::Cell::new((0.0, now)))),
                };
            }
            kind::DEAL => self.wager.deal(m, now),
            kind::HAND => self.wager.hand(m, now),
            kind::VOTES => self.wager.votes(m),
            kind::STATUS => {
                self.floor = m.floor;
                self.cleared = step(m.floor).unwrap_or(0).saturating_sub(1);
                if m.floor > 0 {
                    self.started = Some(now - m.seconds * 1000);
                }
            }
            _ => {}
        }
    }

    /// For the sky: the floor whose colours it wears, and how far through an ascent we are
    /// (from-floor, to-floor, 0 to 1), if one is running.
    /// On a way up, the sky eases after how far along it the leader is, everything drifting down
    /// past us as we climb.
    /// The floors here are steps of the climb (`step`); an encounter's own sky isn't this one's.
    pub fn sky(&self, now: i32) -> (u8, Option<(u8, u8, f32)>, f32) {
        let step = |f: u8| step(f).unwrap_or(5);
        if let Some((from, to, target, shown)) = &self.way {
            let (t, last) = shown.get();
            let dt = (now - last).clamp(0, 100) as f32 / 1000.0;
            let t = t + (target - t) * (1.0 - (-dt * 1.5).exp());
            shown.set((t, now));
            return (step(*to), Some((*from, step(*to), t)), 0.22);
        }
        // (changed while the jaws are shut)
        if let Some((from, end)) = self.swallowed {
            let inside = now - from > JAWS_IN.0 + 100 && end.is_none_or(|e| now - e < JAWS_OUT.0 + 100);
            if inside {
                return (crate::cruciblesky::THROAT, None, 0.0);
            }
        }
        match self.ascend {
            Some((from, to, at)) if now - at < ASCEND_MS => (step(to), Some((step(from), step(to), (now - at) as f32 / ASCEND_MS as f32)), 0.0),
            _ => (step(self.floor), None, 0.0),
        }
    }

    fn clock(&self, now: i32) -> Option<i32> {
        self.stopped.or_else(|| self.started.map(|s| ((now - s) / 1000).max(0)))
    }

    /// Everything over the world: the tracker, then whichever moments are running.
    pub fn draw(&self, ui: &mut Ui, lay: &Layout, now: i32) {
        if let Some((from, end)) = self.swallowed {
            let (age, (shut, stay, open)) = end.map_or((now - from, JAWS_IN), |e| (now - e, JAWS_OUT));
            let k = if age < shut {
                (age as f32 / shut as f32).powi(3)
            } else {
                1.0 - ((age - shut - stay) as f32 / open as f32).clamp(0.0, 1.0).powi(2)
            };
            draw_jaws(ui, lay, k, now);
        }
        // an encounter outside the Crucible has no climb to track
        if encounter(self.floor).is_none() {
            self.draw_tracker(ui, lay, now);
            self.draw_canvas(ui, lay, now);
            self.wager.draw(ui, lay, now);
        }
        if let Some((from, to, at)) = self.ascend {
            draw_ascend(ui, lay, from, to, now - at);
        }
        if let Some((floor, champion, at)) = self.title {
            draw_title(ui, lay, floor, champion, now - at);
        }
        if let Some((cue, floor, champion, english, at)) = &self.cue {
            draw_cue(ui, lay, *cue, *floor, *champion, english, now - at);
        }
        if let Some((floor, secs, at)) = self.cleared_banner {
            draw_cleared(ui, lay, floor, secs, now - at);
        }
        if let Some((secs, at)) = self.victory {
            draw_victory(ui, lay, secs, now - at);
        }
        if let Some(t) = self.trials {
            draw_trials(ui, lay, t, now);
        }
    }

    /// Nocthul's canvas, under the tracker: light running in from the left over ink, a gilded notch
    /// where he is unveiled, the whole of it shining once it's reached.
    fn draw_canvas(&self, ui: &mut Ui, lay: &Layout, now: i32) {
        let Some((lit, need, at, shown)) = &self.canvas else { return };
        let (was, last) = shown.get();
        let dt = (now - last).clamp(0, 100) as f32 / 1000.0;
        let t = was + (*lit as f32 / 100.0 - was) * (1.0 - (-dt * 7.0).exp());
        shown.set((t, now));
        let a = ((now - at) as f32 / 350.0).clamp(0.0, 1.0);
        let s = lay.s;
        let (w, h) = (236.0 * s, 13.0 * s);
        let (x, y) = ((lay.view_w() / 2.0 - w / 2.0).round(), (86.0 * s).round());
        let won = *lit >= *need;
        let pulse = 0.5 + 0.5 * (now as f32 / 170.0).sin();
        let label = tr("Light the canvas");
        let ls = lay.font(9.5);
        let lw = ui.measure(label, ls, true);
        ui.label_alpha(label, (lay.view_w() / 2.0 - lw / 2.0).round(), y - ls * 1.45, ls, true, if won { 0xFFE9A0 } else { color::TEXT }, a);
        // its frame, gilt as his
        if won {
            theme::fill(ui.renderer, [x - 5.0 * s, y - 5.0 * s, w + 10.0 * s, h + 10.0 * s], 5.0 * s, 0xFFD860, (0.18 + 0.2 * pulse) * a);
        }
        theme::fill(ui.renderer, [x - 2.5 * s, y - 2.5 * s, w + 5.0 * s, h + 5.0 * s], 3.0 * s, 0x6E3F12, a);
        theme::fill(ui.renderer, [x - 1.5 * s, y - 1.5 * s, w + 3.0 * s, h + 3.0 * s], 2.5 * s, 0xE8AC38, a);
        theme::fill(ui.renderer, [x, y, w, h], 1.5 * s, 0x0A0814, a);
        ui.renderer.fill(x, y + 1.0 * s, w, 2.0 * s, 0x29244A, a);
        let lw = (w * t.clamp(0.0, 1.0)).round();
        if lw >= 1.0 {
            ui.renderer.fill(x, y, lw, h, 0xFFC858, a);
            ui.renderer.fill(x, y + 1.0 * s, lw, h * 0.4, 0xFFF0B8, a);
            // its edge uneven, as wet paint's is
            for k in 0..5 {
                let reach = (2.0 + 3.0 * ((now as f32 / 260.0) + k as f32 * 1.9).sin().abs()) * s;
                let reach = reach.min(w - lw);
                ui.renderer.fill(x + lw, y + h * k as f32 / 5.0, reach.max(0.0), h / 5.0, 0xFFDC80, a);
            }
        }
        // where he is unveiled
        let nx = (x + w * *need as f32 / 100.0).round();
        ui.renderer.fill(nx - 1.0 * s, y - 3.0 * s, 2.0 * s, h + 6.0 * s, 0xFFFBE0, a);
        diamond(ui, nx, y - 4.5 * s, 3.6 * s, if won { 0xFFFFFF } else { 0xFFE07A }, a);
    }

    /// How far the sun is up over the Summit (0 to 1): further with each phase of the fight, a few
    /// seconds to each.
    pub fn dawn(&self, now: i32) -> f32 {
        let (to, at, last) = self.sunrise.get();
        let dt = (now - last).clamp(0, 100) as f32 / 1000.0;
        let at = at + (to - at) * (1.0 - (-dt * 0.45).exp());
        self.sunrise.set((to, at, now));
        at
    }

    /// How dark Tavrex's Blackout has made the floor (0 to 1, `Particles::gloom`): in as his drums
    /// go out, back as he is struck out of it. Or Mirabel's Blind Bet.
    pub fn darkness(&self, now: i32) -> f32 {
        let blind = self.wager.darkness(now);
        let Some((from, end)) = self.blackout else { return blind };
        let shown = ((now - from) as f32 / 900.0).clamp(0.0, 1.0);
        blind.max(shown * end.map_or(1.0, |e| (1.0 - (now - e) as f32 / 500.0).clamp(0.0, 1.0)))
    }

    fn draw_tracker(&self, ui: &mut Ui, lay: &Layout, now: i32) {
        let s = lay.s;
        let cx = (lay.view_w() / 2.0).round();
        // wider with more floors, so their numerals never touch
        let w = (250.0 + 14.0 * (FLOORS as f32 - 5.0)) * s;
        let h = 58.0 * s;
        let r = [(cx - w / 2.0).round(), (8.0 * s).round(), w.round(), h.round()];
        theme::fill(ui.renderer, r, 8.0 * s, 0x0B0814, 0.7);
        let glow = floor_color(self.floor);
        theme::fill(ui.renderer, [r[0] + 20.0 * s, r[1], r[2] - 40.0 * s, 2.0 * s], 1.0 * s, glow, 0.9);
        // the kicker and the clock
        let ks = lay.font(10.0);
        let kick = tr("THE CRUCIBLE");
        ui.label(kick, r[0] + 10.0 * s, r[1] + 6.0 * s, ks, true, color::GOLD);
        if let Some(t) = self.clock(now) {
            let txt = format!("{}:{:02}", t / 60, t % 60);
            let tw = ui.measure(&txt, ks, true);
            ui.label(&txt, r[0] + r[2] - 10.0 * s - tw, r[1] + 6.0 * s, ks, true, color::TEXT);
        }
        // a diamond a floor, joined by a line: cleared gold, the current one pulsing in its colour
        let y = r[1] + 27.0 * s;
        let x0 = r[0] + 30.0 * s;
        let gap = (r[2] - 60.0 * s) / (FLOORS - 1) as f32;
        ui.renderer.fill(x0, y - 1.0 * s, gap * (FLOORS - 1) as f32, 2.0 * s, 0x3A3050, 1.0);
        let done = gap * (self.cleared as f32 - 1.0).max(0.0);
        if self.cleared > 0 {
            ui.renderer.fill(x0, y - 1.0 * s, done, 2.0 * s, color::GOLD, 1.0);
        }
        let pulse = 0.5 + 0.5 * ((now as f32) / 300.0).sin();
        // on a way up, the floor it leads to
        let current = step(self.way.as_ref().map_or(self.floor, |w| w.1)).unwrap_or(0);
        for f in 1..=FLOORS {
            let x = x0 + gap * (f - 1) as f32;
            let (fill, a, size) = if f <= self.cleared {
                (color::GOLD, 1.0, 6.0)
            } else if f == current {
                (step_color(f), 0.65 + 0.35 * pulse, 7.0 + 1.5 * pulse)
            } else {
                (0x4A4060, 1.0, 5.0)
            };
            if f == current && f > self.cleared {
                diamond(ui, x, y, (size + 4.0) * s, step_color(f), 0.25 * pulse);
            }
            diamond(ui, x, y, size * s, fill, a);
            let n = numeral(f);
            let ns = lay.font(8.0);
            let nw = ui.measure(n, ns, true);
            ui.label_alpha(n, (x - nw / 2.0).round(), y + 8.0 * s, ns, true, if f <= self.cleared || f == current { color::TEXT } else { color::TEXT_MUTED }, 1.0);
        }
        // the countdown, or the floor's name
        let ls = lay.font(9.5);
        let line = match self.countdown {
            Some((secs, at, k)) => {
                let left = (secs - (now - at) / 1000).max(0);
                if k == kind::LOBBY {
                    tf!("The climb begins in {seconds} s · say GO", seconds = left)
                } else {
                    tf!("Ascending in {seconds} s · say GO", seconds = left)
                }
            }
            None if self.way.is_some() => {
                let to = self.way.as_ref().map_or(0, |w| w.1);
                tf!("The way up to {floor}", floor = floor_name(to))
            }
            None if self.floor == 0 => tr("Waiting for climbers").to_owned(),
            None => floor_name(self.floor).to_owned(),
        };
        let line = crate::npc::fit(ui, &line, ls, r[2] - 16.0 * s);
        let lw = ui.measure(&line, ls, false);
        ui.label(&line, (cx - lw / 2.0).round(), r[1] + r[3] - ls * 1.35, ls, false, color::TEXT_DIM);
    }
}

/// Ouroveth's jaws over the whole world, shut as far as `k`: gums from the top and the bottom, a row
/// of fangs on each, meeting between one another. In cells, as his art is.
fn draw_jaws(ui: &mut Ui, lay: &Layout, k: f32, now: i32) {
    if k <= 0.0 {
        return;
    }
    let cell = (5.0 * lay.s).round().max(3.0);
    let (w, h) = (lay.view_w(), lay.h);
    let (cols, mid) = ((w / cell).ceil() as i32, h * 0.5 / cell);
    let pitch = (cols as f32 / 9.0).max(14.0);
    // shut, nothing shows between the teeth
    if k >= 0.97 {
        ui.renderer.fill(0.0, h * 0.3, w, h * 0.4, 0x14030E, 1.0);
    }
    // wet light running along the gums
    let sheen = now as f32 / 260.0;
    for x in 0..cols {
        let u = (x as f32 + 0.5) / cols as f32 * 2.0 - 1.0;
        for (side, shift) in [(1.0f32, 0.0f32), (-1.0, 0.5)] {
            let at = x as f32 / pitch + shift;
            let (n, t) = (at.floor(), (at.fract() * 2.0 - 1.0));
            // every third is one of the great ones
            let long = if (n as i32).rem_euclid(3) == 1 { 0.62 } else { 0.42 } * mid;
            let tooth = long * (1.0 - t.abs().powf(1.35));
            // open, the gums are off the screen; shut, they're past the middle by the corners
            let gum = -long - 6.0 + (mid * 0.72 + long + 6.0 + mid * 0.18 * u * u) * k;
            let mut band = |from: f32, to: f32, c: u32| {
                let (from, to) = (from.round().max(0.0), to.round());
                if to > from {
                    let y = if side > 0.0 { from * cell } else { h - to * cell };
                    ui.renderer.fill(x as f32 * cell, y, cell, (to - from) * cell, c, 1.0);
                }
            };
            band(0.0, gum - 13.0, 0x0C0208);
            band(gum - 13.0, gum - 6.0, 0x2A0616);
            band(gum - 6.0, gum, 0x6A1434);
            let wet = (x as f32 * 0.35 + sheen + shift * 4.0).sin() > 0.72;
            band(gum - 4.0, gum - 3.0, if wet { 0xFFB0A0 } else { 0x921F3E });
            if tooth > 0.8 {
                let c = if t < -0.35 { 0xFFFBEA } else if t < 0.3 { 0xF0E2C0 } else { 0xB89468 };
                band(gum, gum + tooth, c);
                band(gum + tooth, gum + tooth + 1.0, 0x1A0810);
                // darker where it comes out of the gum
                band(gum, gum + 2.0, 0x9A7050);
            }
        }
    }
}

/// The warning before entering, in the middle of the world: its box, Climb and Not now.
pub fn ask_layout(lay: &Layout) -> ([f32; 4], [f32; 4], [f32; 4]) {
    let s = lay.s;
    let (w, h) = (400.0 * s, 196.0 * s);
    let frame = [((lay.view_w() - w) / 2.0).round(), (lay.h * 0.42 - h / 2.0).round(), w.round(), h.round()];
    let bw = 150.0 * s;
    let by = frame[1] + frame[3] - 44.0 * s;
    let climb = [(frame[0] + frame[2] / 2.0 - bw - 6.0 * s).round(), by.round(), bw.round(), (32.0 * s).round()];
    let not_now = [(frame[0] + frame[2] / 2.0 + 6.0 * s).round(), by.round(), bw.round(), (32.0 * s).round()];
    (frame, climb, not_now)
}

/// Before the Crucible Portal lets anyone in: how often it can be climbed and that its champions
/// are made for a group, then Climb or Not now.
pub fn draw_ask(ui: &mut Ui, lay: &Layout, mouse: (f64, f64)) {
    let s = lay.s;
    let (f, climb, not_now) = ask_layout(lay);
    crate::hud::hud_box(ui, f, s);
    theme::fill(ui.renderer, [f[0] + 24.0 * s, f[1], f[2] - 48.0 * s, 2.0 * s], 1.0 * s, color::GOLD, 0.9);
    let cx = f[0] + f[2] / 2.0;
    let ks = lay.font(16.0);
    centred(ui, tr("THE CRUCIBLE"), cx, f[1] + 12.0 * s, ks, true, color::GOLD, 1.0, f[2]);
    let size = lay.font(12.0);
    let mut y = f[1] + 40.0 * s;
    for (text, rgb) in [
        (tr("One climb a day, or two with a Gilded Realm Pass. A climb counts once it begins: leaving the lobby before then costs nothing."), color::TEXT),
        (tr("Its champions are made for a group. Bring friends: up to four can climb together."), color::ACCENT_HI),
    ] {
        for line in lines(ui, text, size, f[2] - 36.0 * s) {
            centred(ui, &line, cx, y, size, false, rgb, 1.0, f[2]);
            y += size * 1.35;
        }
        y += 6.0 * s;
    }
    ui.button(climb, tr("Climb"), theme::Kind::Primary, crate::hud::inside(climb, mouse), s);
    ui.button(not_now, tr("Not now"), theme::Kind::Secondary, crate::hud::inside(not_now, mouse), s);
}

/// `text` in rows no wider than `max_w`, broken at spaces.
pub(crate) fn lines(ui: &mut Ui, text: &str, size: f32, max_w: f32) -> Vec<String> {
    let mut rows: Vec<String> = Vec::new();
    let mut row = String::new();
    for (gap, word) in crate::text::words(text) {
        let next = if row.is_empty() { word.to_owned() } else { format!("{row}{gap}{word}") };
        if !row.is_empty() && ui.measure(&next, size, false) > max_w {
            rows.push(std::mem::replace(&mut row, word.to_owned()));
        } else {
            row = next;
        }
    }
    if !row.is_empty() {
        rows.push(row);
    }
    rows
}

pub(crate) fn diamond(ui: &mut Ui, x: f32, y: f32, r: f32, rgb: u32, a: f32) {
    let white = ui.renderer.white();
    let tint = bsk_render::Tint::color(rgb, a.clamp(0.0, 1.0));
    ui.renderer.triangle(white, [[x, y - r], [x + r, y], [x, y + r]], [[0.5, 0.5]; 3], tint);
    ui.renderer.triangle(white, [[x, y - r], [x, y + r], [x - r, y]], [[0.5, 0.5]; 3], tint);
}

pub(crate) fn ease_out(t: f32) -> f32 {
    1.0 - (1.0 - t.clamp(0.0, 1.0)).powi(3)
}

/// In over `fade_in`, out over `fade_out` at the end of `life`.
pub(crate) fn fade(age: i32, life: i32, fade_in: i32, fade_out: i32) -> f32 {
    if age < 0 || age >= life {
        0.0
    } else if age < fade_in {
        age as f32 / fade_in as f32
    } else if age > life - fade_out {
        (life - age) as f32 / fade_out as f32
    } else {
        1.0
    }
}

pub(crate) fn centred(ui: &mut Ui, text: &str, cx: f32, y: f32, size: f32, bold: bool, rgb: u32, a: f32, max_w: f32) {
    let text = crate::npc::fit(ui, text, size, max_w);
    let w = ui.measure(&text, size, bold);
    // a dark copy under it, so it reads over anything
    ui.label_alpha(&text, (cx - w / 2.0).round() + 2.0, y.round() + 2.0, size, bold, 0x000000, a * 0.6);
    ui.label_alpha(&text, (cx - w / 2.0).round(), y.round(), size, bold, rgb, a);
}

/// Rays turning round (cx, cy), out to `reach`, in `rgb`.
fn rays(ui: &mut Ui, cx: f32, cy: f32, reach: f32, rgb: u32, a: f32, turn: f32, count: usize) {
    let white = ui.renderer.white();
    let [r, g, b] = bsk_render::rgb_f32(rgb);
    for i in 0..count {
        let a0 = turn + i as f32 / count as f32 * TAU;
        let w = TAU / count as f32 * 0.32;
        let p = |ang: f32| [cx + reach * ang.cos(), cy + reach * ang.sin()];
        ui.renderer.triangle_colors(white, [[cx, cy], p(a0 - w), p(a0 + w)], [[0.5, 0.5]; 3], [[r, g, b, a], [r, g, b, 0.0], [r, g, b, 0.0]]);
    }
}

/// The ascent: the screen washes over in the next floor's colour as streaks of light rush down
/// past us; at its height (halfway) the server moves us up, hidden under it.
fn draw_ascend(ui: &mut Ui, lay: &Layout, from: u8, to: u8, age: i32) {
    if !(0..ASCEND_MS).contains(&age) {
        return;
    }
    let t = age as f32 / ASCEND_MS as f32;
    // up to nearly opaque at the middle, then clearing
    let wash = (1.0 - (2.0 * t - 1.0).abs()).powf(0.7);
    let (w, h) = (lay.view_w(), lay.h);
    let c0 = floor_color(from);
    let c1 = floor_color(to);
    let tint = if t < 0.5 { c0 } else { c1 };
    ui.renderer.fill(0.0, 0.0, w, h, 0x08060E, wash * 0.85);
    ui.renderer.fill(0.0, 0.0, w, h, tint, wash * 0.18);
    // streaks rushing downwards, faster as it peaks
    let white = ui.renderer.white();
    let [r, g, b] = bsk_render::rgb_f32(tint);
    let mut seed = 0x9E37_79B9u32;
    let mut rnd = || {
        seed ^= seed << 13;
        seed ^= seed >> 17;
        seed ^= seed << 5;
        (seed % 10_000) as f32 / 10_000.0
    };
    let speed = 0.4 + 2.6 * wash;
    for _ in 0..70 {
        let x = rnd() * w;
        let len = (40.0 + rnd() * 160.0) * lay.s * (0.4 + wash);
        let phase = rnd();
        let y = ((phase + t * speed * (0.6 + rnd())) % 1.0) * (h + len) - len;
        let thick = (1.0 + rnd() * 2.5) * lay.s;
        let a = (0.25 + 0.6 * rnd()) * wash;
        ui.renderer.triangle_colors(white, [[x, y], [x + thick, y], [x + thick, y + len]], [[0.5, 0.5]; 3], [[r, g, b, 0.0], [r, g, b, 0.0], [r, g, b, a]]);
        ui.renderer.triangle_colors(white, [[x, y], [x + thick, y + len], [x, y + len]], [[0.5, 0.5]; 3], [[r, g, b, 0.0], [r, g, b, a], [r, g, b, a]]);
    }
    // the floor coming, in the middle
    let a = fade(age, ASCEND_MS, 500, 700) * wash.max(0.3);
    let cx = w / 2.0;
    let ks = lay.font(14.0);
    let big = lay.font(44.0);
    let cy = h * 0.42;
    centred(ui, tr("ASCENDING"), cx, cy - ks * 2.2, ks, true, color::TEXT_DIM, a, w * 0.9);
    centred(ui, roman(to), cx, cy, big, true, c1, a, w * 0.9);
}

/// A floor's title card: letterbox bars, its numeral, its name with a line drawn out under it,
/// and its champion.
fn draw_title(ui: &mut Ui, lay: &Layout, floor: u8, champion: u16, age: i32) {
    if !(0..TITLE_MS).contains(&age) {
        return;
    }
    let (w, h, s) = (lay.view_w(), lay.h, lay.s);
    let bars = ease_out(age as f32 / 500.0) * fade(age, TITLE_MS, 1, 700);
    let bar_h = h * 0.11 * bars;
    ui.renderer.fill(0.0, 0.0, w, bar_h, 0x000000, 0.92);
    ui.renderer.fill(0.0, h - bar_h, w, bar_h, 0x000000, 0.92);
    let glow = floor_color(floor);
    ui.renderer.fill(0.0, bar_h - 2.0 * s, w, 2.0 * s, glow, 0.7 * bars);
    ui.renderer.fill(0.0, h - bar_h, w, 2.0 * s, glow, 0.7 * bars);

    let a = fade(age - 200, TITLE_MS - 200, 400, 800);
    let cx = w / 2.0;
    let top = h * 0.2;
    let ks = lay.font(15.0);
    let ts = lay.font(34.0);
    let kicker = match encounter(floor) {
        Some((_, k, _)) => tr(k).to_owned(),
        None => tf!("FLOOR {floor}", floor = roman(floor)),
    };
    centred(ui, &kicker, cx, top, ks, true, glow, a, w * 0.9);
    let name = floor_name(floor);
    centred(ui, name, cx, top + ks * 1.6, ts, true, color::TEXT, a, w * 0.92);
    // the line drawn out from the middle
    let line = ease_out((age - 350) as f32 / 700.0) * (w * 0.32).min(380.0 * s);
    let ly = top + ks * 1.6 + ts * 1.3;
    ui.renderer.fill(cx - line, ly, line * 2.0, 2.0 * s, glow, a);
    diamond(ui, cx - line, ly + 1.0 * s, 3.5 * s, glow, a);
    diamond(ui, cx + line, ly + 1.0 * s, 3.5 * s, glow, a);
    // the champion: portrait and name, a beat later
    let ca = fade(age - 900, TITLE_MS - 900, 500, 800);
    if ca > 0.0 && champion != 0 {
        let portrait = 52.0 * s;
        let py = ly + 14.0 * s + portrait / 2.0;
        theme::fill(ui.renderer, [cx - portrait * 0.7, py - portrait * 0.7, portrait * 1.4, portrait * 1.4], portrait * 0.7, 0x0B0814, 0.6 * ca);
        object_icon(ui, champion, cx, py, portrait);
        let champ = ui.data.objects.get(&champion).map(|d| d.display_id.clone()).unwrap_or_default();
        centred(ui, &champ, cx, py + portrait * 0.75, lay.font(16.0), true, color::GOLD, ca, w * 0.9);
    }
}

/// A phase begins: a slash of the floor's colour sweeps across, the champion's name above the
/// phase's.
fn draw_cue(ui: &mut Ui, lay: &Layout, cue: u8, floor: u8, champion: u16, english: &str, age: i32) {
    if !(0..CUE_MS).contains(&age) {
        return;
    }
    let (w, h, s) = (lay.view_w(), lay.h, lay.s);
    let glow = floor_color(floor);
    let a = fade(age, CUE_MS, 1, 700);
    let sweep = ease_out(age as f32 / 450.0);
    let cy = h * 0.3;
    let band = 54.0 * s;
    let x1 = w * sweep;
    let slant = 30.0 * s;
    let white = ui.renderer.white();
    let [r, g, b] = bsk_render::rgb_f32(0x0B0814);
    let [gr, gg, gb] = bsk_render::rgb_f32(glow);
    // the dark band, slanted at its leading edge
    let top = cy - band / 2.0;
    let bot = cy + band / 2.0;
    let dark = [r, g, b, 0.78 * a];
    // the slant stops at the view's edge, short of the side panel
    ui.renderer.triangle_colors(white, [[0.0, top], [(x1 + slant).min(w), top], [x1, bot]], [[0.5, 0.5]; 3], [dark; 3]);
    ui.renderer.triangle_colors(white, [[0.0, top], [x1, bot], [0.0, bot]], [[0.5, 0.5]; 3], [dark; 3]);
    // its edges in the floor's colour, brightest at the leading edge
    for (y0, y1) in [(top - 2.0 * s, top), (bot, bot + 2.0 * s)] {
        ui.renderer.triangle_colors(white, [[0.0, y0], [x1, y0], [x1, y1]], [[0.5, 0.5]; 3], [[gr, gg, gb, 0.0], [gr, gg, gb, a], [gr, gg, gb, a]]);
        ui.renderer.triangle_colors(white, [[0.0, y0], [x1, y1], [0.0, y1]], [[0.5, 0.5]; 3], [[gr, gg, gb, 0.0], [gr, gg, gb, a], [gr, gg, gb, 0.0]]);
    }
    let ta = fade(age - 250, CUE_MS - 250, 300, 700);
    let cx = w / 2.0;
    let champ = ui.data.objects.get(&champion).map(|d| d.display_id.clone()).unwrap_or_default();
    let ks = lay.font(11.0);
    let ts = lay.font(24.0);
    centred(ui, &champ.to_uppercase(), cx, top + 5.0 * s, ks, true, glow, ta, w * 0.9);
    centred(ui, &cue_name(cue, english).to_uppercase(), cx, top + 5.0 * s + ks * 1.4, ts, true, color::TEXT, ta, w * 0.9);
}

/// How long a failed trial's box takes to be crossed out.
const STRIKE_MS: i32 = 650;

/// The Duat's strike counter, at the bottom right of the world, left of the interact area:
/// "Failed" and a box for each trial that may fail, crossed out in red as they do (the last ends
/// the run); under it, while pets are weaker there, Pet Impairment.
fn draw_trials(ui: &mut Ui, lay: &Layout, t: Trials, now: i32) {
    let s = lay.s;
    let limit = t.limit.max(1);
    let failed = t.failed.min(limit);
    let ls = lay.font(12.0);
    let label = tr("Failed");
    let lw = ui.measure(label, ls, true);
    let b = (22.0 * s).round();
    let gap = (6.0 * s).round();
    let pad = (9.0 * s).round();
    let boxes = limit as f32 * b + (limit - 1) as f32 * gap;
    let ps = lay.font(9.5);
    let pets = (t.pets < 100).then(|| tf!("Pet Impairment: {percent}%", percent = t.pets));
    let pw = pets.as_ref().map_or(0.0, |p| ui.measure(p, ps, false));
    let w = (pad * 2.0 + lw + 10.0 * s + boxes).max(pad * 2.0 + pw);
    let h = pad * 2.0 + b + if pets.is_some() { ps * 1.5 } else { 0.0 };
    let ib = lay.interact_box();
    let r = [(ib[0] - 10.0 * s - w).round(), (lay.h - 10.0 * s - h).round(), w.round(), h.round()];
    // the latest failure: the panel flashes red as its box is crossed out
    let age = now - t.at;
    let flash = if (0..STRIKE_MS * 2).contains(&age) { 1.0 - age as f32 / (STRIKE_MS * 2) as f32 } else { 0.0 };
    theme::fill(ui.renderer, r, 6.0 * s, 0x0B0814, 0.78);
    if flash > 0.0 {
        theme::fill(ui.renderer, r, 6.0 * s, 0xC42A1E, 0.35 * flash);
    }
    let line = if failed > 0 { 0xE0402C } else { floor_color(ENCOUNTER + 1) };
    theme::fill(ui.renderer, [r[0] + 10.0 * s, r[1], r[2] - 20.0 * s, 2.0 * s], 1.0 * s, line, 0.9);
    let by = r[1] + pad;
    ui.label(label, r[0] + pad, (by + (b - ls * 1.2) / 2.0).round(), ls, true, if failed > 0 { 0xFF8A70 } else { color::TEXT });
    let x0 = r[0] + pad + lw + 10.0 * s;
    for i in 0..limit {
        let bx = (x0 + i as f32 * (b + gap)).round();
        theme::frame(ui.renderer, [bx, by, b, b], 3.0 * s, (1.5 * s).max(1.0), (0x6A5A80, 1.0), ((0x150F22, 0.95), (0x1C142C, 0.95)));
        if i >= failed {
            continue;
        }
        // crossed out: a red box and a white X, the newest stamped in from bigger
        let k = if i + 1 == failed { ease_out(age as f32 / STRIKE_MS as f32) } else { 1.0 };
        if k <= 0.0 {
            continue;
        }
        theme::fill(ui.renderer, [bx + 2.0 * s, by + 2.0 * s, b - 4.0 * s, b - 4.0 * s], 2.0 * s, 0xA81E18, 0.95 * k);
        let (cx, cy) = (bx + b / 2.0, by + b / 2.0);
        let arm = b * 0.3 * (1.8 - 0.8 * k);
        cross(ui, cx, cy, arm, (2.6 * s).max(1.5), 0xFFFFFF, k);
    }
    if let Some(p) = pets {
        ui.label(&p, r[0] + pad, by + b + ps * 0.3, ps, false, 0xB8E07A);
    }
}

/// An X of two bars `thick` wide, `arm` from (cx, cy) to each tip.
fn cross(ui: &mut Ui, cx: f32, cy: f32, arm: f32, thick: f32, rgb: u32, a: f32) {
    let white = ui.renderer.white();
    let tint = bsk_render::Tint::color(rgb, a.clamp(0.0, 1.0));
    let h = thick / 2.0 / std::f32::consts::SQRT_2;
    for d in [1.0f32, -1.0] {
        // the bar from (-arm, -arm·d) to (arm, arm·d), widened across itself
        let (p0, p1) = ([cx - arm, cy - arm * d], [cx + arm, cy + arm * d]);
        let (nx, ny) = (h * d, -h);
        let q = [[p0[0] + nx, p0[1] + ny], [p1[0] + nx, p1[1] + ny], [p1[0] - nx, p1[1] - ny], [p0[0] - nx, p0[1] - ny]];
        ui.renderer.triangle(white, [q[0], q[1], q[2]], [[0.5, 0.5]; 3], tint);
        ui.renderer.triangle(white, [q[0], q[2], q[3]], [[0.5, 0.5]; 3], tint);
    }
}

/// A floor cleared: rays behind the words, its time.
fn draw_cleared(ui: &mut Ui, lay: &Layout, floor: u8, secs: i32, age: i32) {
    if !(0..CLEARED_MS).contains(&age) {
        return;
    }
    let (w, h, s) = (lay.view_w(), lay.h, lay.s);
    let a = fade(age, CLEARED_MS, 300, 900);
    let cx = w / 2.0;
    let cy = h * 0.3;
    rays(ui, cx, cy, 170.0 * s * ease_out(age as f32 / 600.0), color::GOLD, 0.22 * a, age as f32 / 2400.0, 14);
    let ts = lay.font(30.0);
    let ss = lay.font(13.0);
    centred(ui, tr("FLOOR CLEARED"), cx, cy - ts * 0.7, ts, true, color::GOLD, a, w * 0.9);
    let line = tf!("{floor} in {time}", floor = floor_name(floor), time = format!("{}:{:02}", secs / 60, secs % 60));
    centred(ui, &line, cx, cy + ts * 0.65, ss, false, color::TEXT, a, w * 0.9);
}

/// The last champion has fallen: the whole tower's colours in turning rays, sparks thrown out, the
/// climb's time.
fn draw_victory(ui: &mut Ui, lay: &Layout, secs: i32, age: i32) {
    if !(0..VICTORY_MS).contains(&age) {
        return;
    }
    let (w, h, s) = (lay.view_w(), lay.h, lay.s);
    let a = fade(age, VICTORY_MS, 400, 1500);
    let cx = w / 2.0;
    let cy = h * 0.32;
    // a white flash as it begins
    let flash = (1.0 - age as f32 / 600.0).max(0.0);
    if flash > 0.0 {
        ui.renderer.fill(0.0, 0.0, w, h, 0xFFFFFF, flash * 0.55);
    }
    let grow = ease_out(age as f32 / 900.0);
    for (i, c) in FLOOR_COLOR[1..].iter().enumerate() {
        rays(ui, cx, cy, (220.0 + 30.0 * i as f32) * s * grow, *c, 0.12 * a, age as f32 / (3000.0 + 700.0 * i as f32) * if i % 2 == 0 { 1.0 } else { -1.0 }, 10);
    }
    // sparks flying out in the floors' colours
    let mut seed = 0x1234_5678u32;
    let mut rnd = || {
        seed ^= seed << 13;
        seed ^= seed >> 17;
        seed ^= seed << 5;
        (seed % 10_000) as f32 / 10_000.0
    };
    let t = age as f32 / 1000.0;
    for i in 0..60 {
        let ang = rnd() * TAU;
        let speed = (60.0 + rnd() * 220.0) * s;
        let delay = rnd() * 1.5;
        let life = 1.6 + rnd() * 1.4;
        let k = ((t - delay) / life).clamp(0.0, 1.0);
        if k <= 0.0 || k >= 1.0 {
            continue;
        }
        let d = speed * k * (2.0 - k);
        let (x, y) = (cx + ang.cos() * d, cy + ang.sin() * d + 40.0 * s * k * k);
        let size = (2.0 + 2.0 * rnd()) * s * (1.0 - k * 0.5);
        ui.renderer.fill(x - size / 2.0, y - size / 2.0, size, size, FLOOR_COLOR[1 + i % (FLOOR_COLOR.len() - 1)], (1.0 - k) * a);
    }
    let ts = lay.font(36.0);
    let ss = lay.font(15.0);
    centred(ui, tr("THE CRUCIBLE IS CONQUERED"), cx, cy - ts * 0.8, ts, true, color::GOLD, a, w * 0.94);
    centred(ui, &tf!("Climbed in {time}", time = format!("{}:{:02}", secs / 60, secs % 60)), cx, cy + ts * 0.6, ss, true, color::TEXT, a, w * 0.9);
}
