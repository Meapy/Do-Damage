"""The Duat's music, synthesised (no samples): written to
source/Shared/resources/web/music/the_duat.mp3, as the account server serves it.

    python tools/duat/sound.py

Needs numpy and lameenc (pip install numpy lameenc), as tools/black_between/sound.py does, whose
room, choir and glass it shares. The output is committed, so the build doesn't need them; run this
again only to change the music. The random parts are seeded, so a run gives the same file.

"the_duat": a loop of 32 bars at 76 beats a minute (about 101 s), in D Hijaz (D Eb F# G A Bb C),
the Black Between's dark carried on into Kheperu's own: the river of the dead under everything (a
low drone, wind swelling over it), a choir on D, Eb, Cm and D, a plucked lute in the maqsum
rhythm, and from bar 5 a frame drum (its dum and tek). From bar 9 a sistrum shakes on the
off-beats and a ney sings the theme; from bar 17 his two lights sing it together, the ney and
the Black Between's glass a beat apart, an octave up; from bar 25 the glass alone with its echo,
over the ney holding each chord's root. Its reverb's tail is folded back onto its start, so it
loops without a seam.
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from black_between.sound import (  # noqa: E402
    SR, WEB, bandpass, choir, convolve, decay, env, glass, hz, lowpass, master, mp3, pan, place,
    reverb_ir, t_of,
)

rng = np.random.default_rng(12042026)

BPM = 76
BEAT = 60 / BPM
BAR = 4 * BEAT
BARS = 32
LOOP = BARS * BAR
# the loop's samples, and its length as they make it
N = int(LOOP * SR)
SPAN = N / SR

# D, Eb, Cm, D (with its seventh): two bars each, round four times; each chord's notes and its
# root (the lute's and the drone's)
CHORDS = [
    ([50, 54, 57, 62], 38),   # D (D3 F#3 A3 D4)
    ([51, 55, 58, 63], 39),   # Eb, the Hijaz step down to D
    ([48, 55, 60, 63], 36),   # Cm
    ([50, 54, 57, 60], 38),   # D7, leaning home
]
# the maqsum (eighth notes): dum, tek, -, tek, dum, -, tek, -
MAQSUM = [("dum", 0), ("tek", 1), ("tek", 3), ("dum", 4), ("tek", 6)]
# the lute on the maqsum's strokes: which of the chord's notes (an octave up), the bar's second
# half a step lower; in each chord's second bar the last eighth leans on the Hijaz's Eb or C#
LUTE = [(0, 0), (1, 2), (3, 1), (4, 3), (6, 2)]
# the theme (MIDI, beats): eight bars, the two phrases
THEME = [
    (62, 2), (63, 1), (66, 1), (67, 3), (66, 1), (63, 2), (62, 2), (60, 1), (62, 1), (58, 2),
    (60, 1), (63, 1), (67, 2), (67, 1), (63, 1), (60, 2), (62, 1), (63, 1), (66, 2), (63, 1), (62, 3),
]
assert sum(b for _, b in THEME) == 32


def whole(f):
    """f nudged to a whole number of cycles in the loop, so what runs all through it loops."""
    return round(f * SPAN) / SPAN


# ---- voices ----

def river():
    """the river of the dead, the whole loop of it: D1, A1 and D2, beating saws through a dark
    low-pass, and wind (noise low-passed, by FFT so it wraps round) swelling and falling every four
    bars."""
    t = np.arange(N) / SR
    seconds = SPAN
    out = np.zeros(len(t))
    for m, a in ((26, 1.0), (33, 0.55), (38, 0.3)):
        for d in (-0.18, 0.18):
            f = whole(hz(m) * (1 + d / 100))
            # each from a phase of its own, so they don't all snap back at once where the loop
            # starts
            out += a * (2 * ((f * t + rng.uniform(0, 1)) % 1.0) - 1)
    out = lowpass(out, 150)
    wind = bandpass(rng.standard_normal(len(t)), 120, 900)
    wind = wind / np.abs(wind).max()
    swell = 0.5 - 0.5 * np.cos(2 * np.pi * t / (4 * BAR))
    return out * (0.85 + 0.15 * np.sin(2 * np.pi * t / (seconds / 2))) + 0.5 * wind * swell ** 2


def lute(freq, seconds):
    """a plucked string: harmonics each dying faster than the one below, a little stretched (a
    real string's stiffness), and the pick's click."""
    t = t_of(seconds)
    n = len(t)
    out = np.zeros(n)
    for k in range(1, 9):
        fk = freq * k * (1 + 0.0008 * k * k)
        out += np.sin(2 * np.pi * fk * t) * decay(n, 0.9 / k ** 0.8) / k ** 1.1
    pick = bandpass(rng.standard_normal(n), 1500, 6000) * decay(n, 0.006)
    return (out + 0.25 * pick) * env(n, 0.002, 0.08)


def dum(seconds=0.7):
    """the frame drum's deep stroke: the skin's pitch falling, a thud of air."""
    t = t_of(seconds)
    n = len(t)
    pitch = 62 * (1 + 0.5 * decay(n, 0.03))
    body = np.sin(2 * np.pi * np.cumsum(pitch) / SR) * decay(n, 0.28)
    air = lowpass(rng.standard_normal(n), 300) * decay(n, 0.04)
    return (body + 0.5 * air) * env(n, 0.001, 0.1)


def tek(seconds=0.25):
    """its rim, struck: a bright slap."""
    t = t_of(seconds)
    n = len(t)
    slap = bandpass(rng.standard_normal(n), 1800, 7000) * decay(n, 0.025)
    ring = np.sin(2 * np.pi * 720 * t) * decay(n, 0.035)
    return (slap + 0.4 * ring) * env(n, 0.0005, 0.05)


def sistrum(seconds=0.4):
    """the sistrum shaken: its loose rings, a few clashes close together."""
    t = t_of(seconds)
    n = len(t)
    out = np.zeros(n)
    for i, at in enumerate((0.0, 0.032, 0.061, 0.095)):
        k = int(at * SR)
        m = n - k
        tt = t[:m]
        clash = sum(np.sin(2 * np.pi * f * tt + rng.uniform(0, 6.3)) for f in (4170, 5630, 7290, 8810, 10450))
        hiss = bandpass(rng.standard_normal(m), 5000, 12000)
        out[k:] += (0.6 * clash / 5 + 0.4 * hiss) * decay(m, 0.05) * (1 - 0.18 * i)
    return out * env(n, 0.001, 0.08)


def ney(freq, seconds, slide_from=None):
    """the reed flute: a breathy, nearly pure tone, its vibrato coming in late, sliding up or
    down from the note before."""
    t = t_of(seconds)
    n = len(t)
    f = freq * (1 + 0.006 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - 0.25) / 0.5, 0, 1))
    if slide_from:
        f = f * (slide_from / freq) ** np.clip(1 - t / 0.09, 0, 1)
    ph = 2 * np.pi * np.cumsum(f) / SR
    tone = np.sin(ph) + 0.16 * np.sin(2 * ph) + 0.06 * np.sin(3 * ph)
    breath = bandpass(rng.standard_normal(n), freq * 0.9, freq * 4)
    breath = breath / (np.abs(breath).max() + 1e-9)
    return (tone + 0.22 * breath) * env(n, 0.11, min(0.35, seconds * 0.4))


# ---- the music ----

def theme(buf, voice, first_bar, gain, p, octave=0, delay=0.0, echo=None):
    """the theme from `first_bar`, on `voice` (ney or glass)."""
    at_beat = first_bar * 4 + delay
    prev = None
    for note, beats in THEME:
        f = hz(note + 12 * octave)
        if voice is ney:
            s = ney(f, beats * BEAT + 0.3, prev)
        else:
            s = glass(f, beats * BEAT + 0.4)
        place(buf, pan(s, p) * gain, int(at_beat * BEAT * SR))
        if echo:
            # the Black Between's answer: an octave down, quieter, half a beat behind
            place(buf, pan(glass(hz(note + 12 * octave - 12), beats * BEAT + 0.4), -p) * echo,
                  int((at_beat + 0.5) * BEAT * SR))
        prev = f
        at_beat += beats


def mix():
    n = N
    dry = np.zeros((2, n))
    wet = np.zeros((2, n))

    # the river, all through (in one piece, its length the loop's)
    place(dry, pan(river(), 0) * 0.30, 0)

    for bar in range(BARS):
        chord, root = CHORDS[(bar // 2) % 4]
        second = bar % 2 == 1
        start = int(bar * BAR * SR)
        eighth = BEAT / 2
        # the choir, a chord over two bars, overlapping the next a little; the upper voices from
        # bar 9
        if not second:
            place(wet, pan(choir(chord, 2 * BAR + 0.8), -0.2) * 0.19, start)
            if bar >= 8:
                place(wet, pan(choir([m + 12 for m in chord[1:3]], 2 * BAR + 0.8), 0.35) * 0.07, start)
        # the lute from bar 3, on the maqsum's strokes
        if bar >= 2:
            for i, (pos, k) in enumerate(LUTE):
                note = chord[k] + 12 if pos < 4 else chord[k]
                at = start + int(pos * eighth * SR)
                vol = 0.11 if pos in (0, 4) else 0.07
                place(wet, pan(lute(hz(note), 1.4), 0.35 if i % 2 else -0.15) * vol, at)
            if second:
                # the Hijaz leaning into the next chord: Eb over D, C# under D
                lean = {38: 63, 39: 62, 36: 61}[root]
                place(wet, pan(lute(hz(lean), 0.9), 0.25) * 0.06, start + int(7 * eighth * SR))
        # the frame drum from bar 5 (only its dums until bar 9)
        if bar >= 4:
            for stroke, pos in MAQSUM:
                at = start + int(pos * eighth * SR)
                if stroke == "dum":
                    place(dry, pan(dum(), -0.1) * (0.42 if pos == 0 else 0.32), at)
                elif bar >= 8:
                    place(wet, pan(tek(), 0.3) * 0.12, at + int(rng.uniform(-0.004, 0.004) * SR))
            if bar >= 8 and bar % 8 == 7:
                # a run of teks into the next phrase
                for i in range(4):
                    place(wet, pan(tek(), 0.3) * (0.06 + 0.025 * i), start + int((6 + i * 0.5) * eighth * SR))
        # the sistrum from bar 9, on the off-beats
        if bar >= 8:
            for beat in (1, 3):
                place(wet, pan(sistrum(), 0.55) * 0.05, start + int(beat * BEAT * SR))

    # the ney's theme from bar 9; from bar 17 the two lights, the ney and the glass an octave up a
    # beat behind; from bar 25 the glass alone with its echo, the ney holding each chord's root
    theme(wet, ney, 8, 0.12, -0.15)
    theme(wet, ney, 16, 0.10, -0.3)
    theme(wet, glass, 16, 0.07, 0.35, octave=1, delay=1.0)
    theme(wet, glass, 24, 0.10, 0.1, echo=0.05)
    for bar in range(24, 32, 2):
        chord, root = CHORDS[(bar // 2) % 4]
        place(wet, pan(ney(hz(root + 24), 2 * BAR + 0.2), -0.35) * 0.045, int(bar * BAR * SR))

    # the room: the Black Between's long, dark reverb, a little longer here; its tail folds back
    # onto the start
    ir = reverb_ir(5.0, damp=0.5, seed=4)
    room = np.zeros((2, n))
    for ch in range(2):
        r = convolve(wet[ch], ir[ch:ch + 1])[0]
        room[ch] += r[:n]
        tail = r[n:]
        k = 0
        while k < len(tail):
            m = min(n, len(tail) - k)
            room[ch, :m] += tail[k:k + m]
            k += m
    return dry + 0.55 * wet + 0.5 * room


# how hard the drum's strokes are rounded off, so the whole sits about as loud as the Black
# Between's
DRIVE = 1.25


def finish(x):
    x = x / np.abs(x).max()
    return master(np.tanh(x * DRIVE) / np.tanh(DRIVE), 0.58)


def music():
    return finish(mix())


def main():
    mp3(music(), os.path.join(WEB, "music", "the_duat.mp3"), 160, 2)


if __name__ == "__main__":
    main()
