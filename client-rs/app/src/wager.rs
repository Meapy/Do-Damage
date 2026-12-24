//! Mirabel's cards on screen (the Crucible's ninth floor, the server's `Wager.cs`), told by three
//! `Crucible` messages: the three she has dealt (`kind::DEAL`), how many climbers stand on each
//! (`kind::VOTES`) and what's in play (`kind::HAND`). While a deal is open its cards are shown
//! under the climb's tracker, each with what it gives and what it costs, the one we're standing on
//! lit; what's in play is listed under them, and on its own once the deal is settled.

use crate::crucible::{centred, ease_out};
use crate::hud::{alt_icon, Layout, Ui};
use crate::i18n::{mark, tr};
use crate::theme::{self, color};
use bsk_proto::Crucible;
use bsk_world::World;

/// A card: its name, what it gives the climbers, and what it costs them. In the server's order
/// (`Card`), which is that of the Dealt Card's looks too.
const DECK: [(&str, &str, &str); 11] = [
    ("", "", ""),
    (mark("Glass Table"), mark("She takes a quarter more damage"), mark("She deals a quarter more, too")),
    (mark("Loaded Dice"), mark("She can't move"), mark("She attacks a third faster")),
    (mark("Double or Nothing"), mark("Purses fall: healing and Damaging"), mark("Bombs fall on you, too")),
    (mark("Short Stack"), mark("She has half her shots"), mark("The table loses its edge")),
    (mark("High Tide"), mark("You heal quickly"), mark("The felt slides under you")),
    (mark("Joker"), mark("One card's gain"), mark("Another card's price")),
    (mark("Blackjack"), mark("Every 21st hit costs her dearly"), mark("She throws 21 coins at a time")),
    (mark("Court Cards"), mark("You are Armored"), mark("Her knaves join in")),
    (mark("Quick Shuffle"), mark("You are Speedy"), mark("She keeps vanishing")),
    (mark("Blind Bet"), mark("You are Berserk"), mark("The lights go out")),
];

/// The card that puts the lights out.
const BLIND: u8 = 10;
/// How near a card is standing on it (`WagerRules.SpotReach`).
const REACH: f64 = 2.6;

const GAIN: u32 = 0x8CF0A8;
const PRICE: u32 = 0xFF8C8C;
const VIOLET: u32 = 0xB890FF;

/// `crucible::Climb`'s part of her fight.
#[derive(Default)]
pub struct Wager {
    deal: Option<Deal>,
    /// The deal just settled: which was taken goes on showing a moment.
    hand: Vec<(u8, u8)>,
    hand_at: i32,
    /// The lights: since when they've been as they are, and whether that's out.
    blind: (bool, i32),
    /// The card we stand on, by its face.
    on: Option<u8>,
}

struct Deal {
    cards: [u8; 3],
    marked: Option<usize>,
    at: i32,
    /// When it closes.
    until: i32,
    votes: [u8; 3],
    /// When a card was last turned over, and which.
    turned: Option<(usize, i32)>,
}

impl Wager {
    pub fn deal(&mut self, m: &Crucible, now: i32) {
        let cards = [0, 4, 8].map(|s| (m.champion >> s & 15) as u8);
        if m.champion == 0 {
            self.deal = None;
            return;
        }
        let until = now + m.seconds;
        self.deal = Some(match self.deal.take() {
            // the marked one turning over: the same deal
            Some(d) if m.seconds < 2500 => {
                let turned = (0..3).find(|&i| d.cards[i] != cards[i]).map(|i| (i, now));
                Deal { cards, until, turned: turned.or(d.turned), ..d }
            }
            _ => Deal { cards, marked: (m.cue as usize).checked_sub(1).filter(|&i| i < 3), at: now, until, votes: [0; 3], turned: None },
        });
    }

    pub fn votes(&mut self, m: &Crucible) {
        if let Some(d) = &mut self.deal {
            d.votes = [0, 8, 16].map(|s| (m.seconds >> s & 255) as u8);
        }
    }

    pub fn hand(&mut self, m: &Crucible, now: i32) {
        self.deal = None;
        self.hand = [0, 8].map(|s| ((m.champion >> s & 15) as u8, (m.champion >> (s + 4) & 15) as u8)).into_iter().filter(|h| *h != (0, 0)).collect();
        self.hand_at = now;
        let out = self.hand.iter().any(|h| h.1 == BLIND);
        if out != self.blind.0 {
            self.blind = (out, now);
        }
    }

