//! The Bard's lute: every sound of a song (`particles/ballad.rs` asks for them as `Cue`s), made
//! here rather than fetched, so each note can be the one the song needs.
//!
//! The strings are plucked (Karplus-Strong: a soft burst of noise ringing round a tuned delay
//! line, mellowing as it rings), the shimmer above them is a music-box bell (nearly pure sines),
//! the drums are tamed noise and a falling sine, and each sound is set in a small warm room and
//! its top smoothed off, so nothing in it hisses or shrills (`tests::nothing_shrill` holds it to
//! that).
//!
//! The song is in D, a chord every two beats round the oldest progression there is (I V vi IV),
//! and the notes are the chord's: a note in time is always in tune. The better the song is
//! played, the more it sounds like one:
//! - under our own Bard the beat plays (`Cue::Beat`): a kick and the chord's root to play along
//!   to, then a hi-hat, the chord strummed, shakers, and at the top of the Crescendo a swell
//!   rising into the next beat (the Finale is ready);
//! - a note climbs the chord with the Crescendo (`Cue::Note`); a Perfect one rings bright, a Good
//!   one is muted, a Miss is two strings a semitone apart, choked;
//! - the streak of Perfect notes in a row (kept across songs, lost on anything less) fills each
//!   note out: a harmony under it at 2, a bell over it at 3, a flourish and an echo at 5, a pad
//!   and a doubled string at 8;
//! - the Finale comes home to D: every string rolled, a crash and a cascade of bells, grander
//!   still after a song played flawlessly.

use std::f32::consts::TAU;

