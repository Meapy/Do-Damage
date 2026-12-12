//! The Bard's lute: every sound of a song (`particles/ballad.rs` asks for them as `Cue`s), put
//! together from recordings of real instruments, each note pitched to the one the song needs.
//!
//! The recordings (`Bank`) are VSCO 2: Community Edition's (Versilian Studios, CC0): a concert
//! harp from D2 to D6, a glockenspiel, hand drums, a tambourine, a suspended cymbal and a bell
//! tree, trimmed by `tools/lute_samples.py` into `app/sounds/lute/` and built into the client
//! (`RECORDINGS`), so they play on any server. `audio.rs` decodes them, one a frame, once a Bard is
//! near, and plays nothing of a song until they're all in.
//!
//! The song is in D, a chord every two beats round the oldest progression there is (I V vi IV),
//! and the notes are the chord's: a note in time is always in tune. The better the song is
//! played, the more it sounds like one:
//! - under our own Bard the beat plays (`Cue::Beat`): a hand drum and the harp's bass to play
//!   along to, then a tambourine, the chord, shakes of it, and at the top of the Crescendo a
//!   cymbal rolling up into the next beat (the Finale is ready);
//! - a note climbs the chord with the Crescendo (`Cue::Note`); a Perfect one rings out, a Good
//!   one is damped, a Miss is a string slipping flat as it's choked, over a dull knock;
//! - the streak of Perfect notes in a row (kept across songs, lost on anything less) fills each
//!   note out: a harmony under it at 2, the glockenspiel over it at 3, a flourish and an echo at
//!   5, the bell tree and the bass at 8;
//! - the Finale comes home to D: the harp swept from the bottom up, the bass drum and cymbal, the
//!   glockenspiel climbing, and after a flawless song the bell tree and the glockenspiel coming
//!   back down.

use std::collections::HashMap;

pub const RATE: u32 = 44_100;
const SR: f32 = RATE as f32;
/// D3, the song's key (MIDI).
const KEY: i32 = 50;
/// The progression, a chord every two beats: I V vi IV (D A Bm G), semitones over the key.
const CHORDS: [[i32; 3]; 4] = [[0, 4, 7], [7, 11, 14], [9, 12, 16], [5, 9, 12]];
/// A beat, ms (`particles::ballad::BEAT_MS`).
const BEAT: f32 = 750.0;

/// The harp's recordings, by the note each sounds (MIDI).
const HARP: [(&str, i32); 15] = [
    ("harp_D2", 38),
    ("harp_F2", 41),
    ("harp_A2", 45),
    ("harp_C3", 48),
    ("harp_E3", 52),
    ("harp_G3", 55),
    ("harp_B3", 59),
    ("harp_D4", 62),
    ("harp_F4", 65),
    ("harp_A4", 69),
    ("harp_C5", 72),
    ("harp_E5", 76),
    ("harp_G5", 79),
    ("harp_B5", 83),
    ("harp_D6", 86),
];
/// The glockenspiel's: it sounds an octave over the note its file is named for.
const GLOCK: [(&str, i32); 5] = [("glock_G4", 79), ("glock_C5", 84), ("glock_G5", 91), ("glock_C6", 96), ("glock_G6", 103)];
/// The rest, played as they are.
const DRUMS: [&str; 9] = ["drum_low", "drum_tap", "drum_log", "bass_drum", "tamb_hit", "tamb_shake", "cymbal", "bell_tree", "cymbal_roll"];

/// Every recording the lute plays, by name.
pub fn files() -> impl Iterator<Item = &'static str> {
    HARP.iter().chain(GLOCK.iter()).map(|(n, _)| *n).chain(DRUMS)
}

macro_rules! recordings {
    ($($name:literal),* $(,)?) => {
        [$(($name, include_bytes!(concat!("../sounds/lute/", $name, ".mp3")) as &[u8])),*]
    };
}

/// The recordings themselves, MP3s built into the client (`files()` names each; a test checks).
pub const RECORDINGS: [(&str, &[u8]); 29] = recordings!(
    "harp_D2", "harp_F2", "harp_A2", "harp_C3", "harp_E3", "harp_G3", "harp_B3", "harp_D4", "harp_F4", "harp_A4", "harp_C5", "harp_E5",
    "harp_G5", "harp_B5", "harp_D6", "glock_G4", "glock_C5", "glock_G5", "glock_C6", "glock_G6", "drum_low", "drum_tap", "drum_log",
    "bass_drum", "tamb_hit", "tamb_shake", "cymbal", "bell_tree", "cymbal_roll",
);