    /// How dark Blind Bet has made it (0 to 1).
    pub fn darkness(&self, now: i32) -> f32 {
        let t = ((now - self.blind.1) as f32 / 700.0).clamp(0.0, 1.0);
        0.9 * if self.blind.0 { t } else if self.blind.1 == 0 { 0.0 } else { 1.0 - t }
    }

    /// Which card we're standing on, from the world.
    pub fn look(&mut self, world: &World, data: &bsk_data::GameData) {
        self.on = None;
        let (Some(_), Some(me)) = (&self.deal, world.player()) else { return };
        self.on = world
            .objects
            .values()
            .filter(|o| (o.x - me.x).hypot(o.y - me.y) <= REACH && data.objects.get(&o.object_type).is_some_and(|d| d.id == "Dealt Card"))
            .find_map(|o| o.stat_int(61))
            .map(|c| c as u8);
    }

    pub fn draw(&self, ui: &mut Ui, lay: &Layout, now: i32) {
        let s = lay.s;
        let Some(card) = ui.data.object_ids.get("Dealt Card").copied() else { return };
        let cx = (lay.view_w() / 2.0).round();
        let mut top = 74.0 * s;
        if let Some(d) = self.deal.as_ref().filter(|d| now < d.until + 1500) {
            top = self.draw_deal(ui, lay, d, card, cx, top, now);
        }
        // what's in play
        let a = ((now - self.hand_at) as f32 / 300.0).clamp(0.0, 1.0);
        for &(gain, price) in &self.hand {
            let same = gain == price;
            let face = if gain != 0 { gain } else { price };
            let (_, g, _) = DECK[gain.min(10) as usize];
            let (_, _, p) = DECK[price.min(10) as usize];
            let ns = lay.font(10.0);
            let name = if same { tr(DECK[face.min(10) as usize].0) } else if gain == 0 { tr("Bluff called") } else { tr("Joker") };
            let texts = [(name, true, color::GOLD), (if gain != 0 { tr(g) } else { "" }, false, GAIN), (tr(p), false, PRICE)];
            let gap = 9.0 * s;
            let icon = 26.0 * s;
            let widths = texts.map(|(t, bold, _)| if t.is_empty() { 0.0 } else { ui.measure(t, ns, bold) + gap });
            let w = (widths.iter().sum::<f32>() + icon + 10.0 * s).min(lay.view_w() - 8.0 * s);
            let h = 22.0 * s;
            let x = (cx - w / 2.0).round();
            theme::fill(ui.renderer, [x, top, w, h], 6.0 * s, 0x1A0A14, 0.78 * a);
            theme::fill(ui.renderer, [x + 8.0 * s, top, w - 16.0 * s, 1.5 * s], 0.0, 0xFFD860, 0.8 * a);
            alt_icon(ui, card, face as i32, x + 4.0 * s + icon / 2.0, top + h / 2.0, icon);
            let mut tx = x + icon + 9.0 * s;
            for ((t, bold, c), tw) in texts.into_iter().zip(widths) {
                if !t.is_empty() {
                    let t = crate::npc::fit(ui, t, ns, (x + w - tx).max(1.0));
                    ui.label_alpha(&t, tx.round(), (top + (h - ns * 1.22) / 2.0).round(), ns, bold, c, a);
                }
                tx += tw;
            }
            top += h + 4.0 * s;
        }
    }

