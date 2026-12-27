"""Clears up the old set skins that couldn't be made out at the size the game draws them: dark or
speckled, with no eyes. The characters are as they were; what's done to them:

    python tools/clear_set_skins.py [--preview <png>]

- each kind of colour (a robe, bone, a claw) goes to a few tones set well apart (`tones`), a lone
  pixel of another tone taking its neighbours' (`calm`);
- eyes are lit in the dark of the face, in every frame (`eyes`: a run of the original's own letters,
  as it reads across, and what it becomes: * an eye, # the dark round it);
- the Rosen Blade, whose frames hardly moved, is drawn anew (tools/great_skins/rose.py).

The originals are kept in tools/great_skins/set_skins.png, their dye masks beside them, a block a
skin in SKINS' order; this writes the skins' blocks in the client's playersSkins16.png and its mask.
Needs Pillow. `--preview` saves before and after side by side.
"""
import os
import sys

from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_druid as druid  # noqa: E402
from great_skins.rose import ROSEN  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
SHEET = os.path.join(os.path.dirname(HERE), "client", "src", "kabam", "rotmg", "assets", "prod", "objects", "playersSkins16")
KEPT = os.path.join(HERE, "great_skins", "set_skins")
W, H, CELL = 112, 48, 16


def hexes(text):
    return [tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) for c in text.split()]


class Clear:
    """`tones`: (the original's colours, the tones they go to, dark to light). `eyes`: (run, what it
    becomes) over `letters`, the original's colours by letter; looked for in each frame's rows down
    to `low`, the first match of each. `light`, `dark`: the eye's colour and what's round it."""

    def __init__(self, index, tones, letters="", eyes=(), light="ffffff", dark="0a0810", low=7, calm=True):
        self.index, self.eyes, self.low, self.calm = index, eyes, low, calm
        self.tones = [(hexes(a), hexes(b)) for a, b in tones]
        self.letters = {hexes(v)[0]: k for k, v in (p.split("=") for p in letters.split())}
        self.paint = {"*": hexes(light)[0], "#": hexes(dark)[0]}

    def block(self, was, was_mask):
        out, mask = was.copy(), was_mask.copy()
        level = {}
        for n, (colors, tones) in enumerate(self.tones):
            # by how light each is, between the darkest and the lightest of its kind
            light = {c: 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2] for c in colors}
            low, high = min(light.values()), max(light.values())
            for c, v in light.items():
                k = (v - low) / max(1, high - low)
                level[c] = (n, min(len(tones) - 1, int(k * len(tones))))
        for f in range(W // CELL):
            for r in range(3):
                at = {}
                for y in range(CELL):
                    for x in range(CELL):
                        c = was.getpixel((f * CELL + x, r * CELL + y))
                        if c[3] and c[:3] in level:
                            at[x, y] = level[c[:3]]
                new = dict(at)
                for (x, y), (n, k) in at.items():
                    near = [at[p][1] for p in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)) if p in at and at[p][0] == n]
                    if self.calm and len(near) >= 3 and k not in near:
                        new[x, y] = (n, max(set(near), key=lambda v: (near.count(v), -abs(v - k))))
                for (x, y), (n, k) in new.items():
                    out.putpixel((f * CELL + x, r * CELL + y), self.tones[n][1][k] + (255,))
        # facing right and down; frames 5 and 6 are one picture two cells wide
        for r in range(2):
            for f, wide in ((0, 1), (1, 1), (2, 1), (4, 1), (5, 2)):
                rows = ["".join(self.letters.get(was.getpixel((f * CELL + x, r * CELL + y))[:3], "?") if was.getpixel((f * CELL + x, r * CELL + y))[3]
                                else "." for x in range(CELL * wide)) for y in range(self.low + 1)]
                for run, to in self.eyes:
                    y = next((y for y, row in enumerate(rows) if run in row), None)
                    if y is None:
                        continue
                    x = rows[y].index(run)
                    for i, ch in enumerate(to):
                        if ch in self.paint:
                            place = (f * CELL + x + i, r * CELL + y)
                            out.putpixel(place, self.paint[ch] + (255,))
                            mask.putpixel(place, (0, 0, 0, 0))
        return out, mask


