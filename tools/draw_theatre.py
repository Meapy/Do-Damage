"""Cuts the Puppet Master's Theatre's two new puppets out of Exalted Sanctum's sheet.

    python tools/draw_theatre.py --from <exalted-sanctum>/client/Assets/StreamingAssets/Sheets

Exalted Sanctum (AGPL-3.0, as this repository) added a Summoner Puppet and a Druid Puppet (and its
beast form) to the Theatre, drawn as our other puppets are (chars8x8rEncounters), so they are taken
as they are: from exaltChars8x8rEncountersEmbed_.png, whose cells are 8x8 with a square of space
right and below (9 apart), rows 161 (Summoner), 217 (Druid) and 218 (its beast form), each a row of
seven frames.

Writes client/src/kabam/rotmg/assets/custom/images/TheatreChars8x8.png (56x24: row 0 the Summoner
Puppet, row 1 the Druid Puppet, row 2 its beast). Their objects are in xml/custom/PuppetTheatre.xml.
It needs Pillow.
"""
import argparse
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "images", "TheatreChars8x8.png")
ROWS = [161, 217, 218]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--from", dest="src", required=True, help="Exalted Sanctum's Sheets folder")
    a = ap.parse_args()
    sheet = Image.open(os.path.join(a.src, "exaltChars8x8rEncountersEmbed_.png")).convert("RGBA")
    out = Image.new("RGBA", (56, 8 * len(ROWS)), (0, 0, 0, 0))
    for r, row in enumerate(ROWS):
        for f in range(7):
            out.paste(sheet.crop((f * 9, row * 9, f * 9 + 8, row * 9 + 8)), (f * 8, r * 8))
    out.save(OUT)
    print("wrote", OUT)


if __name__ == "__main__":
    main()
