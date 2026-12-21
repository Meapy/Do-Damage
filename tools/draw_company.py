"""Draws the Lantern Company, the NPC adventurers of the Nexus and Realm 2 (SETUP-LOCAL.md, "The
Lantern Company"), the lantern pet a new player gets from them, and writes their objects.

    python tools/draw_company.py [--preview <png>]

Eight figures, 8 by 8, seen from the side, the front and behind, walking and attacking, laid out as
the classes' own sprites are (tools/draw_king.py `figure`), but none of them a class sprite: each
wears the Company's teal scarf and carries a lit lantern in the free hand, so nobody takes them for
a player.

  Bram         a brown beard under an open steel helm, a broad sword
  Tilly        ginger hair in a tail, a leaf-green tunic, a bow
  Old Fenn     a tall blue hat bent at the tip, a long white beard, a staff with a warm stone
  Sister Oda   a white veil banded in rose, a white and rose habit, a short wand
  Pip          a brown hood too big for him, a patched coat, a dagger
  Dorrin       wild red hair and beard under a horned helm, bare arms, an axe
  Kestrel      black hair with a red feather, dark skin, a cloak of moss, a horn bow
  Morrow       a pale face in a plum hood, a skull on the staff

Outputs (generated, don't edit):
- Company8x8.png (the eight, 56 by 24 each) and CompanyLantern16x16.png (the pet) in the client's
  custom/images, registered for the Rust client by tools/gen_rs_manifest.py ("companyChars8x8",
  "companyLantern16x16");
- LanternCompany.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML): each adventurer, each again as a new player's own guide (class
  CompanyGuide, which has a panel), the lantern pet, and the gifts that can't be passed on.
Type codes 0xF200 on, fixed here: never renumber one (players own the pet and the gifts). Needs
Pillow. `--preview` also saves them enlarged beside three classes.
"""
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_bard as bard  # noqa: E402
import draw_druid as druid  # noqa: E402
import draw_king as king  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
IMAGES = os.path.join(ASSETS, "custom", "images")
OUT_CHARS = os.path.join(IMAGES, "Company8x8.png")
OUT_PET = os.path.join(IMAGES, "CompanyLantern16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "LanternCompany.xml"),
           os.path.join(ASSETS, "custom", "xmls", "LanternCompany.xml")]

ADVENTURER = 0xF200     # to 0xF207
GUIDE = 0xF208          # to 0xF20F
PET, PET_ITEM, RELIC, POTION = 0xF210, 0xF211, 0xF212, 0xF213

# the Company's own: the scarf, and the lantern's light over its brass foot
OWN = {"t": 0x2FD0C0, "T": 0x1C8C88, "y": 0xFFE88A, "Y": 0xC88A28}
# the lantern hangs under the free hand: at column 0 (7 seen from behind), its foot on the legs' row
LEGS = {"right": ["Yl...l..", "Y.lll..."], "down": ["Yl...l..", "Y.l.....", "Y...l..."],
        "up": ["..l...lY", ".....l.Y", "...l...Y"]}


def sword(blade="b", hilt="k", hand="s"):
    return king.scepter(head=blade, rod=blade, hand=hand, top=blade) if hilt == blade else {
        way: {pose: ([(x, y, hilt if ch == "w" else ch) for x, y, ch in v] if isinstance(v, list) else v)
              for pose, v in poses.items()}
        for way, poses in king.scepter(head=blade, rod="w", hand=hand, top=blade).items()}


