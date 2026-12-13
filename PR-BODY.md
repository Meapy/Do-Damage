Release 2.7.5: phone autofire aims at the nearest enemy, phones fill the whole screen and show more of the world, the Arena's stages leave far less lava, which now burns monsters too, and death replays show you in the blast that hit you. Deploys the client and the world server; nobody is disconnected.

## For players

### Phones and tablets
- **Autofire aims for you:** with Auto on and the aim stick let go, shots go at the nearest enemy within 13 tiles (aim assist's reach), and the dotted aim line points at it. With no enemy that near, they keep going the last way you aimed. Holding the aim stick still aims by hand, with aim assist as set in Options.
- **More of what's ahead:** playing by touch, you stand three quarters of the way down the world rather than just below the middle. The Touch tab in Options has its own Center on player switch to go back; the Graphics tab's one is for mouse play.
- **The whole screen:** on an iPhone the game left black strips at both sides and the bottom (where the notch and home bar are). It now fills the screen; the world runs under them, and the buttons, the top-left lists, the chat and the bar keep clear of them. The bar sits against the side away from the notch, so the world is wider.
- **More of the world:** a phone shows 20 tiles from top to bottom instead of 16 (near a 1080p monitor's 21.6). Chat that comes in while playing keeps to 4 lines across half the world on the left, off the move stick; tapping Chat or scrolling back shows the whole box.

### Arena
- **Less lava, more fighting:** the Shifting Ring's stages (waves 11 on) leave far more floor to fight on. Every stage built over lava (the Shattered Isles, Crossroads, Twin Moons, Orbits, Narrow Halo, Serpent Coil, Shattered Crown, Galaxy, Needle, Broken Rim and Archipelago) keeps a solid stone floor 11 tiles out from the middle, and its isles, bridges, roads, rings and arms are about twice as wide. The Twin Moons has three or four moons, the Orbits' rings never leave a thread of lava between them, and the Bloom, the Frostglass and the Ember Steps reach further out before the lava starts. The hardest stages still have the least floor, but at least two fifths of the room monsters spawn in, where some draws had a sixth.
- **Lava burns monsters too:** the Arena's lava (not its deep water) burns monsters, 4% of their health every half second, and they keep off it: they won't walk into it, slide along its edge instead, and one caught in it (the floor shifting under it, a knock) hurries out to the nearest floor. One held at the edge for 2 seconds crosses anyway, burning, so lava is never a wall to hide behind. A monster the lava finishes drops its loot for the nearest player. Bosses, Empowered bosses and monsters made for hurting ground are left alone. The Ember Steps' seams have a stone step over each side's middle, and the Lava Rivers' fords are two squares thick, so monsters can reach the whole floor without the lava.

### Game
- **Replays show you in the blast that hit you:** a death replay shows you a moment ahead of where the server last had you, as your own screen did, so shots line up with you. A boss's blast or strike (Aurel's divine lightning, a ground mark landing) is judged on where the server had you, though, so you could be seen dying a step or two outside the circle that killed you. Around each such hit the replay now eases back to the server's place, so you're standing in it as it lands.

## Details

### Phone autofire aims itself
Before, touch autofire kept firing along the last aim-stick direction and only picked the nearest enemy (at any distance) when nothing had been aimed yet and aim assist was on. Now, while autofire is on and the aim stick isn't held, it targets the nearest live enemy within `touch::ASSIST_RANGE`, whatever the aim assist setting, falling back to the last aim; the aim line follows the target (`Touch::auto_aim`). Desktop autofire is unchanged (mouse, or staff's `/autoaim`).

Files: `client-rs/app/src/main.rs`, `client-rs/app/src/touch.rs`, `client-rs/CHANGELOG.md`, `website/wiki/how-to-play.md`. Client only (the web client and desktop builds); no server change, nobody disconnected, no Redis data touched.

### Arena stages: less lava
Players found some stages more about staying on the floor than fighting the wave. Measured over 24 draws of each, the share of the fighting room (within the spawn radius, 22, outside the dais) that can be stood on was 19-38% for the Twin Moons, Crossroads, Shattered Isles and every tier 3 stage, with draws down to 15%. Now it is 43% at the least for tier 3 and 47% for the rest; the deep-water stages (Marsh, Tidal Ring) and the open ones are unchanged.

