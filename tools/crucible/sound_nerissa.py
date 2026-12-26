"""Nerissa, the Tidecaller: a siren's barcarolle. F sharp minor, six to the bar, rocking: she sings it
alone over a harp with the sea coming and going behind her; then the wind gets up and the strings take
her tune; then you're under it, where it's quiet and the light's a long way up; and then the whole sea
comes down with her voice on top."""
from synth import *  # noqa: F401,F403

# eight bars and eight more: the bass, and the chord over it
CHORDS = [(42, 61, 66, 69), (38, 62, 66, 69), (45, 61, 64, 69), (40, 59, 64, 68), (42, 61, 66, 69), (38, 62, 66, 69), (47, 59, 62, 66), (37, 61, 65, 68),
          (42, 61, 66, 69), (38, 62, 66, 69), (45, 61, 64, 69), (40, 59, 64, 68), (38, 62, 66, 69), (47, 59, 62, 66), (37, 61, 65, 68), (42, 61, 66, 69)]
TUNE = [(0, 0, 3, 73), (0, 3, 2, 78), (0, 5, 1, 80), (1, 0, 4, 81), (1, 4, 2, 78), (2, 0, 4, 76), (2, 4, 2, 73), (3, 0, 3, 71), (3, 3, 2, 68), (3, 5, 1, 71),
        (4, 0, 3, 73), (4, 3, 2, 78), (4, 5, 1, 80), (5, 0, 3, 81), (5, 3, 2, 83), (5, 5, 1, 81), (6, 0, 3, 78), (6, 3, 3, 74), (7, 0, 5, 77),
        (8, 0, 4, 85), (8, 4, 2, 81), (9, 0, 3, 83), (9, 3, 2, 81), (9, 5, 1, 78), (10, 0, 4, 81), (10, 4, 2, 76), (11, 0, 3, 80), (11, 3, 2, 76), (11, 5, 1, 71),
        (12, 0, 3, 78), (12, 3, 3, 81), (13, 0, 3, 83), (13, 3, 3, 78), (14, 0, 3, 80), (14, 3, 2, 77), (14, 5, 1, 73), (15, 0, 5, 78)]
SAYS = ("ah", "oh", "oo", "ah", "eh")


def harp(m, secs=2.0):
    return pluck(m, secs, .38, .9978)


