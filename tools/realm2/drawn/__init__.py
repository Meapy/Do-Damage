"""The realm's monsters, drawn with the Crucible's forge (tools/crucible/forge.py): small ones and
helpers at 48x48, the bosses of its lands, camps and events and the gods at 80x80. kit.py has the
parts they share, the rest a monster a function.
tools/build_realm2.py puts them on its sheets."""
from PIL import Image

from . import bosses1, bosses2, bosses3, bosses4, bosses5, camps, events, gods, lands1, lands2, lands3

SPRITES = {n: draw for part in (lands1, lands2, lands3, camps, gods, events, bosses1, bosses2, bosses3, bosses4, bosses5)
           for n, draw in part.SPRITES.items()}

# each one's land or camp (its heal group's name and its sounds)
AREAS = {name: area for area, names in {
    "cube": ["R2 Cubelet", "R2 Prism Sentinel", "R2 Shard Walker", "R2 Cube Overseer", "R2 Tesseract",
             "R2 Hypercube Warden"],
    "penta": ["R2 Floating Eye", "R2 Eye Swarmer", "R2 Gazer", "R2 Watcher Stalk", "R2 Eye of the Pentagram",
              "R2 Elder Watcher"],
    "lost": ["R2 Lost Sentry", "R2 Forsaken Archer", "R2 Wailing Wraith", "R2 Ruin Golem", "R2 Sentry Captain",
             "R2 Forgotten Warlord"],
    "hermit": ["R2 Hermit Brute", "R2 Tide Snapper", "R2 Barnacle Turret", "R2 Kelp Lurker",
               "R2 Shellback Champion", "R2 Ancient Snapper"],
    "ship": ["R2 Drowned Buccaneer", "R2 Spectral Gull", "R2 Bone Gunner", "R2 Wreck Wraith",
             "R2 Phantom Sloop", "R2 Phantom Quartermaster", "R2 Abyssal Kraken"],
    "sphinx": ["R2 Scarab", "R2 Tomb Mummy", "R2 Jackal Guard", "R2 Sun Obelisk", "R2 Tomb Sentinel",
               "R2 Sand Scourge"],
    "skull": ["R2 Bone Flayer", "R2 Skull Wisp", "R2 Blood Imp", "R2 Shrine Cultist", "R2 Shrine Keeper",
              "R2 Marrow Fiend"],
    "garden": ["R2 Komainu", "R2 Oni Mask", "R2 Kitsune Spirit", "R2 Lantern Wisp", "R2 Oni Warlord",
               "R2 Jade Golem"],
    "dragon": ["R2 Drakeling", "R2 Magma Salamander", "R2 Ember Wyrm", "R2 Obsidian Golem", "R2 Wyrm Matriarch",
               "R2 Elder Drake"],
    "kingdom": ["R2 Shattered Knight", "R2 Forgotten Mage", "R2 Stone Gargoyle", "R2 Soul Lantern",
                "R2 Forgotten Archmage", "R2 King's Champion"],
    "bees": ["R2 Worker Bee", "R2 Hornet Drone", "R2 Honey Slime", "R2 Pollen Sprite", "R2 Royal Guard Bee",
             "R2 Hornet Queen"],
    "thief": ["R2 Hoard Rat", "R2 Cutpurse", "R2 Bazaar Bruiser", "R2 Gold Gremlin", "Gilded Thief",
              "Gilded Decoy", "Gilded Coffer", "Gilded Mimic", "R2 Bandit King", "R2 Gilded Effigy"],
    "star": ["R2 Star Mote", "R2 Astral Sentinel", "R2 Meteorling", "R2 Void Watcher", "Starborn Colossus",
             "Star Satellite", "Star Fragment", "R2 Star Prism", "R2 Comet Wraith"],
    "blight": ["R2 Spore Puff", "R2 Rot Shambler", "R2 Shroom Brute", "R2 Blight Webspinner", "Blight Mother",
               "Blight Spore Pod", "Sporeling", "R2 Mycelial Horror", "R2 Rotcap Elder"],
    "frost": ["R2 Ice Mite", "R2 Barrow Mummy", "R2 Rime Wraith", "R2 Frostfang Wolf", "Rime Herald",
              "Herald's Sarcophagus", "Herald's Dead", "R2 Barrow Colossus", "R2 Frostfang Packmother"],
    "plague": ["Plague Doctor", "Plague Cure", "Spilt Cure", "R2 Hollow Bellringer", "R2 Plague Abbess",
               "R2 Plague Rat", "R2 Bell Penitent", "R2 Leech Bearer"],
    "hollow": ["Possessed Pumpkin", "Possessed Pumpkinling", "R2 Headless Rider", "R2 Hollow Witch",
               "R2 Sickle Scarecrow", "R2 Hollow Bat", "R2 Harvest Ghost"],
    "primal": ["Ancient Kaiju", "R2 Tyrant King", "R2 Horned Elder", "R2 Raptor", "R2 Club Tail",
               "R2 Pterosaur"],
    "tavern": ["R2 Tavern Brawler", "R2 Tavern Cutlass", "R2 Haunted Piano"],
    "pack": ["R2 Pack Wolf", "R2 Pack Alpha"],
    "merchant": ["R2 Smuggled Tiger", "R2 Smuggled Basilisk", "R2 Smuggled Unicorn", "R2 Smuggled Parrot",
                 "R2 Beast Merchant"],
    "falsword": ["R2 False Sword"],
    "rebel": ["R2 Rebel Engineer", "R2 Rebel Sharpshooter", "R2 Rebel Brawler", "R2 Rebel Commander"],
    "brood": ["R2 Critter Egg", "R2 Critter Hatchling", "R2 Critter Skitterer", "R2 Critter Brood",
              "R2 Critter Goliath"],
    "forge": ["R2 Forged Sword", "R2 Forged Axe", "R2 Forged Spear", "R2 Infernal Ironsmith",
              "R2 Infernal Anvil"],
    "hoard": ["R2 Slumbering Dragon", "R2 Dragon's Treasure"],
    "guard": ["R2 Iron Marshal", "R2 Marshal's Soldier", "R2 Gilded Magistrate", "R2 Magistrate's Double",
              "R2 Pale Prophet", "R2 Orb of Dawn", "R2 Orb of Dusk"],
    "gods": ["Trickster Loki", "Loki Illusion", "Chronos", "Raijin", "Apollo", "Huntress Artemis", "Fenrir",
             "Fenrir Pup"],
}.items() for name in names}


def strip(draw):
    """A monster's cell size and its seven frames: stand, two steps, (none), stand again before the
    strike, and the strike, two cells wide."""
    poses = [draw(p) for p in range(4)]
    size = poses[0].height
    out = Image.new("RGBA", (size * 7, size), (0, 0, 0, 0))
    for pose, cell in ((0, 0), (1, 1), (2, 2), (0, 4), (3, 5)):
        out.paste(poses[pose], (cell * size, 0))
    return size, out
