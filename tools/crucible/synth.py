"""The instruments and the desk that the champions' music and sounds are made with (no samples:
everything here is worked out from sines, saws, noise and a plucked string).

`Song` is a loop: whatever is placed past its end comes round to its start, its hall included, so
it plays on without a seam. `Hit` is one sound with a tail. `write` makes the MP3s. A champion's own
module (`sound_<name>.py`) has `music()` and `sounds()`; `python tools/crucible/boss_sound.py` runs
them. Needs numpy, scipy and ffmpeg (on the PATH or at C:/ffmpeg/bin)."""
import functools
import os
import shutil
import subprocess
import tempfile
import wave

import numpy as np
from scipy import signal

SR = 44100
rng = np.random.default_rng(20261224)


def seed(n):
    global rng
    rng = np.random.default_rng(n)


def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def T(secs):
    return np.arange(max(1, int(secs * SR))) / SR


def noise(secs):
    return rng.standard_normal(len(T(secs)))


def _sos(x, kind, f, order=2):
    f = np.clip(np.asarray(f, float), 15, SR / 2 * 0.95)
    return signal.sosfilt(signal.butter(order, f, kind, fs=SR, output="sos"), x)


def low(x, f, order=2):
    return _sos(x, "lowpass", f, order)


def high(x, f, order=2):
    return _sos(x, "highpass", f, order)


def band(x, lo, hi, order=2):
    return _sos(x, "bandpass", (lo, hi), order)


def peak(x, f, q):
    b, a = signal.iirpeak(min(f, SR * 0.45), q, fs=SR)
    return signal.lfilter(b, a, x)


def fall(n, secs):
    return np.exp(-np.arange(n) / (secs * SR))


def shape(n, attack=0.005, release=0.05):
    """Up, along, and down."""
    e = np.ones(n)
    a, r = min(n, int(attack * SR)), min(n, int(release * SR))
    if a:
        e[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    if r:
        e[-r:] *= np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    return e


def curve(points, n):
    """Straight lines through (seconds, value)."""
    s, v = zip(*points)
    return np.interp(np.arange(n) / SR, s, v)


def saw(f, n, phase=None):
    """A saw at a frequency that may move, its corner rounded so that it doesn't alias much."""
    f = np.broadcast_to(np.asarray(f, float), (n,))
    dt = f / SR
    p = (np.cumsum(dt) + (rng.random() if phase is None else phase)) % 1.0
    y = 2 * p - 1
    a = p < dt
    q = p / np.maximum(dt, 1e-9)
    y = np.where(a, y - (2 * q - q * q - 1), y)
    b = p > 1 - dt
    q = (p - 1) / np.maximum(dt, 1e-9)
    return np.where(b, y - (q * q + 2 * q + 1), y)


def sine(f, n, phase=0.0):
    f = np.broadcast_to(np.asarray(f, float), (n,))
    return np.sin(2 * np.pi * (np.cumsum(f) / SR + phase))


def drive(x, k):
    return np.tanh(x * k) / np.tanh(k)


def sweep(x, f, q=0.9, steps=512):
    """A low-pass whose corner moves (a value a sample), worked in short blocks."""
    out, zi = np.empty(len(x)), np.zeros((1, 2))
    for i in range(0, len(x), steps):
        w = 2 * np.pi * min(float(f[i]), SR * 0.42) / SR
        al, c = np.sin(w) / (2 * q), np.cos(w)
        s = np.array([[(1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al]]) / (1 + al)
        out[i:i + steps], zi = signal.sosfilt(s, x[i:i + steps], zi=zi)
    return out


def pan(x, p):
    if x.ndim == 2:
        return x
    a = (p + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)]) * 1.2


def wide(make, spread=0.8):
    """Two takes of the same thing, one to each side."""
    a, b = make(), make()
    n = min(len(a), len(b))
    s = (1 - spread) / 2
    return np.stack([a[:n] * (1 - s) + b[:n] * s, b[:n] * (1 - s) + a[:n] * s])


# ---- strings plucked and struck ----

