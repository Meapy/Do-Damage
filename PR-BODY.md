Release 2.7.7: Realm 2 remade richer, with camps to find.

## For players

### Realm 2
- **Camps to find:** eleven camps stand in every Realm 2 from the moment it opens, one of each of eight kinds and three more in the Godlands. The Pirate's Tavern (lowlands and midlands): a haunted piano nobody can hurt until its drinkers are down. The Werewolf Pack's den, the Illegal Animal Merchant (who lets a tiger, a basilisk and a unicorn out in turn) and the False Sword in the Stone (swords fall on the marked ground): midlands. The Rebel Outpost: midlands and Godlands. The Giant Critter Brood, the Infernal Ironsmith (who forges his weapons against you) and the Slumbering Dragon, whose treasure can be robbed at a price: Godlands. A camp goes on the map and the events list once someone comes within sight, and new ones come as others are cleared.

## Details

### Realm 2's camps
- Inspired by the heroes' camps of Exalted Sanctum's realm; art, names, health and loot are this game's. See SETUP-LOCAL.md, "Realm 2's camps".
- Files: `Realm2Camps.cs`, `RealmManager.Camps.cs`, `BehaviorDb.Realm2Camps.cs`, `RealmManager*.cs`, `RealmSnapshots.cs`, `Command.Realm2.cs`; `tools/realm2/camps_art.py` and `tools/build_realm2.py`, which regenerated `Realm2Chars*.png`, `Realm2Env8x8.png`, `Realm2Grounds.xml`, `Realm2Objects.xml` and `types.json`; the wiki's `gen_camps`.
- World server and client (new art) redeploy; nobody is disconnected. The snapshot gains `Camps`; a realm saved without it gets fresh camps.

## Checks
- `Realm2CampTests`: every camp's monsters and scenery are in the data, five seeds have room for all eleven, each camp can be walked into, and the snapshot keeps them.
