Release 2.7.9: the Crucible goes on to ten floors, with five new champions, the Ice Tomb and 98 of Realm 2's monsters are redrawn, and the Key & Pet Storage takes Vials, Oryx's incantations and runes. Deploys the world server, the account server and the client; nobody is disconnected.

## For players

### The Crucible
- **Five more floors above the Apex:** the way up builds itself on past Vaelith to five harder champions, each a little harder than the last. Each has an arena that changes shape as the fight goes on, and one trick the whole fight turns on that you can use against them.
- **A way home from the fifth floor up:** once Vaelith falls, a portal to the Nexus opens beside the way up, and again after each floor above. From there on a climb keeps every floor it cleared, whether you leave by the portal or fall further up. Falling before the fifth floor is cleared still loses it.
- **VI. The Stormspire, Tavrex, the Storm Warden:** his lightning follows you and strikes where you lead it. Three charged storm rods strike him instead. The lights go out, and wires come alive across the floor.
- **VII. The Lightless Gallery, Nocthul, the Unlit:** the floor is a canvas flooded with ink, and wherever you walk turns to light. Light enough of it and he's laid bare. He turns the canvas over, and paints portraits that come after you.
- **VIII. The Wyrmcoil, Ouroveth, the Sky-Eater:** a serpent as long as the arena who bites the floor away. Burst the length of him a bite went into and it falls back. Then he swallows you, and you fight his heart from inside.
- **IX. The Gilded Table, Mirabel, the Last Wager:** she deals three cards, each a gain for you and one for her, and you pick by standing on one. There's a roulette wheel to ride, dice, and a marked card that catches her cheating.
- **X. The Summit, Caedryn, the First Climber:** he fights with your own class's craft, and dodging it puts him off balance. The tower's other champions come back beside him, there's one last stair to run while it falls away, and the sun comes up as you win.
- **Something to keep from each:** a Life or Mana potion for certain; a white bag, Tavrex's Conductor (Sorcerer), Nocthul's Brush (Ninja), Ouroveth's Fang (Summoner), Mirabel's Marked Deck (Trickster) and The First Climber's Band (a ring for any class); and a pet, Lil' Tavrex, Nocthul, Ouroveth, Mirabel and Caedryn.
- **Heard as well as seen:** all ten champions, the first five too, have music of their own, sounds for what they do, and a wordless voice as they speak. Ferrogrim marches to anvils, Nerissa sings, Pyrrhax has drums and shouting, Chronarch a clockwork fugue that's played backwards when he turns time back, and Vaelith a great organ that brings back the tune of each champion she calls up. You can hear the tide draw back, the hours about to strike and the gates coming up.
- **The first five champions, redrawn:** Ferrogrim is a walking castle with a furnace behind its gate, Nerissa rides her own wave, Pyrrhax carries a white-hot cleaver, Chronarch has a tower's clock turning behind him, and Vaelith has six wings of fire. Each has its other forms redrawn too, and all thirty of their shots are new and animated. Their pets wear the new look.

### The Ice Tomb
- **Redrawn from the door to the thrones:** Kaldrun stands in the glacier's own plate, Ysolde wears the northern lights and turns to an eclipse at half health, and Hrimgar's armour shatters off a frozen heart. The three Seal Keepers, nine monsters and the serpent under the ice, the relics, the seals and their lanterns, the coffins that crack as you come near, the thrones and the gate are all new, and the fourteen kinds of shot are bigger drawings that move. The pets match. Nothing in the fights changed.

### Realm 2
- **98 monsters redrawn:** the smaller monsters of all its lands and camps, the six newer gods of the Godlands with Loki's illusions and Fenrir's pups, and the Gilded Thief, Starborn Colossus, Blight Mother and Rime Herald with everything they bring. They were 8 or 16 pixels a side, many of them recolours of other monsters. Each is now its own drawing at 48 or 80, with its own strike. The smallest stand a little bigger so the detail shows; what hits them, and what they do, is the same. The pets and the Blight Mother's allies that look like them match.

### Your vault
- **Key & Pet Storage takes more:** what unlocks the way to a dungeon now goes in with your keys: the Vial of Pure Darkness, Oryx's incantations (the Inferno's and Elysium's among them) and the Sword, Shield and Helmet Runes. It holds as many of each as it does of each key, and "Store all" takes them too.

## Details

