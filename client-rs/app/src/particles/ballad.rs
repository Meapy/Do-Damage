//! The Bard's Ballad (the server's `Player.Ballad.cs`): `ShowEffect` 41 looks 77 to 80
//! (`relic::look`), each with the lute's tier in `object_type` and its colour
//! (`Player.SongColors`), the Bard in `target_object_id`.
//!
//! - 77, the song strikes up round the Bard, `pos2.x` its radius, `duration` ms long: a strum, a
//!   ring of notes thrown out. It sets the song's clock: the beats come every `BEAT_MS` after.
//! - 78, a beat: the song pulses out to `pos2.x`; `duration` is how late after the beat the server
//!   sent it, so the clock keeps to the beat itself. `object_type` + 16 x the Crescendo.
//! - 79, a note: from `pos1` towards `duration` degrees, `pos2.x` tiles; `object_type` the tier +
//!   16 x the grade (0 a miss, 1 good, 2 perfect) + 64 x the Crescendo after. In time, a wave of
//!   sound flies out, bright and wide for a perfect one; a miss is a sour puff, a broken note
//!   falling.
//! - 80, the Finale: a great chord round the Bard out to `pos2.x`: rings, notes flung out on every
//!   side, the staff blazing.
//!
//! The song itself is the `SONG` stat (1 + the Crescendo + 8 x tier), drawn on whoever has it
//! (`draw_song`, from `view.rs`): the staff's five lines bent into a ring on the ground round them,
//! turning, and the Crescendo as a scale climbing a staff over their head, glowing when the Finale is ready.
//! Round our own Bard, the beat to play on: a ring closing in on the staff, meeting it as the beat
//! falls (`next_beat`).
//!
//! And the song is heard (`lute.rs` makes the sounds, `Cue`s here): the strum as it strikes up,
//! under our own Bard the beat (played a moment ahead from the song's clock, so it lands on it),
//! each note as it's played, and the Finale. Our own notes are heard as the key goes down, judged
//! here as the server will (`ballad_press`), and only put right if the server hears them otherwise;
//! the streak of Perfect notes in a row (`Band`) fills them out.

use super::relic::{look, mix, DecalKind, Pen, GRAVITY};
use super::{Motion, Particle, Particles};
use crate::view::Camera;
use bsk_proto::ShowEffect;
use bsk_render::{Renderer, Tint};
use bsk_world::World;
use crate::lute::Cue;
use std::collections::VecDeque;
use std::f64::consts::PI;

/// The lutes' colours by tier (the server's `Player.SongColors`).
pub const COLORS: [u32; 9] = [0xE8C890, 0xD8A060, 0xC8D0DC, 0xE8F4FF, 0xFFC850, 0xFF6A7A, 0x8AD8FF, 0xB890FF, 0xFF7A30];
/// A beat every this many ms (`Player.BeatMs`), the Crescendo's top (`Player.CrescendoMax`), a
/// note's flight (`Player.NoteSpeed`, tiles a ms), and the mana a note costs (`Player.NoteMp`).
pub const BEAT_MS: i32 = 750;
pub const CRESCENDO_MAX: i32 = 4;
const NOTE_SPEED: f64 = 20.0 / 1000.0;
pub const NOTE_MP: i32 = 10;
const GOLD: u32 = 0xFFD86A;
const GOLD_LIGHT: u32 = 0xFFF4C0;
const SOUR: u32 = 0x8A8A96;
const MAX_SONGS: usize = 32;
/// How near a beat a note is Perfect, or Good, ms (`Player.PerfectMs`, `GoodMs`).
const PERFECT_MS: i32 = 90;
const GOOD_MS: i32 = 170;
/// How far ahead of its beat the beat's sound is made, ms (it waits that long in it), and how
/// late it may still start.
const BEAT_LEAD: i32 = 40;
const BEAT_LATE: i32 = 60;
/// How long our own note heard ahead waits for the server's judgement, ms.
const HEARD_MS: i32 = 1500;
/// At most this many sounds wait to be played (a replay plays none).
const MAX_CUES: usize = 16;