    /// The three on offer; where what's under them may start.
    #[allow(clippy::too_many_arguments)]
    fn draw_deal(&self, ui: &mut Ui, lay: &Layout, d: &Deal, card: u16, cx: f32, top: f32, now: i32) -> f32 {
        // no wider than the world, whatever the screen
        let s = lay.s * ((lay.view_w() - 12.0) / (566.0 * lay.s)).min(1.0);
        let (w, h, gap) = (182.0 * s, 84.0 * s, 8.0 * s);
        let x0 = cx - (3.0 * w + 2.0 * gap) / 2.0;
        let font = |px: f32| lay.font(px) * s / lay.s;
        for (i, &c) in d.cards.iter().enumerate() {
            // dealt one after another, down from above
            let t = ease_out((now - d.at - 90 * i as i32) as f32 / 320.0);
            let mine = self.on == Some(c);
            let marked = d.marked == Some(i);
            let (x, y) = ((x0 + i as f32 * (w + gap)).round(), (top - (1.0 - t) * 40.0 * s).round());
            let pulse = 0.5 + 0.5 * (now as f32 / 130.0).sin();
            if mine {
                theme::fill(ui.renderer, [x - 4.0 * s, y - 4.0 * s, w + 8.0 * s, h + 8.0 * s], 9.0 * s, 0xFFE48A, (0.35 + 0.35 * pulse) * t);
            }
            let edge = if marked { VIOLET } else if mine { 0xFFF0B0 } else { 0xC8862A };
            theme::fill(ui.renderer, [x - 1.5 * s, y - 1.5 * s, w + 3.0 * s, h + 3.0 * s], 7.0 * s, edge, t);
            theme::fill(ui.renderer, [x, y, w, h], 6.0 * s, if mine { 0x3A1626 } else { 0x1E0C18 }, 0.96 * t);
            // turned over just now: a flash of it
            if let Some((_, at)) = d.turned.filter(|(k, _)| *k == i) {
                let f = 1.0 - ((now - at) as f32 / 500.0).clamp(0.0, 1.0);
                theme::fill(ui.renderer, [x, y, w, h], 6.0 * s, 0xFFFFFF, f * 0.8);
            }
            let (name, gain, price) = DECK[c.min(10) as usize];
            // (the card itself is the middle 28 of its picture's 48 pixels)
            let icon = 58.0 * s;
            if t > 0.3 {
                alt_icon(ui, card, c as i32, x + 4.0 * s + icon * 0.42, y + h * 0.47, 92.0 * s);
            }
            let tx = x + icon + 1.0 * s;
            let tw = x + w - tx - 5.0 * s;
            let ns = font(11.5);
            let name = crate::npc::fit(ui, tr(name), ns, tw);
            ui.label_alpha(&name, tx.round(), (y + 5.0 * s).round(), ns, true, if marked { 0xE0CCFF } else { color::GOLD }, t);
            let ls = font(9.5);
            let mut ty = y + 5.0 * s + ns * 1.4;
            for (text, c) in [(gain, GAIN), (price, PRICE)] {
                for line in crate::crucible::lines(ui, tr(text), ls, tw).into_iter().take(2) {
                    ui.label_alpha(&line, tx.round(), ty.round(), ls, false, c, t);
                    ty += ls * 1.22;
                }
                ty += 2.0 * s;
            }
            if marked && d.turned.is_none() {
                centred(ui, tr("Marked"), x + 4.0 * s + icon * 0.42, y + h - font(9.0) * 1.35, font(9.0), true, VIOLET, t, icon);
            }
            // who's on it
            for v in 0..d.votes[i].min(8) {
                crate::crucible::diamond(ui, x + w - (8.0 + 10.0 * v as f32) * s, y + h, 4.5 * s, 0xFFFFFF, t);
            }
        }
        // the time left, under them all
        let left = ((d.until - now) as f32 / (d.until - d.at).max(1) as f32).clamp(0.0, 1.0);
        let full = 3.0 * w + 2.0 * gap;
        let y = top + h + 8.0 * s;
        ui.renderer.fill(x0, y, full, 3.0 * s, 0x1A0A14, 0.8);
        let run = full * left;
        ui.renderer.fill(cx - run / 2.0, y, run, 3.0 * s, if left < 0.25 { 0xFF6A6A } else { 0xFFD860 }, 1.0);
        let ls = font(11.0);
        let line = if self.on.is_some() { tr("You are standing on it") } else { tr("Stand on the card you want") };
        centred(ui, line, cx, y + 5.0 * s, ls, true, color::TEXT, 1.0, full);
        y + 5.0 * s + ls * 1.6
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn told(kind: u8, cue: u8, champion: u16, seconds: i32) -> Crucible {
        Crucible { kind, floor: 9, cue, champion, seconds, text: String::new() }
    }

    #[test]
    fn a_deal_is_laid_turned_over_and_taken() {
        let mut w = Wager::default();
        w.deal(&told(11, 2, 1 | 4 << 4 | 10 << 8, 5500), 1000);
        let d = w.deal.as_ref().unwrap();
        assert_eq!((d.cards, d.marked), ([1, 4, 10], Some(1)));
        w.votes(&told(13, 0, 0, 2 | 1 << 16));
        // the marked one shows its true face: the same deal, its votes kept
        w.deal(&told(11, 2, 1 | 7 << 4 | 10 << 8, 1100), 5400);
        let d = w.deal.as_ref().unwrap();
        assert_eq!((d.cards, d.votes, d.turned, d.at), ([1, 7, 10], [2, 0, 1], Some((1, 5400)), 1000));
        // Blind Bet taken: the lights out, and back with the next hand
        w.hand(&told(12, 0, 10 | 10 << 4, 0), 6500);
        assert!(w.deal.is_none() && w.hand == [(10, 10)]);
        assert!(w.darkness(9000) > 0.8);
        w.hand(&told(12, 0, 0, 0), 9000);
        assert!(w.hand.is_empty() && w.darkness(12000) == 0.0);
    }
}