def music():
    seed(201)
    s = Song(210, 56, beats=6, room=4.0, dark=5200)
    e = s.beat                     # a quaver
    long = e * 6
    for bar in range(56):
        # 0 she sings, 1 the wind gets up, 2 under the water, 3 the whole sea
        part = 0 if bar < 16 else 1 if bar < 32 else 2 if bar < 40 else 3
        k = (bar - 40) % 16 if part == 3 else bar % 16
        low_, *up = CHORDS[k]
        steps = (low_ + 12, up[0], up[1], up[2], up[1], up[0]) if bar % 2 == 0 else (low_ + 12, up[0], up[2], up[1] + 12, up[2], up[1])
        if part != 2:
            for i, m in enumerate(steps):
                s.put(harp(m), bar, i, (.62, .42, 0, .36)[part] * (1.15 if i % 3 == 0 else .85), -.45 + .18 * i, .35)
        else:
            # from below: the harp slow and far off, whales, air going up
            for i, m in enumerate((up[2] + 12, up[0] + 12)):
                s.put(bell(m, 3.2, 2.0, .7, 1.4), bar, 3 * i, .24, .5 if i else -.5, .9)
            s.put(voices(low_ + 12, long * 1.1, "oo", 6, .5, .7, to="oh"), bar, 0, .5, -.2, .7)
            s.put(low(bowed(low_ + 24, long * 1.05, 6, 700, attack=.5, release=.5), 600), bar, 0, .5, .2, .6)
            if bar % 2 == 0:
                s.put(wide(lambda: bubbles(long * 1.8, 11)), bar, 0, .22, 0, .5)
                w = low(soprano(54 + (bar // 2) % 3 * 2, long * 1.6, "oo", 61, .5, .9), 900)
                s.put(w, bar, 1, .55, -.6 if bar % 4 else .6, 1.0)
        # the sea, a wave to every four bars
        if bar % 4 == 2 and part != 2:
            s.put(wide(lambda: surf(long * 3.6, .5, 3200 + 900 * part)), bar, 0, (.16, .22, 0, .3)[part], 0, .15)
        s.put(bowed(low_, long * 1.02, 5, 800, attack=.12, release=.2), bar, 0, (.5, .5, .3, .55)[part], 0, .25)
        if part == 0 and bar >= 8:
            for m in up:
                s.put(bowed(m, long * 1.03, 6, 1700, attack=.35, release=.35), bar, 0, .2, (m - 65) / 7, .5)
        if part in (1, 3):
            for m in up:
                s.put(voices(m, long * 1.04, "ah" if part == 3 else "oo", 7, .12, .3), bar, 0, .17 + .05 * (part == 3), (m - 65) / 7, .5)
            # the wind in the rigging
            for i in range(12):
                m = up[(0, 1, 2, 1, 2, 1)[i % 6]] + (12 if part == 3 and i % 6 in (2, 4) else 0)
                s.put(bowed(m, e * .47, 5, 3400, attack=.008, release=.04), bar, i / 2, (.26 if i % 6 == 0 else .16) * (1.15 if part == 3 else .9), .5 if i % 2 else .3, .2)
            for b, g in ((0, .55), (3, .32)) if part == 1 else ((0, .7), (2, .25), (3, .5), (5, .28)):
                s.put(timpani(low_ if low_ > 38 else low_ + 12, 1.2), bar, b, g, -.1, .3)
            for b in ((0, 3) if part == 1 else (0, 3, 5)):
                s.put(bowed(low_ + 12, e * 1.4, 6, 1500, attack=.015, release=.1), bar, b, .32, -.4, .15)
        if part == 3:
            for b, d in ((0, 2.6), (3, 2.6)):
                for m in up:
                    s.put(brass(m - 12, e * d, 3, .85, .04, .15), bar, b, .17, (m - 65) / 8, .35)
            for i in range(6):
                s.put(ride(.35), bar, i, .1 if i % 3 else .18, .45, .15)
            s.put(taiko(.95), bar, 0, .45, 0, .25)
        if bar in (16, 24, 40, 48):
            s.put(crash(3.0), bar, 0, .4 if bar >= 40 else .22, .25, .5)
        if bar in (15, 39):
            s.put(swell(long, 8000, 250), bar, 0, .42 if bar == 39 else .2, 0, .3)
            for i in range(12):
                s.put(harp(CHORDS[k][1 + i % 3] + 12 * (i // 3 % 3), 1.6), bar, i / 2, .16 + .02 * i, -.7 + .12 * i, .5)
        if bar == 32:
            # and down
            s.put(wide(lambda: surf(long * 2.4, .16, 6000)), bar, 0, .5, 0, .4)
            s.put(low(taiko(1.0), 160), bar, 0, .8, 0, .5)
    was = None
    for i, (bar, b, ln, m) in enumerate(TUNE):
        t = ln * e
        slide = was if was is not None and abs(was - m) > 2 else None
        was = m
        # she sings it, holding on to each note till the next
        s.put(soprano(m, t * 1.06, SAYS[i % 5], slide), bar, b, .5, -.05, .8)
        s.put(bowed(m, t * 1.03, 7, 3200, .007, .07, .16), 16 + bar, b, .46, -.25, .4)
        s.put(bowed(m - 12, t * 1.03, 6, 2200, .007, .07, .16), 16 + bar, b, .34, .25, .35)
        if bar >= 8:
            s.put(soprano(m, t * 1.06, "ah", slide), 16 + bar, b, .5, .1, .8)
        s.put(soprano(m, t * 1.06, SAYS[i % 5], slide), 40 + bar, b, .72, 0, .6)
        s.put(soprano(m - 5 if m - 5 in (73, 76, 78, 69) else m - 12, t * 1.05, "ah"), 40 + bar, b, .34, .5, .6)
        s.put(bowed(m, t * 1.03, 8, 4600, .006, .05, .14), 40 + bar, b, .44, -.3, .35)
        s.put(brass(m - 12, t, 3, 1.0, .04, .12), 40 + bar, b, .4, .25, .35)
    return s.mix(.165)


def sounds():
    seed(202)
    splash = over((0, 1, high(noise(.5), 1200) * fall(len(T(.5)), .09)), (0, .8, low(noise(.4), 600) * fall(len(T(.4)), .06)), (.05, .6, bubbles(.5, 26, 400, 1700)))
    wave = over((0, .9, wide(lambda: surf(2.6, .32, 6000))), (.75, .7, low(taiko(1.0), 260)), (.8, .5, splash))
    run = lambda ms, d=.055: over(*((d * i, .5, harp(m, 1.4)) for i, m in enumerate(ms)))   # noqa: E731
    calls = lambda m, d, frm, v="ah": over((0, .8, soprano(m, d, v, frm, .06, .5)), (.02, .35, soprano(m - 12, d, v, frm - 12, .06, .5)))   # noqa: E731
    return {
        "hit": tail(over((0, .9, splash[:int(.3 * SR)] * shape(int(.3 * SR), 0, .1)), (0, .5, bell(78, .5, 2.0, 1.1, .2))), .5, .16),
        # her voice going out like a light, and the sea closing over it
        "death": tail(over((0, .9, soprano(85, 1.6, "ah", 78, .05, .5)), (1.3, .7, soprano(73, 2.6, "oh", 85, .2, 1.8, to="oo")), (.6, .9, wide(lambda: surf(3.8, .4, 5200))), (2.4, .5, bubbles(2.2, 16)), (0, .6, run((90, 85, 81, 78, 73, 69, 66, 61, 57, 54), .12))), 3.6, .42),
        "cue": tail(over((0, .6, run((54, 61, 66, 69, 73, 78, 81, 85))), (.4, .9, calls(85, 1.3, 78)), (.4, .5, wide(lambda: surf(1.8, .3)))), 2.8, .42),
        "maelstrom": tail(over((0, .9, wave), (0, .8, wide(lambda: whoosh(2.4, 120, 1500))), (.5, .8, calls(90, 2.0, 73)), *((.5, .4, voices(m, 2.0, "ah", 7, .15, .8)) for m in (54, 61, 65, 69)), (.75, .9, taiko(1.0)), (.8, .5, crash(2.4))), 3.2, .38),
        # the water goes out from under you
        "draw": tail(backwards(over((0, 1, wide(lambda: surf(1.6, .12, 2600))), (.1, .3, bubbles(1.3, 12)[None].repeat(2, 0)))), .9, .22),
        "wave": tail(wave, 1.8, .25),
        # round, and round
        "whirl": tail(np.stack([low(noise(3.2), 900) * (.45 + .55 * sine(.62, len(T(3.2)), p)) + .5 * band(noise(3.2), 500, 1800) * (.5 + .5 * sine(1.25, len(T(3.2)), p)) for p in (0, .5)]) * shape(len(T(3.2)), 1.0, 1.4), 1.4, .25),
        "flood": tail(over((0, 1, wide(lambda: surf(3.6, .55, 4600))), (0, .7, low(thunder(3.2, 0), 200)), (.2, .5, bubbles(2.8, 20)), (1.6, .7, taiko(1.0)), *((.6 + .1 * i, .4, voices(m, 2.4, "oo", 6, .8, .9, to="ah")) for i, m in enumerate((54, 61, 66, 69)))), 2.8, .34),
    }