@functools.lru_cache(4096)
def pluck(m, secs, bright=0.5, ring=0.996, at=0.13):
    """A plucked string: noise going round a loop as long as its note, duller each time."""
    f = hz(m)
    n = len(T(secs))
    period = SR / f - 0.5
    p = int(period)
    frac = period - p
    x = np.zeros(n)
    burst = low(rng.standard_normal(p + 1), 800 + 9000 * bright, 1)
    burst -= np.roll(burst, max(1, int(p * at))) * 0.7
    x[:min(n, p + 1)] = burst[:n]
    a = np.zeros(p + 3)
    a[0] = 1
    g = ring ** (f / 110 + 0.25)
    # half and half, and the part of a sample over
    a[p] -= g * 0.5 * (1 - frac)
    a[p + 1] -= g * 0.5
    a[p + 2] -= g * 0.5 * frac
    y = signal.lfilter([1.0], a, x)
    y = y / (np.max(np.abs(y)) + 1e-9)
    return y * shape(n, 0.0005, min(0.05, secs / 3))


@functools.lru_cache(512)
def guitar(notes, secs, palm=False, gain=9.0):
    """A string or a power chord through an amplifier turned up; `palm` damped with the hand."""
    x = sum(pluck(m, secs, 0.75, 0.93 if palm else 0.9985) for m in notes) / len(notes) ** 0.7
    x = high(x, 90)
    y = drive(x + 0.12 * x * x, gain)
    y = low(high(y, 85), 4300, 4)
    y += 0.5 * peak(y, 1900, 1.2) - 0.35 * peak(y, 500, 1.4)
    return y * shape(len(y), 0.001, 0.03 if palm else 0.06) * 0.5


@functools.lru_cache(4096)
def piano(m, secs, touch=0.7, honky=0.0):
    n = len(T(secs))
    t = np.arange(n) / SR
    f, out = hz(m), np.zeros(n)
    for d in ((-1, 1) if honky else (0,)):
        f0 = f * 2 ** (d * honky / 1200)
        for k in range(1, 26):
            fk = f0 * k * np.sqrt(1 + 0.00035 * k * k)
            if fk > 9000:
                break
            a = (touch ** (k * 0.35)) / k ** 0.75 * abs(np.sin(np.pi * k * 0.12)) * 2.4
            out += a * np.sin(2 * np.pi * fk * t + k * 1.3) * (0.75 * np.exp(-t * (1.1 + 0.28 * k) * (f / 262) ** 0.5) + 0.25 * np.exp(-t * 0.6 * (f / 262) ** 0.4))
    out += band(rng.standard_normal(n), 200, 2800) * np.exp(-t / 0.012) * 0.25 * touch
    return out * shape(n, 0.001, min(0.12, secs / 3)) * 0.32


@functools.lru_cache(2048)
def bell(m, secs, ratio=3.5, index=2.2, ring=0.7):
    """A struck bar: music box (ratio 3.5 or so), celesta (4), a church's bell (1.4)."""
    n = len(T(secs))
    f = hz(m)
    e = fall(n, ring)
    x = np.sin(2 * np.pi * f * np.arange(n) / SR + index * fall(n, ring * 0.25) * sine(f * ratio, n))
    x = x * e + 0.25 * sine(f * 2.01, n) * fall(n, ring * 0.5)
    return x * shape(n, 0.001, 0.05) * 0.5


@functools.lru_cache(1024)
def vibes(m, secs, speed=5.4):
    n = len(T(secs))
    f = hz(m)
    x = sine(f, n) * fall(n, 1.1) + 0.35 * sine(f * 4, n) * fall(n, 0.28) + 0.1 * sine(f * 10, n) * fall(n, 0.06)
    return x * (1 + 0.35 * sine(speed, n)) * shape(n, 0.002, 0.08) * 0.42


# ---- held notes ----

def bowed(m, secs, players=5, bright=2600, vib=0.0045, attack=0.12, release=0.2, slide=None):
    """Strings together: each a little off, each with a vibrato of its own."""
    n = len(T(secs))
    out = np.zeros(n)
    f = hz(m) * np.ones(n)
    if slide is not None:
        k = np.clip(np.arange(n) / (0.12 * SR), 0, 1)
        f = hz(slide) ** (1 - k) * hz(m) ** k
    for _ in range(players):
        w = 1 + vib * sine(5 + rng.random(), n, rng.random()) * np.minimum(1, np.arange(n) / (0.35 * SR))
        out += saw(f * w * 2 ** ((rng.random() - 0.5) * 14 / 1200), n)
    out = low(high(out / players ** 0.6, 120, 1), bright)
    return out * shape(n, attack, release) * 0.42


def tremolo(m, secs, rate=13, **kw):
    x = bowed(m, secs, **kw)
    return x * (0.55 + 0.45 * np.abs(sine(rate / 2, len(x), rng.random())))


