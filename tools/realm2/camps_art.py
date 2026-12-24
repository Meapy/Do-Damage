"""Realm 2's camps (tools/build_realm2.py): a palette for each, and the pixel-map scenery of the small
fights that wait between its lands (RealmManager.Camps.cs). Their monsters are in drawn/camps.py
(the small ones) and drawn/bosses4.py.
"""
from . import art

art.PALETTES.update({
    # the Pirate's Tavern: dark wood, sailors' red, lamplight
    "tavern": art.palette(_1="#2e1a10", _2="#5c3820", _3="#8e5c34", _4="#5a1418", _5="#a82c2c", _6="#e86a50",
                          _7="#48c8a0", _8="#d0fff0"),
    # the Werewolf Pack: fur like wet slate, moonlight
    "pack": art.palette(_1="#23242e", _2="#454858", _3="#7c8296", _4="#3a2c28", _5="#6e5448", _6="#b09480",
                        _7="#e8c840", _8="#fff8c0"),
    # the Slumbering Dragon's hoard: gold, rubies and a sapphire or two
    "hoard": art.palette(_1="#7a4a08", _2="#c88a18", _3="#ffd24a", _4="#8a1a2a", _5="#e04050", _6="#ffa8a8",
                         _7="#20a0d8", _8="#fffbd0"),
    # the False Sword in the Stone: old rock and a light that isn't holy
    "falsword": art.palette(_1="#2c2e38", _2="#50545f", _3="#848a98", _4="#6a4a10", _5="#d0a030", _6="#fff0a0",
                            _7="#8a50e0", _8="#e8d0ff"),
    # the Illegal Animal Merchant: travelling canvas, cage iron
    "merchant": art.palette(_1="#22381c", _2="#44682c", _3="#86a848", _4="#5a3014", _5="#a8602c", _6="#e8b070",
                            _7="#f0a020", _8="#ffe8a0"),
    # the Infernal Ironsmith: black iron and coals
    "forge": art.palette(_1="#1c1a20", _2="#38343e", _3="#6a6674", _4="#7a1c08", _5="#e05010", _6="#ff9a30",
                         _7="#ffc848", _8="#fff6c8"),
    # the Giant Critter Brood: amber shells, sick yellow-green eggs
    "brood": art.palette(_1="#2a1608", _2="#6a3c10", _3="#b87820", _4="#4a5a18", _5="#98b038", _6="#e0f090",
                         _7="#d84020", _8="#ffb070"),
    # the Rebel Outpost: deserters in blue, dull steel, a torn banner
    "rebel": art.palette(_1="#16243e", _2="#2c4a7c", _3="#5a88c4", _4="#4a3a20", _5="#8a7040", _6="#d8c080",
                         _7="#e8e8f0", _8="#ffffff"),
})

# the camps' scenery: name -> (palette, picture)
art.DECOR8.update({
    "R2 Ale Keg": ("tavern", [
        "..3333..",
        ".322223.",
        ".GGGGGG.",
        ".322223.",
        ".3222y3.",
        ".GGGGGG.",
        ".322223.",
        "..1111..",
    ]),
    "R2 Gnawed Bones": ("pack", [
        "........",
        "........",
        ".ww..w..",
        "..wGw...",
        "...wG.w.",
        ".w.GwwG.",
        "wGw...w.",
        "........",
    ]),
    "R2 Rebel Banner": ("rebel", [
        "5.......",
        "5333322.",
        "53883322",
        "5388332.",
        "53333322",
        "5..33.2.",
        "5.......",
        "5.......",
    ]),
})

# how each stands (build_realm2.py's DECOR)
DECOR = {
    "R2 Ale Keg": ("block", 80, 100), "R2 Gnawed Bones": ("flat", 90, 110), "R2 Rebel Banner": ("block", 110, 120),
}
FLICKER = set()

art.WALLS["R2 Tavern Wall"] = ("tavern", "2", "3", "planks")
