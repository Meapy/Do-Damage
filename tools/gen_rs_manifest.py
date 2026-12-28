"""Write client-rs/assets/manifest.json: the asset list of the AIR client, for the Rust client.

Usage:
    python tools/gen_rs_manifest.py

The AIR client embeds its sprite sheets, 3D models and game data with [Embed] tags and registers
them in code (AssetLoader.as, DoomedAssets.as, EmbeddedData.as). This script reads those files and
writes the same registrations as JSON, so the Rust client loads exactly what the AIR client loads,
from the same files. Run it again whenever those files change; don't edit the JSON by hand.

Sheets, characters, models and game data only the Rust client uses (`RS_ONLY_SETS`,
`RS_ONLY_CHARS`, `RS_ONLY_MODELS`, `RS_ONLY_GROUND_XML`, `RS_ONLY_OBJECT_XML`: art made after the
AIR client was retired) are added
after the AIR client's.

All paths in the manifest are relative to client/src.
"""

import glob
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "client", "src")
OUT = os.path.join(ROOT, "client-rs", "assets", "manifest.json")

# The fonts for letters Myriad Pro lacks (tools/build_fonts.py): what the client calls each
# (app/src/text.rs, `covers`), its files' name and kind, and whether it has a bold one (the client
# thickens the regular one's letters where not).
OTHER_FONTS = [("names", "NotoSansNames", "ttf", True), ("kr", "NotoSansKR", "otf", False),
               ("jp", "NotoSansJP", "otf", False), ("sc", "NotoSansSC", "otf", False),
               ("tc", "NotoSansTC", "otf", False), ("latin", "NotoSans", "ttf", True),
               ("thai", "NotoSansThai", "ttf", True)]