/// Each Bard's streak of Perfect notes in a row, and our own notes heard before they're judged.
#[derive(Default)]
pub struct Band {
    streaks: Vec<(i32, u32)>,
    /// (when, the grade we heard it as).
    heard: VecDeque<(i32, u8)>,
    /// When we heard our own Finale ahead of the server's.
    finale: Option<i32>,
}

impl Band {
    fn streak(&self, id: i32) -> u32 {
        self.streaks.iter().find(|s| s.0 == id).map_or(0, |s| s.1)
    }

    fn set(&mut self, id: i32, streak: u32) -> u32 {
        match self.streaks.iter_mut().find(|s| s.0 == id) {
            Some(s) => s.1 = streak,
            None => {
                if self.streaks.len() >= MAX_SONGS {
                    self.streaks.remove(0);
                }
                self.streaks.push((id, streak));
            }
        }
        streak
    }

    /// A note of `grade` by `id`: the streak after it (only Perfect notes keep it going).
    fn judge(&mut self, id: i32, grade: u8) -> u32 {
        let next = if grade == 2 { self.streak(id) + 1 } else { 0 };
        self.set(id, next)
    }
}

/// How a note `off` ms from its beat is judged (`Player.Judge`).
pub fn judge(off: i32) -> u8 {
    match off.abs() {
        o if o <= PERFECT_MS => 2,
        o if o <= GOOD_MS => 1,
        _ => 0,
    }
}

/// A song we've seen strike up: whose, when its beats fall and until when.
#[derive(Clone, Copy, Debug)]
pub struct SongClock {
    pub id: i32,
    /// When a beat fell, on our clock: the next come every `BEAT_MS` after.
    pub beat: i32,
    pub until: i32,
    pub radius: f64,
    pub color: u32,
    /// When it struck up, for the staff opening out.
    pub start: i32,
    /// When the last beat pulsed, for the staff's flash.
    pub pulsed: i32,
    /// How many beats it keeps.
    pub beats: i32,
    /// The last beat whose sound was made (ours), and the last we played a note on in time.
    backed: i32,
    noted: i32,
}

impl SongClock {
    /// When the next beat falls, after `now`.
    pub fn next_beat(&self, now: i32) -> i32 {
        let since = (now - self.beat).max(0);
        self.beat + (since / BEAT_MS + 1) * BEAT_MS
    }

    /// Which beat of the song falls at `at`, about (0 the strum).
    pub fn beat_at(&self, at: i32) -> i32 {
        ((at - self.start) as f64 / BEAT_MS as f64).round() as i32
    }

    /// The beat nearest `now` that can be played on (the first is a beat after the strum).
    fn nearest(&self, now: i32) -> i32 {
        let b = self.next_beat(now - BEAT_MS / 2);
        if b - self.start < BEAT_MS / 2 {
            b + BEAT_MS
        } else {
            b
        }
    }
}

/// What the `SONG` stat holds: the lute's tier and the Crescendo, or nothing (silent).
pub fn song_parts(stat: i32) -> Option<(usize, i32)> {
    (stat > 0).then(|| (((stat - 1) / 8).min(8) as usize, ((stat - 1) % 8).min(CRESCENDO_MAX)))
}

fn ease(t: f64) -> f64 {
    let t = t.clamp(0.0, 1.0);
    1.0 - (1.0 - t).powi(3)
}

