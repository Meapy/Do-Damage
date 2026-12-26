"""Vaelith, the Crucible Sovereign: a coronation. E flat minor, 84 to the minute: a great organ, a choir,
and trumpets with her tune. Then she calls up the four who fell to bring you here, and each comes back in
their own music, played on hers: Ferrogrim's march, Nerissa's song, Pyrrhax's dragging five, Chronarch's
fugue; then all four at once; and at the last she sings it herself."""
import sound_chronarch
import sound_ferrogrim
import sound_nerissa
import sound_pyrrhax
from synth import *  # noqa: F401,F403

# the bass, and the chord over it
CHORDS = [(39, 58, 63, 66), (35, 59, 63, 66), (42, 58, 61, 66), (37, 56, 61, 65), (32, 59, 63, 68), (34, 58, 63, 66), (35, 59, 63, 66), (34, 58, 62, 65)]
TUNE = [(0, 0, 2, 75), (0, 2, 2, 78), (1, 0, 3, 83), (1, 3, 1, 82), (2, 0, 2, 82), (2, 2, 2, 78), (3, 0, 3, 80), (3, 3, 1, 77),
        (4, 0, 2, 80), (4, 2, 2, 83), (5, 0, 3, 82), (5, 3, 1, 78), (6, 0, 1.5, 78), (6, 1.5, .5, 77), (6, 2, 2, 75), (7, 0, 4, 74)]
# the same bones, sung: she takes her time getting to each note, and goes higher
ARIA = [(0, 0, 2, 75, "ah"), (0, 2, 1.5, 78, "ah"), (0, 3.5, .5, 80, "ah"), (1, 0, 3, 83, "ah"), (1, 3, .5, 82, "eh"), (1, 3.5, .5, 80, "eh"),
        (2, 0, 2, 82, "oh"), (2, 2, 1, 78, "oh"), (2, 3, 1, 85, "ah"), (3, 0, 3, 84, "ah"), (3, 3, 1, 80, "ah"),
        (4, 0, 1.5, 80, "eh"), (4, 1.5, .5, 82, "eh"), (4, 2, 2, 83, "ah"), (5, 0, 3, 87, "ah"), (5, 3, .5, 85, "ah"), (5, 3.5, .5, 83, "ah"),
        (6, 0, 1, 82, "oh"), (6, 1, 1, 80, "oh"), (6, 2, 1, 78, "oh"), (6, 3, 1, 77, "oh"), (7, 0, 4, 74, "ah")]
FULL = ((.5, .6), (1, 1), (2, .8), (3, .35), (4, .55), (6, .2), (8, .35), (12, .12))
SOFT = ((1, 1), (2, .4), (4, .12))


def iron(s, at, g):
    """Four bars of the march (D minor, up one)."""
    for bar, b, ln, m in sound_ferrogrim.TUNE:
        if bar < 4:
            s.put(brass(m + 1 - 12, ln * s.beat * .97, 4, 1.1, .03, .1), at + bar, b, .5 * g, -.35, .35)
            s.put(brass(m + 1, ln * s.beat * .97, 2, 1.0, .03, .1), at + bar, b, .22 * g, -.2, .35)
    for bar in range(4):
        for b, m in ((.75, 82), (1, 75), (2.25, 82), (3, 75), (3.5, 75)):
            s.put(sound_ferrogrim.hammer(m, 1.0), at + bar, b, .36 * g, .55 if m == 82 else -.55, .35)