def axe():
    """A long haft (w) with a broad head (b) that swings down in front of him."""
    return {
        "right": {
            "weapon": [(7, 0, "b"), (7, 1, "b"), (6, 0, "b"), (7, 2, "w"), (7, 3, "w"), (7, 4, "s"), (7, 5, "w")],
            "raise": [(5, 0, "b"), (6, 0, "b"), (6, 1, "b"), (7, 1, "w"), (7, 2, "w"), (7, 3, "s"), (7, 4, "w")],
            "strike": [(6, 4, "s"), (7, 4, "w"), (8, 4, "w"), (9, 4, "w"), (10, 3, "b"), (10, 4, "b"), (10, 5, "b"),
                       (11, 4, "b"), (11, 5, "b")],
            "hand": "s",
        },
        "down": {
            "weapon": [(7, 0, "b"), (7, 1, "b"), (6, 0, "b"), (7, 2, "w"), (7, 3, "w"), (7, 4, "s"), (7, 5, "w")],
            "raise": [(7, 0, "b"), (6, 0, "b"), (7, 1, "w"), (7, 2, "w"), (7, 3, "s"), (7, 4, "w")],
            "strike": [(7, 3, "w"), (7, 4, "s"), (6, 5, "w"), (5, 6, "w"), (4, 7, "b"), (3, 7, "b"), (4, 6, "b")],
            "hand": "s",
        },
        "up": {
            "weapon": [(0, 0, "b"), (0, 1, "b"), (1, 0, "b"), (0, 2, "w"), (0, 3, "w"), (0, 4, "s"), (0, 5, "w")],
            "raise": [(0, 0, "b"), (1, 0, "b"), (0, 1, "w"), (0, 2, "w"), (0, 3, "s"), (0, 4, "w")],
            "strike": [(1, 4, "w"), (1, 5, "s"), (1, 6, "w"), (0, 7, "b"), (1, 7, "b")],
            "hand": "s",
        },
    }


def bow(wood="w", tip="W"):
    b = bard.bow(wood=wood, tip=tip, arrow="a", head="A")
    for way in b:
        b[way]["hand"] = "s"
    return b


def figure(name, colors, right, down, up, weapon):
    return king.figure(name, None, dict(OWN, **colors), {}, right, down, up, weapon=weapon, legs=LEGS)


BRAM = figure(
    "Bram",
    {"h": 0xD4DAE4, "H": 0x8E98AA, "b": 0xE8EEF6, "k": 0xC08A30, "d": 0xA87850, "D": 0x7A5234,
     "a": 0xA4AEC0, "A": 0x6A748A, "l": 0x4A4E5E},
    ["..hhh...",
     ".Hhhhh..",
     ".Hsgsg..",
     ".Ddddd..",
     "AatttaA.",
     "s.aTa...",
     "yaaAaa.."],
    ["..hhh...",
     ".hhhhh..",
     ".sgsgs..",
     ".ddddd..",
     "AatttaA.",
     "s.aTa...",
     "yaaAaa.."],
    ["...hhh..",
     "..hhhhh.",
     "..HhhhH.",
     "..HHHHH.",
     ".AatttaA",
     "...aTa.s",
     "..aaTaay"],
    sword(),
)

TILLY = figure(
    "Tilly",
    {"h": 0xF08A32, "H": 0xB85A1C, "v": 0x5CB848, "V": 0x37822E, "k": 0x7A4A24, "l": 0x6A4426,
     "w": 0xA8703A, "W": 0x6E4420, "a": 0xE8E0C8, "A": 0xD0D8E0},
    ["..hhhh..",
     "Hhhhhh..",
     "Hhsgsg..",
     "H.ssss..",
     "vvtttvv.",
     "s.vTv...",
     "yvvVv..."],
    ["..hhh...",
     ".hhhhh..",
     ".hgsgh..",
     ".hsssh..",
     "vvtttvv.",
     "s.vTv...",
     "yvvVvv.."],
    ["...hhh..",
     "..hhhhh.",
     "..hhHhh.",
     "..hHHHh.",
     ".vvtHtvv",
     "...vHv.s",
     "..vvVvvy"],
    bow(),
)