impl Particles {
    /// Looks 77 to 80 (`relic` hands them here).
    pub(super) fn ballad_look(&mut self, e: &ShowEffect, which: u8, world: &World, now: i32) {
        let (x, y) = (e.pos1.x as f64, e.pos1.y as f64);
        let color = e.color & 0xFF_FFFF;
        let tier = (e.object_type % 16).min(8) as u8;
        let id = e.target_object_id;
        let at = world.objects.get(&id).map_or((x, y), |o| (o.x, o.y));
        let r = (e.pos2.x as f64).clamp(0.5, 8.0);
        let mine = world.me == Some(id);
        match which {
            look::SONG => {
                self.songs.retain(|s| s.id != id);
                if self.songs.len() < MAX_SONGS {
                    let ms = e.duration.clamp(BEAT_MS, 20_000);
                    let beats = ms / BEAT_MS;
                    self.songs.push(SongClock { id, beat: now, until: now + ms + BEAT_MS / 2, radius: r, color, start: now, pulsed: now, beats, backed: now, noted: now });
                }
                if mine {
                    self.bards.heard.clear();
                    self.cue(Cue::Strum { tier, streak: self.bards.streak(id) });
                }
                self.strum(at, r, color, tier, now);
            }
            look::BEAT => {
                let late = e.duration.clamp(0, BEAT_MS);
                if let Some(s) = self.songs.iter_mut().find(|s| s.id == id) {
                    s.beat = now - late;
                    s.pulsed = now;
                    s.radius = r;
                }
                let crescendo = ((e.object_type >> 4) & 7) as i32;
                self.pulse(at, r, color, crescendo, now);
            }
            look::NOTE => {
                let grade = ((e.object_type >> 4) & 3) as u8;
                let crescendo = ((e.object_type >> 6) & 7) as i32;
                let heading = (e.duration as f64).to_radians();
                let reach = (e.pos2.x as f64).clamp(1.0, 12.0);
                self.note_heard(id, mine, grade, crescendo, tier, now);
                if grade == 0 {
                    self.sour(at, now);
                } else {
                    self.note_wave((x, y), heading, reach, color, grade == 2, crescendo, tier);
                }
            }
            _ => {
                self.songs.retain(|s| s.id != id);
                if !(mine && self.bards.finale.take().is_some_and(|t| now - t < HEARD_MS)) {
                    self.cue(Cue::Finale { streak: self.bards.streak(id), tier, other: !mine });
                }
                self.finale(at, r, color, tier, now);
            }
        }
    }

    pub(super) fn cue(&mut self, c: Cue) {
        if self.cues.len() < MAX_CUES {
            self.cues.push(c);
        }
    }

    /// A note judged by the server: heard now, or (ours, heard as the key went down) put right
    /// if the server heard it otherwise.
    fn note_heard(&mut self, id: i32, mine: bool, grade: u8, crescendo: i32, tier: u8, now: i32) {
        let beat = self.song(id).map_or(0, |s| s.beat_at(s.nearest(now)));
        if mine {
            while self.bards.heard.front().is_some_and(|h| now - h.0 > HEARD_MS) {
                self.bards.heard.pop_front();
            }
            if let Some((_, heard)) = self.bards.heard.pop_front() {
                if heard != grade {
                    let streak = if grade == 2 { 1 } else { 0 };
                    self.bards.set(id, streak);
                    if grade == 0 {
                        self.cue(Cue::Sour { beat });
                    }
                }
                return;
            }
        }
        let streak = self.bards.judge(id, grade);
        self.cue(Cue::Note { beat, grade, step: crescendo, streak, tier, other: !mine });
    }

    /// Our own Bard plays a note: heard at once, judged against the song's clock as the server
    /// will judge it (`Player.PlayNote`), and the Finale with it if it's due.
    pub fn ballad_press(&mut self, world: &World, now: i32) {
        let Some(me) = world.player() else { return };
        let Some((tier, crescendo)) = me.stat_int(bsk_proto::stat::SONG).and_then(song_parts) else { return };
        let id = me.id;
        let Some(s) = self.songs.iter_mut().find(|s| s.id == id) else { return };
        let target = s.nearest(now);
        let grade = if target <= s.noted { 0 } else { judge(now - target) };
        if grade > 0 {
            s.noted = target;
        }
        let beat = s.beat_at(target);
        let finale = grade > 0 && crescendo >= CRESCENDO_MAX;
        if finale {
            // no more beats after it
            s.backed = i32::MAX;
        }
        let step = if grade == 0 { (crescendo - 1).max(0) } else { (crescendo + 1).min(CRESCENDO_MAX) };
        let streak = self.bards.judge(id, grade);
        self.bards.heard.push_back((now, grade));
        let tier = tier as u8;
        self.cue(Cue::Note { beat, grade, step, streak, tier, other: false });
        if finale {
            self.bards.finale = Some(now);
            self.cue(Cue::Finale { streak, tier, other: false });
        }
    }

    /// Whether any song we've seen is playing.
    pub fn singing(&self) -> bool {
        !self.songs.is_empty()
    }

    /// The song of player `id`, if one we've seen is playing.
    pub fn song(&self, id: i32) -> Option<&SongClock> {
        self.songs.iter().find(|s| s.id == id)
    }

