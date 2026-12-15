Release 2.7.6: the First White Star's statue stands clear of the Arena court's signs. Deploys the account server and the world server; nobody is disconnected.

## For players

### Game
- **The First White Star's statue stands clear:** it moved three squares back in the Arena court, so the Arena's and the Crucible's record signs no longer cover it from any side. The weapon racks behind it moved to the court's west edge.

## Details

### The White Star Monument further back, and its skin for Pillow
The leaderboards' cards are drawn over the world, and at the default camera angle the Crucible's fell on the statue. `WHITE_STAR` in `tools/build_nexus_islands.py` goes from (158, 94) to (158, 97), five squares or more from both boards, and the two weapon racks from behind it to (154, 95) and (154, 96); `Nexus Islands 1.jm` and `Nexus Islands Christmas 1.jm` regenerated.

The First White Star skin also goes to Pillow (account 6, looked up read-only on the live Redis): `GIVEN_TO` in `tools/draw_white_star_skin.py`, both `WhiteStarSkin.xml` regenerated.

The account server and the world server; nobody disconnected. The client's copy of the XML only gains the tag, which it doesn't read. **Redis: the account server adds 0xE2F0 to account 6's skins as it starts** (logged as "Skins: The First White Star given to account 6").

## Checks
- The statue: on an isolated stack (slot 2), in the Christmas Nexus, shots of the court at three camera angles (the default, north up, and from the path's side): no sign, rack or banner over it. Not tried: the Nexus outside Christmas (same layout).
- Pillow's skin: account 6 isn't in the test copy's data, so the gift runs first on the live server; the same code gave it to the test account for 2.7.5.