/// Recording `i` of `RECORDINGS` decoded: `(name, channels, rate, samples)`, for `Bank::new`.
pub fn decode(i: usize) -> Option<(String, u16, u32, Vec<f32>)> {
    use rodio::Source;
    let (name, bytes) = RECORDINGS.get(i)?;
    let d = rodio::Decoder::new(std::io::Cursor::new(*bytes)).ok()?;
    let (channels, rate) = (d.channels(), d.sample_rate());
    Some((name.to_string(), channels, rate, d.collect()))
}

/// The recordings, mono at `RATE`, by name (`harp_D4`).
pub struct Bank {
    sounds: HashMap<String, Vec<f32>>,
}

impl Bank {
    /// From `files()`' sounds as decoded: `(name, channels, rate, samples)`. Mixed down to mono,
    /// brought to `RATE`, and the near-silence an MP3 starts with cut, so each lands on its beat.
    pub fn new(decoded: impl IntoIterator<Item = (String, u16, u32, Vec<f32>)>) -> Self {
        let mut sounds = HashMap::new();
        for (name, channels, rate, samples) in decoded {
            let ch = channels.max(1) as usize;
            let mono: Vec<f32> = samples.chunks(ch).map(|c| c.iter().sum::<f32>() / ch as f32).collect();
            let mut s = if rate == RATE || rate == 0 { mono } else { resample(&mono, rate as f32 / SR) };
            let peak = s.iter().fold(0f32, |m, v| m.max(v.abs()));
            if let Some(first) = s.iter().position(|v| v.abs() > peak * 0.02) {
                s.drain(..first.saturating_sub(RATE as usize / 1000));
            }
            sounds.insert(name, s);
        }
        Bank { sounds }
    }

    /// Whether it has every recording the lute plays.
    pub fn complete(&self) -> bool {
        files().all(|f| self.sounds.contains_key(f))
    }

    fn get(&self, name: &str) -> &[f32] {
        self.sounds.get(name).map_or(&[], |s| s.as_slice())
    }

    /// The recording nearest `midi` from `set`, and how much faster to play it to sound `midi`.
    fn nearest(&self, set: &[(&str, i32)], midi: f32) -> (&[f32], f32) {
        let (name, at) = set.iter().min_by(|a, b| (a.1 as f32 - midi).abs().total_cmp(&(b.1 as f32 - midi).abs())).copied().unwrap_or(("", 0));
        (self.get(name), 2f32.powf((midi - at as f32) / 12.0))
    }
}

/// `s` played `ratio` times as fast (linear between samples).
fn resample(s: &[f32], ratio: f32) -> Vec<f32> {
    let n = (s.len() as f32 / ratio) as usize;
    (0..n)
        .map(|i| {
            let p = i as f32 * ratio;
            let k = p as usize;
            let f = p - k as f32;
            s.get(k).copied().unwrap_or(0.0) * (1.0 - f) + s.get(k + 1).copied().unwrap_or(0.0) * f
        })
        .collect()
}

/// A sound of a song.
#[derive(Clone, Copy, Debug, PartialEq)]
pub enum Cue {
    /// The song strikes up.
    Strum { tier: u8, streak: u32 },
    /// Beat `beat` of our own song, `lead` ms from now.
    Beat { beat: i32, crescendo: i32, lead: i32 },
    /// A note of `grade` (0 a miss, 1 good, 2 perfect) near beat `beat`, the Crescendo at `step`
    /// after it, `streak` Perfect notes in a row with it. `other`: another player's.
    Note { beat: i32, grade: u8, step: i32, streak: u32, tier: u8, other: bool },
    /// The note we heard as in time was a Miss after all.
    Sour { beat: i32 },
    /// The Finale, `streak` Perfect notes in a row leading to it.
    Finale { streak: u32, tier: u8, other: bool },
    /// An Adept's glyph closing, the `closed`-th of their line (0 a line tied off): the harp the
    /// song is played on does for the quill's light too.
    Glyph { closed: i32, grand: bool, other: bool },
}

