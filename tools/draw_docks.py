"""Draws the Deadwater Docks' sheets in the game's own look, from Exalted Sanctum's.

    python tools/draw_docks.py --from <exalted-sanctum>/client/Assets/StreamingAssets/Sheets [--preview <png>]

Exalted Sanctum (AGPL-3.0, as this repository) remade the Docks with sheets of their own: the
floors, walls, furniture and shots (deadwaterDocksObjects8x8 and 16x16) and the crew
(deadwaterDocksChars8x8 and 16x16). This keeps every cell where it is, so their XML's indices hold,
and redraws each as ours are drawn: in each cell (or each character's row of frames, together)
every hue family's shades fall into at most three flat tones, a little brighter and more
saturated; near-black is our outline black; lone pixels take their neighbours' tone (no dithering).

Writes, in client/src/kabam/rotmg/assets/custom/images: DocksObjects8x8.png,
DocksObjects16x16.png, DocksChars8x8.png, DocksChars16x16.png. Their objects are in
xml/custom/DeadwaterDocks.xml. It needs Pillow.
"""
import argparse
import colorsys
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IMAGES = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "images")
# (theirs, ours, cell size, a character sheet: rows of frames restyled together)
SHEETS = [
    ("deadwaterDocksObjects8x8Embed_.png", "DocksObjects8x8.png", 8, False),
    ("deadwaterDocksObjects16x16Embed_.png", "DocksObjects16x16.png", 16, False),
    ("deadwaterDocksChars8x8Embed_.png", "DocksChars8x8.png", 8, True),
    ("deadwaterDocksChars16x16Embed_.png", "DocksChars16x16.png", 16, True),
]
BLACK = (20, 18, 28)
FAMILIES = (("orange", 15, 45), ("yellow", 45, 75), ("green", 75, 165), ("cyan", 165, 200),
            ("blue", 200, 250), ("violet", 250, 300), ("pink", 300, 345))
SATURATE = 1.18   # how much more saturated each tone is
LIGHTEN = 0.04    # and how much lighter


def family(c):
    h, l, s = colorsys.rgb_to_hls(c[0] / 255, c[1] / 255, c[2] / 255)
    if s < 0.14 or l < 0.05:
        return "grey"
    d = h * 360
    for name, lo, hi in FAMILIES:
        if lo <= d < hi:
            return name
    return "red"


def lightness(c):
    return colorsys.rgb_to_hls(c[0] / 255, c[1] / 255, c[2] / 255)[1]


def brighten(c):
    h, l, s = colorsys.rgb_to_hls(c[0] / 255, c[1] / 255, c[2] / 255)
    r, g, b = colorsys.hls_to_rgb(h, min(1.0, l + LIGHTEN * (1 - l)), min(1.0, s * SATURATE))
    return int(r * 255 + 0.5), int(g * 255 + 0.5), int(b * 255 + 0.5)


def restyle(frames):
    """Frames (RGBA images) redrawn together: each hue family's pixels split by lightness into up
    to three bands, each painted in its band's mean colour, brightened; near-black is BLACK."""
    pix = {}
    for i, im in enumerate(frames):
        src = im.load()
        for y in range(im.height):
            for x in range(im.width):
                c = src[x, y]
                if c[3] >= 128:
                    pix[i, x, y] = c[:3]
    groups = {}
    for k, c in pix.items():
        if lightness(c) < 0.08:
            continue
        groups.setdefault(family(c), []).append(k)
    tone = {}
    colours = {}
    for fam, keys in groups.items():
        ls = sorted({lightness(pix[k]) for k in keys})
        lo, hi = ls[0], ls[-1]
        bands = 1 if hi - lo < 0.06 else 2 if len(ls) < 3 or hi - lo < 0.16 else 3
        cuts = [lo + (hi - lo) * j / bands for j in range(1, bands)]
        sums = {}
        for k in keys:
            l = lightness(pix[k])
            b = sum(1 for c in cuts if l > c)
            tone[k] = (fam, b)
            s = sums.setdefault(b, [0, 0, 0, 0])
            for j in range(3):
                s[j] += pix[k][j]
            s[3] += 1
        for b, s in sums.items():
            colours[fam, b] = brighten(tuple(v / s[3] for v in s[:3]))
    out = []
    for i, im in enumerate(frames):
        o = Image.new("RGBA", im.size, (0, 0, 0, 0))
        dst = o.load()
        here = {(x, y): tone.get((i, x, y), ("black", 0)) for (j, x, y) in pix if j == i}
        fixed = dict(here)
        for (x, y), t in here.items():
            n = [here.get((x + dx, y + dy)) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
            if t[0] != "black" and all(v is not None and v[0] == t[0] for v in n):
                ts = {v for v in n}
                if len(ts) == 1 and t not in ts:
                    fixed[x, y] = ts.pop()
        for (x, y), t in fixed.items():
            dst[x, y] = (BLACK if t[0] == "black" else colours[t]) + (255,)
        out.append(o)
    return out


def redraw(path, size, chars):
    im = Image.open(path).convert("RGBA")
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    cols, rows = im.width // size, im.height // size
    for r in range(rows):
        cells = [im.crop((c * size, r * size, c * size + size, r * size + size)) for c in range(cols)]
        groups = [list(range(cols))] if chars else [[c] for c in range(cols)]
        for g in groups:
            live = [c for c in g if cells[c].getbbox()]
            if not live:
                continue
            for c, done in zip(live, restyle([cells[c] for c in live])):
                out.paste(done, (c * size, r * size))
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--from", dest="src", required=True, help="Exalted Sanctum's client Sheets folder")
    ap.add_argument("--preview", help="also write theirs beside ours, enlarged")
    a = ap.parse_args()
    shots = []
    for theirs, ours, size, chars in SHEETS:
        src = os.path.join(a.src, theirs)
        done = redraw(src, size, chars)
        done.save(os.path.join(IMAGES, ours))
        print("wrote", ours, done.size)
        shots.append((Image.open(src).convert("RGBA"), done))
    if a.preview:
        scale = 3
        w = max(t.width + o.width for t, o in shots) * scale + 8
        h = sum(max(t.height, o.height) for t, o in shots) * scale + 8 * len(shots)
        sheet = Image.new("RGBA", (w, h), (40, 40, 48, 255))
        y = 0
        for t, o in shots:
            sheet.paste(t.resize((t.width * scale, t.height * scale), Image.NEAREST), (0, y), t.resize((t.width * scale, t.height * scale), Image.NEAREST))
            big = o.resize((o.width * scale, o.height * scale), Image.NEAREST)
            sheet.paste(big, (t.width * scale + 8, y), big)
            y += max(t.height, o.height) * scale + 8
        sheet.save(a.preview)


if __name__ == "__main__":
    main()
