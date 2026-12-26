"""Nocthul, the Unlit: a waltz on a music box that has stood in the dark too long, a piano gone out
of tune under it, a cello, and something breathing. D minor, 104 to the minute, in three. The tune comes
back upside down when he turns his canvas over, the ink rises under it, and at the last both play at
once: the tune and its reflection."""
from synth import *  # noqa: F401,F403

CH = [(38, 57, 62, 65), (37, 57, 61, 64), (36, 57, 62, 66), (35, 56, 62, 65), (34, 58, 62, 65), (33, 57, 60, 64), (31, 58, 62, 67), (33, 55, 61, 64)]
# bar of eight, beat, length, note
TUNE = [(0, 0, 2, 74), (0, 2, 1, 77), (1, 0, 1.5, 76), (1, 1.5, .5, 77), (1, 2, 1, 73), (2, 0, 2, 74), (2, 2, 1, 69), (3, 0, 3, 68),
        (4, 0, 2, 70), (4, 2, 1, 74), (5, 0, 1.5, 72), (5, 1.5, .5, 70), (5, 2, 1, 69), (6, 0, 1, 67), (6, 1, 1, 70), (6, 2, 1, 74), (7, 0, 2, 73), (7, 2, 1, 69)]
DEEP = [(0, 3, 50), (1, 3, 49), (2, 3, 48), (3, 3, 47), (4, 3, 46), (5, 3, 45), (6, 2, 43), (6.67, 1, 46), (7, 3, 45)]


STEPS = [12 * o + n for o in range(4, 9) for n in (2, 4, 5, 7, 9, 10, 13)]  # D minor, its leading note raised


def mirrored(m):
    """The tune turned over about its first note: as many steps down as it went up."""
    near = min(range(len(STEPS)), key=lambda i: abs(STEPS[i] - m))
    return STEPS[2 * STEPS.index(74) - near]


def music():
    seed(701)
    s = Song(104, 40, beats=3, room=4.2, dark=3600)
    b1 = s.beat
    for bar in range(40):
        k = bar % 8
        part = bar // 8                 # 0 the box alone, 1 the piano and cello, 2 turned over, 3 the ink rising, 4 both
        low_, *up = CH[k]
        rust = (rng.random() - .5) * 0.05
        # what's breathing
        if bar % 2 == 0:
            s.put(wide(lambda: band(noise(b1 * 5.6), 240, 900) * shape(len(T(b1 * 5.6)), b1 * 2.6, b1 * 2.8) * .5), bar, 0, .10 + .02 * part, 0, .5)
        s.put(low(bowed(low_, b1 * 3.2, 4, 500, attack=.5, release=.6), 300), bar, 0, .55, 0, .25)
        # the piano's left hand: one, and two and three behind it
        if part in (1, 3, 4):
            s.put(piano(low_, b1 * 2.6, .55, 9), bar, 0, .62, -.35, .3)
            for b in (1, 2):
                for m in up:
                    s.put(piano(m, b1 * .8, .32, 11), bar, b, .23, -.25, .35, .012 + rust * .2)
        elif part == 2:
            for i, m in enumerate((low_ + 12, *up)):
                s.put(piano(m, b1 * 3, .3, 14), bar, i * .5, .22, .3 - .2 * i, .6)
        # and a cello going down the stairs
        if part in (1, 3, 4):
            for at, long, m in DEEP:
                if int(at) == k:
                    s.put(bowed(m, long * b1 * 1.02, 1, 1700, .011, .1, .15), bar, (at % 1) * 3, .3, .3, .4)
        if part >= 2:
            for m in up:
                s.put(tremolo(m + (12 if part > 2 else 0), b1 * 3.1, 12, players=4, bright=1500 + 500 * part, attack=.3), bar, 0, .10 + .035 * (part - 2), (m - 62) / 7, .5)
        if part >= 3:
            for m in up[-2:]:
                s.put(voices(m + 12, b1 * 3.2, "oo", 5, .5, .6, .2, "ah" if part == 4 else None), bar, 0, .2, -(m - 63) / 5, .6)
            # a heart, or a brush put down wet
            for b, g in ((0, .8), (.42, .5)):
                s.put(taiko(.95, .1), bar, b, g * .62, 0, .15)
            for b in (1, 2):
                s.put(whoosh(.16, 900, 6500, False), bar, b - .16 / b1, .3, .5 if b == 1 else -.5, .3)
        if part == 4:
            for i in range(6):
                s.put(piano((*up, *(u + 12 for u in up))[(i * 2 + bar) % 6] + 12, b1 * .5, .45, 8), bar, i / 2, .2, .6 - .24 * i, .3)
            if k % 2 == 0:
                s.put(timpani(low_ + 12), bar, 0, .5, .1, .3)
        if bar in (15, 23, 31, 39):
            s.put(swell(b1 * 3, 5000, 200), bar, 0, .4, 0, .4)
        if bar in (24, 32):
            s.put(crash(3), bar, 0, .25, -.3, .6)
        if bar % 8 == 7:
            # the box runs down a little, and is wound
            for i in range(9):
                s.put(high(noise(.012), 2500) * fall(len(T(.012)), .004), bar, 2 + i / 9, .3, .3, .3)
    for part in range(5):
        for bar, beat, long, m in TUNE:
            late = (rng.random() - .5) * .024
            at = 8 * part + bar
            turned = mirrored(m)
            if part != 2:
                s.put(bell(m + 12, 1.8, 3.5, 1.5, .55), at, beat, .5 if part == 0 else .38, .2, .5, late)
                # the tooth that's bent
                if long >= 2:
                    s.put(bell(m + 12, 1.1, 3.52, 1.3, .3) * .5, at, beat + 1.5, .26, -.5, .7, late)
            if part in (2, 4):
                s.put(bell(turned + 12, 1.8, 3.5, 1.5, .55), at, beat + (0 if part == 2 else .5), .42, -.35, .6, late)
            if part >= 3:
                s.put(bowed(m, long * b1, 5, 3400, .008, .1, .2), at, beat, .34 if part == 3 else .42, -.15, .4)
            if part == 4:
                s.put(piano(m, long * b1, .8, 9), at, beat, .4, .1, .3)
                s.put(piano(m + 12, long * b1, .8, 9), at, beat, .32, .15, .3)
    return s.mix(.165)


