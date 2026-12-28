"""Who stands in Oryx's Sanctuary, Inferno and Elysium: whose pictures each is drawn from, and by what. The courts and
the Protectors are in court.py, the Mad Gods in mad_god.py, infernal.py and celestial.py, the Inferno's lesser horrors
in horde.py; each paints one pose of a figure by what each of its pixels is of.

GROUPS: the colours of each courtier's own picture, by material. ACTORS: an object's name -> its look and its
AltTextures'."""
import numpy as np
from PIL import Image
from scipy import ndimage

from . import celestial, court as people, horde, infernal, mad_god
from elder.drawn import lift
from elder.drawn.lift import CELL, CLEAR, finer, lum

GROUPS = {
    "Aristocrat": {"cloth": "84293e 490f37", "pale": "fcfcff b5b5ff", "gold": "e0b219 e06919", "black": "0a0000", "wood": "843e2d a57856"},
    "Noble": {"cloth": "422049 772657 681018", "pale": "f7e6e1 ccbdb9 ada09d ffffff f4f4f4", "horn": "a86f5c d1997a e9d0af", "wood": "563e2d", "gold": "e49341", "hand": "9e3321", "black": "000000"},
    "Deacon": {"cloth": "33227a 5846a0", "robe": "9085bc dbdbdb", "gold": "ffd149 e49341", "wood": "70533b a87c59 493627", "black": "000000"},
    "Cardinal": {"cloth": "1f1e2d 0b0b0f 232133", "mark": "ffffff", "wood": "70533b a87c59 493627", "black": "000000"},
    "Sergeant": {"armour": "84818e 55535b d8c9c5", "cloth": "7c0059 c60059", "horn": "a86f5c d1997a e9d0af", "gold": "ffd640 e6892b", "wood": "875c3a", "blade": "ffffff", "hand": "61558c 58497f 9086aa 8670c1", "black": "000000"},
    "Officer": {"armour": "c5e0f7 6791b8 416280", "cloth": "ff0000 890000", "horn": "a86f5c d1997a e9d0af", "gold": "ffd640 e6892b", "blade": "ffffff", "dark": "222233", "black": "000000"},
    "Major": {"armour": "6791b8 e5fffc", "cloth": "c40003 770001", "horn": "fff3c9 ce9f79 726357", "dark": "0b0b0f 222233"},
    "Cleric": {"cloth": "9e3321 84293e 681018", "staff": "c3cfe0", "gold": "ffd149 c78d22", "pale": "fff3c9 ce9f79", "black": "000000"},
}


def court(who, world):
    return lambda src, p: people.courtier(src, p, who, world, GROUPS[who])


def past(src, p):
    """An Oryx of before these worlds, as big as the one he became: his own colours, each patch of them rounded."""
    n = infernal.CELL
    big = np.array(finer(finer(src.crop((0, 0, 16, 16)))))
    a = np.zeros((n, n, 4), np.uint8)
    a[infernal.OY:infernal.OY + 64, infernal.OX:infernal.OX + 64] = big
    on = a[..., 3] > 0
    code = a[..., 0].astype(int) << 16 | a[..., 1].astype(int) << 8 | a[..., 2]
    h = np.zeros((n, n))
    for c in np.unique(code[on]):
        m = on & (code == c)
        h += np.sqrt(np.minimum(ndimage.distance_transform_edt(m), 5)) * m + lum((c >> 16, c >> 8 & 255, c & 255)) / 120 * m
    gy, gx = np.gradient(ndimage.gaussian_filter(h, .7))
    t = np.clip(gx * .55 + gy * .85, -.75, 1) * .55 + .3 * (on & ~np.roll(on, 1, 0)) - .25 * (on & ~np.roll(on, -1, 0))
    t = np.round(t * 6) / 6
    rgb_ = a[..., :3].astype(float)
    rgb_ = np.where(t[..., None] > 0, rgb_ + (255 - rgb_) * np.clip(t, 0, 1)[..., None] * .6 + 26 * np.clip(t, 0, 1)[..., None], rgb_ * (1 + np.clip(t, -1, 0)[..., None] * .8))
    a[..., :3] = np.where(on[..., None], np.clip(rgb_, 0, 255), 0).astype(np.uint8)
    im = Image.fromarray(a)
    red = [(x, y) for y in range(8) for x in range(16) if src.getpixel((x, y))[3] and src.getpixel((x, y))[0] > 130 and max(src.getpixel((x, y))[1:3]) < 70]
    if len(red) == 2:
        out = np.array(im)
        infernal.eyes_(out, sorted(red), sum(x for x, _ in red) / 2, p, ["#ffffff", "#ffd8c0", "#ff5c40", "#d81c1c", "#840c14", "#40060c"])
        im = Image.fromarray(out)
    return im


