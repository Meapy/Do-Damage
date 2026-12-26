"""Tavrex, the Storm Warden: war drums and an amplifier turned up under a thunderhead. E minor, 140
to the minute: his drums alone, then the riff, brass over it; a blackout where only the heart of it
goes on and the air crackles; and the storm itself, with his tune on top."""
from synth import *  # noqa: F401,F403

E, B = 40, 47
RIFF = [(0, 40), (.5, 40), (1, 43), (1.5, 40), (1.75, 40), (2, 46), (2.5, 45), (3, 40), (3.5, 43)]
RIFF2 = [(0, 40), (.5, 40), (1, 43), (1.5, 40), (1.75, 40), (2, 47), (2.5, 46), (3, 45), (3.5, 43)]
CHORDS = [(40, 47, 52), (36, 43, 48), (38, 45, 50), (35, 42, 47), (40, 47, 52), (36, 43, 48), (33, 40, 45), (35, 42, 47)]
HIGH = [(64, 67, 71), (64, 67, 72), (62, 66, 69), (63, 66, 71), (64, 67, 71), (64, 67, 72), (64, 69, 72), (63, 66, 71)]
TUNE = [(0, 0, 1.5, 71), (0, 1.5, .5, 76), (0, 2, 1, 79), (0, 3, 1, 78), (1, 0, 2, 76), (1, 2, 1, 72), (1, 3, 1, 74),
        (2, 0, 1.5, 74), (2, 1.5, .5, 78), (2, 2, 2, 81), (3, 0, 1, 79), (3, 1, 1, 78), (3, 2, 2, 75),
        (4, 0, 1.5, 83), (4, 1.5, .5, 81), (4, 2, 1, 79), (4, 3, 1, 78), (5, 0, 2, 79), (5, 2, 2, 76),
        (6, 0, 1, 84), (6, 1, 1, 83), (6, 2, 1, 81), (6, 3, 1, 76), (7, 0, 2, 78), (7, 2, 2, 75)]