def wet(secs, lo=180, hi=2400, blobs=40):
    """Something thick and wet: bubbles, each a note sliding up as it closes."""
    n = len(T(secs))
    out = np.zeros(n)
    for _ in range(blobs):
        d = .03 + .09 * rng.random()
        m = len(T(d))
        f = lo * (hi / lo) ** rng.random() * .5
        x = sine(f * np.linspace(1, 1.9, m), m) * np.hanning(m) * (.3 + rng.random())
        i = int(rng.random() ** 1.4 * max(1, n - m))
        out[i:i + m] += x[:n - i]
    return out * .45 + band(noise(secs), lo, hi) * shape(n, .02, secs * .8) * .18


def sounds():
    seed(702)
    knock = low(noise(.12), 900) * fall(len(T(.12)), .018)
    return {
        "hit": tail(over((0, .8, wet(.2, 160, 900, 8)), (0, .8, knock)), .4, .12),
        "death": tail(over((0, .8, wet(2.6, 90, 1400, 110)), (0, .7, voices(62, 2.6, "ah", 7, .02, 1.6, .5, "oo")), (0, .5, voices(68, 2.4, "ah", 5, .02, 1.6, .5, "oo")),
                           *((.25 * i, .5 - .04 * i, bell(98 - 2 * i - (i % 3), 1.4, 3.5, 1.6, .5)) for i in range(9)), (2.3, .8, piano(26, 2.6, .8, 14))), 3.4, .4),
        "cue": tail(over((0, .9, piano(26, 2.8, .9, 13)), (0, .7, piano(38, 2.8, .9, 13)), (0, .5, piano(44, 2.8, .8, 13)), (.05, .5, voices(61, 1.8, "oo", 6, .3, 1.0, .3, "ah")), (.0, .5, wet(1.2, 120, 900, 30)), (.25, .35, bell(97, 1.6)), (.5, .3, bell(92, 1.6))), 3, .35),
        "stroke": tail(over((0, 1.3, whoosh(.5, 220, 3600)), (.1, .8, wet(.55, 160, 1700, 24))), .9, .2),
        "blot": tail(over((0, .9, knock), (0, 1.1, wet(.5, 140, 1300, 30))), .8, .2),
        "unveiled": tail(over((0, .8, high(noise(1.6), 3500) * fall(len(T(1.6)), .3)), (0, .7, voices(74, 1.7, "ah", 7, .02, 1.0, .3)), (0, .6, voices(81, 1.7, "ah", 5, .02, 1.0, .3)), (0, .8, taiko(.9)),
                              *((.03 * i, .4, bell(m, 1.8, 3.5, 1.8, .7)) for i, m in enumerate((86, 90, 93, 98, 102, 105)))), 3, .4),
        "turn": tail(over((0, .9, whoosh(.7, 200, 5200, False)), (0, .6, bell(74, .7, 3.5)[::-1].copy()), (.0, .5, bell(81, .7, 3.5)[::-1].copy()), (.68, .9, piano(38, 1.8, .9, 12)), (.68, .6, bell(86, 1.8)), (.68, .6, taiko(.8))), 2.2, .3),
        "wiped": tail(over((0, 1, high(whoosh(.45, 700, 7000), 500)), (.25, .6, bell(93, 1.4)), (.33, .6, bell(98, 1.4)), (.41, .6, bell(101, 1.6))), 1.8, .35),
        "burnt": tail(over((0, 1, band(noise(1.3), 1800, 9000) * fall(len(T(1.3)), .4) * (1 + .6 * low(noise(1.3), 30) * 9)), (0, .7, voices(66, 1.3, "eh", 6, .02, .8, .5, "oo")), (0, .6, taiko(.7))), 1.8, .3),
        "spill": tail(over((0, 1, wet(1.5, 90, 1100, 90)), (0, .5, low(noise(1.5), 300) * shape(len(T(1.5)), .2, 1.1))), 1.2, .25),
    }