impl Cue {
    /// Which voice it plays in (the mixer's limits are a voice's).
    pub fn voice(&self) -> &'static str {
        match self {
            Cue::Strum { .. } => "lute/strum",
            Cue::Beat { .. } => "lute/beat",
            Cue::Note { other: true, .. } | Cue::Finale { other: true, .. } => "lute/other",
            Cue::Note { .. } | Cue::Sour { .. } => "lute/note",
            Cue::Finale { .. } => "lute/finale",
            Cue::Glyph { other: true, .. } => "glyph/other",
            Cue::Glyph { .. } => "glyph",
        }
    }

    pub fn volume(&self) -> f32 {
        match self {
            Cue::Note { other: true, .. } | Cue::Finale { other: true, .. } => 0.35,
            Cue::Strum { .. } => 0.8,
            Cue::Beat { .. } => 0.6,
            Cue::Note { .. } => 0.9,
            Cue::Sour { .. } => 0.6,
            Cue::Finale { .. } => 0.95,
            Cue::Glyph { other: true, .. } => 0.25,
            Cue::Glyph { .. } => 0.7,
        }
    }

    /// The sound, mono at `RATE`.
    pub fn render(&self, bank: &Bank) -> Vec<f32> {
        match *self {
            Cue::Strum { tier, streak } => strum(bank, tier, streak),
            Cue::Beat { beat, crescendo, lead } => beat_sound(bank, beat, crescendo, lead),
            Cue::Note { grade: 0, beat, .. } | Cue::Sour { beat } => sour(bank, beat),
            Cue::Note { beat, grade, step, streak, .. } => note(bank, beat, grade, step, streak),
            Cue::Finale { streak, .. } => finale(bank, streak),
            Cue::Glyph { closed, grand, .. } => glyph(bank, closed, grand),
        }
    }
}

/// The chord at beat `beat`.
pub fn chord(beat: i32) -> [i32; 3] {
    CHORDS[(beat.max(0) / 2 % 4) as usize]
}

/// The chord's notes from D4 up to A5, low to high: what a note climbs.
fn ladder(beat: i32) -> Vec<i32> {
    let mut notes: Vec<i32> = (0..4).flat_map(|o| chord(beat).map(|c| KEY + 12 + (c % 12) + 12 * o)).filter(|&m| (KEY + 12..=KEY + 31).contains(&m)).collect();
    notes.sort_unstable();
    notes
}

/// Which rung of the ladder a note with the Crescendo at `step` after it and `streak` stands on.
fn rung(step: i32, streak: u32, len: usize) -> usize {
    (step.max(0) as usize + (streak as usize / 3).min(2)).min(len - 1)
}

/// A sound being put together.
struct Mix<'a> {
    buf: Vec<f32>,
    bank: &'a Bank,
}

impl<'a> Mix<'a> {
    fn new(bank: &'a Bank, ms: f32) -> Self {
        Mix { buf: vec![0.0; (ms * SR / 1000.0) as usize], bank }
    }

    /// `s` from `skip` samples in, at `at` ms, `ratio` times as fast; `damp`: choked over that
    /// many seconds, and duller (a hand on the strings).
    fn put(&mut self, at: f32, s: &[f32], skip: usize, ratio: f32, amp: f32, damp: Option<f32>) {
        let start = ((at.max(0.0) * SR / 1000.0) as usize).min(self.buf.len());
        let mut lp = 0.0;
        for (k, o) in self.buf[start..].iter_mut().enumerate() {
            let p = skip as f32 + k as f32 * ratio;
            let i = p as usize;
            if i + 1 >= s.len() {
                break;
            }
            let f = p - i as f32;
            let mut v = s[i] * (1.0 - f) + s[i + 1] * f;
            if let Some(d) = damp {
                lp += 0.25 * (v - lp);
                v = lp * (-(k as f32) / (d * SR)).exp();
            }
            *o += amp * v;
        }
    }

    fn harp(&mut self, at: f32, midi: i32, amp: f32) {
        let (s, r) = self.bank.nearest(&HARP, midi as f32);
        self.put(at, s, 0, r, amp, None);
    }

    /// A harp string damped after it's plucked, `midi` may be between notes (a string slipping).
    fn harp_damped(&mut self, at: f32, midi: f32, amp: f32, seconds: f32) {
        let (s, r) = self.bank.nearest(&HARP, midi);
        self.put(at, s, 0, r, amp, Some(seconds));
    }