VOWELS = {"ah": ((730, 1.0, 7), (1090, 0.6, 9), (2440, 0.28, 11)), "oh": ((570, 1.0, 7), (840, 0.6, 9), (2410, 0.12, 11)),
          "oo": ((300, 1.0, 6), (870, 0.25, 9), (2240, 0.05, 11)), "ee": ((270, 0.8, 6), (2290, 0.5, 11), (3010, 0.3, 12)),
          "eh": ((530, 1.0, 7), (1840, 0.5, 10), (2480, 0.25, 11))}


def voices(m, secs, vowel="ah", people=6, attack=0.18, release=0.3, breath=0.05, to=None):
    """People singing a vowel (or going from one to another)."""
    n = len(T(secs))
    src = np.zeros(n)
    f = hz(m)
    for _ in range(people):
        w = 1 + 0.006 * sine(4.6 + 1.2 * rng.random(), n, rng.random()) + 0.004 * low(rng.standard_normal(n), 4, 1) * 20
        src += saw(f * w * 2 ** ((rng.random() - 0.5) * 22 / 1200), n)
    src = low(src / people ** 0.6, 3800, 1) + breath * rng.standard_normal(n)

    def said(v):
        return sum(a * peak(src, q, k) for q, a, k in VOWELS[v]) + 0.05 * low(src, 500)
    out = said(vowel)
    if to:
        k = np.clip(np.arange(n) / n * 1.6 - 0.3, 0, 1)
        out = out * (1 - k) + said(to) * k
    return out * shape(n, attack, release) * 0.95


def brass(m, secs, players=3, bite=1.0, attack=0.035, release=0.09, swell=False, mute=False):
    """Horns and trumpets: brighter the harder they're blown."""
    n = len(T(secs))
    blow = shape(n, attack, release)
    if swell:
        blow = blow * np.linspace(0.25, 1, n) ** 1.4
    else:
        blow = blow * (0.72 + 0.28 * np.exp(-np.arange(n) / (0.09 * SR)))
    x = np.zeros(n)
    scoop = 1 - 0.018 * np.exp(-np.arange(n) / (0.03 * SR))
    for _ in range(players):
        w = 1 + 0.004 * sine(5.2, n, rng.random()) * np.minimum(1, np.arange(n) / (0.4 * SR))
        x += saw(hz(m) * scoop * w * 2 ** ((rng.random() - 0.5) * 9 / 1200), n)
    x = sweep(x / players ** 0.6, 250 + (900 + 3300 * bite) * blow ** 1.5 + hz(m), 0.8)
    if mute:
        x = 1.5 * peak(x, 1500, 2.2) + 0.7 * peak(x, 2600, 3) + 0.12 * x
    return x * blow * 0.55


def reed(m, secs, slide=None, attack=0.05, release=0.12, growl=0.0):
    """A lone old pipe, breath and all."""
    n = len(T(secs))
    f = np.ones(n) * hz(m)
    if slide is not None:
        k = np.clip(np.arange(n) / (0.16 * SR), 0, 1) ** 0.7
        f = hz(slide) ** (1 - k) * hz(m) ** k
    f = f * (1 + 0.011 * sine(5.3, n, 0.2) * np.clip(np.arange(n) / (0.5 * SR) - 0.3, 0, 1))
    x = drive(sine(f, n) + 0.6 * sine(f * 3, n) * 0.5 + 0.22 * sine(f * 5, n), 1.6)
    x += 0.10 * band(rng.standard_normal(n), 700, 3600)
    if growl:
        x *= 1 + growl * sine(31, n)
    return low(peak(x, 1100, 1.0) + 0.5 * x, 3600) * shape(n, attack, release) * 0.42


def throat(m, secs, moves=((0, 400), (1, 1400))):
    """One low voice, and the whistle over it that a throat can pick out."""
    n = len(T(secs))
    f = hz(m) * (1 + 0.004 * sine(4.1, n) + 0.01 * low(rng.standard_normal(n), 3, 1) * 20)
    x = saw(f, n) + 0.8 * saw(f * 0.5, n)
    c = curve([(s * secs, v) for s, v in moves], n)
    y, zi = np.empty(n), np.zeros((1, 2))
    for i in range(0, n, 512):
        b, a = signal.iirpeak(c[i], 14, fs=SR)
        y[i:i + 512], zi = signal.sosfilt(np.array([[*b, *a]]), x[i:i + 512], zi=zi)
    return (low(x, 340) * 0.55 + y * 1.6) * shape(n, 0.25, 0.4) * (1 + 0.15 * sine(hz(m) / 4, n)) * 0.5


