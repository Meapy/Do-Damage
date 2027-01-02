"""A generated dungeon's .jm: a sample of its random layout, for the wiki (which reads a dungeon's
monsters from its .jm) and for its world to fall back on. The game lays these dungeons out anew
each visit (source/Shared/terrain/LibraryLayout.cs, TombLayout.cs); this takes one layout their
tests dumped:

    set BSK_LAYOUT_DUMP=<folder>
    dotnet test source/Tests --filter "CursedLibraryTests|TombTests|ParasiteTests|MagicWoodsTests|MadLabTests|WoodlandLabyrinthTests|ForestMazeTests|LostHallsTests|CultistHideoutTests"
    python tools/layout_jm.py <folder>/library0.json "Cursed Library" [--png <out.png>]
    python tools/layout_jm.py <folder>/tomb0.json "Tomb of the Ancients"
    python tools/layout_jm.py <folder>/parasite0.json "Parasite Chambers"
    python tools/layout_jm.py <folder>/woods0.json "Magic Woods"
    python tools/layout_jm.py <folder>/lab0.json "Mad Lab"
    python tools/layout_jm.py <folder>/labyrinth0.json "Woodland Labyrinth"
    python tools/layout_jm.py <folder>/forest0.json "Forest Maze"
    python tools/layout_jm.py <folder>/halls0.json "Lost Halls"
    python tools/layout_jm.py <folder>/elderhalls0.json "Elder Lost Halls" --out "source/Shared/resources/worlds/Doomed/Elder Lost Halls.jm"
    python tools/layout_jm.py <folder>/hideout0.json "Cultist Hideout"
    python tools/layout_jm.py <folder>/elderhideout0.json "Elder Cultist Hideout" --out "source/Shared/resources/worlds/Doomed/Elder Cultist Hideout.jm"

What a layout places as monsters between squares (the Tomb's) goes in at the square it stands on.
"""
import argparse
import base64
import json
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DUNGEONS = ROOT / "source/Shared/resources/worlds/Dungeons"


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("layout")
    ap.add_argument("dungeon", help="the .jm's name in worlds/Dungeons")
    ap.add_argument("--png", help="also draw it (needs Pillow)")
    ap.add_argument("--out", help="write here instead")
    a = ap.parse_args()
    a.out = a.out or str(DUNGEONS / (a.dungeon + ".jm"))
    d = json.load(open(a.layout, encoding="utf-8"))
    w, h, cells = d["w"], d["h"], [list(c) for c in d["cells"]]
    for name, x, y in d.get("things", []):
        c = cells[int(y) * w + int(x)]
        if not c[1]:
            c[1] = name
    sx, sy = d["spawn"]
    used = [(x, y) for y in range(h) for x in range(w) if cells[y * w + x][0] or cells[y * w + x][1]]
    x0 = min(x for x, _ in used) - 4
    y0 = min(y for _, y in used) - 4
    x1 = max(x for x, _ in used) + 4
    y1 = max(y for _, y in used) + 4
    cw, ch = x1 - x0 + 1, y1 - y0 + 1
    entries, index, data = [], {}, bytearray()
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            g, o = cells[y * w + x] if 0 <= x < w and 0 <= y < h else (None, None)
            e = {}
            if g:
                e["ground"] = g
            if o:
                e["objs"] = [{"id": o}]
            if (x, y) == (sx, sy):
                e["regions"] = [{"id": "Spawn"}]
            key = json.dumps(e, sort_keys=True)
            if key not in index:
                index[key] = len(entries)
                entries.append(e)
            data += struct.pack(">H", index[key])
    jm = {"width": cw, "height": ch, "dict": entries, "data": base64.b64encode(zlib.compress(bytes(data), 9)).decode()}
    Path(a.out).write_text(json.dumps(jm), encoding="utf-8")
    print(f"{a.out}: {cw}x{ch}, {len(entries)} kinds of square")
    if a.png:
        from PIL import Image
        img = Image.new("RGB", (cw, ch))
        for y in range(ch):
            for x in range(cw):
                gx, gy = x + x0, y + y0
                g, o = cells[gy * w + gx] if 0 <= gx < w and 0 <= gy < h else (None, None)
                c = (0, 0, 0)
                if g:
                    c = (40, 40, 60) if g == "Space" else (120, 100, 80) if "Very Dark" in g else (150, 130, 100)
                if o:
                    c = (90, 50, 20) if ("Bookshelf" in o or "Wall" in o or "Pillar" in o) else (200, 200, 80)
                    if o in ("Library Switch Corrupted", "Active Sarcophagus", "Inactive Sarcophagus"):
                        c = (255, 0, 255)
                    elif o in ("Library Avalon the Archivist", "Tomb Boss Anchor"):
                        c = (255, 0, 0)
                    elif o in ("Portal of Cowardice", "Tomb Portal of Cowardice"):
                        c = (0, 255, 0)
                    elif o == "Library Corrupt Flame Wall":
                        c = (0, 200, 255)
                img.putpixel((x, y), c)
        img.resize((cw * 4, ch * 4), Image.NEAREST).save(a.png)


if __name__ == "__main__":
    main()
