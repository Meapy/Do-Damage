Release 2.7.6: the First White Star's statue stands clear of the Arena court's signs, and his skin's animations and effects are redone. The Woodland Labyrinth is remade, and the Docks' and Crawling Depths' invisible monsters are drawn again. The Realm Pass's January and February seasons, Emberwake and Starfall, are ready with eight skins and two pets. Hard Mode characters can take back what they put in the vault and buy loot boosts. Phones get a big Nexus button. Swapping weapons while shooting no longer disconnects. In the Arena, the Horrific Creation and the Nightmare Colony can be beaten and monsters keep out of the corner towers. Deploys the client, the account server and the world server; nobody is disconnected. **To be live before 1 January 2027, 00:00 UTC, when Emberwake starts.**

## For players

### Game
- **The First White Star's statue stands clear:** it moved three squares back in the Arena court, centred between the Arena's and the Crucible's records, so their signs no longer cover it from any side. The weapon racks behind it moved to the court's west edge.
- **The First White Star skin moves like a champion:** his marble and gold look stays, with a fuller stone cape in deep folds with a scalloped gold hem. Walking, his arms swing against his legs and the cape flies behind him; attacking, he sinks and heaves the greatsword level over his head, then lunges into a cut that leaves a crescent of golden light, whichever way he faces. Under him the white star turns in a double ring of gold, small stars rise off him, and stars glint and fade where he stepped.
- **Swapping weapons while shooting:** swapping two weapons (or abilities) back and forth while firing could disconnect you, more often the higher your ping. It no longer does, and the weapon just put away doesn't jump back into your hand for a moment.

### Hard Mode
- **Take back your own:** a Hard Mode character can now take out of the Hard Mode chests what it put in itself, which frees its vault space. What your other Hard Mode characters sealed stays locked to them until they die, and what a dead one left still goes only to your ordinary characters.
- **Loot boosts:** it can buy Loot Drop Potions (150 fame, in the Specials shop). It has one loot boost at a time: a Loot Drop Potion or Lucky Clover used while one runs is refused and not spent, where other characters' boosts add up.