# ---- things struck ----

@functools.lru_cache(128)
def taiko(size=1.0, hard=1.0):
    """A great skin: 1 the biggest, 0.4 a small one."""
    n = len(T(0.5 + 0.9 * size))
    f = 48 / size ** 0.75
    p = f * (1 + 1.1 * fall(n, 0.028 * size))
    x = sine(p, n) * fall(n, 0.26 * size) + 0.45 * sine(p * 1.59, n) * fall(n, 0.13 * size) + 0.25 * sine(p * 2.3, n) * fall(n, 0.07 * size)
    x += low(rng.standard_normal(n), 1400 / size ** 0.5) * fall(n, 0.018) * 1.5 * hard
    return drive(x, 1.6) * shape(n, 0.0004, 0.08)


@functools.lru_cache(32)
def kick(tight=0.16):
    n = len(T(0.45))
    x = sine(46 + 150 * fall(n, 0.016), n) * fall(n, tight) + high(rng.standard_normal(n), 2000) * fall(n, 0.003) * 0.4
    return drive(x, 2) * shape(n, 0.0003, 0.05)


@functools.lru_cache(32)
def snare(body=190, wires=0.11):
    n = len(T(0.4))
    x = sine(body * (1 + 0.5 * fall(n, 0.01)), n) * fall(n, 0.06) + band(rng.standard_normal(n), 1400, 9500) * fall(n, wires) * 0.9
    return drive(x, 1.5) * shape(n, 0.0003, 0.05) * 0.7


@functools.lru_cache(64)
def hat(secs=0.05, f=7500):
    n = len(T(secs * 4 + 0.05))
    m = sum(np.sign(sine(q, n, 0.1 * q)) for q in (3170, 4290, 5410, 6230, 8110, 9470)) / 6
    return high(m + 0.6 * rng.standard_normal(n), f) * fall(n, secs) * 0.5


@functools.lru_cache(32)
def ride(secs=0.9):
    n = len(T(secs * 2))
    m = sum(sine(q, n, 0.13 * i) for i, q in enumerate((2210, 3170, 3910, 4870, 5530, 6890, 7810, 9210))) / 6
    return (m * fall(n, secs * 0.4) + high(rng.standard_normal(n), 6500) * (fall(n, 0.012) + 0.12 * fall(n, secs * 0.5))) * 0.36


@functools.lru_cache(32)
def crash(secs=2.2):
    n = len(T(secs))
    m = high(sum(np.sign(sine(q, n)) for q in (1970, 2710, 3530, 4190, 5230)) / 8 + rng.standard_normal(n), 2600)
    return m * (fall(n, secs * 0.2) + 0.5 * fall(n, 0.03)) * shape(n, 0.0005, 0.3) * 0.42


def swell(secs, to=9000, frm=300):
    """Noise rising to a stroke."""
    n = len(T(secs))
    k = np.arange(n) / n
    return sweep(rng.standard_normal(n), frm * (to / frm) ** k, 1.2) * k ** 2.4 * 0.5


@functools.lru_cache(64)
def timpani(m, secs=1.6):
    n = len(T(secs))
    f = hz(m)
    x = sum(a * sine(f * q * (1 + 0.03 * fall(n, 0.03)), n) * fall(n, d) for q, a, d in ((1, 1, 0.55), (1.5, 0.55, 0.34), (1.99, 0.35, 0.25), (2.44, 0.2, 0.15)))
    return (x + low(rng.standard_normal(n), 700) * fall(n, 0.012) * 0.8) * shape(n, 0.0005, 0.1) * 0.62


def anvil(f=640, secs=1.8):
    n = len(T(secs))
    x = sum(a * sine(f * q, n) * fall(n, d) for q, a, d in ((1, 1, 0.6), (2.76, 0.6, 0.35), (5.4, 0.45, 0.2), (8.93, 0.28, 0.12), (11.3, 0.15, 0.07)))
    return (x * 0.4 + high(rng.standard_normal(n), 3000) * fall(n, 0.004) * 0.6) * shape(n, 0.0003, 0.2)


