//! "How did you find Do Damage?": a small card in the Nexus, once an account. The server asks
//! (`GlobalNotification` kind 2, `GlobalNotificationMessage.AskFoundUs`) while the account has
//! neither answered nor closed it, at most once a day; the answer goes back as `/foundus <id>`,
//! or `/foundus skip` for its X, and either is for good (`Shared/database/FoundUsPoll.cs`, counted
//! on the staff dashboard).
//!
//! It keeps out of the way: in the corner by the HUD's bar (on a phone, whose corners are the
//! thumbs', a strip with only the question under the top buttons, clear of the First Steps, which a
//! tap opens), a few seconds after we arrive, gone while a window is open, on leaving the
//! Nexus, and by itself after a minute. It never takes the keys, and only the card itself takes
//! clicks.

use crate::hud::{inside, Layout, Ui};
use crate::i18n::{mark, tr};
use crate::theme::{self, color, Kind};

/// `GlobalNotification`'s kind for the question.
pub const KIND: i32 = 2;

/// The answers: what the server knows each by (`FoundUsPoll.Options`, in the same order), and its button.
const OPTIONS: [(&str, &str); 9] = [
    ("realmdex-site", mark("RealmDex website")),
    ("realmdex-discord", mark("RealmDex Discord")),
    ("youtube", "YouTube"),
    ("instagram-facebook", "Instagram/Facebook"),
    ("tiktok", "TikTok"),
    ("google", "Google"),
    ("reddit", "Reddit"),
    ("friends", mark("Friends")),
    ("other", mark("Other")),
];
const SKIP: &str = "skip";
/// The phone's strip, which opens; not an answer.
const OPEN: &str = "open";

/// It comes this long after we arrive, slides in, and goes by itself after a minute.
const WAIT_MS: i32 = 3_000;
const SLIDE_MS: i32 = 350;
const SHOW_MS: i32 = 60_000;
/// Clicks count only once it has stood still a moment, so one meant for the world picks nothing.
const SETTLE_MS: i32 = 400;
const THANKS_MS: i32 = 1_800;

/// Its size, HUD units.
const HEAD: f32 = 32.0;
const PAD: f32 = 10.0;
const GAP: f32 = 6.0;
const BUTTON: f32 = 27.0;

struct Card {
    /// How long it has been up (not counting while a window covered it), and when that was.
    up: i32,
    drawn: i32,
    /// Since when it's going (`up`).
    leaving: Option<i32>,
    /// Answered: it says thanks, then goes.
    thanked: Option<i32>,
    /// The phone's strip was tapped: the answers show.
    open: bool,
}

impl Card {
    /// How far it's in: 0 out of sight, 1 in its place.
    fn shown(&self) -> f32 {
        let come = (self.up - WAIT_MS) as f32 / SLIDE_MS as f32;
        let gone = self.leaving.map_or(0.0, |t| (self.up - t) as f32 / SLIDE_MS as f32);
        let k = come.min(1.0 - gone).clamp(0.0, 1.0);
        1.0 - (1.0 - k) * (1.0 - k)
    }

    fn settled(&self) -> bool {
        self.up >= WAIT_MS + SLIDE_MS + SETTLE_MS && self.leaving.is_none() && self.thanked.is_none()
    }
}

#[derive(Default)]
pub struct FoundUs {
    card: Option<Card>,
    /// Where it was last drawn, and its answers (the X's is `SKIP`).
    at: Option<[f32; 4]>,
    hits: Vec<(&'static str, [f32; 4])>,
}

impl FoundUs {
    /// The server asks.
    pub fn ask(&mut self, now: i32) {
        self.card = Some(Card { up: 0, drawn: now, leaving: None, thanked: None, open: false });
    }

    /// We're in another world: unanswered, the server asks again another day.
    pub fn clear(&mut self) {
        self.card = None;
        self.hide();
    }

    /// Not drawn this frame: nothing to click.
    pub fn hide(&mut self) {
        self.at = None;
        self.hits.clear();
    }