### Phones and tablets
- **A big Nexus button:** a round button by the right thumb, over Auto, goes back to the Nexus with one tap (left-handed, it's on the left). It's hidden in the Nexus itself. The small one in the bar stays, its picture larger and without the keyboard's key.

### Dungeons
- **The Woodland Labyrinth, remade:** laid out anew each visit: 20 to 26 autumn rooms joined by covered passages that hide whoever walks in them, with turrets, goblins, squirrels and moths. The Megamoth Larva, five or six rooms in, pukes pools that burn until the fight is over; killed, she rises as the Mammoth Megamoth, which flies from corner to corner and fires widening fans, and that as the Murderous Megamoth, which charges, circles and fills the room with leaves. Larvae killed near them come back as moths. In a treasure room down a dark passage a Swarm Tree sleeps until struck, with loot of its own and a way home.
- **Invisible monsters fixed:** sixteen of the Deadwater Docks' crew (Bartholomew and the crabs among them), the Crawling Depths' five bigger spiders and two of the Druid's puppets weren't drawn at all in 2.7.5.

### Arena
- **Two bosses that couldn't be beaten:** since 2.7.5 the Horrific Creation and the Nightmare Colony could only be hurt with their own dungeons' vats and barrels, which the Arena doesn't have, so a wave with either never ended. In the Arena they can be hurt now, except for a moment as the Creation charges up and between the Colony's phases. Should a wave ever be left with nothing that can be hurt, it ends by itself after a minute.
- **No more monsters hiding in the corners:** since the lava began to burn monsters in 2.7.5, those caught in it near a wall fled into the four corner towers and stayed there, out of reach over the lava. Monsters and bosses keep out of the towers now, and one that lands in one comes back to the ring. They still follow a player who goes in.

### The Realm Pass
- **Emberwake (January) and Starfall (February):** each has 60 tiers, four Gilded skins (tiers 1, 10, 22 and 60) and a season pet (tier 56), beside the auras, name colour, pet effects, gold and items.
- **Eight new skins:** no two share a weapon, an attack or an effect. The Cinderblade Ronin draws from the hip in one flat cut of flame; the Slagborn Knight brings a molten maul down and the ground splits; Pyreheart throws a jet of fire; the Phoenix Reborn opens wings of fire and sends out a burning bird. The Stargazer calls down a comet; Voidstep comes apart into stardust and strikes with two crossed daggers; the Moonlit Huntress looses a crescent of moonlight; the Living Constellation reaps with a scythe strung from stars.
- **Season pets:** the Cinderling and the Starling, Large pets only the pass gives.
- **Shorter seasons cost less:** 1,500 XP a tier in Emberwake and 1,350 in Starfall (Frostfall stays at 2,000), so a full pass takes about the same play a day.
- **A seamless change:** the new season starts while you play, with no relog. What you reached and didn't claim is paid at once, and the new season opens with its own scene, its prizes and what you were paid. In a season's last week the pass has a Coming next tab, and the Nexus reminds you once a day of the days left.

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

### The Realm Pass's Emberwake and Starfall
- **Skins:** `tools/pass_skins/rig.py` poses every frame from a standing drawing, as the First White Star's script does, and gives each weapon its own wind-up and blow, two cells wide on all three rows. The drawings are in `emberwake.py` and `starfall.py`, `tools/draw_pass_skins.py` writes `PassSkins16x16.png` and both `PassSkins.xml` (0xE103 to 0xE10A, fixed in `types.json`). Their live effects are in the client's `auras.rs`.
- **Pets:** `tools/draw_season_pets.py` writes `SeasonPets16x16.png` and both `SeasonPets.xml` (0xE2A0 to 0xE2A3); behaviours in `BehaviorDb.DoomedPets.cs`. `<SeasonPet/>` keeps them out of mystery boxes.
- **Seasons:** `pass.json`'s rewards; a season may set its own `xpPerTier` (`PassData.TierCost`). Frostfall is untouched: 2,000 XP a tier and the same rewards.
- **The change of season:** `PassBook` closes the old season at its own tier cost and pays what was reached, once, and keeps a summary (`ended` in the account's `pass` JSON) until the player has seen the opening (`PassAct` 8). A player online when it happens gets it at once (`PassTracker`), and an unlock is refused for 10 seconds after a change, so nobody pays 1,000 gold for a season they didn't mean to. `PassData` (172) gains fields at its end: the season's prizes, the opening and the next season. Older clients stop reading before them.
- **Client:** `pass.rs`: the opening, the Coming next tab, a banner when the window is shut, Emberwake's volcano and Starfall's night sky. 14 new lines in all ten languages.
- **Wiki:** the Realm Pass page shows each season's dates, XP and skins; the pets page lists both season pets.
- **Redeploys:** the client and the world server together; the account server for the skins' XML. A deploy disconnects nobody. **Redis:** nothing to migrate; `pass` gains two optional fields.
- **For the owner:** it has to be live before 1 January 2027, 00:00 UTC. The Christmas Nexus ends at the same midnight.
- **Not in it:** no seasonal Nexus decorations, and nothing new after February: from March the rotation brings Frostfall II, then Emberwake II and Starfall II.

### The Arena's unbeatable bosses
- `CreationFight` (LabFights.cs) outside `MadLabWorld` is never Invulnerable and wakes at once; the first two seconds or so of its charge stay Invincible. `NightmareColonyFight` (ParasiteFights.cs) outside `ParasiteWorld` wakes after a second and is shielded for a second between phases, and leaves no Realm Portal in an Arena. In their dungeons both fights are as they were.
- `DoomedBattleArena.ClearStuck`: when everything left of a fight, a boss among it, has been untouchable for 60 s with a player within 10 tiles of a boss, it fades, an error names it in the log and the next wave comes.
- Redeploys the world server only; nobody is disconnected; no Redis data.

### The Arena's corner towers
- **The bug:** each corner tower has a patch of 49 floor squares cut off by lava. `DoomedBattleArena` counted it as the ring's floor, so a monster in the lava near it made for it (`TickLava`), and then wouldn't step back into the lava.
- **The fix:** the ring's floor is now only what can be walked to from the middle without crossing lava (`Joined`, in `ComputeInside`). The towers with the lava round them, and other floor cut off by a stage (the gateways' ends), are nooks (`Nook`, `Stranded`): no monster walks in, bosses too, and one that is in one makes for the ring's floor. A player in a nook lets those within 15 tiles of them in, so it's no safe spot.
- Bosses still stand in the rest of the lava, as before.
- **Files:** `DoomedBattleArena.Lava.cs`, `DoomedWorlds.cs`, `ArenaSeason3Tests.cs`, the wiki's Arena page. Redeploys the world server only; nobody is disconnected; no Redis data.

### Swapping weapons while shooting
- **The bug:** the world server disconnected anyone whose shot came from an item not in their weapon or ability slot ("Attempting to shoot a item that they dont have": 118 times in the live logs from 7 November to 16 December, to more than two dozen players). The client shows a swap at once, but a tick carrying an earlier swap's result put the old weapon back for a moment, and the next shot was from it. A swap the server refused did the same.
- **Server** (`PlayerShootHandler`): such a shot is passed over like one fired too soon, using up its bullet id, volley and damage roll so both sides stay in step. This alone ends the disconnects, for older clients too.
- **Client** (`swaps.rs`): until the server answers a move (`InvResult`), ticks leave its slots as shown, so no shots are lost to it.
- **Redeploys:** the world server and the client, in either order; nobody is disconnected. No Redis data.

### Hard Mode: its own items back, and loot boosts
- **Taking back** (`HardModeRules.CheckSwap`, `Own`): a swap out of the account's own vault chests is allowed for what this character sealed (`ItemData.Sealed` is its id); the seal comes off. It can't use an item straight from the chest, nor move it to an ordinary one. Changing one of its own for another works with all 8 slots used.
- **Stacks:** tokens and stackables sealed by different characters no longer join inside the vault (`SealsDiffer`), or a dead character's could have come out as a living one's; two of the same character's keep their seal, which joining used to lose.
- **Loot boosts:** `MayBuyItem` adds the Loot Drop Potion; `Player.UseItem` refuses any loot boost item while one runs; `/gear`'s starts the running one again at most (`LootBoosts.Started`). Boosts already stacked run out as they are.
- **Client:** `VaultContents` gains a last list, whether each sealed item is the playing character's own; the vault window (`vault.rs`) lets those out. New words in the tooltips and on the class page, in all ten languages.
- **Redeploys:** the world server and the client, in either order; nobody is disconnected. A 2.7.5 client takes its items back by walking up to the chest, but its vault window still refuses. No Redis data.

### The phone's Nexus button
`touch::Control::Nexus`, 56 CSS pixels across (the bar's is about 23 tall), as `Bind::Nexus`; it acts as the finger lifts on it, so sliding off cancels. Where there's no room under the minimap's zoom buttons it goes beside the minimap and the top row moves over. The bar's button stays because the round ones hide while a window is open. Client only.

## Checks
- The phone's Nexus button: `cargo test -p bsk-client` (203 pass; a new test keeps it clear of the other buttons and the minimap on four phone screens, at the smallest to largest button size, both hands). On an isolated stack, a scripted tap on it in the Vault went to the Nexus, where it's hidden. Not tried on a real phone.
- Hard Mode's items and boosts: server tests (829) and client tests pass. On an isolated stack (slot 3), the bot as a Hard Mode character: a Loot Drop Potion started, a second and a Lucky Clover refused and kept; items put in the Hard Mode chest and taken back; another Hard Mode character and an ordinary one refused the same item, then its owner took it. The Specials stall's purchase (by a unit test of the allowed items) and the vault window's clicks (by its own test) weren't played.
- The redrawn skin: `cargo test -p bsk-client`; on an isolated stack, shots of a Paladin in it standing and walking in the Nexus, and firing right, down and up in the vault (the heave and the cut both seen).
- The statue: on an isolated stack (slot 2), in the Christmas Nexus, shots of the court at three camera angles (the default, north up, and from the path's side): no sign, rack or banner over it. Not tried: the Nexus outside Christmas (same layout).
- Pillow's skin: account 6 isn't in the test copy's data, so the gift runs first on the live server; the same code gave it to the test account for 2.7.5.
- The Woodland Labyrinth: 40 layouts checked whole (`WoodlandLabyrinthTests`), the server and client tests, every Shoot's shot exists, its wiki page read. On an isolated stack: the three forms fought and killed in turn with no exceptions, and client shots of the passages' roofs, the monsters, each boss and the Swarm Tree's stars. The fixed Docks and Crawling Depths sheets are checked by the new test, not looked at in play.
- The Realm Pass: on an isolated stack (slot 6) with the clock moved on (`/passadmin time`), both changes of season with a player online, Frostfall to Emberwake with the window open and Emberwake to Starfall with it shut: 47 and 56 tiers of both tracks paid once, the new season at 0 XP and not Gilded, the banner, the opening and its dismissal. All eight skins photographed walking and attacking, both pets hatched. Server tests (`PassBookTests` among them) and client tests pass. Not tried: the real midnight, with the Christmas Nexus ending at the same moment, as its clock can't be moved.
- The Arena: on an isolated stack, `/arenatest probe`: before, the Creation and the Colony were untouched after 90 s and 75 s; after, dead in 24 s and 29 s. 22 other Arena bosses, most of those remade in 2.7.5 among them, can be hurt too. `ClearStuck` seen ending a real wave with the Creation made untouchable for the test.
- The Arena's corner towers: a new test on the real map (the Proving Ground and 8 draws of each stage) and the server tests. On an isolated stack (slot 5), with temporary code starting half a wave's monsters in the towers, on the Needle: 14 were on the towers' floor at the start, none after a second or in the 88 s after, with no exceptions. Not tried in game: a player standing in a tower.
- Swapping weapons: on an isolated stack (slot 4), the bot with an ordinary account firing at the vault's Training Dummy and swapping two staffs each second. Before, it was disconnected at the first swap with the live logs' message; after, 25 swaps, 30 shots passed over, no disconnect and no desync logged. The client's side by unit tests (`swaps.rs`), not played on a slow connection.