ASSET_LOADER = "com/company/assembleegameclient/util/AssetLoader.as"
EMBEDDED_ASSETS = "kabam/rotmg/assets/EmbeddedAssets.as"
EMBEDDED_DATA = "kabam/rotmg/assets/EmbeddedData.as"
DOOMED_ASSETS = "kabam/rotmg/assets/doomed/DoomedAssets.as"
EMOTES = "kabam/rotmg/emotes/Emotes.as"
EMOTES_XML = "kabam/rotmg/assets/custom/xmls/EmotesXML.xml"
# (name, file, cell width, cell height): sheets the AIR client doesn't register
RS_ONLY_SETS = [
    # the White Star Monument's model's texture (tools/build_white_star_monument.py)
    ("whiteStarMonument128x128", "kabam/rotmg/assets/custom/images/WhiteStarMonument128x128.png", 128, 128),
    # the vault's Hard Mode chest (tools/draw_hard_vault.py)
    ("hardVault8x8", "kabam/rotmg/assets/custom/images/HardVault8x8.png", 8, 8),
    # the Black Between's floor, shots, walls of light, rift and planted sword (tools/build_black_between.py)
    ("blackBetween8x8", "kabam/rotmg/assets/custom/images/BlackBetween8x8.png", 8, 8),
    ("blackBetween16x16", "kabam/rotmg/assets/custom/images/BlackBetween16x16.png", 16, 16),
    ("blackBetween32x32", "kabam/rotmg/assets/custom/images/BlackBetween32x32.png", 32, 32),
    # the Crucible's floors, shots, scenery, portal and sigil (tools/build_crucible.py)
    ("crucible8x8", "kabam/rotmg/assets/custom/images/Crucible8x8.png", 8, 8),
    ("crucible16x16", "kabam/rotmg/assets/custom/images/Crucible16x16.png", 16, 16),
    ("crucible32x32", "kabam/rotmg/assets/custom/images/Crucible32x32.png", 32, 32),
    # its upper floors' (VI to X): their floors' mosaics, their shots and their scenery
    ("crucibleTiles16x16", "kabam/rotmg/assets/custom/images/CrucibleTiles16x16.png", 16, 16),
    ("crucibleShots32x32", "kabam/rotmg/assets/custom/images/CrucibleShots32x32.png", 32, 32),
    ("crucible48x48", "kabam/rotmg/assets/custom/images/Crucible48x48.png", 48, 48),
    # the Ice Tomb's floors, walls, scenery and shots (tools/build_ice_tomb.py)
    ("iceTomb8x8", "kabam/rotmg/assets/custom/images/IceTomb8x8.png", 8, 8),
    ("iceTomb16x16", "kabam/rotmg/assets/custom/images/IceTomb16x16.png", 16, 16),
    ("iceTombShots32x32", "kabam/rotmg/assets/custom/images/IceTombShots32x32.png", 32, 32),
    ("iceTomb48x48", "kabam/rotmg/assets/custom/images/IceTomb48x48.png", 48, 48),
    # the Elder Ice Tomb's (tools/build_elder_ice_tomb.py)
    ("elderIceTomb8x8", "kabam/rotmg/assets/custom/images/ElderIceTomb8x8.png", 8, 8),
    # the Elder Mad Lab's models, lamps, portal and key (tools/elder/lab.py)
    ("elderLab8x8", "kabam/rotmg/assets/custom/images/ElderLab8x8.png", 8, 8),
    ("elderLab16x16", "kabam/rotmg/assets/custom/images/ElderLab16x16.png", 16, 16),
    ("elderIceTomb16x16", "kabam/rotmg/assets/custom/images/ElderIceTomb16x16.png", 16, 16),
    ("elderIceTombShots32x32", "kabam/rotmg/assets/custom/images/ElderIceTombShots32x32.png", 32, 32),
    ("elderIceTomb48x48", "kabam/rotmg/assets/custom/images/ElderIceTomb48x48.png", 48, 48),
    # the Duat's floors and temple, its shots, the trials' things and the sealed Rift (tools/build_duat.py)
    ("duat8x8", "kabam/rotmg/assets/custom/images/Duat8x8.png", 8, 8),
    ("duat16x16", "kabam/rotmg/assets/custom/images/Duat16x16.png", 16, 16),
    ("duat32x32", "kabam/rotmg/assets/custom/images/Duat32x32.png", 32, 32),
    # the Divine Forge and the Enchanter, and the imprints' wisps and bolt (tools/draw_forge_sprite.py)
    ("customAssets32x32", "kabam/rotmg/assets/custom/images/CustomAssets32x32.png", 32, 32),
    ("imprintFx8x8", "kabam/rotmg/assets/custom/images/ImprintFx8x8.png", 8, 8),
    # the Tinkerer and the Chronicler, the quest NPCs (tools/draw_quest_npcs.py)
    ("questNpcs16x16", "kabam/rotmg/assets/custom/images/QuestNpcs16x16.png", 16, 16),
    # the Deadwater Docks' floors, walls, furniture and shots (tools/draw_docks.py)
    ("docksObjects8x8", "kabam/rotmg/assets/custom/images/DocksObjects8x8.png", 8, 8),
    ("docksObjects16x16", "kabam/rotmg/assets/custom/images/DocksObjects16x16.png", 16, 16),
    # the Hidden Interregnum's room, shots, items and how its bosses come and go (from Exalted Sanctum)
    ("interregnum8x8", "kabam/rotmg/assets/custom/images/Interregnum8x8.png", 8, 8),
    ("interregnum16x16", "kabam/rotmg/assets/custom/images/Interregnum16x16.png", 16, 16),
    ("interregnumFx48x32", "kabam/rotmg/assets/custom/images/InterregnumFx48x32.png", 48, 32),
    # the Beachzone's dance floor, court, bar, torches and shots (tools/draw_beachzone.py)
    ("beachzoneObjects8x8", "kabam/rotmg/assets/custom/images/BeachzoneObjects8x8.png", 8, 8),
    ("beachzoneObjects16x16", "kabam/rotmg/assets/custom/images/BeachzoneObjects16x16.png", 16, 16),
    # the Crawling Depths' floors, walls, webs, eggs and shots (tools/draw_crawling.py)
    ("crawlingObjects8x8", "kabam/rotmg/assets/custom/images/CrawlingObjects8x8.png", 8, 8),
    ("crawlingObjects16x16", "kabam/rotmg/assets/custom/images/CrawlingObjects16x16.png", 16, 16),
    # the Woodland Labyrinth's black, the Swarm Tree and its stars (tools/draw_woodland.py)
    ("woodlandObjects8x8", "kabam/rotmg/assets/custom/images/WoodlandObjects8x8.png", 8, 8),
    ("woodlandTree32x32", "kabam/rotmg/assets/custom/images/WoodlandTree32x32.png", 32, 32),
    # the Forest Maze's two untiered items and their shots (tools/draw_forest_maze.py)
    ("forestMazeObjects8x8", "kabam/rotmg/assets/custom/images/ForestMazeObjects8x8.png", 8, 8),
    # the Elder Undead Lair's new traps (tools/draw_elder_heroic.py)
    ("elderHeroicTraps8x8", "kabam/rotmg/assets/custom/images/ElderHeroicTraps8x8.png", 8, 8),
    # the Hall of Champions' monument and plinths (tools/draw_champions.py)
    ("champions32x32", "kabam/rotmg/assets/custom/images/Champions32x32.png", 32, 32),
    # Oryx's Inferno's burnt sanctuary tiles and portal (tools/build_hash_cellar.py)
    ("hashCellar8x8", "kabam/rotmg/assets/custom/images/HashCellar8x8.png", 8, 8),
    ("hashCellar16x16", "kabam/rotmg/assets/custom/images/HashCellar16x16.png", 16, 16),
    ("hashCellar32x32", "kabam/rotmg/assets/custom/images/HashCellar32x32.png", 32, 32),
    # Oryx's Elysium's marble and gold tiles, gates, portals and divine shots (tools/build_elysium.py)
    ("elysium8x8", "kabam/rotmg/assets/custom/images/Elysium8x8.png", 8, 8),
    ("elysium16x16", "kabam/rotmg/assets/custom/images/Elysium16x16.png", 16, 16),
    ("elysium32x32", "kabam/rotmg/assets/custom/images/Elysium32x32.png", 32, 32),
    # the gateways of Oryx's Inferno and Oryx's Elysium, and the Oryx chain's incantations
    # (tools/draw_oryx_gates.py)
    ("oryxGates32x32", "kabam/rotmg/assets/custom/images/OryxGates32x32.png", 32, 32),
    ("oryxIncantations16x16", "kabam/rotmg/assets/custom/images/OryxIncantations16x16.png", 16, 16),
    # the T15 weapons, their T14s in Oryx 5's colours (tools/draw_t15_weapons.py; only the Fists of the
    # Ascended use theirs now), and the T16 armours, hand-drawn
    ("t15Weapons8x8", "kabam/rotmg/assets/custom/images/T15Weapons8x8.png", 8, 8),
    ("t16Armors8x8", "kabam/rotmg/assets/custom/images/T16Armors8x8.png", 8, 8),
    # the dual blades' icons over their shots, and the T15 weapons' beside theirs, hand-drawn
    ("bladesAndT15s8x8", "kabam/rotmg/assets/custom/images/BladesAndT15s8x8.png", 8, 8),
    # the forge shards and Oryx 5's Ascended pieces (tools/build_ascended_items.py)
    ("ascendedItems8x8", "kabam/rotmg/assets/custom/images/AscendedItems8x8.png", 8, 8),
    ("ascendedItems16x16", "kabam/rotmg/assets/custom/images/AscendedItems16x16.png", 16, 16),
    # the Enthroned Rings of Wrath and Grace, hand-drawn
    ("enthronedRings8x8", "kabam/rotmg/assets/custom/images/EnthronedRings8x8.png", 8, 8),
    # the Enthroned weapons, their shots, armours and boots, hand-drawn (tools/build_ascended_items.py)
    ("enthronedItems8x8", "kabam/rotmg/assets/custom/images/EnthronedItems8x8.png", 8, 8),
    # the Fists, T0 to T15 (Cloth Hand Wraps to Fists of the Ascended), a cell each, hand-drawn by the owner
    ("fistsItems8x8", "kabam/rotmg/assets/custom/images/FistsItems8x8.png", 8, 8),
    # the Ascendant's halos, tier 0 to 8, a cell each (tools/draw_halos.py)
    ("ascendantHalos16x16", "kabam/rotmg/assets/custom/images/AscendantHalos16x16.png", 16, 16),
    # the Father's censers, tier 0 to 8, a cell each (tools/draw_censers.py)
    ("fatherCensers16x16", "kabam/rotmg/assets/custom/images/FatherCensers16x16.png", 16, 16),
    # the Mechanic's blueprints and turrets, tier 0 to 8 and the War Turret, and their shots
    # (tools/draw_turrets.py)
    ("mechanicTurrets16x16", "kabam/rotmg/assets/custom/images/MechanicTurrets16x16.png", 16, 16),
    ("mechanicShots8x8", "kabam/rotmg/assets/custom/images/MechanicShots8x8.png", 8, 8),
    # the Druid's pearls, tier 0 to 8 (tools/draw_pearls.py)
    ("druidPearls16x16", "kabam/rotmg/assets/custom/images/DruidPearls16x16.png", 16, 16),
    # the Bard's lutes, tier 0 to 8 (tools/draw_bard.py)
    ("bardLutes16x16", "kabam/rotmg/assets/custom/images/BardLutes16x16.png", 16, 16),
    # the Monk's fountains, the Flowing Strike's icons by tier (tools/draw_monk.py)
    ("monkFountains16x16", "kabam/rotmg/assets/custom/images/MonkFountains16x16.png", 16, 16),
    # the Monk's fists' chi strikes, a shot by tier (tools/draw_monk.py)
    ("monkStrikes8x8", "kabam/rotmg/assets/custom/images/MonkStrikes8x8.png", 8, 8),
    # the King's scepters, the Royal Decree's icons by tier (tools/draw_king.py)
    ("kingScepters16x16", "kabam/rotmg/assets/custom/images/KingScepters16x16.png", 16, 16),
    # the Sharklord's oceanic spells, the Maw of the Deep's icons by tier (tools/draw_sharklord.py)
    ("sharklordMaws16x16", "kabam/rotmg/assets/custom/images/SharklordMaws16x16.png", 16, 16),
    # the Vaelith's wings, the Sovereign's Descent's icons by tier (tools/draw_vaelith.py)
    ("vaelithWings16x16", "kabam/rotmg/assets/custom/images/VaelithWings16x16.png", 16, 16),
    # the Blademaster's jackets: the Blade Arts' by tier, then the Jacket of Balance
    # (tools/draw_blademaster.py)
    ("blademasterCoats16x16", "kabam/rotmg/assets/custom/images/BlademasterCoats16x16.png", 16, 16),
    # the Adept's quills, their glyphs' icons by tier (tools/draw_adept.py)
    ("adeptQuills16x16", "kabam/rotmg/assets/custom/images/AdeptQuills16x16.png", 16, 16),
    # sprites players drew in the Sprite Editor and admins approved (tools/community_sprites.py)
    ("communitySprites8x8", "kabam/rotmg/assets/custom/images/CommunitySprites8x8.png", 8, 8),
    ("communitySprites16x16", "kabam/rotmg/assets/custom/images/CommunitySprites16x16.png", 16, 16),
    # the Quests and Nexus buttons' pictures and the Herald's week (tools/draw_ui_icons.py)
    ("uiIcons16x16", "kabam/rotmg/assets/custom/images/UiIcons16x16.png", 16, 16),
    # the Realm Pass's pet food and Growth Tonic (tools/draw_pet_treats.py)
    ("petTreats8x8", "kabam/rotmg/assets/custom/images/PetTreats8x8.png", 8, 8),
    # the Arena's pickups (tools/draw_arena_pickups.py)
    ("arenaPickups8x8", "kabam/rotmg/assets/custom/images/ArenaPickups8x8.png", 8, 8),
    # the Infernal potions, which take a stat past its maximum (tools/build_infernal_potions.py)
    ("infernalPotions8x8", "kabam/rotmg/assets/custom/images/InfernalPotions8x8.png", 8, 8),
    # Oryx 4's red-shaded daggers, Oryx 5's Ascended gems, and his weapons' shots and helpers
    # (tools/draw_oryx_uts.py)
    ("oryxUts8x8", "kabam/rotmg/assets/custom/images/OryxUts8x8.png", 8, 8),
    ("oryxUts16x16", "kabam/rotmg/assets/custom/images/OryxUts16x16.png", 16, 16),
    # the realm's signature lines: their materials, UTs, Realmforged items and shots
    # (tools/build_realm_lines.py, drawn in tools/realm_line_art.py)
    ("realmLines8x8", "kabam/rotmg/assets/custom/images/RealmLines8x8.png", 8, 8),
    ("realmLines16x16", "kabam/rotmg/assets/custom/images/RealmLines16x16.png", 16, 16),
    # ability shots recoloured for items of their own (tools/draw_ability_fx.py)
    ("abilityFx8x8", "kabam/rotmg/assets/custom/images/AbilityFx8x8.png", 8, 8),
    # what the Elder bosses change to in their fights (tools/elder/looks.py)
    ("elderStates48x48", "kabam/rotmg/assets/custom/images/ElderStates48x48.png", 48, 48),
    ("elderThings48x48", "kabam/rotmg/assets/custom/images/ElderThings48x48.png", 48, 48),
    ("elderShots48x48", "kabam/rotmg/assets/custom/images/ElderShots48x48.png", 48, 48),
    # Oryx's Sanctuary, Inferno and Elysium: floors, walls, props, shots (tools/oryx_worlds/looks.py)
    ("oryxWorlds16x16", "kabam/rotmg/assets/custom/images/OryxWorlds16x16.png", 16, 16),
    ("oryxWorlds32x32", "kabam/rotmg/assets/custom/images/OryxWorlds32x32.png", 32, 32),
    ("oryxWorlds48x48", "kabam/rotmg/assets/custom/images/OryxWorlds48x48.png", 48, 48),
    ("oryxWorlds64x64", "kabam/rotmg/assets/custom/images/OryxWorlds64x64.png", 64, 64),
    ("elderTiles16x16", "kabam/rotmg/assets/custom/images/ElderTiles16x16.png", 16, 16),
    # Realm 2's grounds, scenery, walls, key and portal (tools/build_realm2.py)
    ("realm2Env8x8", "kabam/rotmg/assets/custom/images/Realm2Env8x8.png", 8, 8),
    ("realm2Env16x16", "kabam/rotmg/assets/custom/images/Realm2Env16x16.png", 16, 16),
    ("realm2Env32x32", "kabam/rotmg/assets/custom/images/Realm2Env32x32.png", 32, 32),
    ("realm2Scenery48x48", "kabam/rotmg/assets/custom/images/Realm2Scenery48x48.png", 48, 48),
    ("realm2Shots32x32", "kabam/rotmg/assets/custom/images/Realm2Shots32x32.png", 32, 32),
    ("realm2Floors128x128", "kabam/rotmg/assets/custom/images/Realm2Floors128x128.png", 128, 128),
    ("realm2Models128x128", "kabam/rotmg/assets/custom/images/Realm2Models128x128.png", 128, 128),
    # the Nexus garden's grounds, scenery, floor portals and models' textures
    # (tools/build_nexus_garden.py)
    ("nexusGarden8x8", "kabam/rotmg/assets/custom/images/NexusGarden8x8.png", 8, 8),
    ("nexusGarden16x16", "kabam/rotmg/assets/custom/images/NexusGarden16x16.png", 16, 16),
    ("nexusGarden32x32", "kabam/rotmg/assets/custom/images/NexusGarden32x32.png", 32, 32),
    ("nexusGarden48x48", "kabam/rotmg/assets/custom/images/NexusGarden48x48.png", 48, 48),
    ("nexusGarden64x64", "kabam/rotmg/assets/custom/images/NexusGarden64x64.png", 64, 64),
    ("nexusGarden192x192", "kabam/rotmg/assets/custom/images/NexusGarden192x192.png", 192, 192),
    ("nexusGardenModels128x128", "kabam/rotmg/assets/custom/images/NexusGardenModels128x128.png", 128, 128),
    # the Nexus islands' own: rims, bridges, the Arena tower, the bar (tools/build_nexus_islands.py)
    ("nexusIslands8x8", "kabam/rotmg/assets/custom/images/NexusIslands8x8.png", 8, 8),
    ("nexusIslands16x16", "kabam/rotmg/assets/custom/images/NexusIslands16x16.png", 16, 16),
    ("nexusIslandsModels128x128", "kabam/rotmg/assets/custom/images/NexusIslandsModels128x128.png", 128, 128),
    # the Nexus islands at Christmas (tools/build_nexus_christmas.py)
    ("nexusChristmas8x8", "kabam/rotmg/assets/custom/images/NexusChristmas8x8.png", 8, 8),
    ("nexusChristmas16x16", "kabam/rotmg/assets/custom/images/NexusChristmas16x16.png", 16, 16),
    ("nexusChristmas32x32", "kabam/rotmg/assets/custom/images/NexusChristmas32x32.png", 32, 32),
    ("nexusChristmas48x48", "kabam/rotmg/assets/custom/images/NexusChristmas48x48.png", 48, 48),
    ("nexusChristmasModels128x128", "kabam/rotmg/assets/custom/images/NexusChristmasModels128x128.png", 128, 128),
    # the Necromantic Relic, the soul bolt and wisp, the ritual's soul and the Wailing Soul
    # (tools/build_resurrection.py)
    ("resurrection8x8", "kabam/rotmg/assets/custom/images/Resurrection8x8.png", 8, 8),
    ("resurrection16x16", "kabam/rotmg/assets/custom/images/Resurrection16x16.png", 16, 16),
]
# (name, file, frame width, frame height, sheet width, sheet height, direction): characters
RS_ONLY_CHARS = [
    # the Elder Undead Lair's and Elder Abyss's heroic monsters, their statues and bone heaps
    # (tools/draw_elder_heroic.py)
    ("elderHeroicChars16", "kabam/rotmg/assets/custom/images/ElderHeroicChars16x16.png", 16, 16, 112, 16, "right"),
    ("elderHeroicChars8", "kabam/rotmg/assets/custom/images/ElderHeroicChars8x8.png", 8, 8, 56, 8, "right"),
    # (a sheet's last two sizes are one character's block, not the whole sheet's)
    # the Deadwater Docks' crew (tools/draw_docks.py)
    ("docksChars8x8", "kabam/rotmg/assets/custom/images/DocksChars8x8.png", 8, 8, 56, 8, "right"),
    ("theatreChars8x8", "kabam/rotmg/assets/custom/images/TheatreChars8x8.png", 8, 8, 56, 8, "right"),
    ("docksChars16x16", "kabam/rotmg/assets/custom/images/DocksChars16x16.png", 16, 16, 112, 16, "right"),
    # the Wanderer, his shadow and his four companions (from Exalted Sanctum)
    ("interregnumChars16x16", "kabam/rotmg/assets/custom/images/InterregnumChars16x16.png", 16, 16, 112, 16, "right"),
    ("interregnumChars32x32", "kabam/rotmg/assets/custom/images/InterregnumChars32x32.png", 32, 32, 224, 32, "right"),
    # the Beachzone's party (tools/draw_beachzone.py)
    ("beachzoneChars8x8", "kabam/rotmg/assets/custom/images/BeachzoneChars8x8.png", 8, 8, 56, 8, "right"),
    ("beachzoneChars16x16", "kabam/rotmg/assets/custom/images/BeachzoneChars16x16.png", 16, 16, 112, 16, "right"),
    # the Crawling Depths' spiders (tools/draw_crawling.py)
    ("crawlingChars8x8", "kabam/rotmg/assets/custom/images/CrawlingChars8x8.png", 8, 8, 56, 8, "right"),
    ("crawlingChars16x16", "kabam/rotmg/assets/custom/images/CrawlingChars16x16.png", 16, 16, 112, 16, "right"),
    # the Realm Pass's skins (tools/draw_pass_skins.py)
    ("passSkins16", "kabam/rotmg/assets/custom/images/PassSkins16x16.png", 16, 16, 112, 48, "right"),
    # the Realm Pass's season pets (tools/draw_season_pets.py)
    ("seasonPets16", "kabam/rotmg/assets/custom/images/SeasonPets16x16.png", 16, 16, 112, 16, "right"),
    # the Lantern Company, the NPC adventurers, and the lantern pet they give (tools/draw_company.py)
    ("companyChars8x8", "kabam/rotmg/assets/custom/images/Company8x8.png", 8, 8, 56, 24, "right"),
    ("companyLantern16x16", "kabam/rotmg/assets/custom/images/CompanyLantern16x16.png", 16, 16, 112, 16, "right"),
    # the First White Star, the Paladin skin given to the first white star (tools/draw_white_star_skin.py)
    ("whiteStarSkin16", "kabam/rotmg/assets/custom/images/WhiteStarSkin16x16.png", 16, 16, 112, 48, "right"),
    # the Mechanic's skins sold at the Armoire (tools/draw_mechanic_skins.py)
    ("mechanicSkins8", "kabam/rotmg/assets/custom/images/MechanicSkins8x8.png", 8, 8, 56, 24, "right"),
    ("mechanicSkins16", "kabam/rotmg/assets/custom/images/MechanicSkins16x16.png", 16, 16, 112, 48, "right"),
    # the Druid's skins sold at the Armoire, with their dye masks (tools/draw_druid.py)
    ("druidSkins8", "kabam/rotmg/assets/custom/images/DruidSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/DruidSkinsMask8x8.png"),
    ("druidSkins16", "kabam/rotmg/assets/custom/images/DruidSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/DruidSkinsMask16x16.png"),
    # the Monk's skins sold at the Armoire, with their dye masks (tools/draw_monk.py)
    ("monkSkins8", "kabam/rotmg/assets/custom/images/MonkSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/MonkSkinsMask8x8.png"),
    ("monkSkins16", "kabam/rotmg/assets/custom/images/MonkSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/MonkSkinsMask16x16.png"),
    # the Blademaster's skins sold at the Armoire, with their dye masks (tools/draw_blademaster.py)
    ("blademasterSkins8", "kabam/rotmg/assets/custom/images/BlademasterSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/BlademasterSkinsMask8x8.png"),
    ("blademasterSkins16", "kabam/rotmg/assets/custom/images/BlademasterSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/BlademasterSkinsMask16x16.png"),
    # the Adept's skins sold at the Armoire, with their dye masks (tools/draw_adept.py)
    ("adeptSkins8", "kabam/rotmg/assets/custom/images/AdeptSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/AdeptSkinsMask8x8.png"),
    ("adeptSkins16", "kabam/rotmg/assets/custom/images/AdeptSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/AdeptSkinsMask16x16.png"),
    # the King's skins sold at the Armoire, with their dye masks (tools/draw_king.py)
    ("kingSkins8", "kabam/rotmg/assets/custom/images/KingSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/KingSkinsMask8x8.png"),
    ("kingSkins16", "kabam/rotmg/assets/custom/images/KingSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/KingSkinsMask16x16.png"),
    # the Bard's skins sold at the Armoire, with their dye masks (tools/draw_bard.py)
    ("bardSkins8", "kabam/rotmg/assets/custom/images/BardSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/BardSkinsMask8x8.png"),
    ("bardSkins16", "kabam/rotmg/assets/custom/images/BardSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/BardSkinsMask16x16.png"),
    # the Sharklord's skins sold at the Armoire, with their dye masks (tools/draw_sharklord.py)
    ("sharklordSkins8", "kabam/rotmg/assets/custom/images/SharklordSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/SharklordSkinsMask8x8.png"),
    ("sharklordSkins16", "kabam/rotmg/assets/custom/images/SharklordSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/SharklordSkinsMask16x16.png"),
    # the Vaelith's skins sold at the Armoire, with their dye masks (tools/draw_vaelith.py)
    ("vaelithSkins8", "kabam/rotmg/assets/custom/images/VaelithSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/VaelithSkinsMask8x8.png"),
    ("vaelithSkins16", "kabam/rotmg/assets/custom/images/VaelithSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/VaelithSkinsMask16x16.png"),
    # the Summoner's skins sold at the Armoire, with their dye masks (tools/draw_summoner_skins.py)
    ("summonerSkins8", "kabam/rotmg/assets/custom/images/SummonerSkins8x8.png", 8, 8, 56, 24, "right",
     "kabam/rotmg/assets/custom/images/SummonerSkinsMask8x8.png"),
    ("summonerSkins16", "kabam/rotmg/assets/custom/images/SummonerSkins16x16.png", 16, 16, 112, 48, "right",
     "kabam/rotmg/assets/custom/images/SummonerSkinsMask16x16.png"),
    # Oryx's Inferno's Infernal Court and Oryx 4 (tools/build_hash_cellar.py)
    ("hashCellarChars16x16", "kabam/rotmg/assets/custom/images/HashCellarChars16x16.png", 16, 16, 112, 16, "right"),
    ("hashCellarCharsDown16x16", "kabam/rotmg/assets/custom/images/HashCellarCharsDown16x16.png", 16, 16, 112, 16, "down"),
    ("hashCellarOryx16x16", "kabam/rotmg/assets/custom/images/HashCellarOryx16x16.png", 16, 16, 112, 16, "down"),
    # Oryx's Elysium's Ascended Host and guardians, and Oryx 5 (tools/build_elysium.py)
    ("elysiumChars16x16", "kabam/rotmg/assets/custom/images/ElysiumChars16x16.png", 16, 16, 112, 16, "right"),
    ("elysiumOryx16x16", "kabam/rotmg/assets/custom/images/ElysiumOryx16x16.png", 16, 16, 112, 16, "down"),
    # the Elder bosses and their Necromantic forms (tools/elder/looks.py)
    ("elderBosses48x48", "kabam/rotmg/assets/custom/images/ElderBosses48x48.png", 48, 48, 336, 48, "right"),
    ("raisedBosses48x48", "kabam/rotmg/assets/custom/images/RaisedBosses48x48.png", 48, 48, 336, 48, "right"),
    # the courts of Oryx's Sanctuary, Inferno and Elysium, and the three Oryxes (tools/oryx_worlds/looks.py)
    ("oryxWorldsChars48x48", "kabam/rotmg/assets/custom/images/OryxWorldsChars48x48.png", 48, 48, 336, 48, "right"),
    ("oryxWorldsCharsDown48x48", "kabam/rotmg/assets/custom/images/OryxWorldsCharsDown48x48.png", 48, 48, 336, 48, "down"),
    ("oryxWorldsGod64x64", "kabam/rotmg/assets/custom/images/OryxWorldsGod64x64.png", 64, 64, 448, 64, "right"),
    ("oryxWorldsGodsDown80x80", "kabam/rotmg/assets/custom/images/OryxWorldsGodsDown80x80.png", 80, 80, 560, 80, "down"),
    # and the Elder dungeons' smaller monsters (tools/elder/monsters.py)
    ("elderMonsters48x48", "kabam/rotmg/assets/custom/images/ElderMonsters48x48.png", 48, 48, 336, 48, "right"),
    ("elderMonsters2x48x48", "kabam/rotmg/assets/custom/images/ElderMonsters2x48x48.png", 48, 48, 336, 48, "right"),
    # Realm 2's monsters and quest monsters (tools/build_realm2.py)
    ("realm2Chars48x48", "kabam/rotmg/assets/custom/images/Realm2Chars48x48.png", 48, 48, 336, 48, "right"),
    ("realm2Chars80x80", "kabam/rotmg/assets/custom/images/Realm2Chars80x80.png", 80, 80, 560, 80, "right"),
    # the Nexus's villagers and bees (tools/build_nexus_garden.py)
    ("nexusGardenChars8x8", "kabam/rotmg/assets/custom/images/NexusGardenChars8x8.png", 8, 8, 56, 8, "right"),
    ("nexusGardenChars16x16", "kabam/rotmg/assets/custom/images/NexusGardenChars16x16.png", 16, 16, 112, 16, "right"),
    # the Nexus islands' barman (tools/build_nexus_islands.py)
    ("nexusIslandsChars16x16", "kabam/rotmg/assets/custom/images/NexusIslandsChars16x16.png", 16, 16, 112, 16, "right"),
    # the Black Between's bosses and their forms, and its minions (tools/build_black_between.py)
    ("blackBetweenChars8x8", "kabam/rotmg/assets/custom/images/BlackBetweenChars8x8.png", 8, 8, 56, 8, "right"),
    ("blackBetweenChars32x32", "kabam/rotmg/assets/custom/images/BlackBetweenChars32x32.png", 32, 32, 224, 32, "right"),
    # the Crucible's champions, their echoes and its minions (tools/build_crucible.py)
    ("crucibleChars16x16", "kabam/rotmg/assets/custom/images/CrucibleChars16x16.png", 16, 16, 112, 16, "right"),
    ("crucibleFirst80x80", "kabam/rotmg/assets/custom/images/CrucibleFirst80x80.png", 80, 80, 560, 80, "right"),
    ("crucibleChars48x48", "kabam/rotmg/assets/custom/images/CrucibleChars48x48.png", 48, 48, 336, 48, "right"),
    ("crucibleChars80x80", "kabam/rotmg/assets/custom/images/CrucibleChars80x80.png", 80, 80, 560, 80, "right"),
    # the Ice Tomb's monsters, keepers and the Frozen Court (tools/build_ice_tomb.py)
    ("iceTombChars48x48", "kabam/rotmg/assets/custom/images/IceTombChars48x48.png", 48, 48, 336, 48, "right"),
    ("iceTombChars80x80", "kabam/rotmg/assets/custom/images/IceTombChars80x80.png", 80, 80, 560, 80, "right"),
    # and the Elder Ice Tomb's (tools/build_elder_ice_tomb.py)
    ("elderIceTombChars48x48", "kabam/rotmg/assets/custom/images/ElderIceTombChars48x48.png", 48, 48, 336, 48, "right"),
    ("elderIceTombChars80x80", "kabam/rotmg/assets/custom/images/ElderIceTombChars80x80.png", 80, 80, 560, 80, "right"),
    ("elderIceTombRaised80x80", "kabam/rotmg/assets/custom/images/ElderIceTombRaised80x80.png", 80, 80, 560, 80, "right"),
    # Kheperu, his copies, the keepers and the minions of the Duat (tools/build_duat.py)
    ("duatChars16x16", "kabam/rotmg/assets/custom/images/DuatChars16x16.png", 16, 16, 112, 16, "right"),
    ("duatChars32x32", "kabam/rotmg/assets/custom/images/DuatChars32x32.png", 32, 32, 224, 32, "right"),
    # the Ringborn, the Arena's own bosses and their minions (tools/build_arena_bosses.py)
    ("ringbornChars8x8", "kabam/rotmg/assets/custom/images/RingbornChars8x8.png", 8, 8, 56, 8, "right"),
    ("ringbornChars16x16", "kabam/rotmg/assets/custom/images/RingbornChars16x16.png", 16, 16, 112, 16, "right"),
]
# The Nexus's scenery (tools/nexus_garden/scenery3d.py), as its scripts list it.
SCENERY_MODELS = os.path.join(ROOT, "tools", "nexus_garden", "scenery_models.json")
# (name, file): 3D models only the Rust client draws: that scenery, the Nexus garden's houses, teahouse,
# storehouse, pagoda, smithy, torii, railings and fences (tools/build_nexus_garden.py)
RS_ONLY_MODELS = [
    (name, "kabam/rotmg/assets/custom/objects/" + file)
    for models in json.load(open(SCENERY_MODELS)).values() for name, file in models
] + [
    (name, "kabam/rotmg/assets/custom/objects/nexusGarden%s.obj" % name[3:].replace(" ", ""))
    for name in ("NG House", "NG Teahouse", "NG Storehouse", "NG Pagoda", "NG Smithy", "NG Torii", "NG Wood Rail",
                 "NG Stone Rail", "NG Bamboo Fence", "NG Yatai", "NG Cart Stall", "NG Parasol Stall", "NG Arch Bridge",
                 "NG Stone Arch")
] + [
    # the Nexus islands' bar (tools/build_nexus_islands.py)
    ("NI Bar", "kabam/rotmg/assets/custom/objects/nexusIslandsBar.obj"),
    ("NI Tower Cap", "kabam/rotmg/assets/custom/objects/nexusIslandsTowerCap.obj"),
    ("NX Great Christmas Tree", "kabam/rotmg/assets/custom/objects/nexusChristmasGreatTree.obj"),
    # the White Star Monument in the Arena court (tools/build_white_star_monument.py)
    ("White Star Monument", "kabam/rotmg/assets/custom/objects/whiteStarMonument.obj"),
] + [
    # Realm 2's solid scenery (tools/build_realm2.py, realm2/solid.py): every realm2*.obj, by its name inside
    (open(p, encoding="utf-8").readlines()[1][2:].strip().replace("_", " "), "kabam/rotmg/assets/custom/objects/" + os.path.basename(p))
    for p in sorted(glob.glob(os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "objects", "realm2*.obj")))
]
# game data only the Rust client loads
RS_ONLY_GROUND_XML = ["kabam/rotmg/assets/custom/xmls/HashCellarGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/ElysiumGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/Realm2Grounds.xml",
                      "kabam/rotmg/assets/custom/xmls/NexusGardenGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/NexusIslandsGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/NexusChristmasGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/BlackBetweenGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/CrucibleGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/IceTombGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/ElderIceTombGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/DuatGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/BeachzoneGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/BelladonnaGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/InterregnumGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/DeadwaterDocksGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/CrawlingDepthsGrounds.xml",
                      "kabam/rotmg/assets/custom/xmls/WoodlandLabyrinthGrounds.xml"]
