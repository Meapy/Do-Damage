Release 2.7.8: the Beachzone's volleyball can always be won, and the Valentine's Mystery Item opens. Deploys the world server and the client; nobody is disconnected.

## For players

### Dungeons
- **The Beachzone's crabs stay on the court:** Captain Pinch's crew could arrive on the grass up to 9 tiles from him, where the giant beach ball never rolls. As only the ball can flip them, the match, and with it the Masked Party God, was out of reach. Pinch and his crabs now arrive and stay inside the court's lines, in the Elder Beach Zone too.

### Items
- **The Valentine's Mystery Item opens:** Belladonna has dropped it (5%) but it was refused with "This item doesn't work yet". It gives one piece of the Valentine's Day Archer Set, a quarter of the time each: the Heartstruck Bow, the Quiver of Dazing Love, Cupid's Garments or the Ring of Unbound Love. Boxes players kept work too. With the inventory full the piece goes to the Gift Chest.

## Details

### The Valentine's Mystery Item
- `Player.MysteryBoxes.cs`: `MysterySets` lists the boxes that give a piece of one set; the pools are built by `MysteryPools`, which `MysteryBoxTests` reads. The box's description lists the four (both copies of the XML; the client's tooltip says "one of the items listed").
- `tools/wiki_data.py` (`mystery_sets`) and `tools/build_collection.py` count a set box's drop as its pieces', at their share of its chance; `collection.json` regenerated. The wiki lists every set piece that has a source (`wiki_gear.py`, `wiki_site.py`, `build_wiki.py`); it hid them all before.
- World server and client (item text). No data changes. Sets give no bonus for wearing the four together: no set does in this game.

### The Beachzone's court
- `logic/behaviors/BeachzoneFights.cs`: one `Court` for the ball's bounds, where the crabs arrive (`InviteGuests.OnCourt`) and where they scuttle (they turn back at the line). Away from the Beachzone it is a square round Captain Pinch. `BehaviorDb.Beachzone.cs` asks for it, `Command.Beachzone.cs` lists crabs off the court, `BeachzoneTests` checks the ball reaches every place a crab can stand.
- World server only; no data changes. A Beachzone already open keeps its old crabs until it closes.

## Checks
- Server tests: 908 pass; client tests: 350 pass. Wiki built and the set's entries read.
- The box, on a test server: six opened with the inventory's keys gave the Garments, the Bow and the Quiver, two each; the ring didn't come up, the test has it in the pool. Icons and the tooltip looked at, the pieces not worn in a fight.
- On a test server, a match each in the regular and the Elder Beachzone, asked every 3 seconds for 24 (`/beach` now says how many crabs are off the court): never one off it, and the ball bowled crabs over in both. Not played to the end.