def thunder(secs=3.0, near=1.0):
    """The crack, then the sky rolling after it."""
    n = len(T(secs))
    t = np.arange(n) / SR
    roll = np.zeros(n)
    for _ in range(int(9 * secs)):
        at, d = rng.random() ** 1.7 * secs * 0.75, 0.08 + 0.3 * rng.random()
        roll += np.where(t >= at, np.exp(-(t - at) / d), 0) * (0.4 + rng.random()) * np.exp(-at / secs * 1.6)
    x = low(rng.standard_normal(n), 170, 2) * roll * 2.6 + low(rng.standard_normal(n), 60) * roll * 3
    if near:
        c = crackle(secs, 260, 0.05) * np.exp(-t / 0.12)
        x += near * (high(rng.standard_normal(n), 900) * np.exp(-t / 0.045) * 1.3 + c * 2.2)
    return drive(x * 0.8, 1.6) * shape(n, 0.0005, secs * 0.3)


def crackle(secs, per_second, width=0.002):
    """Electricity: sharp grains, thick or thin."""
    n = len(T(secs))
    x = np.zeros(n)
    k = rng.poisson(per_second * secs)
    x[rng.integers(0, n, k)] = rng.standard_normal(k) * (0.3 + rng.random(k) ** 3)
    g = high(rng.standard_normal(max(8, int(width * SR))), 1200) * fall(max(8, int(width * SR)), width / 4)
    return signal.fftconvolve(x, g)[:n]


def zap(secs=0.4, f=1800, to=90):
    """A discharge: a buzz falling down through itself."""
    n = len(T(secs))
    p = to + (f - to) * fall(n, secs * 0.16)
    x = saw(p, n) * (1 + 0.8 * np.sign(sine(97, n))) + 0.7 * crackle(secs, 900)
    return drive(high(x, 150), 2.5) * fall(n, secs * 0.32) * shape(n, 0.0005, 0.05) * 0.7


def whoosh(secs, lo=300, hi=4000, back=True):
    """Something big through the air."""
    n = len(T(secs))
    k = np.sin(np.pi * np.arange(n) / n) if back else np.arange(n) / n
    f = lo * (hi / lo) ** k
    return (sweep(rng.standard_normal(n), f, 2.2) - 0.7 * low(rng.standard_normal(n), lo)) * k ** 1.6 * 0.9


def growl(m, secs, mouth=((0, 500), (0.5, 900), (1, 380)), rough=0.8, bend=((0, 1), (1, 0.8))):
    """Something large with a throat."""
    n = len(T(secs))
    f = hz(m) * curve([(s * secs, v) for s, v in bend], n) * (1 + 0.03 * low(rng.standard_normal(n), 9, 1) * 20)
    x = saw(f, n) + 0.7 * saw(f * 1.012, n) + 0.8 * saw(f * 0.5, n)
    x *= 1 + rough * np.sign(low(rng.standard_normal(n), 45) + 0.02 * sine(27, n)) * 0.6
    x += 0.5 * rng.standard_normal(n)
    c = curve([(s * secs, v) for s, v in mouth], n)
    y = sweep(x, c, 3.0) + 0.6 * sweep(x, c * 2.3, 4.0)
    return drive(y * 0.55, 2.2) * shape(n, 0.04, secs * 0.35) * 0.8


# ---- the desk ----

def hall(secs, dark=5000, seedling=5, early=0.35):
    """A room's answer: a cloud of echoes, duller as it dies away."""
    r = np.random.default_rng(seedling)
    n = len(T(secs * 1.4))
    out = []
    for _ in range(2):
        x = r.standard_normal(n) * fall(n, secs / 5)
        a, b = low(x, dark), low(x, dark / 4)
        k = np.clip(np.arange(n) / n * 2.4, 0, 1)
        x = a * (1 - k) + b * k * 1.6
        x[:int(0.012 * SR)] = 0
        for _ in range(9):
            x[int((0.008 + 0.07 * r.random()) * SR)] += early * r.standard_normal() * 9
        out.append(x)
    out = np.stack(out)
    return high(out, 140) / np.sqrt(np.sum(out ** 2, axis=1, keepdims=True))