RS_ONLY_OBJECT_XML = ["kabam/rotmg/assets/custom/xmls/HashCellarObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/ElderHeroic.xml",
                      "kabam/rotmg/assets/custom/xmls/LanternCompany.xml",
                      "kabam/rotmg/assets/custom/xmls/ManorVault.xml",
                      "kabam/rotmg/assets/custom/xmls/Beachzone.xml",
                      "kabam/rotmg/assets/custom/xmls/Interregnum.xml",
                      "kabam/rotmg/assets/custom/xmls/DeadwaterDocks.xml",
                      "kabam/rotmg/assets/custom/xmls/CrawlingDepths.xml",
                      "kabam/rotmg/assets/custom/xmls/WoodlandLabyrinth.xml",
                      "kabam/rotmg/assets/custom/xmls/ForestMazeItems.xml",
                      "kabam/rotmg/assets/custom/xmls/PuppetTheatre.xml",
                      "kabam/rotmg/assets/custom/xmls/ElysiumObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/Realm2Objects.xml",
                      "kabam/rotmg/assets/custom/xmls/NexusGardenObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/NexusIslandsObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/NexusChristmasObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/ElderShots.xml",
                      "kabam/rotmg/assets/custom/xmls/Resurrection.xml",
                      "kabam/rotmg/assets/custom/xmls/BlackBetweenObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/CrucibleObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/IceTombObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/ElderIceTombObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/PassSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/SeasonPets.xml",
                      "kabam/rotmg/assets/custom/xmls/MechanicSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/DruidSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/MonkSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/MonkStrikes.xml",
                      "kabam/rotmg/assets/custom/xmls/AdeptSkins.xml",
                      # the Blademaster's, the same way (tools/draw_blademaster.py)
                      "kabam/rotmg/assets/custom/xmls/BlademasterSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/KingSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/BardSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/SharklordSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/VaelithSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/SummonerSkins.xml",
                      "kabam/rotmg/assets/custom/xmls/DuatObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/RingbornObjects.xml",
                      "kabam/rotmg/assets/custom/xmls/WhiteStarSkin.xml",
                      "kabam/rotmg/assets/custom/xmls/PassSkins.xml"]