# name -> {0: its own look, k: its AltTexture k}, each (which way it faces when still, or how it's kept; source sheet;
# index; painter)
C3 = "oryxSanctuaryChars16x16"
ROW = {"Aristocrat": 5, "Noble": 6, "Deacon": 8, "Cardinal": 9, "Sergeant": 10, "Officer": 11, "Major": 12, "Cleric": 13}
IN_FOUR = {"Infernal Officer": "Officer", "Brimstone Major": "Major", "Cinder Cleric": "Cleric", "Doom Cardinal": "Cardinal"}
ACTORS = {}
for _w, _r in ROW.items():
    ACTORS["Oryx " + _w] = {0: ("right", C3, _r, court(_w, "O3"))}
    ACTORS["Ascended " + _w] = {0: ("right", C3, _r, court(_w, "O5"))}
for _n, _w in IN_FOUR.items():
    ACTORS[_n] = {0: ("right", C3, ROW[_w], court(_w, "O4"))}
ACTORS.update({
    "Infernal Minion of Oryx": {0: ("down", "chars16x16dEncounters2", 38, horde.minion), 1: ("right", "chars16x16rEncounters", 25, horde.minion)},
    "Infernal Assassin of Oryx": {0: ("right", "chars16x16rEncounters", 23, horde.assassin), 1: ("right", "chars16x16rEncounters", 24, horde.assassin)},
    "Oryx the Mad God 3": {0: ("god", "oryxSanctuaryChars32x32", 0, mad_god.oryx)},
    "Oryx the Mad God 4": {0: ("gods", "hashCellarOryx16x16", 0, infernal.paint)},
    "Oryx the Ascended God": {0: ("gods", "elysiumOryx16x16", 0, celestial.paint(False)), 1: ("gods", "elysiumOryx16x16", 1, celestial.paint(True)),
                              # his past selves, as he unravels
                              2: ("gods", "hashCellarOryx16x16", 0, infernal.paint), 3: ("god", "oryxSanctuaryChars32x32", 0, mad_god.oryx),
                              4: ("gods", "lofiChar16x16", 0x54, past), 5: ("gods", "chars16x16dEncounters2", 37, past)},
    "Knight of Doom": {0: ("right", "drRemote_draw_9772594", 0, horde.knight)},
    "Tree of Doom": {0: ("still", "drRemote_draw_220164173", 0, horde.tree)},
})


def row(source, sheet, index, painter):
    """An actor's seven cells. `source(sheet, index)`: a picture as it was before any of this."""
    im = source(sheet, index)
    if painter is mad_god.oryx:
        # his raised sword and his blow are a row of their own, two further down
        up, n = source(sheet, index + 2), mad_god.CELL
        out = Image.new("RGBA", (n * 7, n), CLEAR)
        for p, (strip, x, cell) in enumerate(((im, 0, 0), (im, 1, 1), (im, 2, 2), (up, 3, 4), (up, 4, 5))):
            out.paste(painter(strip.crop((x * 32, 0, x * 32 + 32, 32)), p), (cell * n, 0))
        return out
    if im.width < im.height * 7:                # a still picture: the same in every pose
        one = Image.new("RGBA", (im.height * 7, im.height), CLEAR)
        for k in range(6):
            one.paste(im.crop((0, 0, im.height, im.height)), (k * im.height, 0))
        im = one
    frames = [painter(q, p) for p, q in enumerate(lift.poses(im))]
    if frames[0].height != CELL:                # a god's, bigger: his blow runs over into the seventh cell
        n = frames[0].height
        out = Image.new("RGBA", (n * 7, n), CLEAR)
        for f, cell in zip(frames, (0, 1, 2, 4, 5)):
            out.paste(f.crop((0, 0, n * (2 if cell == 5 else 1), n)), (cell * n, 0))
        return out
    return lift.row(frames)