- `ArenaStages.CoreRadius` (11): the stages made of shapes over the lava (`Cored`) keep plain floor that far out, its edge marked with accent; the Archipelago's tree grows from its edge.
- Wider shapes: Shattered Isles' isles and bridges (5 wide), Crossroads' roads and outer ring, Twin Moons' moons, roads (10 wide) and count (3-4), Orbits' rings (about 5 wide, at least 7 apart, one broad band where only one fits) and spokes, Narrow Halo's halo and spokes, Serpent Coil's road (6 wide), Shattered Crown's isles and bridges, Galaxy's arms (about 7 wide, 4-5 of them), Needle's roads and ends, Broken Rim's rim, spokes (3-4) and size, Archipelago's isles and paths. Bloom 18 -> 24, Frostglass 20 -> 23, Ember Steps 22 -> 26 with wider cells.
- `ArenaSeason3Tests.EveryDrawIsSound` now fails a draw with less than 45% of that room standable (40% for tier 3); `BSK_STAGE_DUMP` also writes `summary.txt` with each stage's share.

Files: `source/WorldServer/core/worlds/impl/ArenaStages.cs`, `source/Tests/ArenaSeason3Tests.cs`, `source/AGENTS.md`, `client-rs/CHANGELOG.md`, `website/wiki/arena.md`. World server only (no message or client change): rolls with the deploy, nobody disconnected; a game under way keeps the stage it has and draws the new shapes from its next shift. No Redis data touched. The stage hints players read are unchanged (they still describe each stage against the others).

### Phones not centered on the player
Touch play has its own `touch_centered` setting (`touchCentered=`, off by default) beside the mouse's `centered`; `Settings::centered(touch)` picks one for the camera, the grave and the death screen, and the Center key toggles the one in use. It's in Options' Touch tab under the existing "Center on player" label, so no new translations. Existing players' saved `cameraCentered` is kept for mouse play; everyone on a phone starts off-center.

Files: `client-rs/app/src/options.rs`, `client-rs/app/src/main.rs`, `client-rs/CHANGELOG.md`, `website/wiki/how-to-play.md`. Client only, nobody disconnected.

### Arena lava burns monsters
Monsters walked through the lava unharmed, so it only ever got in players' way. Now (`core/worlds/impl/doomed/DoomedBattleArena.Lava.cs`):
- `World.MonsterShuns` (new, false outside the Arena): `Entity.ValidateAndMove` won't move a monster from ground it doesn't shun onto ground it does; it slides on one axis where that keeps it off, else stays put and tells the world (`World.MonsterHeldBack`). The Arena shuns its lava (`Burns`: hurting ground other than the stages' Deep Tide; not `!Sink`, as the moat's Crystal Lava sinks too and was missed at first) while the gates are shut, for all but bosses (`HealthBarBoss`, `Quest`), Empowered bosses and `ProtectFromGroundDamage` monsters. Held back `LavaPatienceMs` (2 s) on end, a monster may cross for `LavaCrossMs` (2.5 s).
- `TickLava`, during a fight: a monster in the lava moves out to the nearest firm floor at 4 tiles a second (not while crossing, Paralyzed or in Stasis), and every 500 ms takes 4% of its max health ignoring defense, credited to the nearest player (`Enemy.Damage` needs one; that player gets its loot).
- Stages: the Ember Steps' seams get a stone step at each side's middle (cells were sealed), the Lava Rivers' fords are 2 thick (1 rasterized with holes). `ArenaSeason3Tests` now also fails a draw where monsters, keeping off the lava, reach under 95% of the floor (every stage reaches 100% in all 24 draws), and `summary.txt` lists it.

Files: `DoomedBattleArena.Lava.cs` (new), `DoomedWorlds.cs`, `core/worlds/World.cs`, `core/objects/Entity.cs`, `ArenaStages.cs`, `ArenaSeason3Tests.cs`, `client-rs/CHANGELOG.md`, `website/wiki/arena.md`. World server only: rolls with the deploy, nobody disconnected; no Redis data.