    /// The strum: a flash at the lute, a ring racing out to the song's edge, notes thrown up.
    fn strum(&mut self, at: (f64, f64), r: f64, color: u32, tier: u8, now: i32) {
        let light = mix(color, 0xFFFFFF, 0.55);
        self.add(Particle::new(at.0, at.1, 0.5, light, 520.0, 160, Motion::Spark));
        self.decal(DecalKind::Ring, at.0, at.1, r, light, now, 360, None);
        self.decal(DecalKind::Ring, at.0, at.1, r * 0.6, color, now + 60, 300, None);
        for i in 0..8 {
            let a = 2.0 * PI * i as f64 / 8.0 + self.pm(0.2);
            let s = (0.9 + 0.4 * self.random()) * r / 700.0;
            let c = if i % 2 == 0 { color } else { GOLD_LIGHT };
            let mut p = Particle::new(at.0, at.1, 0.6, c, 110.0, 700, Motion::Ballistic { g: GRAVITY * 0.25 })
                .moving(a.cos() * s, a.sin() * s, 0.004 + 0.002 * self.random());
            p.fade = true;
            self.add(p);
        }
        if tier >= 7 {
            self.decal(DecalKind::Ring, at.0, at.1, r * 1.3, GOLD_LIGHT, now + 120, 420, None);
        }
    }

    /// A beat: the song's ring pulsing out, a note or two rising off it, more with the Crescendo.
    fn pulse(&mut self, at: (f64, f64), r: f64, color: u32, crescendo: i32, now: i32) {
        let light = mix(color, 0xFFFFFF, 0.4);
        self.decal(DecalKind::Ring, at.0, at.1, r, light, now, 260, None);
        for _ in 0..(1 + crescendo) {
            let a = 2.0 * PI * self.random();
            let d = r * (0.7 + 0.3 * self.random());
            let c = if self.random() < 0.5 { color } else { GOLD_LIGHT };
            let mut p = Particle::new(at.0 + d * a.cos(), at.1 + d * a.sin(), 0.3, c, 70.0 + 10.0 * crescendo as f64, 650, Motion::Rising { acc: 0.6 })
                .moving(self.pm(0.0003), self.pm(0.0003), 0.0018);
            p.fade = true;
            self.add(p);
        }
    }

    /// A note played in time: a wave of sound flying out from `from` along `heading`, arcs of it
    /// one after another, sparks left in its wake, bursting where it ends. Perfect: brighter, wider,
    /// gold at its heart.
    #[allow(clippy::too_many_arguments)]
    fn note_wave(&mut self, from: (f64, f64), heading: f64, reach: f64, color: u32, perfect: bool, crescendo: i32, tier: u8) {
        let light = mix(color, 0xFFFFFF, 0.5);
        let (ux, uy) = (heading.cos(), heading.sin());
        let (nx, ny) = (-uy, ux);
        let travel = (reach / NOTE_SPEED) as i32;
        let width = if perfect { 0.75 } else { 0.5 };
        self.add(Particle::new(from.0, from.1, 0.6, if perfect { GOLD_LIGHT } else { light }, if perfect { 600.0 } else { 380.0 }, 140, Motion::Spark));
        // the wave's arcs: a crescent of motes across the way, flying out together
        let arcs = if perfect { 3 } else { 2 };
        for k in 0..arcs {
            let lag = k * 45;
            for j in -3i32..=3 {
                let s = j as f64 / 3.0;
                let bend = -0.25 * s * s;
                let (ox, oy) = (from.0 + ux * (0.5 + bend) + nx * s * width, from.1 + uy * (0.5 + bend) + ny * s * width);
                let c = if j == 0 && perfect { GOLD_LIGHT } else if (j + k as i32) % 2 == 0 { light } else { color };
                let mut p = Particle::new(ox, oy, 0.6, c, if j == 0 { 150.0 } else { 105.0 }, travel, Motion::Plain).moving(ux * NOTE_SPEED, uy * NOTE_SPEED, 0.0);
                p.delay = lag;
                p.alpha = 1.0 - 0.25 * k as f32;
                self.add(p);
            }
        }
        // sparks left in its wake, and a note now and then tumbling off it
        let steps = (reach / 0.5) as i32;
        for k in 0..steps {
            let d = 0.5 + k as f64 * 0.5;
            let side = self.pm(width);
            let mut p = Particle::new(from.0 + ux * d + nx * side, from.1 + uy * d + ny * side, 0.5, if k % 2 == 0 { color } else { GOLD_LIGHT }, 80.0, 260, Motion::Spark);
            p.delay = (d / NOTE_SPEED) as i32;
            self.add(p);
        }
        for _ in 0..(1 + crescendo / 2) {
            let d = reach * self.random();
            let mut p = Particle::new(from.0 + ux * d, from.1 + uy * d, 0.6, GOLD_LIGHT, 90.0, 600, Motion::Ballistic { g: GRAVITY * 0.15 })
                .moving(nx * self.pm(0.0015), ny * self.pm(0.0015), 0.003);
            p.delay = (d / NOTE_SPEED) as i32;
            p.fade = true;
            self.add(p);
        }
        // the burst where it ends
        let (ex, ey) = (from.0 + ux * reach, from.1 + uy * reach);
        let mut p = Particle::new(ex, ey, 0.6, light, if perfect { 480.0 } else { 320.0 }, 170, Motion::Spark);
        p.delay = travel;
        self.add(p);
        if perfect && tier >= 6 {
            self.debris(ex, ey, 4, &[light, GOLD_LIGHT, color], 60.0, 1.0, 4.0, 400, travel);
        }
    }