### The Crucible's floors VI to X
- What and why: asked for by the owner. Five champions after Vaelith, in the same climb, each a little harder: health 370,000 / 400,000 / 435,000 / 470,000 / 560,000, defense 72 to 80. The first five floors fight as they did, and look new (below).
- Server: `CrucibleRules.cs` (the floors, who goes on the board, each floor's music), `CrucibleWorld.cs` (the way home, banking floors, music), `BehaviorDb.CrucibleUpper.cs` (the fights and loot), one file a floor in `logic/behaviors/` (`Stormspire`, `Gallery` with `InkCanvas`, `Wyrmcoil`, `Wager`, `Summit`), `CrucibleArenas.cs` and `FloorMorph.cs` (the changing floors), `Player.CruciblePowers.cs` (the white bags). `/crucible up` (admins) walks a climber up every way, to test a whole climb.
- Client: `particles/storm.rs`, `ink.rs`, `wyrm.rs`, `wager.rs`, `summit.rs` (looks 132 to 136), `wager.rs` (Mirabel's cards on screen), `cruciblesky.rs`, `bosssound.rs`, a short fade between pieces of music (`audio.rs`), and new text in all ten languages. `SETUP-LOCAL.md` ("The Crucible's upper floors") has the rest.
- Regenerated by `tools/build_crucible.py`: the Crucible's XML (both copies), map, sheets and `types.json`; `client-rs/assets/manifest.json` by `tools/gen_rs_manifest.py`. The sprites are drawn in code (`tools/crucible/`), the music, sounds and voices made in code by `tools/crucible/boss_sound.py`; about 10 MB of MP3s come with them.
- The wiki's Markdown lists can nest now (`tools/build_wiki.py`).
- World server, account server (it serves the music and sounds, and the board) and client redeploy; nobody is disconnected. Older clients can climb: they draw the new floors plainly, and miss the new sounds and Mirabel's cards on screen.
- Redis: nothing to migrate. On the leaderboard, "conquered" now means all ten floors, so climbs from before this show as floor 5.
- `tools/testclient/film.py` is new: pictures of a scripted run of the client.
- Not done: the voices speak no words; recorded lines would need a paid voice service.

### The Crucible's first five champions, redrawn
- What and why: asked for by the owner, to bring them up to the upper floors' art. The five champions and their six other forms are 80x80 with a strike two cells wide (they were 32x32), a little bigger in the world (5.2 to 6 tiles, from 4.6 to 5), and never quite still. Their 30 shots are 32x32 with three frames each; the fast ones leave copies of themselves behind. Names, type numbers, damage, speed and the sizes that hit are as they were, so the monsters elsewhere that throw the same shots (Realm 2's) get the new look too.
- Files: `tools/crucible/first.py` is new (champions, echoes, shots); the old drawings are gone from `bosses.py` and `small.py`, and the sheet `CrucibleChars32x32` is replaced by `CrucibleFirst80x80`. `forge.py` no longer keeps a glow on empty space, which the client showed as a dark blot: that cleans up the upper floors' shots too. Regenerated by `tools/build_crucible.py` and `tools/gen_rs_manifest.py`.
- Every champion already dropped its Lil' pet (1 in 200): a test now holds all ten to it.
- Client and world server redeploy; nobody is disconnected. Older clients keep the old look.

### Music, sounds and voices for the first five champions
- What and why: asked for by the owner, so that floors I to V are heard as VI to X are. Five pieces of music (80 to 103 s, each a loop), 33 sounds, 20 lines of voice and a hit and a death each: about 12 MB of MP3s, made in code (`tools/crucible/sound_<name>.py`, `boss_voice.py`, `synth.py`) by `tools/crucible/boss_sound.py`. The tower's own theme now plays between fights.
- Server: these five fight with moving floors and marks that other places use, so the server says when something's heard: `ChampionSounds.cs` sends a `ShowEffect` that shows nothing (look 137). A `CrucibleFloor` tells its own beats (`Heard`), so a sound can't drift from its wave or bell; `Starfall` and `LeapStrike` take one for their landing. No fight changed. `CrucibleRules.Music` names the tracks, and `CrucibleObjects.xml` (both copies, from `tools/build_crucible.py`) the hit and death sounds.
- Client: `bosssound.rs` (look 137, cues 1 to 28, five more voices).
- World server, account server and client redeploy; nobody is disconnected. Older clients hear the music and the hit and death sounds, and ignore the rest.

### The Ice Tomb redrawn
- **What and why:** its art was 8 to 32 pixels a side and looked flat next to the Crucible's champions. The bosses and keepers are 80x80 now, monsters, relics and scenery 48x48, shots 32x32 with three frames, drawn with the Crucible's `forge.py`. Sizes in the XML are scaled so everything stands as tall as before; health, damage, patterns and types are untouched.
- **Files:** new `tools/ice_tomb/court.py` (the Court), `dead.py` (keepers, monsters, relics), `props.py`, `shots.py`; `art.py` keeps the floors, walls and three item icons, `pixels.py` is gone. `tools/build_ice_tomb.py`, `tools/gen_rs_manifest.py`, `draw_layout.py`. Regenerated: both copies of `IceTombObjects.xml` and `IceTombGrounds.xml`, the sheets, `manifest.json`. `IceTombChars16x16.png` and `IceTombChars32x32.png` are replaced by the 48, 80 and shot sheets. The Platinum Sword's, Edict's and Rimejaw's icons moved to the front of their sheets (`DoomedRealms.xml`, `CustomItems.xml`, both copies).
- **Rare, epic and legendary bosses:** the roll added a flat 25 to 75 to `Size`, which on the new smaller `Size`s would have more than doubled a boss. `<RollSize>` (`ObjectDesc.cs`, `Enemy.cs`) sets the step, 25 as before when absent; the tomb's and all ten Crucible champions' are scaled to their cells. `tools/build_crucible.py` and both copies of `CrucibleObjects.xml` too, with a test in `IceTombTests.cs`.
- **Elsewhere:** Realm 2's frozen monsters and the Ringborn throw some of the same shots, and Realm 2 places the same brazier and coffin, so they get the new look too.
- **Redeploy:** client and world server together (sizes are the server's, sheets the client's). Nobody is disconnected by the deploy; no Redis data.
- **Not done:** the floors and walls are the 8x8 ones they were.

### Realm 2's smaller monsters, gods and event bosses redrawn
- **What and why:** asked for by the owner. Every monster of `Realm2Objects.xml` that was drawn at 8x8 or 16x16 (98 of them) is now at 48x48, or 80x80 for the gods and the four event bosses, drawn with the Crucible's `forge.py`. Compared object by object with before, only pictures, `Size` and the big quests' `RollSize` changed: health, damage, shots, behaviours and type numbers are untouched. The old 8x8 ones stand somewhat taller than before; hit areas don't depend on `Size`.
- **Files:** new `tools/realm2/drawn/` (`kit.py` the shared body parts, `lands1.py` to `lands3.py`, `camps.py`, `gods.py`, `events.py`); `adapt.py` and `adapted.py` (the recolours) are gone, and the pixel maps in `art.py` and `camps_art.py` they replace. `tools/build_realm2.py`, `tools/gen_rs_manifest.py`. Regenerated: both copies of `Realm2Objects.xml`, the pets' and `CustomItems.xml` entries that borrow these pictures, `manifest.json`. `Realm2Chars8x8.png` and `Realm2Chars16x16.png` are replaced by `Realm2Chars48x48.png` and `Realm2Chars80x80.png`.
- **Redeploy:** client and world server together (sizes are the server's, sheets the client's). Nobody is disconnected by the deploy; no Redis data.
- **Not done:** the 69 at 32x32 (the lands' and camps' bosses, and the newest lands), the shots, scenery and grounds, and the original game's own realm monsters.

### Vials, incantations and runes in the Key & Pet Storage
- What and why: asked for by the owner. A consumable whose effect is `ChangeObject` (it opens a locked portal, or lights a monument) now counts as a key, next to those that make a portal. In `KeyPetStore.KindOf` and the client's `keypets.rs` `half_of`, which must agree; `KeyPetStorage.cs` says so when it refuses something else.
- World server and client redeploy; nobody is disconnected. With only one side new, these items just can't be stored or aren't shown. No Redis changes: they're kept in `keyPets.<account>` like any key.

## Checks

- The Crucible: a whole climb on an isolated stack, floor I to X, walking every way up and ending in victory (champions beaten with admin commands), then all five new fights with sound on, no errors in the world server's log. All server tests (1,040) and client tests pass, the browser client compiles, the wiki was built. Every sound the client names has its file, and every floor its music (tests).
- The redrawn champions: floors I to V on an isolated stack, each champion and its shots seen in its fight, no errors in the world server's log.
- The first five's music and sounds: floors I to V on an isolated stack with sound on, every phase of each fight; the client's log shows each track, cue, sound and voice as its moment came, no errors in the world server's log.
- Not checked: how hard the new floors are for real players, alone or in a group; the five white bags, the new pets, and Mirabel's "House Broken" in game. Nobody has judged the music by ear before this was written.
- `KeyPetStoreTests` names nine of these items as keys, from the game's own data. The client's storage tests pass, the world server builds without warnings, and the wiki's vault page was built. Not tried in game.
- Ice Tomb: the regenerated XML compared with the old, object by object: only textures, animations and sizes differ (`RollSize` came after). All 1,041 server tests and the client tests pass; the site and the wiki build. In game on a test server: the three keepers with their monsters and seals, the coffins, the Heart, and the Court frozen, awake and in its second forms with their shots and relics. The Sealed Door's gate and lanterns and the thrones were only checked as drawings.
- Realm 2's redrawn monsters: the regenerated XML compared with the old, object by object: only pictures and sizes differ. All 1,041 server tests and the client tests pass; the site and the wiki build. In game on a test server: about 40 of the 98 spawned in Realm 2, all the gods and the four event bosses among them, no errors in the world server's log. The rest were judged from their drawings, not in game; the matching pets weren't looked at in game.