ADD_EMOTE = re.compile(r'addEmote\("((?:[^"\\]|\\.)*)",\s*AssetLibrary\.getImageFromSet\("(\w+)",\s*(\d+)\)(?:,\s*([\d.]+))?')

EMBED_VAR = re.compile(
    r'\[Embed\(source="([^"]+)"[^\]]*\)\]\s*(?:public|private)\s+static\s+(?:var|const)\s+(\w+)\s*:\s*Class')
EMBED_CLASS = re.compile(r'\[Embed\(source="([^"]+)"[^\]]*\)\]\s*public\s+class\s+(\w+)')
ALIAS = re.compile(r'static\s+(?:var|const)\s+(\w+)\s*:\s*Class\s*=\s*(\w+)\s*;')
IMPORT = re.compile(r'import\s+([\w.]+)\s*;')
IMAGE_SET = re.compile(
    r'AssetLibrary\.addImageSet\("(\w+)",\s*new\s+([\w.]+)\(\)\.bitmapData,\s*(\d+),\s*(\d+)\)')
INVISIBLE = re.compile(r'AssetLibrary\.addImageSet\("(\w+)",\s*new\s+BitmapDataSpy\((\d+),\s*(\d+)')
ANIM_CHARS = re.compile(
    r'AnimatedChars\.add\("(\w+)",\s*new\s+([\w.]+)\(\)\.bitmapData,\s*(null|new\s+[\w.]+\(\)\.bitmapData),'
    r'\s*(\d+),\s*(\d+),\s*(\d+),\s*(\d+),\s*AnimatedChar\.(RIGHT|DOWN)\)')