    /// A note off the beat: a grey puff at the lute and a broken note falling out of it.
    fn sour(&mut self, at: (f64, f64), now: i32) {
        self.puffs(at.0, at.1, 4, &[SOUR, 0x6A6A74], 140.0, 0.3, 0.5, 500, 0);
        let mut p = Particle::new(at.0 + 0.2, at.1, 1.0, SOUR, 90.0, 600, Motion::Ballistic { g: GRAVITY * 0.6 }).moving(0.0004, 0.0, 0.002);
        p.fade = true;
        self.add(p);
        let _ = now;
    }

    /// The Finale: a flash, three rings racing out, the staff's light flung wide, notes thrown out
    /// on every side and raining down after.
    fn finale(&mut self, at: (f64, f64), r: f64, color: u32, tier: u8, now: i32) {
        let light = mix(color, 0xFFFFFF, 0.5);
        for (s, c, life) in [(1400.0, GOLD_LIGHT, 220), (900.0, 0xFFFFFF, 140), (1900.0, color, 280)] {
            let mut p = Particle::new(at.0, at.1, 0.5, c, s, life, Motion::Spark);
            if c == color {
                p.alpha = 0.45;
            }
            self.add(p);
        }
        self.decal(DecalKind::Ring, at.0, at.1, r, GOLD_LIGHT, now, 420, None);
        self.decal(DecalKind::Ring, at.0, at.1, r * 0.75, color, now + 90, 380, None);
        self.decal(DecalKind::Ring, at.0, at.1, r * 1.15, light, now + 180, 460, None);
        self.decal(DecalKind::Stars, at.0, at.1, r * 0.6, GOLD, now, 900, None);
        for i in 0..20 {
            let a = 2.0 * PI * i as f64 / 20.0 + self.pm(0.1);
            let s = (0.8 + 0.6 * self.random()) * r / 450.0;
            let c = [color, GOLD_LIGHT, light, GOLD][i % 4];
            let mut p = Particle::new(at.0, at.1, 0.7, c, 130.0, 900, Motion::Ballistic { g: GRAVITY * 0.3 })
                .moving(a.cos() * s, a.sin() * s, 0.005 + 0.003 * self.random());
            p.fade = true;
            self.add(p);
        }
        for _ in 0..12 {
            let a = 2.0 * PI * self.random();
            let d = r * self.random();
            let c = if self.random() < 0.4 { color } else { GOLD_LIGHT };
            let mut p = Particle::new(at.0 + d * a.cos(), at.1 + d * a.sin(), 1.6 + self.random(), c, 80.0, 1100, Motion::Ballistic { g: GRAVITY * 0.06 })
                .moving(self.pm(0.0004), self.pm(0.0004), 0.0);
            p.delay = 200 + (self.random() * 250.0) as i32;
            p.fade = true;
            self.add(p);
        }
        if tier >= 7 {
            self.decal(DecalKind::Ring, at.0, at.1, r * 1.5, GOLD_LIGHT, now + 260, 520, None);
        }
    }