FENN = figure(
    "Old Fenn",
    {"h": 0x4A68D8, "H": 0x2C3F96, "n": 0xF0D060, "d": 0xF6F6F6, "D": 0xC8C8D0, "r": 0x3C56BC, "R": 0x263780,
     "l": 0x3A2A20, "w": 0x8A5E34, "c": 0xFFB040},
    ["Hh.hh...",
     ".hhnhh..",
     "HhHhHhh.",
     ".dsgsg..",
     "rrdddrr.",
     "s.tdt...",
     "yrrdRr.."],
    ["...hhH..",
     "..hnhh..",
     "HhHhHhh.",
     ".dgsgd..",
     "rrdddrr.",
     "s.tdt...",
     "yrRdRr.."],
    ["..Hhh...",
     "..hhnhh.",
     ".HhHhHhh",
     "..ddddd.",
     ".rrtttrr",
     "...rTr.s",
     "..rRTRry"],
    king.scepter(head="c", rod="w", top="c"),
)

ODA = figure(
    "Sister Oda",
    {"h": 0xFFFFFF, "H": 0xD4D0DC, "p": 0xE07898, "P": 0xA84868, "r": 0xF6F2F4, "R": 0xCFC6D2,
     "l": 0x7A5A44, "w": 0xD8B050, "c": 0xFF90B0},
    ["..hhh...",
     ".hpppp..",
     "Hhsgsg..",
     "Hhssss..",
     "rrtttrr.",
     "s.pTp...",
     "yrrpRr.."],
    ["..hhh...",
     ".ppppp..",
     "hhgsghh.",
     "hhssshh.",
     "rrtttrr.",
     "s.pTp...",
     "yrRpRr.."],
    ["...hhh..",
     "..ppppp.",
     ".hhhhhhh",
     ".hhHhHhh",
     ".rrhhhrr",
     "...tTt.s",
     "..rrpRry"],
    king.scepter(head="w", rod="w", top="c"),
)

PIP = figure(
    "Pip",
    {"h": 0x9A6A3C, "H": 0x65421F, "c": 0x7C6A8E, "C": 0x54466A, "q": 0xD08A4A, "l": 0x3A2E2A,
     "b": 0xE4ECF4, "k": 0x8A5A24},
    ["........",
     ".HhhH...",
     "Hhhhhh..",
     ".HsgsgH.",
     "cctttcc.",
     "s.cTq...",
     "y.cCcc.."],
    ["........",
     "..hhh...",
     ".hhhhh..",
     "HhgsghH.",
     "cctttcc.",
     "s.cTc...",
     "y.qCcc.."],
    ["........",
     "...hhh..",
     "..hhhhh.",
     ".HhhHhhH",
     ".cctttcc",
     "...cTc.s",
     "..ccCq.y"],
    {
        "right": {
            "weapon": [(7, 3, "b"), (7, 4, "k"), (6, 5, "s")],
            "raise": [(7, 1, "b"), (7, 2, "b"), (7, 3, "s")],
            "strike": [(6, 4, "s"), (7, 4, "k"), (8, 4, "b"), (9, 4, "b"), (10, 4, "b")],
            "hand": "s",
        },
        "down": {
            "weapon": [(7, 5, "b"), (7, 4, "s"), (7, 6, "b")],
            "raise": [(7, 1, "b"), (7, 2, "b"), (7, 3, "s")],
            "strike": [(6, 5, "s"), (5, 6, "b"), (4, 7, "b")],
            "hand": "s",
        },
        "up": {
            "weapon": [(0, 5, "b"), (0, 4, "s"), (0, 6, "b")],
            "raise": [(0, 1, "b"), (0, 2, "b"), (0, 3, "s")],
            "strike": [(1, 3, "s"), (1, 2, "b"), (1, 1, "b")],
            "hand": "s",
        },
    },
)

DORRIN = figure(
    "Dorrin",
    {"h": 0xD8402A, "H": 0x9A2418, "o": 0xF4EAD0, "m": 0xB08040, "b": 0xD4DCE8, "w": 0x7A4E2A,
     "f": 0x8A5A34, "F": 0x5C3A20, "l": 0x4A3020},
    ["o.mmm.o.",
     "ommmmmo.",
     ".hsgsg..",
     ".hhhhh..",
     "sshthss.",
     "s.hTh...",
     "yffFff.."],
    ["o.mmm.o.",
     "ommmmmo.",
     ".hgsgh..",
     ".hhhhh..",
     "sshhhss.",
     "s.tht...",
     "yffFff.."],
    [".o.mmm.o",
     ".ommmmmo",
     "..hhhhh.",
     "..hHhHh.",
     ".sstttss",
     "...fTf.s",
     "..ffFffy"],
    axe(),
)