### Phones fill the screen
`web/index.html`'s canvas covered only the safe area (`env(safe-area-inset-*)`), leaving black strips on an iPhone held sideways. It now fills the viewport; a hidden `#safe` element padded with the insets is read by `web::safe_insets` (a few times a second), and since iOS reports the notch's inset on both sides in landscape, the side away from the notch (from `screen.orientation.angle`, else `window.orientation`, both through `Reflect`) keeps only 16 px for its rounded corners. `hud::Layout` gets `safe` (`Layout::fitted` replaces `for_touch`): the bar's contents end at the right inset with its glass running on to the edge, its scale fits the height between top and bottom insets, the foot sits above the bottom inset, and `left()`/`bottom()` place the quest's health, the realm events, the boss history, the keys and the chat. `touch::Ctx::safe` keeps the round buttons inside; the camera centres between the left inset and the bar. `--safe l,t,r,b` emulates insets on the desktop (listed in `login::startup`). `PHONE_TILES_TALL` 16 -> 20; the chat's passing lines on a phone are capped at 4 rows and half the world's width.

Files: `client-rs/web/index.html`, `client-rs/app/src/{web,hud,touch,events,main,login}.rs`, `client-rs/AGENTS.md`, `client-rs/CHANGELOG.md`, `website/wiki/how-to-play.md`. Client only (the web client mostly; desktop unchanged without `--safe`), nobody disconnected.

### Replays: the server's own hits
Shoop's death saved #113 (Aurel, the Dawn Blade, 178 at 99 health) showed him outside the gold circle that took him. Decoded, the recording has the divine lightning bolt landing at (15.42, 15.04), radius 1.3, with the server's place for him (16.22, 14.49), 0.97 tiles in: he was hit by it. The replay showed him there `Sync::lead` (290 ms for this one, found from the shots that hit him) ahead along his track, carried on past his last place as he was moving: (17.36, 15.63), 2 tiles out. The lead is right for shots, which his client judges, but `from::HIT` hits (`Player.Damage`: blasts, strikes, `Strike.Land`) are the server's, judged on its own place for him.

`Sync::judged` holds those hits' times, and `Sync::lead_at(t)` eases the lead down to none over `EASE_MS` (500 ms) either side of each; the player's place (`Viewer::step_world`) and the keys use it. For #113 he's now shown at (16.52, 14.79) as the bolt lands, 1.13 tiles in. Shots and their hits are lined up as before.

Files: `client-rs/app/src/replay.rs`, `client-rs/app/src/replay/sync.rs`, `client-rs/CHANGELOG.md`. Client only, nothing recorded changes: every saved replay plays this way once the client updates. Nobody disconnected, no Redis data touched.

## Checks
- Arena lava: one run on an isolated stack (slot 3), a bot standing in `/god` through wave 1 on the Ember Steps with 75-120 monsters crowding it: on average 0.6 of them in the lava at a time, 4 at most, held-back ones crossing after 2 s, no errors in the log (from a temporary log line, since removed). After fixing the moat's Crystal Lava, missed at first (it's `Sink`, so it was taken for water; seen in game: monsters standing in it unhurt), a second run on the Galaxy: monsters held back at the moat lava's edge, 0.25 in it on average, 2 at most.
- Arena stages: `dotnet test source/Tests --filter Arena` passes (150); the stage dumps read before and after (`BSK_STAGE_DUMP`), every stage's floor share in `summary.txt`. Not played in game.
- Phone autofire: `cargo test -p bsk-client` passes (198). Not tried on a phone yet.
- Touch camera: `cargo test -p bsk-client` passes. Not tried on a phone yet.
- Full screen: `cargo test -p bsk-client` passes and the wasm build checks; on the iso stack, `--touch --size 852x393 --safe 59,0,59,21` and `59,0,16,21` shots in the Nexus show the bar, buttons, burger, chat and keys inside the insets, 20 tiles tall. Not tried on a real iPhone: which side `screen.orientation.angle` puts the notch on is from the spec, unconfirmed.
- Replays: `cargo test -p bsk-client replay` passes (a new test of `lead_at`); `lines_up_a_saved_replay` on #113 (`/fame/replay saved=113`) prints him 1.13 tiles from the killing bolt's centre as it lands, where he was 2 out before. Not watched in the client.
