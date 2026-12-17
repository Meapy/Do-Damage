"""Draws the Woodland Labyrinth's last pictures in the game's own look, from Exalted Sanctum's.

    python tools/draw_woodland.py --from <exalted-sanctum>/client/Assets/StreamingAssets/Sheets

Most of its art (AGPL-3.0, as this repository) is in the Crawling Depths' sheets already
(tools/draw_crawling.py: the floors, walls, trees, monsters and shots). This adds what came from
other sheets, redrawn the same way (tools/draw_docks.py's redraw).

Writes, in client/src/kabam/rotmg/assets/custom/images: WoodlandObjects8x8.png (0 black, 1 and 2
the Swarm Tree's pink and green stars) and WoodlandTree32x32.png (0 the Swarm Tree). Their objects
are in xml/custom/WoodlandLabyrinth.xml. It needs Pillow.
"""
import argparse
import os

from PIL import Image

from draw_docks import IMAGES, redraw


def cell(sheet, index, size):
    cols = sheet.width // size
    x, y = index % cols * size, index // cols * size
    return sheet.crop((x, y, x + size, y + size))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--from", dest="src", required=True, help="Exalted Sanctum's client Sheets folder")
    a = ap.parse_args()
    shots = redraw(os.path.join(a.src, "exaltLofiProjsEmbed_.png"), 8, False)
    small = Image.new("RGBA", (128, 8), (0, 0, 0, 0))
    small.paste((0, 0, 0, 255), (0, 0, 8, 8))
    small.paste(cell(shots, 0xab, 8), (8, 0))
    small.paste(cell(shots, 0xac, 8), (16, 0))
    small.save(os.path.join(IMAGES, "WoodlandObjects8x8.png"))
    trees = redraw(os.path.join(a.src, "pirateCaveObjects32x32Embed_.png"), 32, False)
    cell(trees, 0x20, 32).save(os.path.join(IMAGES, "WoodlandTree32x32.png"))
    print("wrote WoodlandObjects8x8.png, WoodlandTree32x32.png")


if __name__ == "__main__":
    main()