MODEL = re.compile(r'"([^"]+)"\s*:\s*new\s+(\w+)\(\)')


def read(rel):
    with open(os.path.join(SRC, rel), encoding="utf-8", errors="replace") as f:
        return f.read()


def strip_comments(text):
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return re.sub(r"//[^\n]*", "", text)


def norm(path):
    return os.path.relpath(path, SRC).replace("\\", "/")


class Scope:
    """The embedded files a class can name: its own [Embed] vars, plus aliases to embed classes."""

    def __init__(self, rel):
        self.rel = rel
        self.dir = os.path.dirname(os.path.join(SRC, rel))
        text = read(rel)
        self.files = {name: norm(os.path.join(self.dir, src)) for src, name in EMBED_VAR.findall(text)}
        code = strip_comments(text)
        imports = {imp.rsplit(".", 1)[1]: imp for imp in IMPORT.findall(code)}
        package_dir = os.path.dirname(rel)
        for alias, target in ALIAS.findall(code):
            path = embed_class_file(imports.get(target), package_dir, target)
            if path:
                self.files[alias] = path

    def resolve(self, expr, owner):
        """`new EmbeddedAssets.foo()` or `new foo()` inside `owner` -> file path."""
        name = expr.split(".")[-1]
        if "." in expr and expr.split(".")[0] != owner:
            raise ValueError(f"{self.rel}: can't resolve {expr}")
        if name not in self.files:
            raise ValueError(f"{self.rel}: no embedded file for {expr}")
        return self.files[name]