class Song:
    def __init__(self, bpm, bars, beats=4, room=2.6, dark=5200):
        self.beat = 60.0 / bpm
        self.beats, self.bars = beats, bars
        self.n = int(round(bars * beats * self.beat * SR))
        self.dry, self.wet = np.zeros((2, self.n)), np.zeros((2, self.n))
        self.duck = np.ones(self.n)
        self.room, self.dark = room, dark

    def put(self, x, bar, beat=0.0, gain=1.0, at=0.0, send=0.2, late=0.0):
        """`x` from `beat` of `bar`, `at` -1 left to 1 right, `send` of it into the hall."""
        x = pan(x, at) * gain
        i = int(round((bar * self.beats + beat) * self.beat * SR + late * SR)) % self.n
        while x.shape[1] > 0:
            k = min(x.shape[1], self.n - i)
            self.dry[:, i:i + k] += x[:, :k]
            self.wet[:, i:i + k] += x[:, :k] * send
            x, i = x[:, k:], 0

    def mix(self, loud=0.17, hall_level=1.0):
        ir = hall(self.room, self.dark)
        ir = np.pad(ir, ((0, 0), (0, max(0, self.n - ir.shape[1]))))[:, :self.n]
        wet = np.fft.irfft(np.fft.rfft(self.wet) * np.fft.rfft(ir), self.n)
        return master(self.dry + wet * hall_level, loud, loop=True)


def master(x, loud=0.17, loop=False):
    """Even it out and bring it up to `loud` (RMS), rounding off what would clip."""
    x = x - np.mean(x, axis=1, keepdims=True)
    # the drums' lowest weight held back, so that the tune stands clear of it
    x = np.stack([c - 0.42 * low(c, 85, 1) for c in x])
    p = np.sqrt(np.mean(x ** 2, axis=0))
    w = np.hanning(int(0.25 * SR))
    w /= w.sum()
    ends = len(w)
    q = np.concatenate([p[-ends:], p, p[:ends]]) if loop else np.pad(p, ends)
    level = np.sqrt(signal.fftconvolve(q ** 2, w, "same")[ends:-ends].clip(1e-12))
    ref = np.sqrt(np.mean(p ** 2)) + 1e-9
    # what's over the middle comes down by a third of how far
    g = np.where(level > ref, (ref / level) ** 0.35, 1.0)
    x = x * g
    x *= loud / (np.sqrt(np.mean(x ** 2)) + 1e-9)
    over = np.abs(x) > 0.7
    return np.where(over, np.sign(x) * (0.7 + 0.28 * np.tanh((np.abs(x) - 0.7) / 0.28)), x)


def tail(x, secs=1.4, wet=0.25, dark=5200):
    """One sound (mono or two sides) with a room after it."""
    x = pan(x, 0) if x.ndim == 1 else x
    ir = hall(secs, dark)
    y = np.stack([signal.fftconvolve(x[i], ir[i]) for i in range(2)]) * wet
    y[:, :x.shape[1]] += x
    e = np.max(np.abs(y), axis=0)
    last = np.nonzero(e > np.max(e) * 0.004)[0][-1] + 1
    y = y[:, :last]
    return y * shape(y.shape[1], 0.0, 0.05)


def over(*parts):
    """Sounds laid over each other: (seconds in, gain, sound)."""
    n = max(int(at * SR) + p.shape[-1] for at, _, p in parts)
    stereo = any(p.ndim == 2 for _, _, p in parts)
    out = np.zeros((2, n)) if stereo else np.zeros(n)
    for at, g, p in parts:
        i = int(at * SR)
        out[..., i:i + p.shape[-1]] += g * (pan(p, 0) if stereo else p)
    return out


def loudness(x, top=0.9):
    """A sound at its full height."""
    return x * top / (np.max(np.abs(x)) + 1e-9)


def write(path, x, kbps):
    pcm = (np.clip(x if x.ndim == 2 else pan(x, 0), -1, 1) * 32767).astype("<i2").T.copy()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    ff = shutil.which("ffmpeg") or "C:/ffmpeg/bin/ffmpeg.exe"
    with tempfile.TemporaryDirectory() as d:
        w = os.path.join(d, "a.wav")
        with wave.open(w, "wb") as f:
            f.setnchannels(2)
            f.setsampwidth(2)
            f.setframerate(SR)
            f.writeframes(pcm.tobytes())
        subprocess.run([ff, "-y", "-loglevel", "error", "-i", w, "-map_metadata", "-1", "-fflags", "+bitexact", "-b:a", f"{kbps}k", path], check=True)


# ---- a voice, speaking no language anyone knows ----

