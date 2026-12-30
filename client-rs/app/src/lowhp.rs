//! Low health: blood creeps in from the sides and corners of the view (`bleed` in the renderer's
//! post.wgsl), further and thicker the less health is left, beating like a heart that quickens.
//! It's drawn on the world, under the HUD, so the bars and the chat stay clear.

use bsk_render::Hurt;

/// The share of our health where it begins, and where it's at its worst.
const FROM: f32 = 0.4;
const WORST: f32 = 0.1;
/// How long it takes to come over all the way, and to go, in ms.
const COMES: f32 = 350.0;
const GOES: f32 = 900.0;
/// A heartbeat as it begins and at its worst, in ms.
const CALM: f32 = 1300.0;
const RACING: f32 = 650.0;

#[derive(Default)]
pub struct LowHp {
    /// How far it has come over (0 to 1), eased toward what our health says.
    strength: f32,
    /// How far through a heartbeat we are (0 to 1): kept, as its length changes.
    beat: f32,
    last: i32,
}

/// How bad `hp` of `max` is: 0 from `FROM` of it up, 1 from `WORST` down. A little shows as soon
/// as it begins, so crossing the line is noticed.
fn badness(hp: i32, max: i32) -> f32 {
    if max <= 0 {
        return 0.0;
    }
    let left = hp.max(0) as f32 / max as f32;
    if left >= FROM {
        return 0.0;
    }
    0.2 + 0.8 * ((FROM - left) / (FROM - WORST)).min(1.0)
}

impl LowHp {
    /// A frame: our health now (`max` 0: none to show).
    pub fn update(&mut self, hp: i32, max: i32, now: i32) {
        let dt = (now - self.last).clamp(0, 200) as f32;
        self.last = now;
        let goal = badness(hp, max);
        self.strength = if goal > self.strength { (self.strength + dt / COMES).min(goal) } else { (self.strength - dt / GOES).max(goal) };
        self.beat = if self.strength > 0.0 { (self.beat + dt / (CALM + (RACING - CALM) * self.strength)).fract() } else { 0.0 };
    }

    /// What the renderer draws: the world shows up to `right` pixels across, `tile` pixels a tile.
    pub fn look(&self, right: f32, tile: f32, now: i32) -> Option<Hurt> {
        (self.strength > 0.0).then(|| Hurt {
            strength: self.strength,
            beat: crate::auras::heartbeat(self.beat * 1400.0),
            right,
            // the art's own pixels: eight to a tile
            cell: (tile / 8.0).round().max(2.0),
            time: now as f32 / 1000.0,
        })
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn comes_with_low_health_and_goes_with_healing() {
        assert_eq!(badness(400, 1000), 0.0);
        assert!(badness(390, 1000) > 0.15);
        assert!(badness(200, 1000) > badness(300, 1000));
        assert_eq!(badness(50, 1000), badness(100, 1000));
        assert_eq!(badness(0, 0), 0.0);

        let mut low = LowHp::default();
        let mut now = 0;
        let mut run = |low: &mut LowHp, hp: i32, ms: i32| {
            for _ in 0..ms / 16 {
                now += 16;
                low.update(hp, 1000, now);
            }
        };
        run(&mut low, 1000, 500);
        assert!(low.look(1000.0, 50.0, 0).is_none());
        run(&mut low, 100, 500);
        assert_eq!(low.look(1000.0, 50.0, 0).unwrap().strength, badness(100, 1000));
        // a potion: it eases away rather than vanishing
        run(&mut low, 1000, 100);
        assert!(low.look(1000.0, 50.0, 0).unwrap().strength > 0.5);
        run(&mut low, 1000, 1000);
        assert!(low.look(1000.0, 50.0, 0).is_none());
    }
}