    /// Where it is on the screen, while it shows.
    pub fn rect(&self) -> Option<[f32; 4]> {
        self.at
    }

    /// Whether a point is on the card (so a click there doesn't shoot).
    pub fn on(&self, pos: (f64, f64)) -> bool {
        self.at.is_some_and(|r| inside(r, pos))
    }

    /// A click: `None` when it isn't on the card, else what to tell the server, if it picked something.
    pub fn click(&mut self, pos: (f64, f64)) -> Option<Option<String>> {
        if !self.on(pos) {
            return None;
        }
        let Some(card) = self.card.as_mut().filter(|c| c.settled()) else { return Some(None) };
        let picked = self.hits.iter().find(|(_, r)| inside(*r, pos)).map(|(id, _)| *id);
        match picked {
            Some(OPEN) => {
                card.open = true;
                return Some(None);
            }
            Some(SKIP) => card.leaving = Some(card.up),
            Some(_) => card.thanked = Some(card.up),
            None => {}
        }
        Some(picked.map(|id| format!("/foundus {id}")))
    }

    /// The card's clock: goes on while it's drawn, stops at its end.
    fn tick(&mut self, now: i32, held: bool) {
        let Some(c) = &mut self.card else { return };
        c.up += (now - c.drawn).clamp(0, 100);
        c.drawn = now;
        let over = match c.thanked {
            Some(t) => c.up >= t + THANKS_MS,
            // (not from under the mouse)
            None => c.up >= WAIT_MS + SHOW_MS && !held,
        };
        if over && c.leaving.is_none() {
            c.leaving = Some(c.up);
        }
        if c.leaving.is_some_and(|t| c.up >= t + SLIDE_MS) {
            self.card = None;
        }
    }

