"""Draws and defines the Realm Pass's season pets: Emberwake's Cinderling, a salamander of cooling
lava, and Starfall's Starling, a bird made of the night sky.

    python tools/draw_season_pets.py [--preview <png>]

They are drawn as the pass's skins are (tools/draw_pass_skins.py: a character a pixel, each letter
a material shaded as it's drawn, upper case in shadow), facing right, 16 by 16.

Outputs (generated, don't edit):
- SeasonPets16x16.png in the client's custom/images: a row of 7 frames a pet (stand, walk, walk, -,
  attack, attack and its reach); registered for the Rust client by tools/gen_rs_manifest.py
  ("seasonPets16");
- SeasonPets.xml in source/Shared/resources/xml/custom and the client's custom/xmls: each pet and its
  generator, which resources/data/pass.json gives. `<SeasonPet/>` keeps the generator out of the
  Mystery Pet Stones (Player.MysteryBoxes.cs): the pass is the only way to one.
Their attacks are behaviours (BehaviorDb.DoomedPets.cs): the damage here and there must agree, as
must `petDps`, worked out as tools/boss_pets.py explains. Type codes are fixed: accounts own the
generators by type. Needs Pillow.
"""
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_pass_skins as dps  # noqa: E402
from boss_pets import shot  # noqa: E402
from pet_healing import healing  # noqa: E402

OUT_PNG = os.path.join(dps.ASSETS, "custom", "images", "SeasonPets16x16.png")
OUT_XML = [os.path.join(dps.ROOT, "source", "Shared", "resources", "xml", "custom", "SeasonPets.xml"),
           os.path.join(dps.ASSETS, "custom", "xmls", "SeasonPets.xml")]
SHEET_NAME = "seasonPets16"
CELL = 16

CINDERLING = {
    "materials": {
        # cooled crust, the lava under it, its flames
        "k": [(142, 112, 116), (88, 64, 72), (56, 38, 48), (32, 20, 28)],
        "q": [(255, 236, 140), (255, 156, 44), (230, 84, 24), (156, 36, 16)],
        "f": [(255, 248, 186), (255, 190, 62), (248, 110, 32), (186, 48, 20)],
        "o": [(255, 226, 150), (255, 178, 84), (232, 126, 52), (176, 78, 34)],
    },
    "glows": {"x": (255, 255, 255), "e": (30, 12, 20)},
    "stand": [
        "..........f.....",
        "........f.ff....",
        "..f....ffffff...",
        ".ff...fkkkkkkk..",
        ".fff..kkkkkkkkk.",
        "..ff..kkkkkxxkk.",
        "..qq..kkkkkxekk.",
        "..kk.kkqkkkeekk.",
        "..kkkkkqqkkkkkk.",
        "...kkqkkqkkoooo.",
        "...kqqkkkkooo...",
        "...kkqqkkooo....",
        "...kkkqkkkoo....",
        "...kkkkkkkkk....",
        "...kkk..kkk.....",
        "..qkk..qkk......",
    ],
    "walk": {
        0: [".........f......", "........ff.f....", "f......ffffff...", "ff....fkkkkkkk..", ".fff..kkkkkkkkk."],
        14: ["....kkk.kkk.....", "....qkk..qkk...."],
    },
    "attack": {0: ["........f..f....", ".......ff.ff.f..", "..f...ffffffff.."]},
}

STARLING = {
    "materials": {
        # the night: body, wing, the comet tail, beak and feet, its pale breast
        "d": [(122, 112, 232), (66, 56, 160), (44, 36, 116), (26, 20, 74)],
        "w": [(168, 140, 255), (108, 82, 214), (72, 52, 162), (44, 30, 110)],
        "p": [(255, 214, 246), (232, 138, 220), (168, 82, 180), (106, 46, 130)],
        "g": [(255, 246, 170), (255, 206, 74), (204, 138, 40), (132, 82, 24)],
        "c": [(236, 232, 255), (190, 184, 244), (140, 132, 206), (94, 86, 158)],
    },
    "glows": {"x": (255, 255, 255), "e": (24, 18, 60), "z": (255, 244, 184)},
    "stand": [
        "................",
        ".........dddd...",
        "........dddddd..",
        "........dddxxd..",
        "........dddxeggg",
        "...p....ddddddg.",
        ".ppp..dddddddd..",
        "pppp.dwwwwwddc..",
        ".pppdwwzwwwdcc..",
        "..ppdwwwwzwccc..",
        "...pddwwwwdccc..",
        "....ddddwddcc...",
        "......ddddd.....",
        ".......g.g......",
        ".......g.g......",
        "......gg.gg.....",
    ],
    "walk": {
        2: ["..ww....dddddd..", "..www...dddxxd..", "..wwzw..dddxeggg", "...wwww.ddddddg.", "ppp.wwzwdddddd..",
            "pppp.wwwwddddc..", ".pppddwwwdddcc..", "..ppdddddddccc..", "...pddddddzccc.."],
    },
    "attack": {
        2: ["..ww....dddddd..", "..www...dddxxd..", "..wwzw..dddxeg..", "...wwww.ddddddgg", "ppp.wwzwdddddd..",
            "pppp.wwwwddddc..", ".pppddwwwdddcc..", "..ppdddddddccc..", "...pddddddzccc.."],
    },
}