KESTREL = figure(
    "Kestrel",
    {"s": 0xB07848, "h": 0x2A2430, "H": 0x16121C, "f": 0xE03030, "v": 0x6A7A3C, "V": 0x465226, "k": 0xA08050,
     "l": 0x3E3222, "w": 0xE0D0A8, "W": 0xA08C60, "a": 0xE8E0C8, "A": 0xE03030},
    [".f.hh...",
     ".fhhhh..",
     ".hsgsg..",
     "Hh.sss..",
     "vvtttvv.",
     "s.kTk...",
     "yvvVv..."],
    [".f.hh...",
     ".fhhhh..",
     ".hgsgh..",
     ".hsssh..",
     "vvtttvv.",
     "s.kTk...",
     "yvvVvv.."],
    ["...hh.f.",
     "..hhhhf.",
     "..hhhhh.",
     "..hHhHh.",
     ".vvtttvv",
     "...vTv.s",
     "..vVvVvy"],
    bow(),
)

MORROW = figure(
    "Morrow",
    {"s": 0xF0E4D8, "h": 0x7A3E8E, "H": 0x4C2460, "r": 0x5C3070, "R": 0x3C1C4C, "m": 0xC85A70, "l": 0x2A1A30,
     "w": 0x5A4A3A, "c": 0xFFFFF0},
    ["..hhh...",
     ".hhhhh..",
     "Hhsgsg..",
     "HhsmmH..",
     "rrtttrr.",
     "s.rTr...",
     "yrrRrr.."],
    ["..hhh...",
     ".hhhhh..",
     "HhgsghH.",
     ".hsmsh..",
     "rrtttrr.",
     "s.rTr...",
     "yrRrRr.."],
    ["...hhh..",
     "..hhhhh.",
     ".HhhhhhH",
     "..hHhHh.",
     ".rrtttrr",
     "...rTr.s",
     "..rRrRry"],
    king.scepter(head="c", rod="w", top="c"),
)

COMPANY = [BRAM, TILLY, FENN, ODA, PIP, DORRIN, KESTREL, MORROW]

# --- the pet: a lantern that follows you ----------------------------------------------------------
# A little brass storm lantern with the Company's flame alight in it, teal, with two dark eyes, and
# the scarf's end tied to its ring. It bobs as it floats, and its flame leaps out as it strikes.

PET_COLORS = {
    "b": 0xF0C050, "B": 0xB8802C, "d": 0x70481C, "g": 0x24505C, "G": 0x183840,
    "f": 0x2FD0C0, "F": 0x1C9C98, "w": 0xD8FFF6, "e": 0x102028, "t": 0x2FD0C0, "T": 0x1C8C88,
}
PET_BODY = [
    "................",
    "......BBBB......",
    ".....B....B.....",
    ".....B....BtT...",
    "......bbbb.tT...",
    ".....bbbbBB.t...",
    "....dBBBBBBd....",
    "....b{0}B....",
    "....b{1}B....",
    "....b{2}B....",
    "....b{3}B....",
    "....b{4}B....",
    "....dBBBBBBd....",
    ".....bbbbBB.....",
    "......dddd......",
    "................",
]
FLAMES = [
    ["GgffgG", "gffffg", "fewewf".replace("w", "f"), "ffwwff", "gFffFg"],
    ["GgfggG", "ggfffg", "fefeff", "ffwwff", "gFffFg"],
    ["GggfgG", "gfffgg", "ffefef", "ffwwff", "gFffFg"],
]
FLARE = ["GfwwfG", "fwwwwf", "wewewf", "fwwwwf", "gFffFg"]