    fn glock(&mut self, at: f32, midi: i32, amp: f32) {
        let (s, r) = self.bank.nearest(&GLOCK, midi as f32);
        self.put(at, s, 0, r, amp, None);
    }

    fn drum(&mut self, at: f32, name: &str, amp: f32) {
        let s = self.bank.get(name);
        self.put(at, s, 0, 1.0, amp, None);
    }

    /// `name` played so that it ends at `end` ms (from `at` on, what's before cut).
    fn drum_ending(&mut self, at: f32, end: f32, name: &str, amp: f32) {
        let s = self.bank.get(name);
        let want = ((end - at).max(0.0) * SR / 1000.0) as usize;
        self.put(at, s, s.len().saturating_sub(want), 1.0, amp, None);
    }

    /// An echo `ms` behind, each repeat `feedback` as loud and a little darker.
    fn echo(&mut self, ms: f32, feedback: f32) {
        let d = (ms * SR / 1000.0) as usize;
        let mut lp = 0.0;
        for i in d..self.buf.len() {
            lp += 0.35 * (self.buf[i - d] - lp);
            self.buf[i] += lp * feedback;
        }
    }

    /// A small warm room round it (four damped combs, two allpasses: Schroeder's), `wet` of it.
    fn room(&mut self, wet: f32) {
        let mut out = vec![0f32; self.buf.len()];
        for len in [1116usize, 1188, 1277, 1356] {
            let mut line = vec![0f32; len];
            let (mut i, mut lp) = (0, 0.0);
            for (k, o) in out.iter_mut().enumerate() {
                let y = line[i];
                lp += 0.6 * (y - lp);
                line[i] = self.buf[k] + lp * 0.8;
                *o += y * 0.25;
                i = (i + 1) % len;
            }
        }
        for len in [556usize, 441] {
            let mut line = vec![0f32; len];
            let mut i = 0;
            for o in out.iter_mut() {
                let y = line[i];
                let x = *o;
                line[i] = x + y * 0.5;
                *o = y - x * 0.5;
                i = (i + 1) % len;
            }
        }
        for (v, r) in self.buf.iter_mut().zip(out) {
            *v += wet * r;
        }
    }

    /// Under full scale, the loudest bent gently over rather than clipped; the end faded.
    fn finish(mut self) -> Vec<f32> {
        let peak = self.buf.iter().fold(0f32, |m, v| m.max(v.abs()));
        if peak > 0.9 {
            let s = 0.9 / 1.2f32.tanh();
            self.buf.iter_mut().for_each(|v| *v = (*v / peak * 1.2).tanh() * s);
        }
        let n = self.buf.len();
        let fade = (0.05 * SR) as usize;
        for k in 0..fade.min(n) {
            self.buf[n - 1 - k] *= k as f32 / fade as f32;
        }
        self.buf
    }
}

fn strum(bank: &Bank, tier: u8, streak: u32) -> Vec<f32> {
    let mut m = Mix::new(bank, 3000.0);
    m.harp(0.0, KEY - 12, 0.5);
    for (i, s) in [0, 7, 12, 16, 19].into_iter().enumerate() {
        m.harp(30.0 + 40.0 * i as f32, KEY + s, 0.34);
    }
    // the finer lutes ring a bell over it
    if tier >= 6 || streak >= 3 {
        m.glock(240.0, KEY + 36, 0.18);
    }
    if streak >= 5 {
        m.drum(150.0, "bell_tree", 0.2);
    }
    m.room(0.18);
    m.finish()
}

