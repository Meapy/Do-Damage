"""Realm 2's camps (tools/build_realm2.py): the bosses, their followers and the scenery of the small
fights that wait between its lands (RealmManager.Camps.cs). Each camp has a palette of its own.
Some are drawn here, pixel maps as art.py's; the rest start from one of the game's own monsters,
recoloured into the camp's palette (adapt.py).
"""
from . import adapted, art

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

HOARD = ["#7a4a08", "#b87a14", "#e8b030", "#fff0a0"]
FUR = ["#16161e", "#2a2c38", "#454858", "#646a7e", "#8e96aa", "#c8d0e0"]
BRONZE = ["#1e1408", "#3e2a10", "#6a4818", "#9a7028", "#cca048", "#f4dc90"]
JADE = ["#08261e", "#104a38", "#1c7656", "#38a878", "#84dcae"]
CHITIN = ["#1e0e06", "#4a280c", "#7c4c14", "#b87820", "#e8b04a", "#ffe49a"]
STEEL = ["#20242c", "#3e4450", "#646c7c", "#949cae", "#ccd4e2", "#ffffff"]
BLUES = ["#101a30", "#1c3058", "#2c4a7c", "#4470ac", "#78a4dc"]
COALS = ["#5a1408", "#b83808", "#f07818", "#ffc040", "#fff4b8"]
IRON = ["#141218", "#24222a", "#38343e", "#524e5a", "#787482", "#a8a4b4"]

art.MOBS16.update({
})

art.MOBS8.update({
    "R2 Forged Sword": ("forge", [
        "......w.",
        ".....wG.",
        "....wG..",
        "6..wG...",
        ".5wG....",
        ".75.....",
        "4.56....",
        "........",
    ], [
        ".......8",
        "......8w",
        "7....8w.",
        ".6..8w..",
        ".568w...",
        "..756...",
        ".4.56...",
        "4.......",
    ]),
    "R2 Forged Axe": ("forge", [
        "...6wG..",
        "..5wGGw.",
        "..6GG4Gw",
        "....4GG.",
        "...4.6..",
        "..4.....",
        ".4......",
        "........",
    ], [
        "..78wG..",
        ".75wGGw.",
        ".76GG48w",
        "..7.4G8.",
        "...4.67.",
        "..4..7..",
        ".4......",
        "........",
    ]),
    "R2 Forged Spear": ("forge", [
        ".....6ww",
        "....5GGw",
        ".....4G6",
        "....4.5.",
        "...4....",
        "..4.....",
        ".4......",
        "4.......",
    ], [
        "....78ww",
        "...76G8w",
        "....748 ".replace(" ", "8"),
        "....4.67",
        "...4..7.",
        "..4.....",
        ".4......",
        "4.......",
    ]),
    "R2 Critter Egg": ("brood", [
        "........",
        "...66...",
        "..6665..",
        ".665655.",
        ".656554.",
        ".565554.",
        "..5544..",
        "....44..",
    ], [
        "...6....",
        "..6.65..",
        ".66k65..",
        ".6k7k55.",
        ".65k554.",
        ".565554.",
        "..5544..",
        "....44..",
    ]),
})

adapted.ADAPTED.update({
    # --- the Pirate's Tavern: its regulars
    "R2 Tavern Brawler": ("tavern", {
        "from": "Deadwater Docks Brawler",
        "rules": [((340, 15), ["4", "5", "6"]), ("dark", ["#2a0c10", "#6a1820"]), ("grey", ["#3a2418", "#8e5c34"])],
    }),
    "R2 Tavern Cutlass": ("tavern", {
        "from": "Deadwater Docks Veteran",
        "rules": [((340, 15), ["#146050", "#48c8a0"]), ("dark", ["#101c1a", "#1e3c34"])],
    }),
    # --- the Werewolf Pack
    "R2 Pack Wolf": ("pack", {
        "from": "Hellhound",
        "rules": [((330, 30), ["#e8c840", "#fff8c0"]), (("lum", 0, 1.01), ["#2a2024", "#4a3a38", "#6e5448", "#94786a"])],
        "contrast": 1.5,
    }),
    # --- the Slumbering Dragon
    # --- the Illegal Animal Merchant and what he sells
    "R2 Smuggled Tiger": ("merchant", {
        "from": "Weretiger",
        "rules": [((280, 345), ["#e89090"])],
    }),
    "R2 Smuggled Basilisk": ("merchant", {
        "from": "Elder Basilisk",
        "rules": [((200, 300), JADE), ((300, 360), ["#a8602c", "#f0a020"]), ((0, 70), ["#f0a020", "#ffe8a0"])],
    }),
    "R2 Smuggled Unicorn": ("merchant", {
        "from": "Crystal Prisoner Steed",
        "rules": [((180, 260), ["#8a98b8", "#b8c8e0", "#e4ecfa", "#ffffff"]), ((330, 30), ["#c84890", "#ff98d0"])],
    }),
    "R2 Smuggled Parrot": ("merchant", {
        "from": "Massive Parrot",
        "rules": [((180, 270), ["#8a1a14", "#e03c28"]), ((80, 170), ["#1c50a0", "#48a0f0"])],
    }),
    # --- the Infernal Ironsmith
    # --- the Giant Critter Brood
    "R2 Critter Hatchling": ("brood", {
        "from": "Oryx Insect Minion",
        "rules": [((0, 360), CHITIN[1:5]), ("grey", CHITIN[1:])],
    }),
    "R2 Critter Skitterer": ("brood", {
        "from": "Crawling Weaver Spider",
        "rules": [((80, 180), CHITIN), ((30, 80), ["#98b038", "#e0f090"]), ("grey", ["#b87820", "#ffe49a"])],
    }),
    # --- the Rebel Outpost
    "R2 Rebel Engineer": ("rebel", {
        "from": "LH Crusade Shipwright",
        "rules": [((80, 200), BLUES[1:]), ((0, 40), ["#4a3a20", "#8a7040", "#d8c080"])],
    }),
    "R2 Rebel Sharpshooter": ("rebel", {
        "from": "Dark Elf Scout",
        "rules": [((160, 220), BLUES[1:]), ("light", ["#e8c8a0"])],
    }),
    "R2 Rebel Brawler": ("rebel", {
        "from": "LH Crusade Soldier",
        "rules": [((340, 30), ["#2c4a7c", "#5a88c4"]), ("grey", STEEL)],
    }),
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
