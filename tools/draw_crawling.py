"""Draws the Crawling Depths' sheets in the game's own look, from Exalted Sanctum's.

    python tools/draw_crawling.py --from <exalted-sanctum>/client/Assets/StreamingAssets/Sheets [--preview <png>]

Exalted Sanctum (AGPL-3.0, as this repository) remade the Crawling Depths with sheets of their own:
the floors, walls, webs, eggs and shots (spiderDenObjects8x8 and 16x16) and the spiders
(spiderDenChars8x8 and 16x16). This keeps every cell where it is, so their XML's indices hold,
and redraws each as tools/draw_docks.py does the Docks': flat tones, a little brighter, our
outline black, no dithering.

Writes, in client/src/kabam/rotmg/assets/custom/images: CrawlingObjects8x8.png,
CrawlingObjects16x16.png, CrawlingChars8x8.png, CrawlingChars16x16.png. Their objects are in
xml/custom/CrawlingDepths.xml. It needs Pillow.
"""
import argparse
import os

from PIL import Image

from draw_docks import IMAGES, redraw

SHEETS = [
    ("spiderDenObjects8x8Embed_.png", "CrawlingObjects8x8.png", 8, False),
    ("spiderDenObjects16x16Embed_.png", "CrawlingObjects16x16.png", 16, False),
    ("spiderDenChars8x8Embed_.png", "CrawlingChars8x8.png", 8, True),
    ("spiderDenChars16x16Embed_.png", "CrawlingChars16x16.png", 16, True),
]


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
            theirs = t.resize((t.width * scale, t.height * scale), Image.NEAREST)
            sheet.paste(theirs, (0, y), theirs)
            big = o.resize((o.width * scale, o.height * scale), Image.NEAREST)
            sheet.paste(big, (t.width * scale + 8, y), big)
            y += max(t.height, o.height) * scale + 8
        sheet.save(a.preview)


if __name__ == "__main__":
    main()