def tide(s, at, g):
    """Eight bars of the siren (F sharp minor, down three), two in the time of one."""
    e = s.beat / 3
    for i, (bar, b, ln, m) in enumerate(sound_nerissa.TUNE):
        if bar < 8:
            s.put(soprano(m - 3, ln * e * 1.06, "oo" if i % 3 else "ah"), at + bar // 2, bar % 2 * 2 + b / 3, .5 * g, .35, .8)
    for bar in range(8):
        low_, *up = sound_nerissa.CHORDS[bar]
        for i, m in enumerate((low_ + 12, up[0], up[1], up[2], up[1], up[0])):
            s.put(sound_nerissa.harp(m - 3), at + bar // 2, bar % 2 * 2 + i / 3, .4 * g, .1 + .13 * i, .4)
    s.put(wide(lambda: surf(s.beat * 15, .5, 3600)), at, 0, .16 * g, 0, .2)


def forge(s, at, g):
    """Four bars of the five (A, up six), stretched over four of hers."""
    q = .8
    for bar, b, ln, m in sound_pyrrhax.TUNE:
        if bar < 4:
            s.put(brass(m - 6, ln * q * s.beat * .98, 4, 1.2, .03, .1), at + bar, b * q, .5 * g, -.3, .3)
            s.put(reed(m + 6, ln * q * s.beat, None, .04, .1, .35), at + bar, b * q, .34 * g, .35, .4)
    for bar in range(4):
        for b, a in sound_pyrrhax.BLOWS:
            s.put(taiko(.95), at + bar, b * q, .32 * a * g, .1, .2)
        for b, up in sound_pyrrhax.RIFF:
            s.put(guitar((39 + up,), s.beat * q * .46, b not in (0, 3), 9), at + bar, b * q, .5 * g, .45, .05)
        s.put(sound_pyrrhax.shout(51, .35), at + bar, 3 * q, .5 * g, -.2, .35)


def hours(s, at, g):
    """Four bars of the fugue (G minor, down four), the second hand half a beat behind."""
    for bar, notes in enumerate(sound_chronarch.SUBJECT[:4]):
        for i, (b, m) in enumerate(notes):
            end = notes[i + 1][0] if i + 1 < len(notes) else 16
            s.put(harpsichord(m - 4, (end - b) / 4 * s.beat * 1.5), at + bar, b / 4, .62 * g, .45, .2)
            s.put(harpsichord(m - 16, (end - b) / 4 * s.beat * 1.5), at + bar, b / 4 + .5, .46 * g, -.45, .2)
        for i in range(8):
            s.put(tick(2350 if i % 2 else 1750), at + bar, i / 2, .3 * g, .1, .2)
    s.put(bell(51, 5, 1.41, 2.4, 2.0), at, 0, .5 * g, 0, .6)


def music():
    seed(501)
    s = Song(84, 36, room=5.0, dark=5200)
    e = s.beat
    long = e * 4
    for bar in range(36):
        # 0 the coronation, 1 the four she calls up, 2 all of them, 3 the aria
        part = 0 if bar < 8 else 1 if bar < 24 else 2 if bar < 28 else 3
        k = (bar - 28) if part == 3 else bar % 8
        low_, *up = CHORDS[k]
        s.put(organ(low_, long * 1.0, ((1, 1), (2, .5), (.5, .5) if low_ > 34 else (3, .1))), bar, 0, (.75, .42, .8, .6)[part], 0, .4)
        for m in up:
            if part in (0, 2):
                for b in (0, 2) if k % 2 == 0 else (0, 1.5, 3):
                    d = (2, 2) if k % 2 == 0 else (1.5, 1.5, 1)
                    s.put(organ(m, e * d[(0, 2).index(b) if k % 2 == 0 else (0, 1.5, 3).index(b)] * .96, FULL), bar, b, .3, (m - 62) / 7, .5)
            else:
                s.put(organ(m, long * .99, SOFT), bar, 0, .22 if part == 1 else .3, (m - 62) / 7, .5)
        if part == 0:
            for m in up:
                s.put(voices(m, long * 1.03, "ah", 9, .2, .35), bar, 0, .17, -(m - 62) / 7, .6)
            s.put(timpani(low_ if low_ > 34 else low_ + 12, 2.0), bar, 0, .5, 0, .35)
            if bar % 2:
                for i in range(6):
                    s.put(timpani(34 if k == 7 else low_ + (0 if low_ > 34 else 12), .5), bar, 2.5 + i / 4, .14 + .05 * i, 0, .3)
        if part == 2:
            for i in range(16):
                s.put(taiko(.6), bar, i / 4, (.42, .15, .28, .2)[i % 4], .5 * (-1) ** i, .2)
            for b in (0, 1.5, 3):
                s.put(taiko(1.0), bar, b, .36, 0, .25)
            for m in up:
                s.put(tremolo(m + 12, long * 1.02, 15, players=5, bright=4600, attack=.15), bar, 0, .16, (m - 62) / 7, .4)
                s.put(voices(m, long * 1.03, "ah", 9, .05, .25), bar, 0, .2, -(m - 62) / 7, .5)
        if part == 3:
            for m in up:
                s.put(bowed(m, long * 1.04, 8, 2300 + 220 * k, attack=.35, release=.4), bar, 0, .2, (m - 62) / 7, .5)
                s.put(voices(m, long * 1.04, "oo" if k < 4 else "ah", 9, .3, .4), bar, 0, .13 + .02 * k, -(m - 62) / 6, .6)
            for i, m in enumerate((low_ + 12, up[0], up[1], up[2], up[0] + 12, up[2], up[1], up[0])):
                s.put(pluck(m, 2.2, .4, .998), bar, i / 2, .36, -.45 + .12 * i, .45)
            if k >= 4:
                s.put(timpani(low_ if low_ > 34 else low_ + 12, 2.0), bar, 0, .5, 0, .35)
                for i in range(16):
                    s.put(bowed(up[(0, 1, 2, 1)[i % 4]] + 12, e * .24, 5, 3600, attack=.01, release=.04), bar, i / 4, .11, .5, .3)
        if bar in (0, 24, 28):
            s.put(crash(3.6), bar, 0, .4 if bar != 28 else .22, .2, .5)
            s.put(bell(51, 6, 1.41, 2.2, 2.4), bar, 0, .4, 0, .6)
        if bar in (7, 23, 27):
            s.put(swell(long, 9000, 220), bar, 0, .36, 0, .4)
        if bar in (12, 16, 20):
            s.put(backwards(crash(1.6)), bar - 1, 4 - 1.6 / e, .3, 0, .4)
    for i, call in enumerate((iron, tide, forge, hours)):
        call(s, 8 + 4 * i, 1.0)
        call(s, 24, (.8, .8, .62, .62)[i])
    for bar, b, ln, m in TUNE:
        t = ln * e
        s.put(brass(m, t * .98, 3, 1.15, .025, .12), bar, b, .46, -.25, .45)
        s.put(brass(m - 12, t * .98, 4, .9, .03, .12), bar, b, .4, .25, .4)
        s.put(organ(m, t * .97, FULL), bar, b, .3, 0, .5)
        # it's still there under the four, a long way off
        for start in (8, 16):
            s.put(bowed(m - 12, t * 1.03, 7, 1500, .006, .15, .25), start + bar, b, .2, 0, .5)
        if bar >= 4:
            s.put(brass(m, t * .98, 3, 1.0, .03, .14), 28 + bar, b, .2, -.3, .5)
    was = None
    for bar, b, ln, m, v in ARIA:
        slide = was if was is not None and abs(was - m) > 1 else None
        was = m
        s.put(soprano(m, ln * e * 1.06, v, slide), 28 + bar, b, .64, 0, .75)
        if bar >= 4:
            s.put(soprano(m - 12, ln * e * 1.05, v), 28 + bar, b, .3, .5, .7)
    return s.mix(.165)


def sounds():
    seed(502)
    chord = lambda d, ms=(39, 51, 58, 63, 66, 70), st=FULL: over(*((0, .5, organ(m, d, st, release=.5)) for m in ms))   # noqa: E731
    glass = lambda d=.9: over((0, .8, high(noise(d), 3200) * fall(len(T(d)), d * .16)), *((.02 * i + .03 * rng.random(), .45, bell(m, 1.0, 3.5, 2, .4)) for i, m in enumerate((94, 90, 87, 97, 85, 82))))   # noqa: E731
    fly = lambda m, frm, d, v="ah", to=None: over((0, .8, soprano(m, d, v, frm, .05, d * .4, to)), (.02, .3, soprano(m - 12, d, v, frm - 12, .05, d * .4, to)))   # noqa: E731
    return {
        "hit": tail(over((0, .8, bell(75, .5, 2.0, 1.6, .16)), (0, .6, high(noise(.12), 2600) * fall(len(T(.12)), .02)), (0, .5, taiko(.42))), .6, .2),
        # the last chord comes apart, and she's the last of it to stop
        "death": tail(over((0, .8, glass(1.4)), (0, .9, chord(1.8)), (0, .9, taiko(1.0)), (1.7, .8, chord(1.2, (39, 51, 58, 63))), (2.8, .7, chord(1.6, (39, 51), SOFT)), (.4, .8, fly(87, 75, 1.6)), (1.9, .7, fly(82, 87, 1.4)), (3.2, .7, fly(75, 82, 3.0, "oh", "oo")), (4.4, .6, bell(51, 5, 1.41, 2.2, 2.4))), 4.4, .45),
        "cue": tail(over((0, 1, chord(1.6)), (0, .8, timpani(39, 2)), *((t, .6, over(*((0, .6, brass(m, d, 3, 1.15, .02, .1)) for m in ms))) for t, d, ms in ((0, .2, (63, 70, 75)), (.24, .1, (63, 70, 75)), (.36, .1, (63, 70, 75)), (.48, 1.1, (66, 75, 78)))), (.48, .6, crash(2.2))), 3.0, .36),
        # everything she built, let go
        "breaks": tail(over((0, .9, chord(2.2, (39, 40, 45, 51, 52, 58, 63, 64))), (0, 1, glass(1.6)), (0, 1.1, taiko(1.0)), (.35, .9, wide(lambda: thunder(3.4, .4))), *((.4 + .22 * i, .8 - .08 * i, taiko(.95 - .06 * i)) for i in range(7)), (.6, .6, fly(87, 90, 1.8))), 3.8, .36),
        # the mask cracks; what's behind it isn't her voice any more
        "unbound": tail(over((0, .9, glass(.8)), (.1, .8, over((0, .8, soprano(75, 2.4, "ah", 87, .1, .8)), (0, .8, drive(soprano(63, 2.4, "ah", 75, .1, .8) + .6 * soprano(57, 2.4, "eh", 75, .1, .8), 3)))), (.1, .7, chord(2.4, (34, 40, 46, 52))), (1.2, .7, backwards(crash(1.4))), (2.55, 1.2, taiko(1.0)), (2.55, .9, chord(1.6, (39, 45, 51, 57, 63)))), 3.4, .36),
        # a line of it, alone
        "aria": tail(over(*((t, .8, fly(m, frm, d, v)) for t, d, m, frm, v in ((0, .75, 75, 70, "ah"), (.7, .7, 78, 75, "ah"), (1.35, 1.2, 83, 78, "ah"), (2.5, .4, 82, 83, "eh"), (2.85, 2.2, 87, 82, "ah"))), *((2.85, .4, voices(m, 2.4, "ah", 9, .3, 1.2)) for m in (51, 58, 63, 66)), (2.85, .5, chord(2.0, (39, 51, 58, 63), SOFT)), (2.85, .7, timpani(39, 2))), 4.4, .5),
        "judgment": tail(over((0, .9, bell(87, 1.4, 2.0, 1.6, .5)), (0, .6, bell(94, 1.2, 2.0, 1.4, .4)), (0, .8, high(noise(.5), 1500) * fall(len(T(.5)), .07)), (0, .8, taiko(.7)), (0, .3, organ(75, .3, FULL))), 1.6, .28),
        "flame": tail(over((0, .9, wide(lambda: whoosh(2.4, 200, 2600))), (.1, .5, fire(2.2) * shape(len(T(2.2)), .8, 1.0)), (.3, .22, voices(63, 1.8, "ah", 6, .7, .8))), 1.6, .28),
    }
