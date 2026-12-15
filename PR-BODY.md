Release 2.7.6: the First White Star's statue stands clear of the Arena court's signs, and his skin's animations and effects are redone. Deploys the client, the account server and the world server; nobody is disconnected.

## For players

### Game
- **The First White Star's statue stands clear:** it moved three squares back in the Arena court, centred between the Arena's and the Crucible's records, so their signs no longer cover it from any side. The weapon racks behind it moved to the court's west edge.
- **The First White Star skin moves like a champion:** his marble and gold look stays, with a fuller stone cape in deep folds with a scalloped gold hem. Walking, his arms swing against his legs and the cape flies behind him; attacking, he sinks and heaves the greatsword level over his head, then lunges into a cut that leaves a crescent of golden light, whichever way he faces. Under him the white star turns in a double ring of gold, small stars rise off him, and stars glint and fade where he stepped.

## Details

### The White Star Monument further back, and its skin for Pillow
The leaderboards' cards are drawn over the world, and at the default camera angle the Crucible's fell on the statue. `WHITE_STAR` in `tools/build_nexus_islands.py` goes from (158, 94) to (159, 97), over five squares from both boards and halfway between them (the Crucible's goes from (155, 92) to (156, 92)), and the two weapon racks from behind it to (154, 95) and (154, 96); `Nexus Islands 1.jm` and `Nexus Islands Christmas 1.jm` regenerated.

The First White Star skin also goes to Pillow (account 6, looked up read-only on the live Redis): `GIVEN_TO` in `tools/draw_white_star_skin.py`, both `WhiteStarSkin.xml` regenerated.

The account server and the world server; nobody disconnected. The client's copy of the XML only gains the tag, which it doesn't read. **Redis: the account server adds 0xE2F0 to account 6's skins as it starts** (logged as "Skins: The First White Star given to account 6").

### The First White Star skin's movement
In 2.7.5 only his feet moved. `tools/draw_white_star_skin.py` now poses the moving frames from parts (head, body, arms, legs, cape) of the standing drawing, whose plate is unchanged, over a cape drawn by hand for each pose, and adds the heave and the cut. It also fills the right-facing second step (frame 2) and the strike's second cell (frame 6) on all three rows, which the client already plays; `WhiteStarSkin16x16.png` regenerated, same size and index. `auras.rs`: `SkinLook::WhiteStar` redone (a new `Pen::star`). Client only.

## Checks
- The redrawn skin: `cargo test -p bsk-client`; on an isolated stack, shots of a Paladin in it standing and walking in the Nexus, and firing right, down and up in the vault (the heave and the cut both seen).
- The statue: on an isolated stack (slot 2), in the Christmas Nexus, shots of the court at three camera angles (the default, north up, and from the path's side): no sign, rack or banner over it. Not tried: the Nexus outside Christmas (same layout).
- Pillow's skin: account 6 isn't in the test copy's data, so the gift runs first on the live server; the same code gave it to the test account for 2.7.5.