def music():
    seed(601)
    s = Song(140, 36, room=2.8, dark=4600)
    for bar in range(36):
        part = 0 if bar < 6 else 1 if bar < 14 else 2 if bar < 20 else 3
        k = (bar - 20) % 8 if part == 3 else bar % 4
        # his drums: the great one, the answer, and a run up to every fourth bar
        if part != 2:
            for b, z, g in ((0, 1.0, 1.0), (.75, .75, .5), (1.5, 1.0, .85), (2.5, .75, .6), (3, 1.0, .9)):
                s.put(taiko(z), bar, b, g * .8, -.1, .22)
            for b, g in ((1, .5), (1.25, .3), (2, .6), (2.25, .28), (3.5, .5), (3.75, .4)):
                s.put(taiko(.42), bar, b, g * .7, .45 if b < 2 else -.45, .25)
            if bar % 4 == 3:
                for i in range(8):
                    s.put(taiko(.55 - .03 * i), bar, 2 + i / 4, .3 + .06 * i, -.6 + .17 * i, .3)
        else:
            for b in (0, .45):
                s.put(taiko(1.0, .2), bar, b, .75 if b == 0 else .45, 0, .35)
            s.put(crackle(1.7, 26 + 14 * (bar - 14)), bar, 0, .4, -.7 if bar % 2 else .7, .5)
            for m in (40, 52, 58 if bar % 2 else 59):
                s.put(tremolo(m, s.beat * 4.1, 14, bright=900 + 260 * (bar - 14), attack=.3), bar, 0, .3, (m - 52) / 14, .4)
            s.put(anvil(1320, 1.2), bar, 2.5, .1, .5, .7)
        if part in (1, 3):
            # the riff, twice over, a side each
            if part == 1:
                for b, m in (RIFF2 if bar % 4 == 3 else RIFF):
                    for side in (-.85, .85):
                        s.put(guitar((m, m + 7) if b in (0, 2, 2.5) else (m,), s.beat * .52, b not in (0, 2, 2.5)), bar, b, .52, side, .06, .004 if side > 0 else 0)
            else:
                c = CHORDS[k]
                for i in range(16):
                    on = i in (0, 6, 12)
                    for side in (-.85, .85):
                        s.put(guitar(c if on else (c[0],), s.beat * (1.2 if on else .26), not on), bar, i / 4, .5 if on else .36, side, .06, .004 if side > 0 else 0)
            root = (E if part == 1 else CHORDS[k][0]) - 12
            for i in range(8):
                s.put(low(guitar((root + 12,), s.beat * .5, False, 3), 420), bar, i / 2, .75, 0, .02)
            for b in (0, 1.5, 2.5) if part == 1 else (0, 1, 2, 3):
                s.put(kick(), bar, b, .7, 0, .02)
            for b in (1, 3):
                s.put(snare(), bar, b, .55, .05, .3)
            for i in range(8 if part == 1 else 16):
                s.put(hat(.03), bar, i / (2 if part == 1 else 4), .16 if i % 2 else .24, .3, .05)
        if bar in (6, 10, 20, 24, 28, 32):
            s.put(crash(), bar, 0, .5, .25, .3)
        if part == 1 and bar >= 10:
            for b, l, c in ((0, .7, (52, 59, 64)), (2, .45, (58, 62, 70)), (2.5, .8, (57, 61, 69))):
                for m in c:
                    s.put(brass(m, s.beat * l, bite=1.1), bar, b, .28, .2, .35)
        if part == 3:
            for m in HIGH[k]:
                s.put(voices(m, s.beat * 4.2, "ah", 5), bar, 0, .2, (m - 68) / 8, .5)
            for m in CHORDS[k][1:]:
                s.put(brass(m + 12, s.beat * 3.9, 2, .5, .08), bar, 0, .14, -.3, .35)
            i8 = [HIGH[k][j % 3] + 12 * (j // 3 % 2) for j in (0, 1, 2, 3, 4, 3, 2, 1)]
            for i in range(16):
                s.put(bowed(i8[i % 8], s.beat * .24, 2, 4200, attack=.01, release=.04), bar, i / 4, .2, .55, .2)
        # the sky over it
        if bar in (0, 5, 13, 19, 27, 35):
            s.put(wide(lambda: thunder(3.4, .7 if bar in (5, 19) else .25)), bar, 2 if bar in (5, 13, 19) else 0, .42, 0, .3)
        if bar in (5, 19):
            s.put(swell(s.beat * 4), bar, 0, .5, 0, .2)
    for rnd in (0, 1):
        for b, beat, long, m in TUNE:
            bar = 20 + 8 * rnd + b
            s.put(brass(m - 12, long * s.beat * .97, 4, .85, .03), bar, beat, .58, -.15, .4)
            if rnd:
                s.put(brass(m, long * s.beat * .97, 2, 1.2, .02), bar, beat, .36, .25, .4)
                s.put(bowed(m, long * s.beat, 4, 5200, attack=.04), bar, beat, .26, -.5, .35)
    return s.mix(.165)


def sounds():
    seed(602)
    drum = [taiko(1.0), taiko(.7), taiko(.42)]
    return {
        "hit": tail(over((0, .8, anvil(520, .5)), (0, .5, taiko(.42))), .5, .12),
        "death": tail(over((0, 1, thunder(3.6)), (.0, .9, drum[0]), (.5, .8, drum[0]), (1.1, .6, drum[0]), (.1, .5, growl(33, 2.4, bend=((0, 1.15), (1, .55)))), (1.8, .4, anvil(210, 2.4))), 3, .3),
        # a phase of his: the drums call it
        "cue": tail(over((0, .9, drum[0]), (.16, .5, drum[1]), (.32, .6, drum[1]), (.48, 1, drum[0]), (.48, .5, wide(lambda: thunder(2.2, .5))), (.48, .4, brass(40, 1.2, 4, .9)), (.48, .3, brass(47, 1.2, 4, .9))), 2.2, .3),
        "bolt": tail(over((0, 1, wide(lambda: thunder(1.5, 1.2))), (0, .55, zap(.35, 3200, 70))), 1.6, .2),
        "charge": tail(over((0, .5, zap(.5, 500, 260)), (0, .6, crackle(.7, 240)), (.05, .5, bell(76, 1.0, 1.41, 3, .5)), (.05, .4, bell(83, 1.0, 1.41, 3, .5))), 1.4, .3),
        "overload": tail(over((0, .8, swell(.42, 7000)), (.4, 1.1, wide(lambda: thunder(3.0, 1.6))), (.4, .8, zap(.9, 4200, 45)), (.42, .9, drum[0]), (.52, .5, zap(.5, 2600, 60)), (.42, .4, anvil(330, 2.2))), 2.8, .3),
        "plant": tail(over((0, .9, drum[1]), (0, .6, anvil(440, 1.2)), (.06, .4, crackle(.6, 200))), 1, .2),
        "arc": tail(over((0, 1, zap(.3, 2600, 160)), (0, .5, crackle(.35, 500))), .8, .2),
    }
