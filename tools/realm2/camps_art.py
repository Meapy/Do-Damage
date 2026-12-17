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
    "R2 Haunted Piano": ("tavern", [
        "................",
        ".kkkkkkkkkkkkkk.",
        ".k333333333333k.",
        ".k322222222223k.",
        ".k327722227723k.",
        ".k328722227823k.",
        ".k322222222223k.",
        ".k321111111123k.",
        "kkkkkkkkkkkkkkkk",
        "kwwkwwkwkwwkwwwk",
        "kwwkwwkwkwwkwwwk",
        "kwwwwwwwwwwwwwwk",
        "kkkkkkkkkkkkkkkk",
        ".k22k111111k22k.",
        ".k2k..kyyk..k2k.",
        ".kkk..kkkk..kkk.",
    ], [
        "...7........8...",
        ".kkkkkkkkkkkkkk.",
        ".k333333333333k.",
        ".k387722227783k.",
        ".k388722227883k.",
        ".k322222222223k.",
        "kkkkkkkkkkkkkkkk",
        "kwwkwwkwkwwkwwwk",
        "kkwkkwkkkkwkkwkk",
        "k44444444444444k",
        "k45555666655554k",
        "kwwwwwwwwwwwwwwk",
        "kkkkkkkkkkkkkkkk",
        ".k22k111111k22k.",
        ".k2k..kyyk..k2k.",
        ".kkk..kkkk..kkk.",
    ]),
    "R2 Dragon's Treasure": ("hoard", [
        "................",
        "................",
        "................",
        "........kk......",
        "......kk38k.....",
        ".....k8333k.....",
        "....k335533kk...",
        "....k2355323 k..".replace(" ", "3"),
        "...k3233233838k.",
        "..k33328323233k.",
        "..k2373333223kk.",
        ".k337872355332k.",
        ".k323732365523kk",
        "k33233332253333k",
        "k11212112112121k",
        ".kkkkkkkkkkkkkk.",
    ], [
        "........8.......",
        ".....8..........",
        "..8......3..8...",
        "........kk......",
        "......kk88k..3..",
        "..3..k8888k.....",
        "....k385588kk...",
        "....k38558238k..",
        "...k8283283838k.",
        "..k33328328283k.",
        "..k2873833223kk.",
        ".k387878355832k.",
        ".k323782365523kk",
        "k33833332253833k",
        "k11212112112121k",
        ".kkkkkkkkkkkkkk.",
    ]),
    "R2 False Sword": ("falsword", [
        ".......kk.......",
        "......k55k......",
        "......k44k......",
        "......k54k......",
        "...kk.k44k.kk...",
        "..k55kk55kk55k..",
        "...k455775554k..",
        "....kkkGwkkkk...",
        "......kGwk......",
        "......kGwk......",
        "......k7wk......",
        "....kkkGwkkk....",
        "..kk33kGwk33kk..",
        ".k333211112233k.",
        "k22222211222222k",
        "kk11kk111111kkkk",
    ], [
        "....8..kk..8....",
        "......k66k......",
        "..8...k55k...8..",
        "......k65k......",
        "...kk.k55k.kk...",
        "..k66kk66kk66k..",
        "...k568888665k..",
        "....kkk8wkkkk...",
        "..7...k8wk...7..",
        "......k8wk......",
        "...7..k8wk..7...",
        "....kkk8wkkk....",
        "..kk37k8wk73kk..",
        ".k377281182773k.",
        "k22277211277222k",
        "kk11kk111111kkkk",
    ]),
    "R2 Infernal Anvil": ("forge", [
        "................",
        "................",
        "................",
        "................",
        "......6..7......",
        "....7.5665.6....",
        "..kkk556655kkkk.",
        ".k333333333333kk",
        "k32222222222222k",
        ".k1222222222kkk.",
        "..kkk12221kk....",
        "....k12221k.....",
        "....k12221k.....",
        "...k1222221k....",
        "..k122222221k...",
        "..kkkkkkkkkkk...",
    ], [
        "......8.........",
        "...7......8.....",
        ".......7....7...",
        "....8.68.6......",
        "..7...6878..8...",
        "....786887.7....",
        "..kkk678876kkkk.",
        ".k337788877333kk",
        "k32267887762222k",
        ".k1222222222kkk.",
        "..kkk12221kk....",
        "....k12221k.....",
        "....k12221k.....",
        "...k1222221k....",
        "..k122222221k...",
        "..kkkkkkkkkkk...",
    ]),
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
    "R2 Pack Alpha": ("pack", {
        "from": "Werewolf",
        "rules": [((300, 70), FUR), ("grey", ["#646a7e", "#e8c840"]), ((70, 300), ["#e8c840", "#fff8c0"])],
        "contrast": 1.2,
    }),
    "R2 Pack Wolf": ("pack", {
        "from": "Hellhound",
        "rules": [((330, 30), ["#e8c840", "#fff8c0"]), (("lum", 0, 1.01), ["#2a2024", "#4a3a38", "#6e5448", "#94786a"])],
        "contrast": 1.5,
    }),
    # --- the Slumbering Dragon
    "R2 Slumbering Dragon": ("hoard", {
        "from": "LOD Limoz the Veridian Dragon",
        "rules": [((60, 170), BRONZE), ((0, 60), HOARD), ("grey", BRONZE[1:]), ((170, 360), ["#8a1a2a", "#e04050"])],
        "contrast": 1.25,
    }),
    # --- the Illegal Animal Merchant and what he sells
    "R2 Beast Merchant": ("merchant", {
        "from": "Treasurer Gemsbok",
        "rules": [((200, 320), ["#14240e", "#22381c", "#44682c", "#86a848"]), ((330, 20), ["#5a3014", "#a8602c", "#e8b070"])],
    }),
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
    "R2 Infernal Ironsmith": ("forge", {
        "from": "Beer God",
        "rules": [((60, 170), IRON[:4]), ((340, 12), COALS[1:4]), ((12, 60), ["#4a1408", "#8a2c10", "#c85420", "#f08840"]),
                  ("light", ["#524e5a", "#787482"]), ("grey", IRON[2:])],
    }),
    # --- the Giant Critter Brood
    "R2 Critter Brood": ("brood", {
        "from": "Infested pD Boss",
        "rules": [("dark", ["#1e0e06"]), ((0, 360), ["#2a1608", "#6a3c10", "#b87820", "#98b038", "#c8dc60", "#e0f090"]),
                  ("grey", ["#b87820", "#ffe49a"])],
        "contrast": 1.2,
    }),
    "R2 Critter Hatchling": ("brood", {
        "from": "Oryx Insect Minion",
        "rules": [((0, 360), CHITIN[1:5]), ("grey", CHITIN[1:])],
    }),
    "R2 Critter Skitterer": ("brood", {
        "from": "Crawling Weaver Spider",
        "rules": [((80, 180), CHITIN), ((30, 80), ["#98b038", "#e0f090"]), ("grey", ["#b87820", "#ffe49a"])],
    }),
    "R2 Critter Goliath": ("brood", {
        "from": "Crawling Goliath Spider",
        "rules": [((200, 290), CHITIN), ((290, 360), ["#98b038", "#e0f090"]), ("dark", CHITIN[:3]), ("grey", CHITIN[1:4])],
        "contrast": 1.3,
    }),
    # --- the Rebel Outpost
    "R2 Rebel Commander": ("rebel", {
        "from": "Henchman of Oryx",
        "rules": [("dark", BLUES[:2]), (("lum", 0.1, 0.45), BLUES), (("lum", 0.45, 1.01), ["#d8c080", "#fff4c8"])],
        "contrast": 1.2,
    }),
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
    "R2 Tavern Table": ("tavern", [
        "........",
        "........",
        ".333333.",
        "33y33G33",
        "22222222",
        ".1.22.1.",
        ".1....1.",
        ".1....1.",
    ]),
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
    "R2 Wolf Den": ("pack", [
        "...33...",
        "..3322..",
        ".332222.",
        "33211122",
        "321kk122",
        "32kkkk12",
        "21kkkk12",
        "........",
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
    "R2 Beast Cage": ("merchant", [
        "GGGGGGGG",
        "gkgkgkgk",
        "gkgkgkgk",
        "gkgkgkgk",
        "gkgkgkgk",
        "gkgkgkgk",
        "55555555",
        "4.4..4.4",
    ]),
    "R2 Merchant Wagon": ("merchant", [
        "..6666..",
        ".666666.",
        "66w66w66",
        "66666666",
        "55555555",
        "44444444",
        ".kgk.kgk",
        "..k...k.",
    ]),
    "R2 Coal Furnace": ("forge", [
        "..222...",
        "..2g2...",
        ".33333..",
        "3322233.",
        "32888232",
        "32767232",
        "32575232",
        "33333333",
    ]),
    "R2 Weapon Rack": ("forge", [
        "........",
        ".w..w.G.",
        ".w.www.w",
        "4w44w44w",
        ".G..4..4",
        ".5..4..4",
        "44444444",
        "4......4",
    ]),
    "R2 Egg Cluster": ("brood", [
        "........",
        "........",
        "...66...",
        "..6655..",
        ".66556 6".replace(" ", "6"),
        "66556655",
        "65545554",
        ".444.44.",
    ]),
    "R2 Rebel Tent": ("rebel", [
        "...8....",
        "...33...",
        "..3322..",
        "..3322..",
        ".333222.",
        ".33k122.",
        "333kk222",
        "33kkk122",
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
    "R2 Sandbags": ("rebel", [
        "........",
        "........",
        "........",
        "..6655..",
        ".665566.",
        "66556655",
        "55665566",
        "44554455",
    ]),
})

# how each stands (build_realm2.py's DECOR)
DECOR = {
    "R2 Tavern Table": ("block", 100, 110), "R2 Ale Keg": ("block", 80, 100),
    "R2 Wolf Den": ("block", 140, 160), "R2 Gnawed Bones": ("flat", 90, 110),
    "R2 Beast Cage": ("block", 130, 130), "R2 Merchant Wagon": ("block", 150, 150),
    "R2 Coal Furnace": ("block", 130, 130), "R2 Weapon Rack": ("block", 100, 110),
    "R2 Egg Cluster": ("plain", 90, 120),
    "R2 Rebel Tent": ("block", 140, 150), "R2 Rebel Banner": ("block", 110, 120), "R2 Sandbags": ("block", 90, 100),
}
FLICKER = {"R2 Coal Furnace"}

art.WALLS["R2 Tavern Wall"] = ("tavern", "2", "3", "planks")