def embed_class_file(qualified, package_dir, name):
    """The file a class-level [Embed] (class X extends BitmapAsset) points at."""
    candidates = []
    if qualified:
        candidates.append(qualified.replace(".", "/") + ".as")
    candidates.append(f"{package_dir}/{name}.as")
    for sub in ("custom/images", "custom/objects", "custom/xmls"):
        candidates.append(f"kabam/rotmg/assets/{sub}/{name}.as")
    for rel in candidates:
        full = os.path.join(SRC, rel)
        if os.path.exists(full):
            m = EMBED_CLASS.search(read(rel))
            if m and m.group(2) == name:
                return norm(os.path.join(os.path.dirname(full), m.group(1)))
    return None


def image_sets(code, scope, owner):
    sets = [{"name": n, "file": scope.resolve(e, owner), "w": int(w), "h": int(h)}
            for n, e, w, h in IMAGE_SET.findall(code)]
    sets += [{"name": n, "file": None, "w": int(w), "h": int(h)} for n, w, h in INVISIBLE.findall(code)]
    return sets


def animated_chars(code, scope, owner):
    chars = []
    for name, expr, mask, w, h, sw, sh, direction in ANIM_CHARS.findall(code):
        mask_file = None
        if mask != "null":
            mask_file = scope.resolve(re.match(r"new\s+([\w.]+)", mask).group(1), owner)
        chars.append({"name": name, "file": scope.resolve(expr, owner), "mask": mask_file,
                      "w": int(w), "h": int(h), "sheet_w": int(sw), "sheet_h": int(sh),
                      "dir": direction.lower()})
    return chars