    pub(super) fn ballad_update(&mut self, world: &World, now: i32) {
        self.songs.retain(|s| now < s.until);
        // our own song's beat, made a moment ahead so it lands on the beat
        let Some(me) = world.player() else { return };
        let crescendo = me.stat_int(bsk_proto::stat::SONG).and_then(song_parts).map_or(0, |p| p.1);
        let Some(s) = self.songs.iter_mut().find(|s| s.id == me.id) else { return };
        let next = s.next_beat(now - BEAT_LATE);
        let beat = s.beat_at(next);
        if next - now > BEAT_LEAD || next <= s.backed.saturating_add(BEAT_MS / 2) || beat < 1 || beat > s.beats {
            return;
        }
        s.backed = next;
        self.cue(Cue::Beat { beat, crescendo, lead: (next - now).max(0) });
    }

    /// `--effect 277` to `280` (tests): a Nether Lute's song on us: from 277 the strum, its beats,
    /// a perfect note, a good one, a miss, three more and the Finale; 278 a beat, 279 a perfect note,
    /// 280 the Finale.
    pub(super) fn test_ballad(&mut self, which: u8, world: &World, now: i32) {
        let Some(me) = world.player() else { return };
        let here = bsk_proto::WorldPos { x: me.x as f32, y: me.y as f32 };
        let e = |look: u8, x: f32, duration: i32, object_type: u16| ShowEffect {
            effect_type: 41,
            target_object_id: me.id,
            pos1: here,
            pos2: bsk_proto::WorldPos { x, y: look as f32 },
            color: 0xFFFF7A30,
            duration,
            object_type,
            source_id: Some(me.id),
        };
        match which {
            look::SONG => {
                self.relic(&e(look::SONG, 3.5, 11 * BEAT_MS, 8), world, now);
                let mut crescendo = 0u16;
                for k in 1..=7 {
                    self.delayed.push((now + k * BEAT_MS, e(look::BEAT, 3.5, 0, 8 + 16 * crescendo)));
                    let grade: u16 = if k == 3 { 0 } else if k == 2 { 1 } else { 2 };
                    crescendo = if grade == 0 { crescendo.saturating_sub(1) } else { (crescendo + 1).min(4) };
                    self.delayed.push((now + k * BEAT_MS + 20, e(look::NOTE, 8.0, 40 * k, 8 + 16 * grade + 64 * crescendo)));
                }
                self.delayed.push((now + 8 * BEAT_MS + 20, e(look::FINALE, 5.6, 4000, 8)));
            }
            look::BEAT => self.relic(&e(look::BEAT, 3.5, 0, 8 + 16 * 2), world, now),
            look::NOTE => self.relic(&e(look::NOTE, 8.0, 0, 8 + 32 + 64 * 3), world, now),
            _ => self.relic(&e(look::FINALE, 5.6, 4000, 8), world, now),
        }
    }
}

fn tri(r: &mut Renderer, pts: [[f32; 2]; 3], rgb: u32, a: f32) {
    if a > 0.005 {
        let white = r.white();
        r.triangle(white, pts, [[0.5, 0.5]; 3], Tint::color(rgb, a.min(1.0)));
    }
}

fn quad(r: &mut Renderer, p: [[f32; 2]; 4], rgb: u32, a: f32) {
    tri(r, [p[0], p[1], p[2]], rgb, a);
    tri(r, [p[0], p[2], p[3]], rgb, a);
}

fn glow(r: &mut Renderer, x: f32, y: f32, rad: f32, rgb: u32, a: f32) {
    if a <= 0.005 {
        return;
    }
    let white = r.white();
    let mid = Tint::color(rgb, a.min(1.0)).mul;
    let edge = Tint::color(rgb, 0.0).mul;
    const N: usize = 12;
    for i in 0..N {
        let (a0, a1) = (i as f32 * std::f32::consts::TAU / N as f32, (i + 1) as f32 * std::f32::consts::TAU / N as f32);
        r.triangle_colors(white, [[x, y], [x + rad * a0.cos(), y + rad * a0.sin()], [x + rad * a1.cos(), y + rad * a1.sin()]], [[0.5, 0.5]; 3], [mid, edge, edge]);
    }
}