fn beat_sound(bank: &Bank, beat: i32, crescendo: i32, lead: i32) -> Vec<f32> {
    let o = lead.max(0) as f32;
    let mut m = Mix::new(bank, o + 1400.0);
    let c = chord(beat);
    let root = KEY - 12 + c[0] % 12;
    m.drum(o, "drum_low", 0.7);
    m.harp_damped(o, root as f32, 0.4, 0.9);
    if crescendo >= 1 {
        m.drum(o + BEAT / 2.0, "tamb_hit", 0.3);
    }
    if crescendo >= 2 {
        m.drum(o + BEAT / 2.0, "drum_tap", 0.35);
        for (i, t) in c.iter().enumerate() {
            m.harp_damped(o + 25.0 * i as f32, (KEY + t) as f32, 0.16, 0.8);
        }
    }
    if crescendo >= 3 {
        m.drum(o + BEAT / 4.0, "tamb_shake", 0.16);
        m.drum(o + BEAT * 3.0 / 4.0, "tamb_shake", 0.16);
        m.harp_damped(o + BEAT / 2.0, (root + 12) as f32, 0.22, 0.6);
    }
    if crescendo >= 4 {
        // the Finale is ready: the cymbal rolling up into the next beat
        m.drum_ending(o + 60.0, o + BEAT, "cymbal_roll", 0.35);
    }
    m.room(0.1);
    m.finish()
}

fn note(bank: &Bank, beat: i32, grade: u8, step: i32, streak: u32) -> Vec<f32> {
    let mut m = Mix::new(bank, 3200.0);
    let rungs = ladder(beat);
    let r = rung(step, if grade == 2 { streak } else { 0 }, rungs.len());
    let n = rungs[r];
    if grade == 1 {
        // Good: in tune, but damped
        m.harp_damped(0.0, n as f32, 0.55, 0.35);
        m.room(0.15);
        return m.finish();
    }
    m.harp(0.0, n, 0.6);
    if streak >= 2 {
        // a harmony: the rung under it
        let under = if r > 0 { rungs[r - 1] } else { n - 12 };
        m.harp(15.0, under, 0.3);
    }
    if streak >= 3 {
        m.glock(20.0, n + 12, 0.16);
    }
    if streak >= 5 {
        // a flourish up the chord after it, and the whole of it echoing on the off-beat
        for (k, up) in [1usize, 2].into_iter().enumerate() {
            let fl = rungs.get(r + up).copied().unwrap_or(n + 12);
            m.harp(120.0 + 120.0 * k as f32, fl, 0.24);
        }
        m.echo(BEAT * 3.0 / 8.0, 0.22);
    }
    if streak >= 8 {
        m.harp(0.0, n - 24, 0.3);
        m.drum(60.0, "bell_tree", 0.14);
    }
    m.room(0.15 + 0.02 * streak.min(5) as f32);
    m.finish()
}

fn sour(bank: &Bank, beat: i32) -> Vec<f32> {
    let mut m = Mix::new(bank, 900.0);
    let n = ladder(beat)[1] as f32;
    // a string slipping flat as it's choked, over a dull knock
    m.harp_damped(0.0, n - 0.6, 0.5, 0.2);
    m.harp_damped(8.0, n - 11.0, 0.3, 0.22);
    m.drum(0.0, "drum_log", 0.4);
    m.room(0.1);
    m.finish()
}

fn finale(bank: &Bank, streak: u32) -> Vec<f32> {
    let mut m = Mix::new(bank, 4800.0);
    let flawless = streak >= 5;
    m.drum(0.0, "bass_drum", 0.75);
    m.drum(0.0, "cymbal", if flawless { 0.4 } else { 0.3 });
    // home: D major, the harp swept from the bottom up
    for (i, s) in [-12, -5, 0, 4, 7, 12, 16, 19, 24, 28, 31, 36].into_iter().enumerate() {
        m.harp(35.0 * i as f32, KEY + s, 0.3);
    }
    // the glockenspiel climbing after it
    let up = [KEY + 24, KEY + 28, KEY + 31, KEY + 36];
    for (i, s) in up.into_iter().enumerate() {
        m.glock(380.0 + 90.0 * i as f32, s, 0.15);
    }
    if flawless {
        // flawless: the bell tree, and the glockenspiel coming back down, echoing
        m.drum(200.0, "bell_tree", 0.35);
        for (i, s) in up.into_iter().rev().skip(1).enumerate() {
            m.glock(840.0 + 90.0 * i as f32, s, 0.1);
        }
        m.echo(BEAT / 2.0, 0.2);
    }
    m.room(0.22);
    m.finish()
}