def pet_frame(flame, dy=0, extra=()):
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    rows = [r.format(*flame) if "{" in r else r for r in PET_BODY]
    for y, row in enumerate(rows):
        assert len(row) == 16, row
        for x, ch in enumerate(row):
            if ch != "." and 0 <= y + dy < 16:
                im.putpixel((x, y + dy), rgb(PET_COLORS[ch]))
    for x, y, ch in extra:
        if 0 <= x < 16 and 0 <= y < 16:
            im.putpixel((x, y), rgb(PET_COLORS[ch]))
    return im


def rgb(c):
    return (c >> 16, c >> 8 & 255, c & 255, 255)


def pet_strip():
    out = Image.new("RGBA", (112, 16), (0, 0, 0, 0))
    wind = pet_frame(FLAMES[1], 0)
    blow = pet_frame(FLARE, -1)
    # the flame leaping out ahead of it, over the frame's edge into the strike's second cell
    tongue = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for x, y, ch in [(12, 8, "f"), (13, 7, "f"), (13, 8, "w"), (13, 9, "F"), (14, 8, "w"), (14, 9, "f"), (15, 8, "f"), (15, 7, "F")]:
        blow.putpixel((x, y), rgb(PET_COLORS[ch]))
    for x, y, ch in [(0, 8, "w"), (1, 8, "f"), (1, 7, "f"), (0, 9, "f"), (2, 8, "f"), (3, 7, "F"), (4, 8, "F")]:
        tongue.putpixel((x, y), rgb(PET_COLORS[ch]))
    for i, f in enumerate([pet_frame(FLAMES[0]), pet_frame(FLAMES[1], -1), pet_frame(FLAMES[2], 1), pet_frame(FLAMES[0]),
                           wind, blow, tongue]):
        out.paste(f, (i * 16, 0))
    return out


# --- the objects ----------------------------------------------------------------------------------

def sub(parent, tag, text=None, **attributes):
    e = ET.SubElement(parent, tag, attributes)
    if text is not None:
        e.text = str(text)
    return e


def obj(root, code, name, display, cls):
    o = ET.SubElement(root, "Object", {"type": "0x%04X" % code, "id": name})
    sub(o, "DisplayId", display)
    sub(o, "Class", cls)
    return o


def texture(o, sheet, index, animated=True):
    at = sub(o, "AnimatedTexture" if animated else "Texture")
    sub(at, "File", sheet)
    sub(at, "Index", index)


def write_xml():
    root = ET.Element("Objects")
    for first, prefix, cls in ((ADVENTURER, "Company ", "GameObject"), (GUIDE, "Company Guide ", "CompanyGuide")):
        for i, fig in enumerate(COMPANY):
            o = obj(root, first + i, prefix + fig["name"], fig["name"], cls)
            texture(o, "companyChars8x8", i)
            sub(o, "Company")
            sub(o, "ShowName")
            sub(o, "NoMiniMap")
            sub(o, "Size", 100)

    # the pet, with the Lantern Wisp's numbers
    o = ET.SubElement(root, "Object", {"type": "0x%04X" % PET, "id": "Company Lantern"})
    sub(o, "DisplayId", "Your Lantern")
    sub(o, "Class", "Character")
    texture(o, "companyLantern16x16", 0)
    sub(o, "NoMiniMap")
    p = sub(o, "Projectile", id="0")
    for tag, v in (("ObjectId", "Fire Bullet"), ("Damage", 179), ("Speed", 100), ("LifetimeMS", 800), ("Wavy", None)):
        sub(p, tag, v)
    sub(o, "Size", 60)
    sub(o, "ShadowSize", 100)

    o = obj(root, PET_ITEM, "Company Lantern Generator", "Your Lantern", "Equipment")
    sub(o, "Item")
    texture(o, "companyLantern16x16", 0)
    for tag, v in (("SlotType", 10), ("Soulbound", None), ("Untradeable", None), ("Consumable", None),
                   ("Description", "Lit for you by the Lantern Company, when you became one of them. It can't be passed on."),
                   ("BagType", 6), ("Sound", "spell/light_heal")):
        sub(o, tag, v)
    sub(o, "Activate", "PermaPet", objectId="Company Lantern", cooldown="10", petDps="250", petSize="Medium",
        petEffects="Hits all enemies within 3 tiles of its target", petHp="23", petHpMs="3000", petMp="19", petMpMs="4000")
    sub(o, "InvUse")

    # Morrow's relic: a Necromantic Relic for the Limon of a new player's own Elder Sprite World
    o = obj(root, RELIC, "Morrow's Relic", "Morrow's Relic", "Equipment")
    sub(o, "Item")
    texture(o, "resurrection8x8", 0, animated=False)
    for tag, v in (("SlotType", 10), ("Ethereal", None),
                   ("Description", "Lent to you by Morrow of the Lantern Company. It raises Elder Limon, in the Elder Sprite World "
                    "Morrow opens for you, and nothing else. It can't be passed on."),
                   ("Soulbound", None), ("Untradeable", None), ("BagType", 9), ("Sound", "use_potion"), ("Consumable", None)):
        sub(o, tag, v)
    sub(o, "Activate", "Resurrect", radius="3")
    sub(o, "InvUse")

    o = obj(root, POTION, "Dorrin's Potion of Max Defense", "Dorrin's Potion of Max Defense", "Equipment")
    return root, o