/// An eighth note on the screen, its head's middle at (x, y), `s` pixels tall: a tilted oval
/// head, a stem up its right side and a flag curling off the top.
pub fn note_glyph(r: &mut Renderer, x: f32, y: f32, s: f32, rgb: u32, a: f32) {
    if a <= 0.01 {
        return;
    }
    // the head: an oval tilted up to the right
    let (hw, hh, tilt) = (0.3 * s, 0.2 * s, -0.45f32);
    let (c, sn) = (tilt.cos(), tilt.sin());
    const N: usize = 10;
    let pt = |k: usize| {
        let t = k as f32 * std::f32::consts::TAU / N as f32;
        let (ex, ey) = (hw * t.cos(), hh * t.sin());
        [x + ex * c - ey * sn, y + ex * sn + ey * c]
    };
    for k in 0..N {
        tri(r, [[x, y], pt(k), pt(k + 1)], rgb, a);
    }
    // the stem, from the head's right up
    let (sx, top) = (x + 0.24 * s, y - 0.95 * s);
    quad(r, [[sx, y - 0.05 * s], [sx + 0.08 * s, y - 0.05 * s], [sx + 0.08 * s, top], [sx, top]], rgb, a);
    // the flag
    tri(r, [[sx + 0.08 * s, top], [sx + 0.42 * s, top + 0.42 * s], [sx + 0.08 * s, top + 0.28 * s]], rgb, a);
}