/// A glyph closing: a quick run up the harp, a step higher for each one of the line, the
/// glockenspiel on its last note; the Grand Glyph's runs on to the top, over a drum and the bell tree.
fn glyph(bank: &Bank, closed: i32, grand: bool) -> Vec<f32> {
    // D major with no fourth or seventh: any of it sounds well over any music
    const STEPS: [i32; 14] = [0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24, 26, 28, 31];
    let mut m = Mix::new(bank, if grand { 3400.0 } else { 1900.0 });
    let from = closed.clamp(0, 6) as usize;
    let notes = if grand { 8 } else if closed == 0 { 2 } else { 3 };
    for i in 0..notes {
        let step = STEPS[(from + i * if grand { 1 } else { 2 }).min(STEPS.len() - 1)];
        let at = 45.0 * i as f32;
        m.harp(at, KEY + 12 + step, 0.4);
        if i + 1 == notes && closed > 0 {
            m.glock(at, KEY + 24 + step % 12, if grand { 0.2 } else { 0.13 });
        }
    }
    if grand {
        m.harp(0.0, KEY - 12, 0.4);
        m.drum(0.0, "bass_drum", 0.5);
        m.drum(120.0, "bell_tree", 0.25);
    }
    m.room(0.18);
    m.finish()
}

#[cfg(test)]
mod tests {
    use super::*;

    /// The recordings built into the client, decoded as `audio.rs` does.
    fn bank() -> Bank {
        Bank::new((0..RECORDINGS.len()).map(|i| decode(i).unwrap_or_else(|| panic!("{} doesn't decode", RECORDINGS[i].0))))
    }

    #[test]
    fn every_recording_named_is_built_in() {
        let built: Vec<&str> = RECORDINGS.iter().map(|r| r.0).collect();
        assert_eq!(files().collect::<Vec<_>>(), built);
    }

    fn loudness(v: &[f32]) -> f32 {
        (v.iter().map(|x| x * x).sum::<f32>() / v.len() as f32).sqrt()
    }

    /// The pitch of a stretch of `s` (the lag at which it best matches itself), Hz.
    fn pitch(s: &[f32], near: f32) -> f32 {
        let corr = |lag: usize| s[..s.len() - 2000].iter().zip(&s[lag..]).map(|(a, b)| a * b).sum::<f32>();
        let (lo, hi) = ((SR / (near * 1.25)) as usize, (SR / (near * 0.8)) as usize);
        let best = (lo..=hi).max_by(|&a, &b| corr(a).total_cmp(&corr(b))).unwrap();
        let (a, b, c) = (corr(best - 1), corr(best), corr(best + 1));
        SR / (best as f32 + 0.5 * (a - c) / (a - 2.0 * b + c))
    }

    #[test]
    fn every_recording_is_there_and_starts_at_once() {
        let b = bank();
        assert!(b.complete());
        for f in files() {
            let s = b.get(f);
            let peak = s.iter().fold(0f32, |m, v| m.max(v.abs()));
            let first = s.iter().position(|v| v.abs() > peak * 0.02).unwrap();
            assert!(first < RATE as usize / 500, "{f} starts {first} samples in");
        }
    }

    #[test]
    fn the_harp_plays_in_tune_between_its_recordings() {
        let b = bank();
        // A4 is recorded; B4 and F#4 are pitched from their neighbours
        for midi in [69, 71, 66, 50] {
            let mut m = Mix::new(&b, 1000.0);
            m.harp(0.0, midi, 0.8);
            let want = 440.0 * 2f32.powf((midi - 69) as f32 / 12.0);
            let f = pitch(&m.buf[(0.2 * SR) as usize..(0.6 * SR) as usize], want);
            let cents = 1200.0 * (f / want).log2();
            assert!(cents.abs() < 15.0, "{midi}: {f} Hz, {cents} cents off");
        }
    }

    #[test]
    fn every_cue_sounds_and_stays_under_full_scale() {
        let b = bank();
        let cues = [
            Cue::Strum { tier: 8, streak: 9 },
            Cue::Beat { beat: 3, crescendo: 4, lead: 20 },
            Cue::Note { beat: 5, grade: 2, step: 4, streak: 12, tier: 8, other: false },
            Cue::Note { beat: 5, grade: 1, step: 2, streak: 0, tier: 0, other: true },
            Cue::Note { beat: 5, grade: 0, step: 0, streak: 0, tier: 0, other: false },
            Cue::Sour { beat: 1 },
            Cue::Finale { streak: 6, tier: 8, other: false },
            Cue::Glyph { closed: 0, grand: false, other: false },
            Cue::Glyph { closed: 4, grand: false, other: false },
            Cue::Glyph { closed: 5, grand: true, other: false },
        ];
        for c in cues {
            let s = c.render(&b);
            assert!(!s.is_empty() && s.iter().all(|v| v.is_finite() && v.abs() <= 0.91), "{c:?}");
            assert!(loudness(&s) > 0.005, "{c:?} is silent");
        }
    }

