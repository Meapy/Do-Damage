Release 2.7.7: Realm 2 remade richer, with camps to find.

## For players

### Realm 2
- **Camps to find:** eleven camps stand in every Realm 2 from the moment it opens, one of each of eight kinds and three more in the Godlands. The Pirate's Tavern (lowlands and midlands): a haunted piano nobody can hurt until its drinkers are down. The Werewolf Pack's den, the Illegal Animal Merchant (who lets a tiger, a basilisk and a unicorn out in turn) and the False Sword in the Stone (swords fall on the marked ground): midlands. The Rebel Outpost: midlands and Godlands. The Giant Critter Brood, the Infernal Ironsmith (who forges his weapons against you) and the Slumbering Dragon, whose treasure can be robbed at a price: Godlands. A camp goes on the map and the events list once someone comes within sight, and new ones come as others are cleared.
- **Sealed waystones:** three waystones stand in chains in the Godlands from the start, far from each other, each held by a guardian. The Iron Marshal's soldiers march round him, take the shots meant for him and fire on his word; the Gilded Magistrate hops about behind walls of shots with one gap, then leaves doubles; the Pale Prophet's light and dark rings alternate while one orb mends him and another blinds. Beat one and its waystone opens for the whole realm to teleport to. Resting beside any open waystone heals about 20 HP and 10 MP a second. Waystones are redrawn, with a glowing circle and pylons.
- **Everything counts a little:** the thirteen events are still what close a Realm 2, but clearing a camp (a fifth of an event), beating a land's quest (about a sixteenth) and killing gods and lands' monsters fill the bar too, up to five events' worth, so at least eight events are always beaten. Each kill also brings the next event a little sooner. The bar creeps between events and has a notch at each.

### The Realm
- **Oryx has opinions:** he had no lines for nearly every event. He now speaks as each comes, taunts you now and then while it stands and complains when it falls, naming whoever landed the last hit.

## Details

### Realm 2's camps
- Inspired by the heroes' camps of Exalted Sanctum's realm; art, names, health and loot are this game's. See SETUP-LOCAL.md, "Realm 2's camps".
- Files: `Realm2Camps.cs`, `RealmManager.Camps.cs`, `BehaviorDb.Realm2Camps.cs`, `RealmManager*.cs`, `RealmSnapshots.cs`, `Command.Realm2.cs`; `tools/realm2/camps_art.py` and `tools/build_realm2.py`, which regenerated `Realm2Chars*.png`, `Realm2Env8x8.png`, `Realm2Grounds.xml`, `Realm2Objects.xml` and `types.json`; the wiki's `gen_camps`.
- World server and client (new art) redeploy; nobody is disconnected. The snapshot gains `Camps`; a realm saved without it gets fresh camps.

### The camps' looks
- Their bosses are drawn at 32x32 with walks, wind-ups and strikes (`tools/realm2/big.py`, `camps32.py`), their scenery is solid (`solid.py`, `camp_scenery.py`: 21 models with their own textures, some with live particles), and each floor has a picture 16 tiles across, four of them glowing.
- New sheets `Realm2Chars32x32.png`, `Realm2Floors128x128.png`, `Realm2Models128x128.png` and `custom/objects/realm2*.obj`, all from `tools/build_realm2.py`; `tools/gen_rs_manifest.py` lists them.

### Sealed waystones
- `Realm2Camps.Waystones` (a camp with `Seals`), `RealmManager.Camps.cs` (`OpenSealed`, `_opened`), `RealmManager.Realm2.cs` (`PlaceBeacon`, `BeaconsHeal`), fights in `BehaviorDb.Realm2Camps.cs`, art in `tools/realm2/guards32.py` (new sheet `Realm2Env32x32.png`). Follows the beacons of Exalted Sanctum's realm, without its instant heal.
- The snapshot gains `Opened` and waystones' names; a realm saved without them has its three set out on the first tick. World server and client redeploy; nobody is disconnected.

### Everything counts, and Oryx's lines
- `RealmManager.Score.cs` (what each kill is worth, the caps), `OryxLines.cs`, `RealmManager*.cs`, `RealmSnapshots.cs` (`Bonus`), `RealmEvents.cs` (a last byte, `Part`); client `events.rs` and the `proto` crate.
- World server and client redeploy, in either order: an older client doesn't read the byte, and a newer one does without it.

## Checks
- `Realm2CampTests`: every camp's monsters and scenery are in the data, five seeds have room for all eleven, each camp can be walked into, and the snapshot keeps them.
- `RealmScoreTests`: the caps hold for any number of events needed, and Oryx has lines for every event.