def data_files(code, scope, array):
    m = re.search(r"static\s+const\s+" + array + r"\s*:\s*Array\s*=\s*\[(.*?)\]", code, re.S)
    if not m:
        raise ValueError(f"EmbeddedData.as: no {array}")
    return [scope.resolve(name, "EmbeddedData") for name in re.findall(r"new\s+(\w+)\(\)", m.group(1))]


def emotes():
    """`Emotes.load`: the XML's emotes and animated emotes, then the ones added in code (a later
    code replaces an earlier one). Each is the text that turns into it, its frames and scale."""
    import xml.etree.ElementTree as ET
    found = {}
    root = ET.fromstring(read(EMOTES_XML))
    for e in root.iter("Emote"):
        tex = e.find("Texture")
        found[":" + e.get("id") + ":"] = {"frames": [[tex.findtext("File"), int(tex.findtext("Index"), 0)]],
                                           "scale": float(e.get("scale") or 1)}
    for e in root.iter("AnimatedEmote"):
        frames = [[f.findtext("File"), int(f.findtext("Index"), 0)] for f in e.iter("Frame")]
        found[":" + e.get("id") + ":"] = {"frames": frames, "scale": float(e.get("scale") or 1)}
    code = strip_comments(read(EMOTES))
    for text, sheet, index, scale in ADD_EMOTE.findall(code):
        text = text.replace("\\'", "'").replace('\\"', '"')
        found[text] = {"frames": [[sheet, int(index)]], "scale": float(scale or 1)}
    return [{"code": k, **v} for k, v in found.items()]