SKINS = [
    # the Twilight Archmage: a black robe with nothing to be seen in it; now dusk violet, green eyes
    Clear(5, [("261b23 120a13 120a12 251a21 160e17 2b1d26 44343e 241920 271b22 41313b 352730 22171f 130c14 10060e 50404a 150d16 3c2b36 3e2e38 170e17 "
               "3a2b34 382932 3d2e37 473741 4a3a44 0f050d 4d3d47 1f141b 24181f 33252e 11070f 251a20 21161e 1e131a 20161c 22171e 140c14 3f3039 150d15",
               "1a1230 2c1f4e 46337a 6a4fb0 947ad8"),
              ("a29472 beb792 dfdfb7", "a8966c d8cc9c fffbe0"), ("a58cad bfbed5 a984ab", "a088d0 dcd8f8"), ("8aff29", "9cff3c")],
          "q=0e050c m=41313b v=3e2e38", [("mqqm", "*##*"), ("vqqv", ".##.")], "9cff3c"),
    # the Lost Golem: brown on brown; now fired clay with embers for eyes
    Clear(14, [("2f160e 3e1c10 993b20 1e0903 89281a a54824 4a190e 28140e 7b341e 3e1c11 a44322 572618 894020 b5652c 602a1a b23c11 37190e 781413 351105 "
                "7f2b0f 762712 af411d 71301d 571b0f 512416 9b3018 98401f 963a1c 85341a 4f0f04 a64220 470707 560808 7a0901 af390e 962312",
                "3a1410 6e2a1a ac4a26 e07c3c ffb468"),
               ("e57e16 c65213 c36b30", "ff8a1e ffd23c")],
          "b=000000", [("bbbbb", "*##*#"), ("bbbb", "*##*"), ("bbb", "*#*")], "ffe04a"),
    # the Horrific Sorcerer: pinks of one lightness; its green eyes were its darkest pixels
    Clear(17, [("7a163b 360c1b a62e62 c32f86 190511 361e28", "3c0a26 7c1444 b8286c e4509e"),
               ("c4aeb5 a77b88 6d3d52 845664", "6e4460 b08aa2 f0dce6"), ("2e7311 54b81c 77f676", "5cff3a c8ffb0"), ("9ede09 d2ff61", "9cec14 e8ff8a")]),
    # the Parasitic Host: eyes in the hood, the flesh paler than the robe, the claws greener
    Clear(18, [("69280b b22b0d ef4d16 823417 3b0000 825248", "3a0808 82200e d23c12 ff7a34"), ("a96464 874a4a d18585 b54e42 ad8989", "9a4a5a d87c86 ffb4b0"),
               ("8a9373 9faa86 6a7353", "5a7a44 9cc46c"), ("f0c4bf f2e2da e9c8c8 efb6aa", "ffdcd2 fffaf2")],
          "h=8a9373 b=3b0000 l=9faa86", [("hblb", ".*#*")], "e4ff5a"),
    # the Ghost Archer: white speckle; its eyes lit all the time, not only as it shoots
    Clear(22, [("a0d7db 75a8bd ffffff", "6cb0dc b4e6f8 ffffff"), ("162e59 3a5378", "22407e 4a78b4"), ("0a1424", "0c1430"), ("2c58a8 213d6e", "f0ffff f0ffff")],
          "d=162e59 f=0a1424 g=2c58a8 h=213d6e", [("dfd", "*#*"), ("gfg", "*#*"), ("hfh", "*#*")], "5cf0ff"),
    # the Acidified Assassin: the hood's face hollow and dark, two acid eyes in it
    Clear(26, [("6ca127 adc718 f2f200", "4e9a28 a4dc20 f6ff4a"), ("216e0f", "14481a"), ("383a52 565f6b 15151f 5c8062", "1a1a2c 44486c 7c88a8")],
          "a=6ca127 d=216e0f", [("dadddad", "##*#*##"), ("daaddad", "#######"), ("dadddaa", "###*#*."), ("ddaddaa", "######.")], "f6ff4a", "10260e", calm=False),
    # the Crystal Kunoichi: her two violets one shade apart; now they are light and dark, her eyes lit
    Clear(28, [("584573", "5a4296"), ("636899", "8c9cea"), ("313040", "2a2444"), ("7cade6 bae9ff", "78c4ff d4f6ff"), ("ffbad5 e87dd1", "ff7ad2 ffc8ec")],
          "a=584573 b=636899 c=313040", [("accca", ".*#*."), ("acccac", ".*#*.."), ("abcca", "..#*."), ("accbb", ".#*..")], "ff9ce8", "1c1632", calm=False),
]
ROSEN_INDEX = 8


def main():
    sheet, mask = Image.open(SHEET + ".png").convert("RGBA"), Image.open(SHEET + "Mask.png").convert("RGBA")
    kept, kept_mask = Image.open(KEPT + ".png").convert("RGBA"), Image.open(KEPT + "_mask.png").convert("RGBA")
    preview = Image.new("RGBA", (W * 2 + 8, H * (len(SKINS) + 1)), (0, 0, 0, 0))
    for i, skin in enumerate(SKINS):
        box = (0, i * H, W, (i + 1) * H)
        was = kept.crop(box)
        new, new_mask = skin.block(was, kept_mask.crop(box))
        sheet.paste(new, (0, skin.index * H))
        mask.paste(new_mask, (0, skin.index * H))
        preview.paste(was, (0, i * H))
        preview.paste(new, (W + 8, i * H))
    sheet.paste(ROSEN.block(), (0, ROSEN_INDEX * H))
    mask.paste(ROSEN.mask(druid.mask_color), (0, ROSEN_INDEX * H))
    preview.paste(kept.crop((0, len(SKINS) * H, W, (len(SKINS) + 1) * H)), (0, len(SKINS) * H))
    preview.paste(ROSEN.block(), (W + 8, len(SKINS) * H))
    sheet.save(SHEET + ".png")
    mask.save(SHEET + "Mask.png")
    print(f"{len(SKINS) + 1} set skins")
    if "--preview" in sys.argv:
        scale = 5
        big = preview.resize((preview.width * scale, preview.height * scale), Image.NEAREST)
        out = Image.new("RGBA", big.size, (88, 104, 78, 255))
        out.paste((0, 0, 0, 255), (0, 0), big.getchannel("A").filter(ImageFilter.MaxFilter(3)))
        out.alpha_composite(big)
        out.save(sys.argv[sys.argv.index("--preview") + 1])


if __name__ == "__main__":
    main()