def finish_potion(o):
    """The gift copies the Potion of Max Defense as it is in the game's data, so it stays the same
    potion when that changes (rerun this)."""
    src = os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "DoomedRealms.xml")
    for e in ET.parse(src).getroot().iter("Object"):
        if e.get("id") == "Potion of Max Defense":
            break
    else:
        sys.exit("no Potion of Max Defense in DoomedRealms.xml")
    for child in e:
        if child.tag in ("DisplayId", "Class", "Description", "FeedPower", "Soulbound"):
            continue
        o.append(child)
    sub(o, "Soulbound")
    sub(o, "Untradeable")
    sub(o, "Description", "A present from Dorrin of the Lantern Company: raises your defense to its maximum. With it there "
        "already, it puts ten defense potions in your storage. It can't be passed on.")


def main():
    sheet = Image.new("RGBA", (56, 24 * len(COMPANY)), (0, 0, 0, 0))
    for i, fig in enumerate(COMPANY):
        sheet.paste(druid.paint(fig), (0, i * 24))
    sheet.save(OUT_CHARS)
    pet = pet_strip()
    pet.save(OUT_PET)
    root, potion = write_xml()
    finish_potion(potion)
    ET.indent(root, "\t")
    text = ("<!-- Generated by tools/draw_company.py, don't edit: the Lantern Company, their guides, and the gifts they give new players -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"{len(COMPANY)} adventurers, {len(root)} objects")
    if "--preview" in sys.argv:
        preview(sheet, pet, sys.argv[sys.argv.index("--preview") + 1])


def preview(sheet, pet, path, scale=10):
    """Three classes, then the eight, three rows each with the frames side by side, two columns of
    figures; the pet under them."""
    players = Image.open(king.PLAYERS).convert("RGBA")
    blocks = [players.crop((0, k * 24, 56, k * 24 + 24)) for k in (0, 1, 4, 6)] + [sheet.crop((0, i * 24, 56, i * 24 + 24)) for i in range(len(COMPANY))]
    cols = 4
    w, h = 60, 28
    rows = (len(blocks) + cols - 1) // cols
    out = Image.new("RGBA", (w * cols, h * rows + 20), (92, 122, 74, 255))
    for i, b in enumerate(blocks):
        out.alpha_composite(b, (i % cols * w + 2, i // cols * h + 2))
    out.alpha_composite(pet, (2, h * rows + 2))
    out.resize((out.width * scale // 2, out.height * scale // 2), Image.NEAREST).save(path)


if __name__ == "__main__":
    main()
