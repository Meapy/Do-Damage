"""Draws the NPCs of the Nexus: the Tinkerer (quests), the Chronicler (daily rewards and
achievements), the Market Broker (the Marketplace), the Herald (the server's week) and the
Warcaller (community goals) and the Pen Keeper (pet upgrades), two frames each.

    python tools/draw_quest_npcs.py [--preview <png>]

Writes `QuestNpcs16x16.png` (client/src/kabam/rotmg/assets/custom/images), 16 by 16 pixels a
cell: cells 0-1 the Tinkerer, 2-3 the Chronicler, 4-5 the Market Broker, 6-7 the Herald, 8-9 the
Warcaller, 10-11 the Pen Keeper (the pet pen by the Arena court), 12-13 the Wayfarer (the Realm Pass),
14 the Key & Pet Storage (a cabinet in the vault's court, one frame). The objects (`The Tinkerer`, `The Chronicler`, `Market Broker`, `The Herald`,
`The Warcaller`, CustomObjects.xml) animate between their two. At Size 100 a 16-pixel cell draws at
the same pixel size as the 8-pixel characters, so they stand a head taller than players. The art
is drawn here rather than in an editor so it can be changed and redrawn; it needs Pillow.
"""
import os
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "images", "QuestNpcs16x16.png")
CELL = 16

# the website's palette where it fits: violets, ember and gold
PALETTE = {
    "o": (20, 14, 30),       # outline
    "k": (236, 190, 146),    # skin
    "K": (198, 142, 104),    # skin in shade
    "e": (40, 26, 40),       # eyes
    "w": (236, 232, 246),    # beard, hair
    "W": (178, 170, 200),    # beard in shade
    "h": (122, 78, 44),      # leather
    "H": (164, 110, 62),     # leather, lit
    "j": (82, 52, 32),       # leather in shade
    "g": (222, 168, 52),     # gold
    "G": (255, 222, 120),    # gold, lit
    "d": (148, 96, 22),      # gold in shade
    "l": (110, 214, 255),    # goggle lens
    "L": (220, 248, 255),    # glint
    "c": (255, 122, 61),     # ember coat
    "C": (196, 78, 34),      # ember in shade
    "s": (242, 230, 196),    # parchment
    "S": (204, 184, 140),    # parchment in shade
    "r": (204, 44, 58),      # wax seal
    "v": (92, 70, 140),      # violet robe
    "V": (60, 44, 96),       # violet in shade
    "u": (128, 104, 186),    # violet, lit
    "p": (255, 246, 214),    # glowing page
    "y": (255, 214, 90),     # glow
    "f": (46, 38, 66),       # boots
    "n": (214, 222, 240),    # steel, lit
    "m": (150, 160, 186),    # steel
    "M": (92, 100, 128),     # steel in shade
    "t": (232, 196, 106),    # straw
    "T": (184, 146, 72),     # straw in shade
    "q": (88, 146, 76),      # green vest
    "Q": (58, 100, 54),      # green in shade
    "b": (64, 104, 168),     # travelling cloak, frost blue
    "B": (40, 64, 118),      # cloak in shade
    "i": (140, 192, 236),    # cloak, lit
    "a": (255, 250, 210),    # lantern, blazing
}

