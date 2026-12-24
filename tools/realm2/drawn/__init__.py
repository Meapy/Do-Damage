"""The realm's small monsters, gods and event bosses at 48x48 and 80x80, drawn with the Crucible's
forge (tools/crucible/forge.py): kit.py has the parts they share, the rest a monster a function.
tools/build_realm2.py puts them on its sheets."""
from PIL import Image

from . import camps, events, gods, lands1, lands2, lands3

SPRITES = {n: draw for part in (lands1, lands2, lands3, camps, gods, events) for n, draw in part.SPRITES.items()}

# each one's land or camp (its heal group's name and its sounds)
AREAS = {name: area for area, names in {
    "cube": ["R2 Cubelet", "R2 Prism Sentinel", "R2 Shard Walker", "R2 Cube Overseer"],
    "penta": ["R2 Floating Eye", "R2 Eye Swarmer", "R2 Gazer", "R2 Watcher Stalk"],
    "lost": ["R2 Lost Sentry", "R2 Forsaken Archer", "R2 Wailing Wraith", "R2 Ruin Golem"],
    "hermit": ["R2 Hermit Brute", "R2 Tide Snapper", "R2 Barnacle Turret", "R2 Kelp Lurker"],
    "ship": ["R2 Drowned Buccaneer", "R2 Spectral Gull", "R2 Bone Gunner", "R2 Wreck Wraith", "R2 Phantom Sloop"],
    "sphinx": ["R2 Scarab", "R2 Tomb Mummy", "R2 Jackal Guard", "R2 Sun Obelisk"],
    "skull": ["R2 Bone Flayer", "R2 Skull Wisp", "R2 Blood Imp", "R2 Shrine Cultist"],
    "garden": ["R2 Komainu", "R2 Oni Mask", "R2 Kitsune Spirit", "R2 Lantern Wisp"],
    "dragon": ["R2 Drakeling", "R2 Magma Salamander", "R2 Ember Wyrm", "R2 Obsidian Golem"],
    "kingdom": ["R2 Shattered Knight", "R2 Forgotten Mage", "R2 Stone Gargoyle", "R2 Soul Lantern"],
    "bees": ["R2 Worker Bee", "R2 Hornet Drone", "R2 Honey Slime", "R2 Pollen Sprite"],
    "thief": ["R2 Hoard Rat", "R2 Cutpurse", "R2 Bazaar Bruiser", "R2 Gold Gremlin", "Gilded Thief", "Gilded Decoy",
              "Gilded Coffer", "Gilded Mimic"],
    "star": ["R2 Star Mote", "R2 Astral Sentinel", "R2 Meteorling", "R2 Void Watcher", "Starborn Colossus",
             "Star Satellite", "Star Fragment"],
    "blight": ["R2 Spore Puff", "R2 Rot Shambler", "R2 Shroom Brute", "R2 Blight Webspinner", "Blight Mother",
               "Blight Spore Pod", "Sporeling"],
    "frost": ["R2 Ice Mite", "R2 Barrow Mummy", "R2 Rime Wraith", "R2 Frostfang Wolf", "Rime Herald",
              "Herald's Sarcophagus", "Herald's Dead"],
    "tavern": ["R2 Tavern Brawler", "R2 Tavern Cutlass"],
    "pack": ["R2 Pack Wolf"],
    "merchant": ["R2 Smuggled Tiger", "R2 Smuggled Basilisk", "R2 Smuggled Unicorn", "R2 Smuggled Parrot"],
    "rebel": ["R2 Rebel Engineer", "R2 Rebel Sharpshooter", "R2 Rebel Brawler"],
    "brood": ["R2 Critter Egg", "R2 Critter Hatchling", "R2 Critter Skitterer"],
    "forge": ["R2 Forged Sword", "R2 Forged Axe", "R2 Forged Spear"],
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