pub const RATE: u32 = 44_100;
const SR: f32 = RATE as f32;
/// D3, the song's key (MIDI).
const KEY: i32 = 50;
/// The progression, a chord every two beats: I V vi IV (D A Bm G), semitones over the key.
const CHORDS: [[i32; 3]; 4] = [[0, 4, 7], [7, 11, 14], [9, 12, 16], [5, 9, 12]];
/// A beat, ms (`particles::ballad::BEAT_MS`).
const BEAT: f32 = 750.0;
/// The highest a bell rings (D6): higher only shrills.
const BELL_TOP: i32 = KEY + 36;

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
        }
    }

    pub fn volume(&self) -> f32 {
        match self {
            Cue::Note { other: true, .. } | Cue::Finale { other: true, .. } => 0.35,
            Cue::Strum { .. } => 0.75,
            Cue::Beat { .. } => 0.55,
            Cue::Note { .. } => 0.85,
            Cue::Sour { .. } => 0.55,
            Cue::Finale { .. } => 0.9,
        }
    }

    /// The sound, mono at `RATE`.
    pub fn render(&self) -> Vec<f32> {
        match *self {
            Cue::Strum { tier, streak } => strum(tier, streak),
            Cue::Beat { beat, crescendo, lead } => beat_sound(beat, crescendo, lead),
            Cue::Note { grade: 0, beat, .. } | Cue::Sour { beat } => sour(beat),
            Cue::Note { beat, grade, step, streak, tier, .. } => note(beat, grade, step, streak, tier),
            Cue::Finale { streak, tier, .. } => finale(streak, tier),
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

/// How bright the lute's strings are, by tier: the better lutes ring clearer.
fn brightness(tier: u8) -> f32 {
    0.5 + 0.05 * tier.min(8) as f32
}

fn hz(midi: f32) -> f32 {
    440.0 * 2f32.powf((midi - 69.0) / 12.0)
}

/// A sound being put together.
struct Mix {
    buf: Vec<f32>,
    seed: u32,
}

impl Mix {
    fn new(ms: f32, seed: u32) -> Self {
        Mix { buf: vec![0.0; (ms * SR / 1000.0) as usize], seed: seed | 1 }
    }

    fn at(&self, ms: f32) -> usize {
        ((ms.max(0.0) * SR / 1000.0) as usize).min(self.buf.len())
    }

    /// White noise, -1 to 1.
    fn noise(&mut self) -> f32 {
        self.seed ^= self.seed << 13;
        self.seed ^= self.seed >> 17;
        self.seed ^= self.seed << 5;
        self.seed as f32 / u32::MAX as f32 * 2.0 - 1.0
    }

    /// A string plucked at `at` ms: `bright` how firm the pick (0 to 1), ringing out over about
    /// `ring` seconds.
    fn pluck(&mut self, at: f32, midi: f32, amp: f32, bright: f32, ring: f32) {
        let f = hz(midi);
        let period = SR / f;
        let bright = bright.clamp(0.0, 1.0);
        // the loop's delay: whole samples, the loss filter's one and an allpass for the rest
        let mut n = (period - 1.0).floor() as usize;
        let mut d = period - 1.0 - n as f32;
        if d < 0.2 {
            n -= 1;
            d += 1.0;
        }
        let c = (1.0 - d) / (1.0 + d);
        // the pick: noise smoothed twice (a fingertip, not a wire brush), less for a firmer one
        let smooth = 0.06 + 0.22 * bright;
        let mut line = vec![0f32; n.max(4)];
        let (mut a, mut b) = (0.0, 0.0);
        for v in line.iter_mut() {
            a += smooth * (self.noise() - a);
            b += smooth * (a - b);
            *v = b;
        }
        // plucked a fifth of the way along: the harmonics a node there would kill, softened
        let at_fifth = (line.len() as f32 * 0.2) as usize;
        let excite: Vec<f32> = (0..line.len()).map(|i| line[i] - 0.7 * line[(i + line.len() - at_fifth) % line.len()]).collect();
        let mean = excite.iter().sum::<f32>() / excite.len() as f32;
        let peak = excite.iter().map(|v| (v - mean).abs()).fold(1e-6, f32::max);
        for (v, e) in line.iter_mut().zip(&excite) {
            *v = (e - mean) / peak;
        }
        // the loss: a three-tap smoothing (a sample's delay, exactly), mellower the softer the pick
        let s = 0.25 - 0.06 * bright;
        let g = 10f32.powf(-3.0 / (f * ring.max(0.05)));
        let start = self.at(at);
        let len = ((ring * 1.2 * SR) as usize).min(self.buf.len() - start);
        let (mut p1, mut p2, mut x1, mut y1, mut i) = (0.0, 0.0, 0.0, 0.0, 0);
        // a soft attack, so the pick doesn't click
        let attack = 0.002 * SR;
        for k in 0..len {
            let x = line[i];
            self.buf[start + k] += amp * x * (k as f32 / attack).min(1.0);
            let f0 = g * (s * x + (1.0 - 2.0 * s) * p1 + s * p2);
            p2 = p1;
            p1 = x;
            let y = c * f0 + x1 - c * y1;
            x1 = f0;
            y1 = y;
            line[i] = y;
            i = (i + 1) % line.len();
        }
    }

    /// A bell, soft as a music box: nearly a pure tone, a little of its octave and twelfth.
    fn bell(&mut self, at: f32, midi: f32, amp: f32, ring: f32) {
        let f = hz(midi.min(BELL_TOP as f32));
        let start = self.at(at);
        let len = ((ring * SR) as usize).min(self.buf.len() - start);
        for (ratio, level, life) in [(1.0, 1.0, 1.0), (2.0, 0.22, 0.5), (3.0, 0.05, 0.3)] {
            let w = TAU * f * ratio / SR;
            let fall = 1.0 / (ring * life * SR / 6.9);
            for k in 0..len {
                let t = k as f32;
                let attack = (t / (0.006 * SR)).min(1.0);
                self.buf[start + k] += amp * level * attack * (-t * fall).exp() * (w * t).sin();
            }
        }
    }

    /// A soft held chord tone: detuned sines swelling in and out over `ms`.
    fn pad(&mut self, at: f32, midi: f32, amp: f32, ms: f32) {
        let start = self.at(at);
        let len = ((ms * SR / 1000.0) as usize).min(self.buf.len() - start);
        for cents in [-6.0, 0.0, 6.0] {
            let w = TAU * hz(midi + cents / 100.0) / SR;
            for k in 0..len {
                let u = k as f32 / len as f32;
                let env = (u / 0.3).min(1.0) * ((1.0 - u) / 0.4).min(1.0);
                self.buf[start + k] += amp / 3.0 * env * (w * k as f32).sin();
            }
        }
    }

    /// A kick: a sine falling from a thump to a hum.
    fn kick(&mut self, at: f32, amp: f32) {
        let start = self.at(at);
        let len = ((0.35 * SR) as usize).min(self.buf.len() - start);
        let mut phase = 0.0;
        for k in 0..len {
            let t = k as f32 / SR;
            phase += TAU * (50.0 + 80.0 * (-t / 0.025).exp()) / SR;
            let attack = (t / 0.002).min(1.0);
            self.buf[start + k] += amp * attack * (-t / 0.14).exp() * phase.sin();
        }
    }

    /// Noise: a soft hi-hat or shaker (`high`, a band of the noise round a few kHz, tamed) or a
    /// thud, dying over `ms`.
    fn hiss(&mut self, at: f32, amp: f32, ms: f32, high: bool) {
        let start = self.at(at);
        let len = ((ms * 5.0 * SR / 1000.0) as usize).min(self.buf.len() - start);
        let (mut a, mut b, mut lp) = (0.0, 0.0, 0.0);
        for k in 0..len {
            let x = self.noise();
            let y = if high {
                a += 0.35 * (x - a);
                b += 0.1 * (x - b);
                (a - b) * 0.8
            } else {
                lp += 0.06 * (x - lp);
                lp * 3.0
            };
            let t = k as f32;
            let attack = (t / (0.003 * SR)).min(1.0);
            self.buf[start + k] += amp * attack * (-t / (ms * SR / 1000.0)).exp() * y;
        }
    }

    /// A swell of soft noise over `ms`, rising (into a beat) or falling (a cymbal's wash).
    fn swell(&mut self, at: f32, amp: f32, ms: f32, rising: bool) {
        let start = self.at(at);
        let len = ((ms * SR / 1000.0) as usize).min(self.buf.len() - start);
        let (mut a, mut b) = (0.0, 0.0);
        for k in 0..len {
            let u = k as f32 / len as f32;
            let (env, open) = if rising { (u * u, 0.02 + 0.12 * u) } else { ((-u * 4.0).exp() * (u / 0.02).min(1.0), 0.16 - 0.1 * u) };
            a += open * (self.noise() - a);
            b += 0.02 * (a - b);
            self.buf[start + k] += amp * env * (a - b) * 2.0;
        }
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

    /// Rounded off: the top smoothed away, the peaks bent gently rather than clipped, under full
    /// scale, the end faded so it doesn't click.
    fn finish(mut self) -> Vec<f32> {
        let a = 1.0 - (-TAU * 5000.0 / SR).exp();
        let (mut l1, mut l2) = (0.0, 0.0);
        for v in self.buf.iter_mut() {
            l1 += a * (*v - l1);
            l2 += a * (l1 - l2);
            *v = l2;
        }
        let peak = self.buf.iter().fold(0f32, |m, v| m.max(v.abs()));
        if peak > 0.9 {
            // bent gently over: the loudest lands at 0.9, the quiet hardly touched
            let s = 0.9 / 1.2f32.tanh();
            self.buf.iter_mut().for_each(|v| *v = (*v / peak * 1.2).tanh() * s);
        }
        let n = self.buf.len();
        let fade = (0.03 * SR) as usize;
        for k in 0..fade.min(n) {
            self.buf[n - 1 - k] *= k as f32 / fade as f32;
        }
        self.buf
    }
}

fn strum(tier: u8, streak: u32) -> Vec<f32> {
    let mut m = Mix::new(2200.0, 77 + tier as u32);
    let b = brightness(tier);
    m.pluck(0.0, (KEY - 12) as f32, 0.4, 0.3, 1.6);
    for (i, s) in [0, 7, 12, 16, 19].into_iter().enumerate() {
        m.pluck(18.0 + 26.0 * i as f32, (KEY + s) as f32, 0.28, b, 1.5);
    }
    if streak >= 3 {
        m.bell(170.0, (KEY + 24) as f32, 0.16, 1.4);
        m.bell(260.0, (KEY + 28) as f32, 0.11, 1.2);
    }
    m.room(0.3);
    m.finish()
}

fn beat_sound(beat: i32, crescendo: i32, lead: i32) -> Vec<f32> {
    let o = lead.max(0) as f32;
    let mut m = Mix::new(o + 1100.0, 1000 + beat as u32);
    let c = chord(beat);
    let root = (KEY - 12 + c[0] % 12) as f32;
    m.kick(o, 0.5);
    m.pluck(o, root, 0.45, 0.2, 0.9);
    if crescendo >= 1 {
        m.hiss(o + BEAT / 2.0, 0.1, 25.0, true);
    }
    if crescendo >= 2 {
        m.hiss(o, 0.05, 15.0, true);
        for (i, t) in c.iter().enumerate() {
            m.pluck(o + 16.0 * i as f32, (KEY + t) as f32, 0.12, 0.25, 0.7);
        }
    }
    if crescendo >= 3 {
        m.hiss(o + BEAT / 4.0, 0.04, 12.0, true);
        m.hiss(o + BEAT * 3.0 / 4.0, 0.04, 12.0, true);
        m.pluck(o + BEAT / 2.0, root + 12.0, 0.25, 0.2, 0.6);
    }
    if crescendo >= 4 {
        // the Finale is ready: a swell rising into the next beat, a bell trembling over it
        m.swell(o + 80.0, 0.12, BEAT - 100.0, true);
        let top = (KEY + 12 + c[0] % 12) as f32;
        for k in 0..4 {
            m.bell(o + 375.0 + 90.0 * k as f32, top + if k % 2 == 0 { 12.0 } else { 7.0 }, 0.05 + 0.015 * k as f32, 0.5);
        }
    }
    m.room(0.15);
    m.finish()
}

fn note(beat: i32, grade: u8, step: i32, streak: u32, tier: u8) -> Vec<f32> {
    let mut m = Mix::new(2600.0, 2000 + beat as u32 * 7 + step as u32);
    let rungs = ladder(beat);
    let r = rung(step, if grade == 2 { streak } else { 0 }, rungs.len());
    let n = rungs[r] as f32;
    if grade == 1 {
        // Good: in tune, but muted
        m.pluck(0.0, n, 0.5, 0.1, 0.5);
        m.room(0.2);
        return m.finish();
    }
    let b = brightness(tier);
    m.pluck(0.0, n, 0.55, b, 1.6);
    if streak >= 2 {
        // a harmony: the rung under it
        let under = if r > 0 { rungs[r - 1] as f32 } else { n - 12.0 };
        m.pluck(8.0, under, 0.26, b * 0.7, 1.3);
    }
    if streak >= 3 {
        m.bell(12.0, n + 12.0, 0.15, 1.3);
    }
    if streak >= 5 {
        // a flourish up the chord after it, and the whole of it echoing on the off-beat
        for (k, up) in [1usize, 2].into_iter().enumerate() {
            let fl = rungs.get(r + up).map_or(n + 12.0, |&v| v as f32);
            m.pluck(110.0 + 110.0 * k as f32, fl, 0.17, b * 0.8, 0.8);
        }
        m.echo(BEAT * 3.0 / 8.0, 0.25);
    }
    if streak >= 8 {
        m.pluck(4.0, n - 12.0, 0.2, b * 0.6, 1.6);
        for t in chord(beat) {
            m.pad(0.0, (KEY + t) as f32, 0.12, 1600.0);
        }
    }
    m.room(0.25 + 0.03 * streak.min(5) as f32);
    m.finish()
}

fn sour(beat: i32) -> Vec<f32> {
    let mut m = Mix::new(800.0, 3000 + beat as u32);
    let n = ladder(beat)[1] as f32;
    // a string slipping flat as it's choked, over a dull knock
    m.pluck(0.0, n - 0.5, 0.45, 0.05, 0.22);
    m.pluck(5.0, n - 11.0, 0.3, 0.05, 0.25);
    m.hiss(0.0, 0.2, 25.0, false);
    m.room(0.15);
    m.finish()
}

fn finale(streak: u32, tier: u8) -> Vec<f32> {
    let mut m = Mix::new(4500.0, 4000 + tier as u32);
    let b = brightness(tier);
    let flawless = streak >= 5;
    m.kick(0.0, 0.8);
    m.swell(0.0, if flawless { 0.22 } else { 0.16 }, 2200.0, false);
    m.pluck(0.0, (KEY - 24) as f32, 0.35, 0.2, 2.5);
    m.pluck(0.0, (KEY - 12) as f32, 0.4, 0.25, 2.5);
    // home: D major, every string from the lowest up, rolled
    for (i, s) in [0, 7, 12, 16, 19, 24, 28, 31].into_iter().enumerate() {
        m.pluck(10.0 + 30.0 * i as f32, (KEY + s) as f32, 0.26, b, 2.6);
    }
    // the bells cascading up, after the roll
    let up = [12, 16, 19, 24, 28, 31, 36];
    for (i, s) in up.into_iter().enumerate() {
        m.bell(300.0 + 75.0 * i as f32, (KEY + s) as f32, 0.12, 1.6);
    }
    if flawless {
        // flawless: and down again, over a held chord, echoing
        for (i, s) in up.into_iter().rev().skip(1).enumerate() {
            m.bell(860.0 + 75.0 * i as f32, (KEY + s) as f32, 0.07, 1.3);
        }
        for t in [0, 7, 12, 16] {
            m.pad(100.0, (KEY + t) as f32, 0.15, 3000.0);
        }
        m.echo(BEAT / 2.0, 0.22);
    }
    m.room(0.35);
    m.finish()
}

#[cfg(test)]
mod tests {
    use super::*;

    fn loudness(v: &[f32]) -> f32 {
        (v.iter().map(|x| x * x).sum::<f32>() / v.len() as f32).sqrt()
    }

    #[test]
    fn every_cue_sounds_and_stays_under_full_scale() {
        let cues = [
            Cue::Strum { tier: 8, streak: 9 },
            Cue::Beat { beat: 3, crescendo: 4, lead: 20 },
            Cue::Note { beat: 5, grade: 2, step: 4, streak: 12, tier: 8, other: false },
            Cue::Note { beat: 5, grade: 1, step: 2, streak: 0, tier: 0, other: true },
            Cue::Note { beat: 5, grade: 0, step: 0, streak: 0, tier: 0, other: false },
            Cue::Sour { beat: 1 },
            Cue::Finale { streak: 6, tier: 8, other: false },
        ];
        for c in cues {
            let s = c.render();
            assert!(!s.is_empty() && s.iter().all(|v| v.is_finite() && v.abs() <= 0.91), "{c:?}");
            assert!(loudness(&s) > 0.005, "{c:?} is silent");
        }
    }

    /// The share of a sound's energy above about 3.5 kHz (two Butterworth high-passes, RBJ's).
    pub(super) fn shrillness(v: &[f32]) -> f32 {
        let w = TAU * 3500.0 / SR;
        let alpha = w.sin() / (2.0 * std::f32::consts::FRAC_1_SQRT_2);
        let a0 = 1.0 + alpha;
        let (b0, b1, a1, a2) = ((1.0 + w.cos()) / 2.0 / a0, -(1.0 + w.cos()) / a0, -2.0 * w.cos() / a0, (1.0 - alpha) / a0);
        let mut x: Vec<f32> = v.to_vec();
        for _ in 0..2 {
            let (mut x1, mut x2, mut y1, mut y2) = (0.0, 0.0, 0.0, 0.0);
            for s in x.iter_mut() {
                let y = b0 * *s + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
                (x2, x1, y2, y1) = (x1, *s, y1, y);
                *s = y;
            }
        }
        x.iter().map(|v| v * v).sum::<f32>() / v.iter().map(|v| v * v).sum::<f32>().max(1e-9)
    }

    #[test]
    fn nothing_shrill() {
        // the first strings had 5% to 28% of their energy up there, and screeched
        for c in [
            Cue::Strum { tier: 8, streak: 9 },
            Cue::Beat { beat: 3, crescendo: 4, lead: 0 },
            Cue::Note { beat: 0, grade: 2, step: 4, streak: 12, tier: 8, other: false },
            Cue::Note { beat: 0, grade: 2, step: 4, streak: 0, tier: 8, other: false },
            Cue::Note { beat: 5, grade: 1, step: 2, streak: 0, tier: 0, other: false },
            Cue::Sour { beat: 1 },
            Cue::Finale { streak: 6, tier: 8, other: false },
        ] {
            let s = shrillness(&c.render());
            assert!(s < 0.025, "{c:?}: {s}");
        }
    }

    #[test]
    fn the_plucked_string_is_in_tune() {
        // A4 and D3: the period is the lag at which a stretch of it best matches itself
        for (midi, want) in [(69.0, 440.0), (50.0, 146.83)] {
            let mut m = Mix::new(1000.0, 9);
            m.pluck(0.0, midi, 0.8, 0.5, 1.0);
            let s = &m.buf[(0.1 * SR) as usize..(0.5 * SR) as usize];
            let corr = |lag: usize| s[..s.len() - 400].iter().zip(&s[lag..]).map(|(a, b)| a * b).sum::<f32>();
            let (lo, hi) = ((SR / (want * 1.2)) as usize, (SR / (want * 0.8)) as usize);
            let best = (lo..=hi).max_by(|&a, &b| corr(a).total_cmp(&corr(b))).unwrap();
            // between the samples: a parabola through the peak
            let (a, b, c) = (corr(best - 1), corr(best), corr(best + 1));
            let lag = best as f32 + 0.5 * (a - c) / (a - 2.0 * b + c);
            let f = SR / lag;
            let cents = 1200.0 * (f / want).log2();
            assert!(cents.abs() < 8.0, "{f} Hz, {cents} cents off {want}");
        }
    }

    #[test]
    fn notes_climb_the_chord_and_streaks_fill_them_out() {
        let l = ladder(0);
        assert_eq!(&l[..4], &[62, 66, 69, 74], "D F# A D");
        assert!(rung(1, 0, l.len()) < rung(4, 0, l.len()));
        let plain = loudness(&note(0, 2, 2, 0, 4));
        let full = loudness(&note(0, 2, 2, 8, 4));
        assert!(full > plain, "{full} <= {plain}");
    }

    /// `LUTE_DEMO=<file.wav> cargo test -p bsk-client lute::tests::demo -- --ignored`: three
    /// songs as our own Bard hears them, played flawlessly twice (the streak carrying into the
    /// second), then sloppily.
    #[test]
    #[ignore]
    fn demo() {
        let Ok(path) = std::env::var("LUTE_DEMO") else { return };
        let mut out = vec![0f32; (32.0 * SR) as usize];
        let mut put = |ms: f32, c: Cue| {
            let at = (ms * SR / 1000.0) as usize;
            for (k, v) in c.render().into_iter().enumerate() {
                if let Some(o) = out.get_mut(at + k) {
                    *o += v * c.volume() * 0.6;
                }
            }
        };
        let mut streak = 0;
        // (start, the grades played on beats 1..)
        for (start, grades) in [(500.0, vec![2u8, 2, 2, 2, 2]), (6500.0, vec![2, 2, 2, 2, 2]), (13000.0, vec![1, 2, 0, 2, 1, 2, 2, 0, 2, 2])] {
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

    #[test]
    fn the_beat_waits_for_its_lead() {
        let s = beat_sound(1, 0, 100);
        assert!(s[..(0.09 * SR) as usize].iter().all(|v| *v == 0.0));
        assert!(s[(0.1 * SR) as usize..(0.15 * SR) as usize].iter().any(|v| v.abs() > 0.01));
    }
}