# The Tinkerer: a gnome tinker in a leather cap with brass goggles, an ember coat and a leather
# apron, holding up the day's quest scroll. Frame 2: the goggles glint and the scroll lifts.
TINKERER = [
    [
        "................",
        "......oooo......",
        "....ooHHHHoo....",
        "...oHHhhhhhho...",
        "..oogGlgogGlgo..",
        "..ohdgggggggdho.",
        ".ohhhhhhhhhhhhho",
        "..ookkkkkkkkoo..",
        "...okekkkkekko..",
        "...oKkkwwkkKo...",
        "..owwwwwwwwwwo..",
        ".oCcowwwwwwocCos",
        ".oCcchwWWwhccoSs",
        ".oKoohhhhhhhooSo",
        "..ooChhhghhCoo..",
        "...ofoo..oofo...",
    ],
    [
        "................",
        "......oooo......",
        "....ooHHHHoo....",
        "...oHHhhhhhho...",
        "..oogLlgogLlgo..",
        "..ohdgggggggdho.",
        ".ohhhhhhhhhhhhho",
        "..ookkkkkkkkoo.s",
        "...okekkkkekkoSs",
        "...oKkkwwkkKoSro",
        "..owwwwwwwwwwKo.",
        ".oCcowwwwwwocco.",
        ".oCcchwWWwhccCo.",
        ".oKoohhhhhhhoo..",
        "..ooChhhghhCo...",
        "...ofoo..oofo...",
    ],
]

# The Chronicler: a hooded scholar in violet robes edged with gold, reading from a great glowing
# book of deeds. Frame 2: the glow brightens and a spark rises from the page.
CHRONICLER = [
    [
        "......oooo......",
        ".....ovvvvo.....",
        "....ovuuvvVo....",
        "...ovuoooovVo...",
        "...ovokkkkoVo...",
        "...ovoekkeoVo...",
        "...ovokkkkoVo...",
        "..ovvgwwwwgvVo..",
        "..ovgvwwwwvgVo..",
        ".ovvgvvwwvvgvVo.",
        ".odGGGGGdGGGGGdo",
        ".odpSSpSdpSpSSdo",
        ".odpSpSSdpSSpSdo",
        "..oddddddddddoo.",
        "...ovvVvvVvvVo..",
        "...ooffoooffoo..",
    ],
    [
        "......oooo....y.",
        ".....ovvvvo.....",
        "....ovuuvvVo..y.",
        "...ovuoooovVo...",
        "...ovokkkkoVoy..",
        "...ovoekkeoVo...",
        "...ovokkkkoVo...",
        "..ovvgwwwwgvVo..",
        "..ovgvwwwwvgVo..",
        ".ovvgvvwwvvgvVo.",
        "yodGGGGGdGGGGGdo",
        ".odySSpSdpSySSdo",
        ".odpSySSdySSpSdo",
        "..oddddddddddoo.",
        "...ovvVvvVvvVo..",
        "...ooffoooffoo..",
    ],
]

# The Market Broker: a merchant in a broad ember hat with a gold band, a grand moustache and a
# violet coat with gold buttons, holding up a gold coin. Frame 2: the coin glints.
BROKER = [
    [
        "................",
        ".....oooooo.....",
        "....occcccco....",
        "....occCCcco....",
        "...ogggggggggo..",
        ".occcccccccccco.",
        "...okkkkkkkko...",
        "...okekkkkeko...",
        "...oKkwwwwkKo...",
        "....oKkkkkKo....",
        "..ovvgvvvvgvvo..",
        ".ovuvvgvvgvvuvkG",
        ".ovVvvgvvgvvVvo.",
        "..ovVvhhhhvVvo..",
        "...ovVvvvvVvo...",
        "...offo..offo...",
    ],
    [
        "................",
        ".....oooooo.....",
        "....occcccco....",
        "....occCCcco....",
        "...ogggggggggo..",
        ".occcccccccccco.",
        "...okkkkkkkko...",
        "...okekkkkeko...",
        "...oKkwwwwkKo...",
        "....oKkkkkKo..y.",
        "..ovvgvvvvgvvo.y",
        ".ovuvvgvvgvvuvky",
        ".ovVvvgvvgvvVvoy",
        "..ovVvhhhhvVvo..",
        "...ovVvvvvVvo...",
        "...offo..offo...",
    ],
]

