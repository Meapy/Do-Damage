"""Builds the Beachzone's map from Exalted Sanctum's island.

    python tools/build_beachzone.py --from <exalted-sanctum>/server/wServer/realm/worlds/beachzone.jm [--png <out.png>]

Exalted Sanctum (AGPL-3.0, as this repository) read the island off the original's layout picture,
square for square. This lays our party on it: the jetty players land on in the west, trails, the
volleyball court in the north, the tiki bar in the south, the cove's boards in the east and the
dance floor in the middle. What stands and fights there is BeachzoneWorld's; its numbers (the
floor, the court, the cove) are the same as here, and BeachzoneTests holds them together.

Writes source/Shared/resources/worlds/Dungeons/Beachzone.jm. Afterwards run
`python tools/make_elder.py` and `python tools/make_elder.py map ElderBeachZone "Elder Beach Zone.jm"`.
"""
import argparse
import base64
import json
import os
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "source", "Shared", "resources", "worlds", "Dungeons", "Beachzone.jm")
WATER = ("Tropical Water Deep", "Tropical Water Mid", "Tropical Water Surf")
FLOOR_X, FLOOR_Y, BLOCK = 48, 45, 4
COLOURS = ["Pink", "Blue", "Green", "Yellow"]
# every colour once in each row and column of blocks, so one is never far
BLOCKS = [[0, 1, 2, 3], [2, 3, 0, 1], [3, 2, 1, 0], [1, 0, 3, 2]]
COURT = (46, 27, 66, 35)        # left, top, right, bottom
BAR = (56, 73)                  # the counter's middle
SPAWN = (13, 68)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--from", dest="src", required=True, help="Exalted Sanctum's beachzone.jm")
    ap.add_argument("--png", help="also draw it (needs Pillow)")
    a = ap.parse_args()
    j = json.load(open(a.src, encoding="utf-8-sig"))
    w, h = j["width"], j["height"]
    raw = zlib.decompress(base64.b64decode(j["data"]))
    g, o, r = {}, {}, {}
    for i in range(w * h):
        e = j["dict"][raw[2 * i] << 8 | raw[2 * i + 1]]
        p = (i % w, i // w)
        g[p] = e["ground"]
        if e.get("objs"):
            o[p] = e["objs"][0]["id"]

    def lay(x, y, ground, thing=None):
        g[x, y] = ground
        o.pop((x, y), None)
        if thing:
            o[x, y] = thing

    # the old middle's patch goes, and nothing stands where he dances
    for y in range(38, 69):
        for x in range(41, 72):
            if g[x, y] == "Dark Sand" or (g[x, y] in ("Gold Sand", "Bridge Light") and 48 <= x <= 64 and 44 <= y <= 61):
                g[x, y] = "Yellow Grass"
            if (x - 55.5) ** 2 + (y - 52.5) ** 2 < 14.5 ** 2:
                o.pop((x, y), None)

    # trails of dark sand between the places, over the grass only
    def trail(x0, y0, x1, y1):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(n + 1):
            x, y = round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n)
            for dx in (0, 1):
                for dy in (0, 1):
                    if g[x + dx, y + dy] == "Yellow Grass":
                        lay(x + dx, y + dy, "Dark Sand")

    trail(30, 66, 49, 55)
    trail(55, 35, 55, 46)
    trail(55, 59, 55, 70)
    trail(62, 54, 76, 57)

    # the jetty
    for x in range(11, 30):
        for y in (67, 68, 69):
            lay(x, y, "Bridge Light")
    for y in range(66, 71):
        for x in (11, 12, 13, 14, 15):
            lay(x, y, "Bridge Light")
    for x, y in ((11, 66), (15, 66), (11, 70), (15, 70)):
        o[x, y] = "Party Torch Lit"
    for x in range(12, 15):
        for y in (67, 68, 69):
            r[x, y] = "Spawn"

    # the dance floor, in its wooden rim
    for y in range(FLOOR_Y - 1, FLOOR_Y + 17):
        for x in range(FLOOR_X - 1, FLOOR_X + 17):
            bx, by = (x - FLOOR_X) // BLOCK, (y - FLOOR_Y) // BLOCK
            lay(x, y, "Party Floor " + COLOURS[BLOCKS[by][bx]] if 0 <= bx < 4 and 0 <= by < 4 else "Party Floor Rim")
    for x, y in ((52, 41), (58, 41), (52, 64), (58, 64)):
        lay(x, y, g[x, y], "Party Speaker")

    # the volleyball court: lines round it and the net's down the middle
    x0, y0, x1, y1 = COURT
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            across, down = y in (y0, y1), x in (x0, (x0 + x1) // 2, x1)
            lay(x, y, "Beach Court Corner" if across and down else "Beach Court Line" if across else
                "Beach Court Side" if down else "Beach Court Sand")

    # the tiki bar: the counter, its stools, torches and speakers
    bx, by = BAR
    for x in range(bx - 5, bx + 6):
        lay(x, by, "Dark Sand", "Tiki Bar Drinks" if (x - bx) % 3 == 0 else "Tiki Bar Counter")
    for x in (bx - 4, bx - 2, bx + 2, bx + 4):
        lay(x, by - 1, "Dark Sand", "Tiki Bar Stool")
    for x in range(bx - 5, bx + 6):
        for y in (by + 1, by + 2):
            lay(x, y, "Bridge Light")
    for x in (bx - 7, bx + 7):
        lay(x, by, "Gold Sand", "Party Torch Lit")
        lay(x, by - 3, "Gold Sand", "Party Speaker")

    # the cove's boards, and a beach that's been played on
    for (x, y), thing in {(75, 48): "Surfboard Pink", (76, 52): "Surfboard Blue", (75, 63): "Surfboard Yellow", (77, 67): "Surfboard Pink",
                          (41, 31): "Beach Umbrella", (34, 35): "Beach Umbrella", (70, 33): "Surfboard Blue", (30, 53): "Beach Umbrella",
                          (31, 72): "Beach Umbrella", (43, 77): "Beach Umbrella", (68, 70): "Beach Umbrella", (72, 73): "Surfboard Yellow",
                          (36, 70): "Sandcastle", (72, 37): "Sandcastle", (29, 44): "Sandcastle", (46, 70): "Sandcastle", (80, 47): "Sandcastle"}.items():
        assert g[x, y] not in WATER, (x, y, g[x, y])
        o[x, y] = thing

    entries, index, out = [], {}, bytearray()
    for y in range(h):
        for x in range(w):
            e = {"ground": g[x, y]}
            if (x, y) in o:
                e["objs"] = [{"id": o[x, y]}]
            if (x, y) in r:
                e["regions"] = [{"id": r[x, y]}]
            key = json.dumps(e, sort_keys=True)
            if key not in index:
                index[key] = len(entries)
                entries.append(e)
            out += index[key].to_bytes(2, "big")
    with open(OUT, "w", encoding="utf-8", newline="") as f:
        json.dump({"data": base64.b64encode(zlib.compress(bytes(out), 9)).decode("ascii"), "dict": entries, "height": h, "width": w}, f,
                  separators=(",", ":"))
    print("wrote", OUT, "%dx%d" % (w, h), len(entries), "kinds of square,", len(o), "things")
    if a.png:
        from PIL import Image
        pal = {"Tropical Water Deep": (65, 180, 230), "Tropical Water Mid": (112, 214, 245), "Tropical Water Surf": (150, 240, 255),
               "Gold Sand": (247, 205, 112), "Yellow Grass": (136, 138, 29), "Dark Sand": (174, 140, 76), "Bridge Light": (219, 150, 56),
               "Party Floor Pink": (255, 95, 176), "Party Floor Blue": (58, 140, 240), "Party Floor Green": (78, 208, 74),
               "Party Floor Yellow": (255, 230, 70), "Party Floor Rim": (120, 80, 40)}
        im = Image.new("RGB", (w, h))
        for p, n in g.items():
            im.putpixel(p, (200, 20, 20) if p in o else (255, 255, 255) if p in r else pal.get(n, (240, 220, 180)))
        im.resize((w * 8, h * 8), Image.NEAREST).save(a.png)


if __name__ == "__main__":
    main()