SAID = {"ah": (730, 1090, 2440), "eh": (530, 1840, 2480), "ee": (270, 2290, 3010), "ih": (390, 1990, 2550), "oh": (570, 840, 2410), "oo": (300, 870, 2240), "uh": (640, 1190, 2390)}
OPENS = {"b": (.03, 200, 700, .5), "d": (.03, 1500, 3500, .5), "k": (.04, 1200, 2600, .7), "s": (.09, 4500, 9000, .45), "sh": (.09, 2000, 5000, .5), "t": (.03, 3000, 7000, .6), "h": (.06, 600, 2400, .3), "": None}


def speak(words, m, rate=5.0, size=1.0, whisper=0.0, lilt=2.0, drop=4.0, rough=0.0):
    """Syllables said one after another: words is "dah-koh_reh" (a consonant, then a vowel; - joins, _
    rests). m the pitch they sit at, size the head they come from (smaller is larger), lilt how far
    the pitch wanders and drop how far it falls by the end, in semitones."""
    items = []
    for word in words.split("_"):
        for syllable in word.split("-"):
            vowel = next(v for v in SAID if syllable.endswith(v))
            items.append((syllable[:-len(vowel)], vowel, (0.8 + 0.4 * rng.random()) / rate))
        items[-1] = (*items[-1][:2], items[-1][2] * 1.5)
        items.append((None, None, 0.55 / rate))
    items.pop()
    secs = sum(i[2] for i in items) + 0.12
    n = len(T(secs))
    marks, loud, pitch, hiss, t = [], [(0, 0)], [], np.zeros(n), 0.02
    for i, (c, v, d) in enumerate(items):
        if c is None:
            loud += [(t, 0), (t + d, 0)]
        else:
            marks += [(t + d * .35, v), (t + d * .75, v)]
            loud += [(t + .001, .12), (t + d * .3, 1), (t + d * .7, .85), (t + d, .1)]
            top = lilt * (rng.random() * 2 - 1) + (lilt if i == 0 else 0) - drop * t / secs
            pitch += [(t + d * .2, top + .6), (t + d * .8, top - .6)]
            if OPENS.get(c):
                w, lo, hi, g = OPENS[c]
                x = band(rng.standard_normal(len(T(w))), lo * size, min(hi * size, 16000)) * np.hanning(len(T(w))) * g
                at = max(0, int((t - w * .3) * SR))
                hiss[at:at + len(x)] += x[:n - at]
        t += d
    f = hz(m) * 2 ** (curve(pitch, n) / 12) * (1 + .012 * low(rng.standard_normal(n), 7, 1) * 20)
    src = saw(f, n)
    if rough:
        src = src + rough * saw(f * .5, n)
        src *= 1 + rough * .5 * np.sign(low(rng.standard_normal(n), 60))
    src = src * (1 - whisper) + rng.standard_normal(n) * (.04 + .5 * whisper)
    out = .25 * low(src, 420 * size) * (1 - whisper)
    for k, (g, q) in enumerate(((1, 5), (.7, 7), (.3, 8))):
        out += g * sweep(src, curve([(at, SAID[v][k] * size) for at, v in marks], n), q, 128)
    return (out * low(np.clip(curve(loud, n), 0, 1), 30, 1) + hiss) * .8


# ---- more to play, for the first five ----

@functools.lru_cache(2048)
def organ(m, secs, stops=((.5, .5), (1, 1), (2, .7), (3, .25), (4, .45), (6, .12), (8, .25)), breath=.03, release=.12):
    """Pipes: a rank to every (times the note, how loud), each a hair off the rest, wind in them all."""
    n = len(T(secs))
    out = np.zeros(n)
    f = hz(m)
    for k, (q, a) in enumerate(stops):
        if f * q > 9000:
            continue
        w = f * q * (1 + .0011 * ((k * 7) % 5 - 2))
        out += a * (sine(w, n, .13 * k) + .3 * sine(w * 2, n, .21 * k) + .12 * sine(w * 3, n, .05 * k))
    out += breath * band(rng.standard_normal(n), max(200, f), max(900, f * 5))
    out += .25 * band(rng.standard_normal(n), 900, 4000) * fall(n, .012)   # the pallets opening
    return out * shape(n, .022, release) * .16