# name, drawing, its type and its generator's, size drawn, what its behaviour does in damage a
# second, its tooltip's effects, its description and its projectiles
PETS = [
    # a fan of three (110 each, all three hit: 330 a second) and a burst of lava (660 on average
    # every 4 s: 165)
    ("Cinderling", CINDERLING, 0xE2A0, 0xE2A1, 80, 495, "Hits all enemies within 2.5 tiles of its target",
     "It hatched in Emberwake's first fire and followed the warmest thing it could find: you. Only the Realm Pass brings one.",
     [shot(0, "Fire Bolt", 110, 85, 1100, size=110)]),
    # a pair (120 each every 0.8 s: 300), a turning ring of eight (100 each every 0.5 s, half of one
    # hits: 102) and a falling star (400 every 4 s: 100)
    ("Starling", STARLING, 0xE2A2, 0xE2A3, 80, 502, "Hits all enemies within 2 tiles of its target",
     "A scrap of the night sky that came down with Starfall and liked it here. Only the Realm Pass brings one.",
     [shot(0, "Magic Star", 120, 100, 1000, size=90), shot(1, "Magic Star", 100, 70, 1200, size=70, multi=True)]),
]


def rows(pet, change):
    out = list(pet["stand"])
    for at, new in change.items():
        out[at:at + len(new)] = new
    assert len(out) == CELL, len(out)
    return out


def strip(pet):
    """A pet's 112 by 16 row of frames."""
    out = Image.new("RGBA", (CELL * 7, CELL), (0, 0, 0, 0))

    def draw(change):
        return dps.shade(dps.grid(rows(pet, change)), pet["materials"], pet["glows"])

    stand, walk, attack = draw({}), draw(pet["walk"]), draw(pet["attack"])
    for i, f in enumerate((stand, walk, stand, None, attack, attack)):
        if f is not None:
            out.paste(f, (i * CELL, 0))
    return out


def animated(parent, row):
    t = dps.sub(parent, "AnimatedTexture")
    dps.sub(t, "File", SHEET_NAME)
    dps.sub(t, "Index", row)


def main():
    sheet = Image.new("RGBA", (CELL * 7, CELL * len(PETS)), (0, 0, 0, 0))
    root = ET.Element("Objects")
    for i, (name, pet, ptype, gtype, size, dps_, effects, text, shots) in enumerate(PETS):
        sheet.paste(strip(pet), (0, i * CELL))
        o = ET.SubElement(root, "Object", {"type": "0x%04X" % ptype, "id": name})
        dps.sub(o, "Class", "Character")
        animated(o, i)
        dps.sub(o, "NoMiniMap")
        for p in shots:
            o.append(p)
        dps.sub(o, "Size", size)
        dps.sub(o, "ShadowSize", 100)

        g = ET.SubElement(root, "Object", {"type": "0x%04X" % gtype, "id": name + " Generator"})
        dps.sub(g, "DisplayId", name)
        dps.sub(g, "Class", "Equipment")
        dps.sub(g, "Item")
        animated(g, i)
        dps.sub(g, "SlotType", 10)
        dps.sub(g, "Soulbound")
        dps.sub(g, "Consumable")
        dps.sub(g, "Description", text)
        dps.sub(g, "BagType", 6)
        dps.sub(g, "Sound", "spell/light_heal")
        hp, hp_ms, mp, mp_ms = healing(name, "Large", dps_)
        a = ET.SubElement(g, "Activate", {
            "objectId": name, "cooldown": "10", "petDps": str(dps_), "petSize": "Large", "petEffects": effects,
            "petHp": str(hp), "petHpMs": str(hp_ms), "petMp": str(mp), "petMpMs": str(mp_ms)})
        a.text = "PermaPet"
        dps.sub(g, "InvUse")
        dps.sub(g, "VaultItem")
        dps.sub(g, "SeasonPet")
    sheet.save(OUT_PNG)
    ET.indent(root, "\t")
    text = ("<!-- The Realm Pass's season pets: generated by tools/draw_season_pets.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"Season pets: {len(PETS)}")
    if "--preview" in sys.argv:
        dps.preview(sheet, sys.argv[sys.argv.index("--preview") + 1], 12)


if __name__ == "__main__":
    main()