def main():
    assets = Scope(EMBEDDED_ASSETS)
    doomed = Scope(DOOMED_ASSETS)
    data = Scope(EMBEDDED_DATA)

    loader = strip_comments(read(ASSET_LOADER))
    doomed_code = strip_comments(read(DOOMED_ASSETS))
    assets_code = strip_comments(read(EMBEDDED_ASSETS))
    data_code = strip_comments(read(EMBEDDED_DATA))

    models_block = re.search(r"models_\s*:\s*Object\s*=\s*\{(.*?)\}", assets_code, re.S).group(1)

    manifest = {
        "_generated_by": "tools/gen_rs_manifest.py; paths are relative to client/src",
        # The AIR client registers in this order; later registrations of a name replace earlier ones.
        "image_sets": image_sets(loader, assets, "EmbeddedAssets") + image_sets(doomed_code, doomed, "DoomedAssets")
                      + [{"name": n, "file": f, "w": w, "h": h} for n, f, w, h in RS_ONLY_SETS],
        "animated_chars": animated_chars(loader, assets, "EmbeddedAssets")
                          + animated_chars(doomed_code, doomed, "DoomedAssets")
                          + [{"name": n, "file": f, "mask": (m[0] if m else None), "w": w, "h": h, "sheet_w": sw,
                              "sheet_h": sh, "dir": d}
                             for n, f, w, h, sw, sh, d, *m in RS_ONLY_CHARS],
        "models": [{"name": n, "file": assets.resolve(e, "EmbeddedAssets")} for n, e in MODEL.findall(models_block)]
                  + [{"name": n, "file": f} for n, f in RS_ONLY_MODELS],
        "particles": assets.resolve("particlesEmbed", "EmbeddedAssets"),
        "ground_xml": data_files(data_code, data, "groundFiles") + RS_ONLY_GROUND_XML,
        "object_xml": data_files(data_code, data, "objectFiles") + RS_ONLY_OBJECT_XML,
        "region_xml": data_files(data_code, data, "regionFiles"),
        "fonts": {"regular": "com/company/ui/fonts/MyriadPro.otf", "bold": "com/company/ui/fonts/MyriadProBold.otf",
                  "others": [{"name": n, "regular": f"com/company/ui/fonts/noto/{f}-Regular.{x}",
                              **({"bold": f"com/company/ui/fonts/noto/{f}-Bold.{x}"} if bold else {})}
                             for n, f, x, bold in OTHER_FONTS]},
        # The game's names, descriptions and server lines in other languages (tools/lang_content.py).
        "texts": {os.path.basename(p)[:-5]: "lang/" + os.path.basename(p) for p in sorted(glob.glob(os.path.join(SRC, "lang", "*.json")))},
        # The title screen's background (TitleView's NewHomeScreen).
        "screens": {"title": "kabam/rotmg/ui/view/ProjectOryx1.png"},
        # Emotes: words in chat and speech balloons drawn as pictures.
        "emotes": emotes(),
    }

    missing = []
    for section in ("image_sets", "animated_chars", "models"):
        for entry in manifest[section]:
            for key in ("file", "mask"):
                if entry.get(key) and not os.path.exists(os.path.join(SRC, entry[key])):
                    missing.append(entry[key])
    for section in ("ground_xml", "object_xml", "region_xml"):
        missing += [p for p in manifest[section] if not os.path.exists(os.path.join(SRC, p))]
    missing += [f[w] for f in manifest["fonts"]["others"] for w in ("regular", "bold")
                if w in f and not os.path.exists(os.path.join(SRC, f[w]))]
    missing += [p for p in manifest["screens"].values() if not os.path.exists(os.path.join(SRC, p))]
    if missing:
        sys.exit("missing files:\n  " + "\n  ".join(sorted(set(missing))))

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, indent=1)
        f.write("\n")
    print(f"{norm(OUT) if OUT.startswith(SRC) else os.path.relpath(OUT, ROOT)}: "
          f"{len(manifest['image_sets'])} image sets, {len(manifest['animated_chars'])} animated sheets, "
          f"{len(manifest['models'])} models, {len(manifest['ground_xml'])} ground, "
          f"{len(manifest['object_xml'])} object, {len(manifest['region_xml'])} region files, "
          f"{len(manifest['emotes'])} emotes")


if __name__ == "__main__":
    main()
