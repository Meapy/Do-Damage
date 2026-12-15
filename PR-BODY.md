Release 2.7.6: the First White Star's statue stands clear of the Arena court's signs, and his skin's animations and effects are redone. The Woodland Labyrinth is remade, and the Docks' and Crawling Depths' invisible monsters are drawn again. Deploys the client, the account server and the world server; nobody is disconnected.

## For players

### Game
- **The First White Star's statue stands clear:** it moved three squares back in the Arena court, centred between the Arena's and the Crucible's records, so their signs no longer cover it from any side. The weapon racks behind it moved to the court's west edge.
- **The First White Star skin moves like a champion:** his marble and gold look stays, with a fuller stone cape in deep folds with a scalloped gold hem. Walking, his arms swing against his legs and the cape flies behind him; attacking, he sinks and heaves the greatsword level over his head, then lunges into a cut that leaves a crescent of golden light, whichever way he faces. Under him the white star turns in a double ring of gold, small stars rise off him, and stars glint and fade where he stepped.

### Dungeons
- **The Woodland Labyrinth, remade:** laid out anew each visit: 20 to 26 autumn rooms joined by covered passages that hide whoever walks in them, with turrets, goblins, squirrels and moths. The Megamoth Larva, five or six rooms in, pukes pools that burn until the fight is over; killed, she rises as the Mammoth Megamoth, which flies from corner to corner and fires widening fans, and that as the Murderous Megamoth, which charges, circles and fills the room with leaves. Larvae killed near them come back as moths. In a treasure room down a dark passage a Swarm Tree sleeps until struck, with loot of its own and a way home.
- **Invisible monsters fixed:** sixteen of the Deadwater Docks' crew (Bartholomew and the crabs among them), the Crawling Depths' five bigger spiders and two of the Druid's puppets weren't drawn at all in 2.7.5.

## Details

### The White Star Monument further back, and its skin for Pillow
The leaderboards' cards are drawn over the world, and at the default camera angle the Crucible's fell on the statue. `WHITE_STAR` in `tools/build_nexus_islands.py` goes from (158, 94) to (159, 97), over five squares from both boards and halfway between them (the Crucible's goes from (155, 92) to (156, 92)), and the two weapon racks from behind it to (154, 95) and (154, 96); `Nexus Islands 1.jm` and `Nexus Islands Christmas 1.jm` regenerated.

The First White Star skin also goes to Pillow (account 6, looked up read-only on the live Redis): `GIVEN_TO` in `tools/draw_white_star_skin.py`, both `WhiteStarSkin.xml` regenerated.

The account server and the world server; nobody disconnected. The client's copy of the XML only gains the tag, which it doesn't read. **Redis: the account server adds 0xE2F0 to account 6's skins as it starts** (logged as "Skins: The First White Star given to account 6").

### The First White Star skin's movement
In 2.7.5 only his feet moved. `tools/draw_white_star_skin.py` now poses the moving frames from parts (head, body, arms, legs, cape) of the standing drawing, whose plate is unchanged, over a cape drawn by hand for each pose, and adds the heave and the cut. It also fills the right-facing second step (frame 2) and the strike's second cell (frame 6) on all three rows, which the client already plays; `WhiteStarSkin16x16.png` regenerated, same size and index. `auras.rs`: `SkinLook::WhiteStar` redone (a new `Pen::star`). Client only.

### The Woodland Labyrinth, after Exalted Sanctum's
- **Layout:** `WoodlandLayout` (Shared.terrain) lays it out from Exalted Sanctum's rooms (`terrain/rooms/WoodlandRooms.cs`, AGPL-3.0 as this repository), `WoodlandLabyrinthWorld` builds it each visit; the world's `<RandomLayout>` is gone and its `.jm` is a sample layout, used only should that fail.
- **Fights:** `BehaviorDb.Woodland.cs` and `WoodlandFights.cs`. Our loot, defence and the Murderous Megamoth's 30,000 health are kept; the Epic Larva has 15,000 (was 45,000) and the Mammoth 20,000 (was 45,000), since the old fight ended them after 12,500 and 14,000 damage and they are now fought to nothing. Each form is raised by the last one's death, so one huge hit can't break the chain. Puke Water does 40, was 55. The Arena's Woodland Labyrinth round and Battle for the Nexus use the same monsters, so they get the new looks and fights.
- **Covered passages:** the Rust client read a ground's `<Top>` but never drew it. It now draws it, a tile up over everything beneath, for grounds marked `<Roof/>` (the Labyrinth's 74). Other worlds' tops (the Forest Maze's, Oryx's Sanctuary's, Draconis's, the Nexuses') still aren't drawn.
- **Invisible monsters:** `docksChars8x8`, `docksChars16x16`, `crawlingChars8x8`, `crawlingChars16x16` and `theatreChars8x8` were registered in `tools/gen_rs_manifest.py` with the whole sheet's size instead of one character's block, so the client took each for one character and drew the rest as nothing. Fixed, and `animated_pictures_are_on_their_sheets` (bsk-data) fails if it happens again.
- **Files:** `xml/custom/WoodlandLabyrinth.xml`, `WoodlandLabyrinthGrounds.xml`, EpicForestMaze, TTesting and Ground XML (both copies), `tools/draw_woodland.py` and its two sheets, `tools/gen_rs_manifest.py` (manifest regenerated), `ground.rs` and `view.rs`, the wiki's words.
- **Redeploys:** the client and the world server together. No Redis data; a deploy disconnects nobody.

## Checks
- The redrawn skin: `cargo test -p bsk-client`; on an isolated stack, shots of a Paladin in it standing and walking in the Nexus, and firing right, down and up in the vault (the heave and the cut both seen).
- The statue: on an isolated stack (slot 2), in the Christmas Nexus, shots of the court at three camera angles (the default, north up, and from the path's side): no sign, rack or banner over it. Not tried: the Nexus outside Christmas (same layout).
- Pillow's skin: account 6 isn't in the test copy's data, so the gift runs first on the live server; the same code gave it to the test account for 2.7.5.
- The Woodland Labyrinth: 40 layouts checked whole (`WoodlandLabyrinthTests`), the server and client tests, every Shoot's shot exists, its wiki page read. On an isolated stack: the three forms fought and killed in turn with no exceptions, and client shots of the passages' roofs, the monsters, each boss and the Swarm Tree's stars. The fixed Docks and Crawling Depths sheets are checked by the new test, not looked at in play.