    #[test]
    fn notes_climb_the_chord_and_streaks_fill_them_out() {
        let l = ladder(0);
        assert_eq!(&l[..4], &[62, 66, 69, 74], "D F# A D");
        assert!(rung(1, 0, l.len()) < rung(4, 0, l.len()));
        let b = bank();
        let plain = loudness(&note(&b, 0, 2, 2, 0));
        let full = loudness(&note(&b, 0, 2, 2, 8));
        assert!(full > plain, "{full} <= {plain}");
    }

    #[test]
    fn the_beat_waits_for_its_lead() {
        let b = bank();
        let s = beat_sound(&b, 1, 0, 100);
        assert!(s[..(0.09 * SR) as usize].iter().all(|v| v.abs() < 1e-4));
        assert!(s[(0.1 * SR) as usize..(0.15 * SR) as usize].iter().any(|v| v.abs() > 0.01));
    }

    /// `LUTE_DEMO=<file.wav> cargo test -p bsk-client lute::tests::demo -- --ignored`: three
    /// songs as our own Bard hears them, played flawlessly twice (the streak carrying into the
    /// second), then sloppily.
    #[test]
    #[ignore]
    fn demo() {
        let Ok(path) = std::env::var("LUTE_DEMO") else { return };
        let b = bank();
        let mut out = vec![0f32; (34.0 * SR) as usize];
        let mut put = |ms: f32, c: Cue| {
            let at = (ms * SR / 1000.0) as usize;
            for (k, v) in c.render(&b).into_iter().enumerate() {
                if let Some(o) = out.get_mut(at + k) {
                    *o += v * c.volume() * 0.6;
                }
            }
        };
        let mut streak = 0;
        // (start, the grades played on beats 1..)
        for (start, grades) in [(500.0, vec![2u8, 2, 2, 2, 2]), (7000.0, vec![2, 2, 2, 2, 2]), (14000.0, vec![1, 2, 0, 2, 1, 2, 2, 0, 2, 2])] {
            put(start, Cue::Strum { tier: 8, streak });
            let mut crescendo = 0;
            for (k, &g) in grades.iter().enumerate() {
                let beat = k as i32 + 1;
                let t = start + BEAT * beat as f32;
                put(t, Cue::Beat { beat, crescendo, lead: 0 });
                let finale = g > 0 && crescendo >= 4;
                crescendo = if g == 0 { (crescendo - 1).max(0) } else { (crescendo + 1).min(4) };
                streak = if g == 2 { streak + 1 } else { 0 };
                let off = if g == 2 { 20.0 } else if g == 1 { 130.0 } else { 260.0 };
                put(t + off, Cue::Note { beat, grade: g, step: crescendo, streak, tier: 8, other: false });
                if finale {
                    put(t + off, Cue::Finale { streak, tier: 8, other: false });
                    break;
                }
            }
        }
        let peak = out.iter().fold(0f32, |m, v| m.max(v.abs())).max(1.0);
        let data = out.len() as u32 * 2;
        let mut wav = Vec::new();
        wav.extend_from_slice(b"RIFF");
        wav.extend_from_slice(&(36 + data).to_le_bytes());
        wav.extend_from_slice(b"WAVEfmt ");
        // 16 bytes of format: PCM, mono, the rate, bytes a second, bytes a sample, bits
        wav.extend_from_slice(&16u32.to_le_bytes());
        wav.extend_from_slice(&[1, 0, 1, 0]);
        wav.extend_from_slice(&RATE.to_le_bytes());
        wav.extend_from_slice(&(RATE * 2).to_le_bytes());
        wav.extend_from_slice(&[2, 0, 16, 0]);
        wav.extend_from_slice(b"data");
        wav.extend_from_slice(&data.to_le_bytes());
        for v in out {
            wav.extend_from_slice(&((v / peak * 30000.0) as i16).to_le_bytes());
        }
        std::fs::write(path, wav).unwrap();
    }
}