# The Herald: a crier in a violet cap with a red plume and a gold-trimmed ember tabard, a long
# gold horn at his lips with the realm's violet banner hanging from it, who keeps the week's
# tally. Frame 2: he blows, the bell flares and the call rings out.
HERALD = [
    [
        "................",
        ".....oooooo..o..",
        "....ovvuuvvoorr.",
        "....ovuuvvvVrro.",
        "...ooVVVVVVVVo..",
        ".....okkkkko....",
        ".....okekeko....",
        ".....okkkkgGGGGo",
        ".....oKkkKoddGGo",
        "....occggccovvVo",
        "...occgcgggcvuVo",
        "..oCcgcrrcgcvvVo",
        "..oCcgcrrcgcvuVo",
        "...oCcgggcCogdgo",
        "....ovVVVVvo....",
        "....offo.offo...",
    ],
    [
        "................",
        ".....oooooo..o..",
        "....ovvuuvvoorr.",
        "....ovuuvvvVrro.",
        "...ooVVVVVVVVo..",
        ".....okkkkko..y.",
        ".....okekeko...y",
        ".....okKkKgGGGGG",
        ".....oKkkKoddGGG",
        "....occggccovvVo",
        "...occgcgggcvuVo",
        "..oCcgcrrcgcvvVo",
        "..oCcgcrrcgcvuVo",
        "...oCcgggcCogdgo",
        "....ovVVVVvo...y",
        "....offo.offo.y.",
    ],
]


# The Warcaller: a knight in a plumed steel helm and an ember surcoat, who holds up the realm's
# violet war banner with its gold star, rallying everyone to the week's goals. Frame 2: the banner
# streams out in the wind and the star flares.
WARCALLER = [
    [
        ".G.......rr.....",
        ".gooo...orro....",
        ".gvvvo.onnnmo...",
        ".gvGvoonnmmmMo..",
        ".gGyGoonmmmmMo..",
        ".gvGvoomyoyomMo.",
        ".gvvvoomMmmmMMo.",
        ".gvovo.occgcco..",
        ".g..oommcgggcmmo",
        ".gkkomcgrrgcmMo.",
        ".gkoomccrrccmMo.",
        ".g...occggccCo..",
        ".g...oCccccCCo..",
        ".g....oCCCCCo...",
        ".g....oMMoMMo...",
        ".o....offoffo...",
    ],
    [
        ".G......rr.....y",
        ".gooo..orro.....",
        ".gvvvo.onnnmo...",
        ".gvyvoonnmmmMo..",
        ".gyyyoonmmmmMo.y",
        ".gvyvoomyoyomMo.",
        ".gvvvoomMmmmMMo.",
        ".gvovo.occgcco..",
        ".g..oommcgggcmmo",
        ".gkkomcgrrgcmMo.",
        ".gkoomccrrccmMo.",
        ".g...occggccCo..",
        ".g...oCccccCCo..",
        ".g....oCCCCCo...",
        ".g....oMMoMMo...",
        ".o....offoffo...",
    ],
]


# The Pen Keeper: a beastkeeper in a red-banded straw hat, a green vest over his shirt and leather
# breeches, leaning on a shepherd's crook by the pet pen. Frame 2: he blinks, smiling, and a chick
# hops onto his hat brim.
PEN_KEEPER = [
    [
        "................",
        ".....oooooo..hh.",
        ".....ottttTo.h.h",
        "...oottrrttToo.h",
        "..otttttttttTToh",
        "....okkkkkKo...h",
        "....okekekKo...h",
        "....okkkKkKo...h",
        "...oqqkkkkqqo..h",
        "..oqqHqqqqHqqokh",
        "..oQqHqgqqHqQokh",
        "..okQhhhhhhQoo.h",
        "...oQqqqqqqQo..h",
        "....oHHjHHjo...h",
        "....ojjojjjo...h",
        "....offoffo....o",
    ],
    [
        "................",
        ".....oooooo..hh.",
        ".yy..ottttTo.h.h",
        ".yGoottrrttToo.h",
        "..otttttttttTToh",
        "....okkkkkKo...h",
        "....okKkKkKo...h",
        "....okkkKkKo...h",
        "...oqqkkkkqqo..h",
        "..oqqHqqqqHqqokh",
        "..oQqHqgqqHqQokh",
        "..okQhhhhhhQoo.h",
        "...oQqqqqqqQo..h",
        "....oHHjHHjo...h",
        "....ojjojjjo...h",
        "....offoffo....o",
    ],
]