/// A Bard's song (the `SONG` stat) round them at (x, y), `z` tiles up at the middle of their
/// sprite: the staff's five lines bent into a ring on the ground at the song's radius (flaring on
/// each beat, opening out as it strikes up), and the Crescendo as a scale climbing a short staff over
/// their head, glowing gold when the Finale is ready. `clock` the song as we've seen it (none: drawn
/// at its tier's usual size); `mine`: our own, so the beat to play on is drawn too, a ring closing
/// in on the staff to meet it as the beat falls.
#[allow(clippy::too_many_arguments)]
pub fn draw_song(r: &mut Renderer, cam: &Camera, x: f64, y: f64, z: f64, stat: i32, clock: Option<&SongClock>, mine: bool, now: i32, alpha: f32) {
    let Some((tier, crescendo)) = song_parts(stat) else { return };
    if alpha <= 0.01 {
        return;
    }
    let color = clock.map_or(COLORS[tier], |c| c.color);
    let light = mix(color, 0xFFFFFF, 0.5);
    let radius = clock.map_or(2.5 + 0.125 * tier as f64, |c| c.radius);
    let open = clock.map_or(1.0, |c| ease((now - c.start) as f64 / 260.0));
    let flash = clock.map_or(0.0, |c| (1.0 - (now - c.pulsed) as f64 / 220.0).max(0.0)) as f32;
    let ready = crescendo >= CRESCENDO_MAX;
    let s = cam.scale as f32;
    {
        let mut pen = Pen { cam, renderer: &mut *r, x, y, z: z - 0.45, dim: alpha };
        let rr = radius * open;
        pen.disc(rr, color, 0.04 + 0.04 * flash);
        // the staff: five thin lines, the middle one brightest; turning notes ride the outer
        for k in 0..5 {
            let at = rr * (0.8 + 0.05 * k as f64);
            let al = if k == 2 { 0.32 } else { 0.18 } + 0.35 * flash;
            pen.band(at - 0.012, at + 0.012, if ready { GOLD_LIGHT } else { light }, al);
        }
        let turn = now as f64 * 0.0006;
        for i in 0..6 {
            let a = turn + i as f64 * PI / 3.0;
            let p = pen.at(rr * (0.82 + 0.05 * (i % 4) as f64), a);
            let size = 0.32 * s;
            note_glyph(pen.renderer, p[0], p[1], size, if i % 2 == 0 { light } else { color }, (0.35 + 0.4 * flash) * alpha);
        }
        // our own beat: a ring closing in to meet the staff as the beat falls
        if mine {
            if let Some(c) = clock {
                let next = c.next_beat(now);
                let t = 1.0 - (next - now) as f64 / BEAT_MS as f64;
                let at = rr * (1.55 - 0.55 * t.clamp(0.0, 1.0));
                let al = (0.15 + 0.55 * t * t) as f32;
                pen.band(at - 0.03, at + 0.03, if ready { GOLD } else { 0xFFFFFF }, al);
                // the beat just fallen: the staff lit where they meet
                if flash > 0.0 {
                    pen.band(rr * 0.98, rr * 1.04, 0xFFFFFF, 0.5 * flash);
                }
            }
        }
    }
    // the Crescendo: a short staff over their head, its notes a scale stepping up it, one a step
    let n = crescendo.clamp(0, CRESCENDO_MAX);
    if n > 0 {
        let [cx, cy] = cam.to_screen(x, y, z);
        let (w, gap) = (0.9 * s, 0.09 * s);
        // over the condition icons that sit on top of the sprite
        let (left, base) = (cx - 0.5 * w, cy - 0.92 * s);
        let lit = if ready { 0.75 + 0.25 * (now as f32 * 0.012).sin() } else { 0.0 };
        if ready {
            glow(r, cx, base - 2.0 * gap, 0.6 * s, GOLD, (0.16 + 0.1 * lit) * alpha);
        }
        let line = if ready { GOLD_LIGHT } else { light };
        for k in 0..5 {
            let ly = base - k as f32 * gap;
            quad(r, [[left, ly], [left + w, ly], [left + w, ly + 0.018 * s], [left, ly + 0.018 * s]], line, 0.45 * alpha);
        }
        for i in 0..n {
            let nx = left + (0.16 + 0.22 * i as f32) * w;
            let ny = base - i as f32 * gap;
            let c = if ready { GOLD_LIGHT } else if i + 1 == n { 0xFFFFFF } else { light };
            glow(r, nx, ny, 0.1 * s, color, 0.3 * alpha);
            note_glyph(r, nx, ny, 0.24 * s, c, alpha);
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_stat_holds_the_song() {
        // the server's Player.SongCode(8, 3) and (0, 0)
        assert_eq!(song_parts(1 + 3 + 8 * 8), Some((8, 3)));
        assert_eq!(song_parts(1), Some((0, 0)));
        assert_eq!(song_parts(0), None);
    }

    #[test]
    fn the_next_beat_keeps_time() {
        let c = SongClock { id: 1, beat: 1000, until: 9000, radius: 3.0, color: 0, start: 1000, pulsed: 1000, beats: 10, backed: 1000, noted: 1000 };
        assert_eq!(c.next_beat(1000), 1000 + BEAT_MS);
        assert_eq!(c.next_beat(1000 + BEAT_MS - 1), 1000 + BEAT_MS);
        assert_eq!(c.next_beat(1000 + BEAT_MS), 1000 + 2 * BEAT_MS);
    }

    #[test]
    fn a_note_is_judged_against_the_nearest_beat_after_the_strum() {
        let c = SongClock { id: 1, beat: 1000, until: 9000, radius: 3.0, color: 0, start: 1000, pulsed: 1000, beats: 10, backed: 1000, noted: 1000 };
        // just after the strum: the first beat is the one to play on
        assert_eq!(c.nearest(1100), 1000 + BEAT_MS);
        assert_eq!(c.nearest(1000 + BEAT_MS + 300), 1000 + BEAT_MS);
        assert_eq!(c.nearest(1000 + 2 * BEAT_MS - 300), 1000 + 2 * BEAT_MS);
        assert_eq!(c.beat_at(1000 + 3 * BEAT_MS), 3);
        assert_eq!((judge(-90), judge(91), judge(170), judge(171)), (2, 1, 1, 0));
    }

    #[test]
    fn only_perfect_notes_keep_the_streak() {
        let mut b = Band::default();
        assert_eq!((b.judge(7, 2), b.judge(7, 2), b.judge(9, 2)), (1, 2, 1));
        assert_eq!((b.judge(7, 1), b.judge(7, 2), b.judge(7, 0), b.streak(9)), (0, 1, 0, 1));
    }
}