    pub fn draw(&mut self, ui: &mut Ui, lay: &Layout, mouse: (f64, f64), now: i32) {
        let held = self.on(mouse);
        self.hide();
        self.tick(now, held);
        let Some(card) = &self.card else { return };
        let k = card.shown();
        if k <= 0.0 {
            return;
        }
        let s = lay.s;
        let folded = lay.compact && !card.open && card.thanked.is_none();
        // three by three in the corner; on a phone low and wide, under the gold and the minimap's side
        let cols = if lay.compact { 5 } else { 3 };
        let rows = OPTIONS.len().div_ceil(cols);
        let h = if folded { HEAD } else { HEAD + rows as f32 * BUTTON + (rows - 1) as f32 * GAP + PAD } * s;
        let (w, r) = if lay.compact {
            // (the gold and fame beside the minimap take 130 units: the popups keep off them too)
            let right = lay.credits_right() - if folded { 130.0 } else { 10.0 } * s;
            let w = (if folded { 215.0 } else { 560.0 } * s).min(right - lay.left() - 10.0 * s);
            let y = lay.safe[1] + if folded { 50.0 } else { 92.0 } * s;
            (w, [(right - w).round(), (y - (1.0 - k) * (y + h)).round(), w, h])
        } else {
            let right = lay.chat_right();
            let w = (360.0 * s).min(right - lay.left() - 24.0 * s);
            let y = lay.bottom() - h - 12.0 * s;
            (w, [(right - w - 12.0 * s).round(), (y + (1.0 - k) * (lay.h - y)).round(), w, h])
        };
        self.at = Some(r);
        theme::panel(ui.renderer, r, s);
        if card.thanked.is_some() {
            let size = lay.font(16.0);
            let size = ui.fit_size(tr("Thank you!"), w - 2.0 * PAD * s, size, true);
            let tw = ui.measure(tr("Thank you!"), size, true);
            ui.label(tr("Thank you!"), r[0] + (w - tw) / 2.0, r[1] + (h - size * 1.22) / 2.0, size, true, color::GOLD);
            return;
        }
        let close = [r[0] + w - HEAD * s, r[1], HEAD * s, HEAD * s];
        let over = inside(close, mouse);
        ui.label_fit(tr("How did you find Do Damage?"), r[0] + PAD * s, r[1] + 8.0 * s, w - (HEAD + PAD) * s, lay.font(13.0), true, color::TEXT);
        theme::cross(ui.renderer, close[0] + close[2] / 2.0, close[1] + close[3] / 2.0, 4.5 * s, (1.8 * s).max(1.0), if over { color::TEXT } else { color::TEXT_MUTED });
        self.hits.push((SKIP, close));
        if folded {
            self.hits.push((OPEN, r));
            return;
        }
        let bw = (w - (2.0 * PAD + (cols - 1) as f32 * GAP) * s) / cols as f32;
        for (i, (id, label)) in OPTIONS.iter().enumerate() {
            let (col, row) = ((i % cols) as f32, (i / cols) as f32);
            let b = [r[0] + PAD * s + col * (bw + GAP * s), r[1] + (HEAD + row * (BUTTON + GAP)) * s, bw, BUTTON * s];
            ui.button(b, tr(label), Kind::Secondary, inside(b, mouse), s * 0.85);
            self.hits.push((id, b));
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    /// The card up for `ms`, with its X and one answer drawn.
    fn up(ms: i32) -> FoundUs {
        let mut f = FoundUs::default();
        f.ask(0);
        for t in (0..=ms).step_by(50) {
            f.tick(t, false);
        }
        f.at = Some([0.0, 0.0, 100.0, 100.0]);
        f.hits = vec![(SKIP, [80.0, 0.0, 20.0, 20.0]), ("reddit", [0.0, 40.0, 50.0, 20.0])];
        f
    }

    #[test]
    fn an_answer_is_sent_once() {
        let mut f = up(10_000);
        assert_eq!(f.click((200.0, 50.0)), None);
        assert_eq!(f.click((60.0, 90.0)), Some(None));
        assert_eq!(f.click((10.0, 50.0)), Some(Some("/foundus reddit".into())));
        // it says thanks: another click, a double one, sends nothing
        assert_eq!(f.click((10.0, 50.0)), Some(None));
        for t in (10_000..13_000).step_by(50) {
            f.tick(t, true);
        }
        assert!(f.card.is_none());
    }

    #[test]
    fn closing_it_is_an_answer() {
        let mut f = up(10_000);
        assert_eq!(f.click((90.0, 10.0)), Some(Some("/foundus skip".into())));
        for t in (10_000..11_000).step_by(50) {
            f.tick(t, false);
        }
        assert!(f.card.is_none());
    }

    #[test]
    fn a_phones_strip_opens_without_answering() {
        let mut f = up(10_000);
        f.hits = vec![(SKIP, [80.0, 0.0, 20.0, 20.0]), (OPEN, [0.0, 0.0, 100.0, 20.0])];
        assert_eq!(f.click((10.0, 10.0)), Some(None));
        assert!(f.card.as_ref().is_some_and(|c| c.open && c.settled()));
        // its X, over the strip, still closes it
        assert_eq!(f.click((90.0, 10.0)), Some(Some("/foundus skip".into())));
    }

    #[test]
    fn a_click_as_it_comes_picks_nothing() {
        assert_eq!(up(WAIT_MS + SLIDE_MS).click((10.0, 50.0)), Some(None));
    }

    #[test]
    fn it_goes_by_itself_but_not_from_under_the_mouse() {
        assert!(up(WAIT_MS + SHOW_MS - 500).card.is_some());
        assert!(up(WAIT_MS + SHOW_MS + 1_000).card.is_none());
        let mut f = up(WAIT_MS + SHOW_MS - 500);
        for t in (WAIT_MS + SHOW_MS - 500..WAIT_MS + SHOW_MS + 5_000).step_by(50) {
            f.tick(t, true);
        }
        assert!(f.card.is_some());
        // a window over it for a while: its minute waits
        let mut f = up(5_000);
        f.tick(500_000, false);
        assert!(f.card.as_ref().is_some_and(|c| c.up < 6_000));
    }
}