# The Wayfarer (the Realm Pass): a traveller in a wide-brimmed hat and a frost-blue cloak with a
# gold clasp and a map tucked in it, a lantern of the season's light hung from his staff.
# Frame 2: the lantern blazes and his cloak stirs.
WAYFARER = [
    [
        "....oooooo......",
        "...ohhhhhho..ooo",
        "...ohHHHHho..oyo",
        ".oohhgggghhoooGo",
        "ohhhhhhhhhhhooyo",
        "...okekkekko..j.",
        "...oKkkkkkKo..j.",
        "..obbbgGbbbo..j.",
        ".obiibbbbbbboKj.",
        ".obibbbbbbbBo.j.",
        ".obibbbsbbbBo.j.",
        ".obbbbbbbbbBo.j.",
        ".oBbbbbbbbBBo.j.",
        "..oBbbbbbbBo..j.",
        "...ofo..ofo...j.",
        "...off..off...o.",
    ],
    [
        "....oooooo......",
        "...ohhhhhho..ooo",
        "...ohHHHHho..oao",
        ".oohhgggghhoooyo",
        "ohhhhhhhhhhhooao",
        "...okekkekko..j.",
        "...oKkkkkkKo..j.",
        "..obbbgGbbbo..j.",
        ".obiibbbbbbboKj.",
        ".obibbbbbbbBo.j.",
        ".obibbbsbbbBo.j.",
        ".obbbbbbbbbBBoj.",
        ".oBbbbbbbbbBBoj.",
        "..oBbbbbbbBBo.j.",
        "...ofo..ofo...j.",
        "...off..off...o.",
    ],
]

# The Key & Pet Storage: a cabinet with keys hung on its upper shelf and a paw on its lower door.
KEY_PETS = [
    [
        "..oooooooooooo..",
        ".oHHHHHHHHHHHHo.",
        ".ohhhhhhhhhhhho.",
        "ojjjjjjjjjjjjjjo",
        "ohfGGGfnnnfcccho",
        "ohfGfGfnfnfcfcho",
        "ohfgggfmmmfCCCho",
        "ohffgfffmfffCfho",
        "ohffggffmmffCCho",
        "oHHHHHHHHHHHHHHo",
        "ohfffwfwwfwfffho",
        "ohffffffffffffho",
        "ohffffwwwwffffho",
        "ohfffwwwwwwfffho",
        "ojjjjjjjjjjjjjjo",
        ".oo..........oo.",
    ],
]


def cell(rows):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    assert len(rows) == CELL, len(rows)
    for y, row in enumerate(rows):
        assert len(row) == CELL, (y, row)
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), PALETTE[ch] + (255,))
    return img


def main():
    frames = TINKERER + CHRONICLER + BROKER + HERALD + WARCALLER + PEN_KEEPER + WAYFARER + KEY_PETS
    sheet = Image.new("RGBA", (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, rows in enumerate(frames):
        sheet.paste(cell(rows), (i * CELL, 0))
    sheet.save(OUT)
    print(f"wrote {OUT}")
    if "--preview" in sys.argv:
        path = sys.argv[sys.argv.index("--preview") + 1]
        bg = Image.new("RGBA", sheet.size, (24, 18, 36, 255))
        bg.alpha_composite(sheet)
        bg.resize((sheet.width * 12, sheet.height * 12), Image.NEAREST).save(path)
        print(f"preview {path}")


if __name__ == "__main__":
    main()
