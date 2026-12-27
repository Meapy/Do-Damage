"""Draws the Forest Maze's two untiered items and their shots in the game's own look, from Exalted
Sanctum's (AGPL-3.0, as this repository).

    python tools/draw_forest_maze.py --from <exalted-sanctum>/client/Assets/StreamingAssets/Sheets

Writes client/src/kabam/rotmg/assets/custom/images/ForestMazeObjects8x8.png: 0 the Bramble Bow, 1
the Cocoon Quiver, 2 the bow's thorn, 3 the quiver's arrow, redrawn as tools/draw_docks.py does.
Their objects are in xml/custom/ForestMazeItems.xml. It needs Pillow.
"""
import argparse
import os

from PIL import Image

from draw_docks import IMAGES, restyle
from draw_woodland import cell


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--from", dest="src", required=True, help="Exalted Sanctum's client Sheets folder")
    a = ap.parse_args()
    items = Image.open(os.path.join(a.src, "exaltLofiObj2Embed_.png")).convert("RGBA")
    shots = Image.open(os.path.join(a.src, "lofiObjShinyEmbed_.png")).convert("RGBA")
    out = Image.new("RGBA", (128, 8), (0, 0, 0, 0))
    for i, (sheet, index) in enumerate(((items, 0x8e), (items, 0x9e), (shots, 345), (shots, 379))):
        out.paste(restyle([cell(sheet, index, 8)])[0], (i * 8, 0))
    out.save(os.path.join(IMAGES, "ForestMazeObjects8x8.png"))
    print("wrote ForestMazeObjects8x8.png")


if __name__ == "__main__":
    main()