@functools.lru_cache(2048)
def harpsichord(m, secs):
    """Plucked by a quill, near the end of the string; the jack falls back as the key's let go."""
    n = len(T(secs))
    x = pluck(m, secs, 1.0, .9972, .06) * .8 + .5 * np.pad(pluck(m + 12, max(.05, secs - .004), 1.0, .996, .08), (n - len(T(max(.05, secs - .004))), 0))
    x = low(high(x, 140), 3600, 1) + .16 * peak(x, 2900, 1.5) + .55 * sine(hz(m), n) * fall(n, .4) * shape(n, .002)
    return x * fall(n, .55) * shape(n, .0004, .02) * .7


def soprano(m, secs, vowel="ah", slide=None, attack=.09, release=.18, to=None):
    """One woman singing: straight at first, then the note begins to shake."""
    n = len(T(secs))
    t = np.arange(n) / SR
    f = np.full(n, hz(m))
    if slide is not None:
        k = np.clip(t / min(.16, secs / 3), 0, 1)
        k = k * k * (3 - 2 * k)
        f = hz(slide) ** (1 - k) * hz(m) ** k
    shake = np.clip((t - .22) / .4, 0, 1)
    f = f * (1 + .013 * shake * sine(5.7, n) + .003 * low(rng.standard_normal(n), 5, 1) * 20)
    x = sum(sine(f * q, n) * a for q, a in ((1, 1), (2, .5), (3, .34), (4, .22), (5, .13), (6, .08), (7, .05)) if hz(m) * q < 12000)

    def said(v):
        return .55 * low(x, 1100) + sum(a * .8 * peak(x, q, k * .6) for q, a, k in VOWELS[v]) + .35 * peak(x, 3000, 4)
    out = said(vowel)
    if to:
        k = np.clip(t / secs * 1.8 - .5, 0, 1)
        out = out * (1 - k) + said(to) * k
    out += .035 * band(rng.standard_normal(n), 1500, 6000)
    return out * (1 + .12 * shake * sine(5.7, n, .1)) * shape(n, attack, release) * .34


def tick(f=2300, body=.012):
    """A clock's escapement."""
    n = len(T(.09))
    x = sine(f, n) * fall(n, body) + .6 * sine(f * 2.7, n) * fall(n, body * .5) + band(rng.standard_normal(n), 1800, 9000) * fall(n, .003)
    return (x + .5 * np.pad(x, (int(.011 * SR), 0))[:n]) * shape(n, .0002, .02) * .5


def surf(secs, top=.55, dark=3800):
    """A sea: gathering, breaking at `top` of the way along, and running out in foam."""
    n = len(T(secs))
    k = np.arange(n) / n
    e = np.where(k < top, (k / top) ** 2.2, np.exp(-(k - top) / (1 - top) * 3.2))
    x = sweep(rng.standard_normal(n), 260 + dark * e, .8) + .9 * low(rng.standard_normal(n), 150) * e
    return (x * e + .35 * high(rng.standard_normal(n), 4200) * np.where(k > top, np.exp(-(k - top) / (1 - top) * 2.2), 0) * .5) * shape(n, .02, secs * .2) * .8


def bubbles(secs, per_second=14, lo=250, hi=1100):
    """Air coming up through something: each a note that rises as it goes."""
    out = np.zeros(len(T(secs)))
    for _ in range(max(1, int(secs * per_second))):
        d = .03 + .07 * rng.random()
        n = len(T(d))
        i = int(rng.random() * max(1, len(out) - n))
        f = lo * (hi / lo) ** rng.random()
        out[i:i + n] += (sine(f * (1 + 1.1 * np.arange(n) / n), n) * np.hanning(n) * (.3 + .7 * rng.random()))[:len(out) - i]
    return out * .6


def fire(secs, roar=1.0):
    """A furnace: its breath, and what it spits."""
    n = len(T(secs))
    w = 1 + .8 * low(rng.standard_normal(n), 7, 1) * 25
    return (low(rng.standard_normal(n), 420) * np.clip(w, .1, 3) * roar * .9 + crackle(secs, 34, .004) * .8 + .12 * band(rng.standard_normal(n), 700, 2600)) * .7


def chain(secs=.8, links=16):
    """Iron links running."""
    parts = [(secs * (i + .6 * rng.random()) / links, .25 + .5 * rng.random(), anvil(1500 + 1900 * rng.random(), .13)) for i in range(links)]
    return over(*parts)


def ringing(x, notes, q=30, wet=.8):
    """A sound heard inside something hollow that has notes of its own."""
    return x * (1 - wet * .5) + wet * sum(peak(x, hz(m), q) for m in notes) * 2.2


def backwards(x):
    return x[..., ::-1].copy()
