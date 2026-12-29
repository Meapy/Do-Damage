# Rust client

The game's client, "Do Damage" to players: in Rust, for Windows, Linux, macOS and the browser. It
replaced the original Adobe AIR client, with its art and server protocol. Browsers (and desktop clients built
for `https://dodmg.com/api`) reach the servers through the WebSocket bridge in `gateway`. Read
[../AGENTS.md](../AGENTS.md) first; [PARITY.md](PARITY.md) lists what the AIR client did.

## Build and run

```
cd client-rs; cargo run -p bsk-client        # desktop, development layout (a bare `cargo run` can't pick a binary)
cargo test -p bsk-client                     # includes the translation checks
python tools\build_client_rs.py              # build\client-rs\native: exe + assets\
python tools\build_client_rs.py --web        # build\client-rs\web: index.html + wasm + assets/
```

The package is `bsk-client`, its binary `betterskillys` (`target/<profile>/betterskillys.exe`). A
fresh worktree's first release build takes about 5 minutes.

- **Releasing to players** (ask the owner first; ../AGENTS.md, Git, "Releasing"): on the release
  branch raise the version and name the changelog section, then squash-merge its pull request. The
  merge deploys it: GitHub's `client` job runs `deploy.py --publish-only`, which, when
  `client-rs/` or `assets/` changed since the server's newest release, builds with
  `--account https://<site>/api --package --publish` and stops the deploy if the version wasn't
  raised. It writes `dist\Do-Damage-windows.zip` (the website's download) and the release's files
  (only the blobs the server lacks, `bsk-publish --known`), and the `deploy` job puts them on the
  VPS at `<account>/client/`. Never publish without `--account` (the script refuses): a build
  without it has `http://127.0.0.1:8080` built in and strands players. Desktop clients switch at
  their next portal or on the menu; browsers at the next page load.
- **Versions:** `[workspace.package] version` in `Cargo.toml`, or `[workspace.metadata] release`
  for a four-part one (1.1.3.1, baked in as `BSK_VERSION`; it must extend the version). Every
  version needs a `CHANGELOG.md` section (a test checks), and `--publish` refuses while
  `## Unreleased` is left.
- **Updates:** `--package` and `--publish` builds carry the update key (`build/client-update.key`);
  they check `<account>/client/` (`update.rs`), download changed files in the background and hand
  over at the next portal (`--resume`, passing the login, the portal's key, the window and the
  chat on a pipe). Other builds never update. `bsk-update` is the release format, `publish` the
  tool. To try it: `--account http://127.0.0.1:8082 --publish --publish-to build/iso1/client`.
- **Web:** needs `rustup target add wasm32-unknown-unknown` and `wasm-bindgen-cli` at the
  `Cargo.lock` version (the script says). Each compressible file gets a `.gz` and `.br` beside it,
  which the gateway serves. Every file is fetched with a content hash as `?v=` (the page names the
  module's, wasm's and manifest's; the manifest's `versions` each asset's), so updates download
  only what changed; the gateway caches `?v=` files for good and the page `no-cache`. The game
  reports assets (`window.bskAssetLoaded`) and readiness (`window.bskReady`) to the page.
  `.claude/launch.json` has `client-rs-web`, a gateway on 8095 for isolated stack slot 1.
- **Keys in the browser:** winit cancels key presses on the canvas; `web.rs` hands back the
  clipboard keys, reload, tabs, zoom and the developer tools, and clipboard text comes through the
  page's events (`textedit.rs` `clipboard`). To test, dispatch `KeyboardEvent`s (with `code`,
  Control first) and `ClipboardEvent`s on the canvas; the built-in browser pane leaves `code`
  empty for some keys, draws about two frames a second in the background (wait a second between
  steps on the sign-in screens) and can't go fullscreen.
- **Touch in the browser:** the pane's `resize_window` mobile preset reports a touch phone, but its
  clicks still arrive as the mouse (which turns Automatic touch play off). To try touch, dispatch
  `PointerEvent`s with `pointerType: "touch"` (`pointerdown`, `pointermove`, `pointerup`, a
  `pointerId` each) on the canvas, or play by `--touch --fingers` on the desktop. A phone held
  sideways is about 844x390 CSS pixels: on a 125% display `--size 1319x610` gives that (a
  1055x488 window), and `--fingers` positions are in that window's pixels. A minimap drag saves
  the turned view in the owner's settings: copy `settings.txt` first and put it back after.
  A synthetic `pointermove` needs `button: -1` (else winit takes it for a button press) and
  `coalescedEvents: [itself]` (winit reads only the coalesced list where the browser has one), or
  the finger never moves. The front screens can't be tried by `--fingers`: a test window in the
  background gets about one frame there, so the script never runs; use the browser.
- **A new flag** must also be listed in `app/src/args.rs` (`ALONE` or `VALUED`; a test looks for
  ones that aren't): the client refuses any other, and the run then stays on the main menu with no
  sign-in and nothing in the log.
- **A whole phone, emulated:** drive a headless Edge over the DevTools protocol (Node has
  `WebSocket`; `--user-data-dir` must be a full path): `Emulation.setDeviceMetricsOverride`
  (844x390, scale 3, mobile), `setTouchEmulationEnabled`, `Input.dispatchTouchEvent` for real
  fingers. It isn't Safari: for an iPhone, delete `navigator.vibrate` and the fullscreen API
  before the page loads. Delete `ResizeObserverEntry.prototype.devicePixelContentBoxSize` too, or
  the emulated scale never reaches winit. `touchEnd` lifts the points it lists, not the rest.
  Count animation frames after each step: an exception thrown in a frame stops the game for good
  with the picture still up, so a screenshot alone looks fine. No keyboard opens there: once
  `document.activeElement` is the page's `input`, set the metrics again about 210 pixels less tall,
  as Android's keyboard shrinks the page, and check the input still has the focus a second later
  (type with `Input.insertText`). Wait for `window.bskReady` and for `#loader` to go before the
  first tap, and serve the build with the gateway: Python's `http.server` drops some of the
  hundreds of downloads. With builds running beside it the headless page can stop drawing.
- **Window title** is "Do Damage", never "betterSkillys". Settings and the
  saved login stay in `betterSkillys-rs` folders.

## Languages

English is written in the code (`app/src/i18n.rs`); German, Spanish, French, Italian, Dutch,
Polish, Brazilian Portuguese, Russian, Turkish, Ukrainian, Japanese, Korean, Chinese (`zh`
Simplified, `zh-tw` Traditional), Vietnamese, Thai and Indonesian are tables in `app/lang/<code>.json`,
built in. The player picks one in Options, Language (`language=<code>`), else the system's is
used. For text players see:

- Wrap it where it's drawn: `tr("Play")`; `tf!("Level {level}", level)` for values (named, so a
  language can reorder them); `tn!(count, "{n} day|{n} days")` for counts (Russian, Ukrainian and
  Polish give three forms, Turkish may give one); `mark("Move up")` in a `const` table with `tr`
  where it's drawn. Never build a sentence from pieces: give each whole line its own key. Put the
  literal right inside the call (`if a { tr("Yes") } else { tr("No") }`), where the test finds it.
- Add the English line as the key in **every** table, translated as a native player would write
  it: the game's own words, the language's quotes and spacing (French « … » with a no-break space
  before `!?:;`, German „…“), short enough for its button. Keep `{name}`s, `/commands`, key names
  and numbers. `cargo test -p bsk-client i18n` fails on a missing or unused line, a differing
  `{name}`, the wrong number of forms, or a character the language's font lacks.
- One English word with two meanings needs two keys: `tr("metal::Gold")` shows as "Gold" in English
  and leaves plain "Gold" for the currency.
- **Fonts:** Myriad Pro lacks Japanese, Korean, Chinese, Thai and part of Vietnamese, so those use Noto
  Sans (`assets/fonts/noto/`, cut down by `tools/build_fonts.py`, which keeps
  the common characters and every one the tables use). Korean, Japanese and Chinese have no bold
  file, to keep the download small: `text.rs` (`thickened`) makes it from the regular. When the font test names a missing character,
  run that tool on a folder of the full fonts from github.com/notofonts. A language's font is loaded
  when it's picked; another script in chat loads its font then, blank until it's there
  (`text.rs`, `Fonts`).
- **Wrapping:** split text with `text::pieces` / `text::words`, never at spaces alone: Japanese and
  Chinese have none.
- **Thai:** its marks stack, which `text::shaped` sees to as letters are drawn (draw text through
  `Text`, never letter by letter), and it has no spaces between words: after changing a `th.json`
  run `python tools/thai_breaks.py`, which marks where lines may break (a zero-width space, never
  drawn; names get none). The client's tests say when lines aren't marked.
- **Typing:** input methods work on the desktop (`App::input_method`, `WindowEvent::Ime`), only
  while a text box has the keys, so they don't swallow the movement keys; a new kind of text box
  must count in `boxes::takes_keys`. In a desktop browser winit has no input methods yet.
- German and Russian run a third longer: `Ui::label_fit` and `button` shrink a line to fit; check
  new windows with `--lang de` and `--lang ru` in a `--shot`, and wrapped text with `--lang ja`.
- **The game's data and what the servers send** (`app/src/content.rs`): item, monster and place
  names, descriptions, quests, speech, messages. The servers and the XML stay English; tables of
  their own, `assets/lang/<code>.json` (`names` and `lines`, English to the language's own; the
  manifest's `texts`), are loaded for the language in use.
  - Names: `GameData::rename` puts them in every `display_id`, so draw that. `desc.english` is the
    name as the data has it: compare with that or `desc.id`, never `display_id`, and search with
    `desc.called(query)`. A name from an object's stats goes through `content::object_name`.
  - Text in the XML: `content::line`. Messages: a new field players read goes into
    `content::localise`; code that acts on a server's wording must read it before (as `Game` does
    with `Text`, which is left to `add_chat`). Players' own chat is never translated.
  - New content or server lines: `python tools/lang_content.py --missing` lists what the tables
    lack (shown in English until then); add it to all 17 in the same commit, using the names as
    the table has them, and `--prune` what the game no longer has. A line filled in by the server is
    kept with numbered holes ("{0} has joined the guild!"), found again by its pattern, so write
    server lines as one whole interpolated string, not joined pieces (a choice in a hole, `(n == 1 ?
    "item waits" : "items wait")`, becomes a line for each answer; what can't be read out of the code
    goes in the tool's `JOINED`). To find what a screen still shows in English, play it with
    `RUST_LOG=debug` and look for "not translated" in the log. Then run `tools/build_fonts.py`,
    list a new language's file under `texts` in `assets/manifest.json`, and run the client's
    `content` tests (holes, fonts).
- Not translated: player names, the What's New window and the logs. A goal's tier and Overdrive
  names are the client's own (`community::SERVER_NAMES`).

## Gateway (browser play)

`bsk-gateway` serves the web build and bridges to the servers on one port: `/api/<path>` to the
account server, `/ws/<host>:<port>` a WebSocket carrying the world server's TCP stream, only to
`--allow`ed servers (`--allow <public>:2051=127.0.0.1:2051` maps one to the other, as on the VPS).
`--world-state <dir>` (`build/live`) routes each bridge to the world server slot its Hello belongs
to, as `tools/world_proxy.py` does (`gateway/src/world.rs`). It binds 127.0.0.1 unless `--bind`
says otherwise; opening it to players is the owner's call. On the VPS it runs in slots
(`bsk-gateway@a`/`b`/`c`): `/healthz` answers `ok <bridges>`, and SIGUSR1 makes it hand over (503
there, exits once its bridges close or after `--drain-limit` seconds).

```
cargo run -p bsk-gateway -- --web build/client-rs/web --account http://127.0.0.1:8080 --allow 127.0.0.1:2051
```

## Testing against the servers

Only ever against an isolated stack. If another session holds the default one (6380/8081/2052),
start your own slot; in a worktree, copy the data from the main checkout:

```
python tools\testclient\iso_stack.py --slot 1 start --data-from <main checkout>\source\Redis\data
cargo run -p bsk-bot -- --account http://127.0.0.1:8082 --credentials <main>\test-account.local.txt --seconds 60
cargo run -p bsk-bot -- --account http://127.0.0.1:8095/api --gateway ws://127.0.0.1:8095/ws --credentials ...
python tools\testclient\iso_stack.py --slot 1 stop
```

- `--aim auto` sends `/autoaim`, which is a toggle the account keeps: the next run turns it off (the
  chat line says which). `/god` heals after each hit but doesn't stop one burst from killing: don't stand
  on a boss that fires rings (`/empower`, then `/tppos` a few tiles away).
- `iso_stack.py start` makes Tester (account 1) an admin, so `/dungeon`, `/tq`, `/empower` work;
  with no account 1 in the data (a fresh stack, or `--main-data` from a worktree) it says so: use
  `--data-from <main checkout>/source/Redis/data`, which only counts while `build/iso<N>/redis` has no
  `appendonly.aof` of its own. Start a client only once the world
  server takes players: port 2052 (plus the slot) listens and its log (`build/iso<N>/ws/ws.out`)
  has `NexusGuide.OpenDungeon` (`RealmManager.Restore` or `opened again` don't always show).
  Before that the account server lists no world servers and the client stops at the server list,
  and a client started the moment `start` returned has hung at sign-in: give it about 8 s.
- `start --map-event none` plays the everyday maps in December, `--map-event Christmas` the snowed-in
  ones in June.
- Each `start --data-from` copies the data again: changes made to the test copy are lost.
- A world server that dies at start with `SocketException (10048)` in `ws.out` found its port
  taken, sometimes by another program's outgoing connection (`netstat -ano` shows the port as a
  local one, ESTABLISHED to some server): stop the slot and start the next one.
- `no account 1 in this stack's data` right after a start with good data, and `bind: No such file or
  directory` in `redis.out`: Windows has reserved the slot's Redis port (`netsh interface ipv4 show
  excludedportrange protocol=tcp`; the ranges change with a restart of the PC, and one can cover
  every low slot). Take a slot past the range: `--slot 22` for 6402 when it ends at 6401.
- `/realm` goes into the Nexus's Realm 2, as `/godlands` does, not a classic realm (no portal
  leads to one: `/realm classic`, admins only). Realm 2 has every realm event as a land: bring
  one with `/realm2 next <land> [empowered]`, then `/realm2 last` to stand beside its arena
  (`/realmevent ... here` does nothing in there; hold `d` 2.5 s, then `w` 1.3 s, to walk in to its
  boss), and
  `/smite <radius> <damage>` to wear it down (`/nothing` lines pad `--say` out to wait). It closes
  after 11 lands, so test at most 10 a run.
- No server is needed for the menu and sign-in screens (`--account http://127.0.0.1:1 --shot ...`)
  or a death replay (`--account http://127.0.0.1:1 --replay <file>`; it starts once the game has loaded,
  so a `--shot-after` under 20 may show its first frame).

### The bot

To film many skins at once, give guest accounts a character in each (`--skin`) and run a bot apiece,
shooting at a spawned Pirate with millions of HP (a Sheep isn't an enemy); `/removepet` first, as pets
hide them. The first `--say` line can be lost, so start it with `/god;;`; so can a `/tppos` just after
joining a fresh stack: send it twice.

`bsk-bot` logs in, joins the Nexus with the first living character (`--char <id>` picks one, or it
makes a Wizard; `--char new` makes a character of `--class` even when the account has living
ones, as Tester's two slots are full on the copied data: free one with `/char/delete`) and follows Reconnects through new connections; it exits non-zero if
disconnected. The second form above goes through the gateway, as a browser does. Every 10 s it
logs the server's ping and the gaps between NewTicks. Its flags:

- `--say "/godlands;;/god"`: lines (split by `;;`) 3 s apart after each join. God mode is lost
  with each world change, so `--say` it after joining (`"/gear;;/arena;;/god"`); `/god` is a
  toggle (a second one turns it off), and nothing else takes it away meanwhile. God mode
  (Invincible) lets shots pass through you, so the client sends no PlayerHit: leave it off to
  test what happens when you're hit. From Git Bash, prefix `MSYS_NO_PATHCONV=1`, or `/godlands`
  is said as a Windows path.
- `--say` also takes the Marketplace window's messages: `!browse` (listings, ids and our tax),
  `!buy <id>`, `!takeback <id>`, `!collect`, `!sellvault <chest> <slot> <price>`; `/sell` lists from the
  inventory. `/give` drops a bag the bot doesn't open: write its `items` in Redis instead, offline.
- `--wander <tiles>`: walk a circle, for load tests (accounts from `/account/register`).
- `--fight`: play like a player (`bot/src/fight.rs`): circle the nearest enemy at weapon reach,
  shoot at the weapon's rate, use the ability, avoid hurting ground. `--class <name or 0x type>`
  for a new character (by name only the first classes, the Bard and the Vaelith: give the others
  by type, as `0xD24B` for the King, from its `<Object type>`), `--view <tiles>` for its sight. It reads the game's XML from `assets/`
  beside it, or the repository's. It uses the ability it has equipped, and `/give` only drops a
  Soulbound Loot Bag, which the bot doesn't open: to fight with a given item, write it into the
  character's `items` in the stack's own Redis while it's offline (`HGET char.<account>.<char>
  items`: two bytes a slot, little-endian, 28 slots, slot 1 the ability; from Python use a socket, as
  `redis-cli` on Windows turns each 0x0A byte into two, and a wrong length closes the connection at `LOAD`), then join with `--char <id>`. The
  vault's Training Dummy (1,000,000 health, not Invincible) is an enemy too: the bot may fight it
  rather than what you `/spawn`, and it has the most health of anything there. Every class gets
  `ServerPlayerShoot`s, so their count at the end doesn't show a power's own shots: to see one
  fire, put a temporary `Console.WriteLine` in it and read `build/iso<N>/ws/ws.out`.
  The Nexus's XP ducks it doesn't hit: `/smite 13 999999` from the spawn kills the nearer ones,
  and `/smite 60 1` counts those alive without killing any (about five others count too).
- `--enter "Wine Cellar Portal;;Oryx's Sanctuary Portal"`: take the first portal with each id,
  once each (with `/tq` and `/smite` it walks the Oryx chain).
- `--vault "put <inv> <chest>;take <chest> <inv>;hardput <inv> <chest>;hardtake <chest> <inv>;movechest <number from 0> <1 Hard Mode, 0 garden>;swap <inv> <inv>;use <inv>;upgrade;buychest [gold];goto x y;wait <s>"`: vault
  moves in turn. In the vault (`--say "/vault"`, with `MSYS_NO_PATHCONV=1` from Git Bash) its
  chests are out of sight of the spawn (47, 75): start with `wait 5;goto 47 62;goto 47 50;goto 47 40`
  or no move ever runs, and for `hardput` and `hardtake` (the vault's first Hard Mode chest, in the
  court to the east) `goto 47 62;goto 47 54;goto 72 54`. `--hard` with `--char new` makes the new character Hard Mode.
  `swap` works in any world, between your own slots (254 and 255 are the health and magic potion
  stacks: `swap 4 254`), as does `use` (a refused item answers `InvResult` 1 and says why in chat;
  one used answers nothing); each move logs the server's `InvResult` (0 done, 1 refused).
- `--arena-vote "5;0"`: vote at each Arena break (1-5 a combine pick, 0 Next) and log `ArenaVotes`.
- `--visit-answer yes|no|wait`: answer `/visit` requests, logging each.
- `--ping "1;3"`: ping those kinds (0 look, 1 danger, 2 go, 3 loot, 4 help) and log every
  `PingShow`; `--ping ""` only listens.
- `--death-fame`: ask for the Records' Death fame every 3 s in game and log it (base, total, the
  bonuses met). `--linger`: stay at the grave as a ghost on dying (the bot says it can, as the
  client does). A ghost's asks go unanswered (`GhostMessages`), so the last figure logged alive is
  the one to compare with the death's `/char/fame` (`accountId`, `charId`). To die on cue, a second
  admin bot in the same realm `/kill <name>`s it; `/killall` outside the vault needs the account's
  `admin` flag (`HSET account.<id> admin 1`), not only rank 6.
- `--shots`: log every enemy volley seen (monster, projectile id, count, spread, angle, damage):
  `/spawn` a monster in a `/vault` to check its behaviour. Thrown bombs and other ground blasts aren't shots: their
  bursts show only as `Aoe` in the message counts logged at the end.

### The client's scripted flags (desktop only)

| Flag | What |
|---|---|
| `--credentials <file>` | Sign in with the file's `email:` and `password:` and play the first character in the list (a new Wizard if none); never saved |
| `--stay` | With `--credentials`: stop at the character list |
| `--screen <name>` | With `--credentials --stay`: show `home`, `account`, `discord`, `discord-code`, `sprites`, `sprites-mine`, `sprites-review` (needs an admin), `sprites-item:<item id>`, `class:0x<type>` (a class's page, every skin and price), `replay:<account>:<char>` (that death's summary, then its replay), `replay:s:<n>` (death saved number n's replay) or `legends:<tab>` (`week`, `month`, `all`, `recent`, `saved`) |
| `--replay <file>` | Play a saved death replay (`.bskreplay`) over the first screen, signed in or not |
| `--no-update` | Don't look for or install updates |
| `--bench` | No vsync or frame cap, and every 2 s the frame rate, slowest frame, CPU time by section and draw calls in the log (measure a release build) |
| `--shot <png> --shot-after <seconds>` | Save one frame, then quit |
| `--size WxH` | Open the window at this size (physical pixels) |
| `--safe l,t,r,b` | With `--touch`: keep those edges clear, as a phone's notch and home bar (`52,0,16,21`: an iPhone sideways, notch on the left) |
| `--touch` | Play by touch: the touch controls, the phone layout (a window under 560 pixels tall at 100% scaling), the Touch tab, the window's touches as fingers |
| `--fingers "down@ms:id:x,y;move@ms:id:x,y;up@ms:id:x,y"` | With `--touch`: fingers on the screen, timed as `--mouse-script` is, at the `--shot` picture's pixels (not `--size`'s) |
| `--look off\|glow\|vivid\|all` | The glow and colours for this run, whatever the options say |
| `--brightness <percent>` | The world's brightness for this run (50 to 150), whatever the options say |
| `--lang <code>` | Use that language for this run |
| `--walk-to x,y[;x,y...]` | Walk to world positions in turn |
| `--hold <key>:<ms>` | Hold keys in turn, one key a flag (repeat the flag; a list in one is ignored), from the first world joined: `w a s d q e r o z 0 1`-`8 space hp mp`, `f` fires toward `--aim`, `i` toggles autofire, `-` waits |
| `--cast <ms>` | Use the ability that often while the `--hold` script runs, so it can be cast walking (a Blademaster's cuts follow the walk) |
| `--aim <degrees>` / `--aim auto` | Where `f` fires, or at the nearest enemy (turns on `/autoaim`, which needs an admin) |
| `--mouse x,y` | Put the mouse there and ignore the real one: tooltips, aiming |
| `--mouse-script "down@ms:x,y;move@ms:x,y;up@ms:x,y;right@ms:x,y"` | Mouse steps after joining (also `middle`, `mdown`, `mup` for pings), timed from the first world joined; with `--stay` from the character list, the main menu or a `--screen class:0x...` page instead |
| `--say <text>` | Chat lines or commands split by `;;`, each once another world is joined or 3 s after the last |
| `--npc <class>` | Open that NPC's window once in the game (`GuildBoard`, `PotionStorage`, `KeyPetStorage` in a vault, `Vault` in a vault, `ScryingGlass`, `CommunityGoals`...); `MarketNPC:<tab>` opens the Marketplace at `browse`, `wanted`, `sell`, `mine`, `offers`, `box` or `history`, and `Forge:<tab>` the Divine Workbench at `shards`, `sell` or `realmforge` |
| `--champions <board>` | Open the Champions board at that board |
| `--chat <channel>[:text]` | Open the chat box on `all`, `local`, `guild` or `party`, with the text typed in |
| `--quests <tab>` | Open the quest log at `daily`, `weekly`, `monthly`, `login`, `achievements`, `first` (a new account's First Steps) or `customize` |
| `--pass <tab>` | Open the Realm Pass at `rewards`, `earn`, `looks`, `pets`, `perks` or `next` (a season's last week). A season's opening covers it until dismissed. `/passadmin time <hours>` moves the pass's clock for the whole server until it restarts; the Christmas Nexus keeps the real one |
| `--options <tab>` | Open Options at `controls`, `gameplay`, `graphics`, `visuals`, `crosshair`, `sound`, `touch` or `language` |
| `--effect <type>` | Show that `ShowEffect` type on you every half second (40: a boss's arrival mark, every 1.5 s; 101 and up: the Necromantic, Ascendant and Father looks, `relic::look`, 133 to 138 the ward's; 140 to 148: the halos' forcefields, tier 0 to 8; 2xx: look xx, for the looks from 39 on (281 to 303: the Realmforged items' powers, `particles/realm.rs`; 304 to 308: the Black Between's gear, `particles/between.rs`, every 1.5 s; 309 and 310: Kheperu's end in the Duat, there too; 311 to 317: the Duat's gear, there too, each once through: 311 the cannon's cone, 312 the seal's heart, 313 to 315 a wall rising, struck and falling, 316 the ka stepping out and back, 317 the Stabilizer; 322 to 324: the Azure Tempest Seal's storm, an arc and its thunderclap, 322 the whole storm every 5 s); 243 plays the Vial of Cascading Dusk's whole cascade and 305 the Trinity Trap's whole throw, every 4 s, 309 Kheperu's swell and pop every 6 s, 310 the pop every 3 s) |
| `--type <text>` | Type into the first NPC prompt, the guild board, the forge's, vault's or Key & Pet Storage's search, the Marketplace's price or the Scrying Glass's chat |
| `--display-of <text>` | Open on the display that window is on (Windows only; by default Visual Studio Code's) |

Runs with `--shot`, `--hold` or `--mouse-script` open without taking focus. A run without
`--credentials` signs in with the owner's saved login (their email on screen): don't share those
shots. Every run shares the owner's settings (`%APPDATA%\betterSkillys-rs\settings.txt`), and a
setting a test changes (an Options switch, the chat's Show in chat list) is saved there for their own
game: put the line back after the run (or delete it, for the default). To keep a run off both,
set `APPDATA` to a scratch folder for it: settings and the saved login are then read and written
under `<that folder>\betterSkillys-rs` (how "Remember me" is tested: write `login.txt` there,
the email and a token or, as older versions kept it, the password, then run without
`--credentials`). `RUST_LOG=info,betterskillys=debug` logs every chat line (`chat <name>: <text>`), and the
log's `sent: {...}` lines show each message sent.

Example, the Arena (portal in the shrine's floor north-west of the spawn; monsters come 60 s in):
`--walk-to "62.5,56;62.5,40;52,40;36,40;34.5,31.5" --hold 0:200 --hold -:6000 --hold f:100000 --aim auto --shot a.png --shot-after 95`.

### Pitfalls

- **A build that fails to link** with `LNK2019` naming the client's own functions (`...llvm.<number>`)
  has a stale incremental cache, not a fault in the code: delete
  `client-rs/target/debug/incremental/betterskillys-*` and build again.
- **Git Bash:** use `MSYS_NO_PATHCONV=1` and `C:/Users/...` paths for `--credentials` and
  `--shot`: a `/c/Users/...` path stays on the sign-in screen or saves nothing.
- **A monster that isn't drawn** shows only its shadow and health bar, with nothing in the log (its
  picture is past the end of its sheet, or the sheet isn't in the manifest): after new art, look for
  the monsters themselves in a `--shot`. In `assets/manifest.json` an animated sheet's `sheet_w`
  and `sheet_h` are one character's block (56x8 for a row of 8x8), not the whole sheet's.
- **Comparing frame rates:** give the old client the old assets: it reads the checkout it's started
  in, so unpack `git archive HEAD assets client-rs/Cargo.toml` somewhere and start it from there.
  Compare `v.objects` (or the section you changed) and `tri verts`, not only fps, which swings by a
  third with what else the PC is doing, and run old and new in turn. After a `pointer shown` in the
  log, drop the rest: someone's mouse came into the window, and a click walks the character off.
- **A hitch in the Arena:** its rounds are drawn at random, so to compare two builds deal both the same
  ones: in throwaway copies (`git archive`), seed `DoomedBattleArena._planner` and set `count` in
  `SpawnWave`, run a stack for each, and read the "slowest frame" after "Wave 11 has begun" with
  `--bench --say "/arena;;/arenatest wave 11;;/god;;GO"`. Time them one after the other with nothing compiling.
- **Timing the browser client:** serve each build with its own gateway and drive a headless Edge
  (`--disable-frame-rate-limit --disable-gpu-vsync`; it uses the real graphics card), wrapping
  `requestAnimationFrame` before the page loads to time each frame. `window.bskLogin` signs in but
  stops at the character list: click a card, or what you type goes in its search box and you time
  the menu. Separate runs differ by 20% with what else the PC does: for a small change, build a
  throwaway client that switches it on and off every 128 frames and compare neighbouring stretches
  (wrap `GPURenderPassEncoder.prototype.draw` to tell them apart), and take a CPU profile
  (`Profiler.start`; the wasm keeps its function names). What costs there is the bytes sent each frame
  (`writeBuffer` and wgpu's copy for it: 30% of the work in the Nexus's forest), not draw calls:
  joining 168 into 46 saved nothing, a corner of 32 bytes instead of 56 saved 1.3 ms of 7.6. Try
  WebGL2 too, with `navigator.gpu` hidden before the page loads.
- **The camera's angle is saved** (`cameraAngle` in `settings.txt`): delete the line for the angle
  players start at (315 degrees). Models show their backs from the other side; sprites never do.
- **A `--shot` that opens black** may be 1x1 pixels: the window had no size then (seen when a client
  started the moment the last one quit). Check the picture's size, leave 5 s between runs and take
  it again.
- **Window size changes from run to run** (1280x800 without `--size`; `--size 1280x720` gave
  2560x1369 once and 1024x576 on a scaled display): take a `--shot` first and read `--mouse` and
  `--mouse-script` positions off that run's size, or the aim lands off the floor. An ability aimed
  at the HUD bar or off the floor is refused without a word.
- **Which character plays:** check the class in the first shot's character card before changing
  one for a test (on the copied data `--credentials` played Tester's character 2, not 1); or
  change both, or take the others out of `alive.1` (The test copy's data, below).
- **Abilities:** `--hold space:<ms>` doesn't always send it (3 of 7 runs with the same flags; never
  for a Mechanic's blueprint in the vault): check the log for `sent:` naming `UseItem`, and MP in
  the shot, before reading anything into it; one run that sends it is enough. However long it's
  held, it's one cast: for several, alternate `--hold space:100` with `--hold -:<ms>`. A refusal
  with a reason comes back as a `chat *Error*: ...` line in the log. To use an inventory item,
  put it in slot 2 and `--hold 2:100`: the owner's settings leave slot 1's key unbound. Even a sent
  `UseItem` may do nothing: the server keeps a halo's, ward's, wings' or turret's cooldown across
  an item swap (`_abilityReadyAt`) and refuses inside it without a word, so an ability equipped
  by a scripted double-click and cast in the same run can leave MP full. Test an ability's logic
  with a server unit test rather than spending runs on it (`RealmLinesTests` casts every
  Realmforged form), and look at a power's effect with `--effect 2xx` (3xx for the Black
  Between's and the Duat's). The ability's own data comes from the checkout the client runs in
  (the log's `assets:` line): run a worktree's client from the worktree's root, or the main
  checkout's XML has no such item and the slot shows empty. On the copied data
  Tester's character 2 already carries a Realmforged blueprint (Overclock, rank I).
- **The Divine Forge's window** opens anywhere with `--npc Forge` (`Forge:realmforge` at that
  tab), but the server only forges for someone standing at it: add `--say "/forge"`. Tester has
  no fame and an empty forge storage on the copied data: set `fame`, and `forgeShards` (24
  little-endian int32s: the 8 shards, Realmstone, then the 15 cores) through `redis-cli -x`.
- **Looking at monsters:** Tester's character on the copied data is a Mechanic, and its turrets
  and pet kill what you `/spawn` in a vault within seconds (a Court boss inside 20 s), and the
  monsters crowd onto you. For a sprite's look, render the sheet with an outline instead
  (`outlined` in `tools/crucible/forge.py`); for a shot in game, take it a few seconds after the
  last `/spawn`. An Empowered boss made with `/spawn` has none
  of its soul attacks: raise it with `/empower <name> [health %]`. For a target that lasts, give it the health:
  `/spawn {"spawns":[{"name":"Skull Shrine","hp":5000000}]}`. A quest
  monster larger than its `Size` is a rare, epic or legendary roll (`RollSize`), one in five. The Ice Tomb's Court needs no seals broken: in the
  tomb, `/spawn` the (Elder) Court Heart, which turns the floor, and any of the three, who wake at once with no
  Heart of Winter near. `/smite` passes over `Static` things, that Heart among them: shots or a pet break it. For the real
  way in, `/tq` each seal, `/smite 40 300000` twice 6 s apart (its keeper, then the seal), then `/tq Court Gate`:
  the hall rises only with somebody at the Sealed Door, and `/tq Court Heart` works some 15 s later (keep the
  pet out, to break the Heart of Winter).
- **"The connection dropped" every second**, with `!AcquireLock(acc)` in `ws.out`: another session's client signed
  in to your stack as Tester (it took your slot for its own). Move to a slot far from the low ones (`--slot 14`).
- **A whole fight in one run:** `python tools/testclient/film.py <prefix> <seconds,...> <client flags>`
  runs the debug client and saves its own window at each of those seconds after it joins (a `--shot`
  saves one frame and quits). For the Crucible, `--say "/crucible;;/god;;/crucible floor 6;;/nothing;;/nothing;;/smite 40 140000;;..."`:
  the champion comes about 8 s after `floor`, can't be hurt for 3 s, and `/smite` past two phases at once skips the first.
  For an aura or a pass skin: `--say "/vault;;/removepet;;/passadmin look <aura> [skin]"` (the test's Lil' Oryx
  otherwise stands on you), a line about every 3 s from the first picture's clock; the skin must be your class's, so set
  `charType` on `char.1.<id>` in the stack's own Redis (the character it joins with) while offline.
  It uses this PC's saved options (Music off there is off in the test): set `CLIENT_APPDATA` to a
  folder with its own `betterSkillys-rs/settings.txt` for others. `music:` and `sound:` lines in the log
  say what played. `/tppos x y` puts you where a phase wants you (whole numbers, on ground that's there:
  onto a realm's sea it does nothing and says nothing, so follow it with `/pos`). To see monsters side by side, `/spawn
  {"spawns":[{"name":"..","x":[..],"y":[..]}]}` round that spot (the server drops a line past 512 characters
  without a word: about four monsters a line). An attack picture is up for 150 ms: take pictures 0.09 s apart.
  A stack just started takes some 10 s more to list its world server: a client opened before that stays on "The account
  server lists no world servers", so wait for the world port to listen first. `/realm2 camp <name>` stops at the
  camp's edge, its boss out of sight. A whole climb:
  `/crucible;;/god;;GO;;/crucible up` (walks you up every way) and a `/smite 60 9999999` every line after.
  With `bsk-bot` the way to floor II takes its full 150 s (`WayMaxMs`), then a floor about 20 s to a minute.
  An admin's climb never goes on the leaderboard: to test that, start the stack from a build whose
  `CrucibleWorld.Begin` leaves `_staff` alone (put the line back at once), and read `crucible.climbs`.
- **The Arena's fights:** `--say "/arena;;/god;;/arenatest probe 70 <names, split by commas>"`
  with the bot, then read `ArenaProbe:` in `build/iso<N>/ws/logs` (about 25 s a boss). A boss whose
  helpers heal themselves can time out with only those left, as the probe's strikes are weak. For one
  wave, `/arenatest wave <n>;;GO`: the bot stands by the gate, out of sight of the middle, so
  `--shots` misses a boss there; the client's `--shot` after 48 s shows it. Probe any
  boss in `ArenaRounds.cs` whose fight changes: one that needs something of its dungeon's to be hurt
  (a vat, a barrel) can't be beaten there.
- **The Arena's stages:** `--say "/arena;;/god;;/arenatest stage <name>"` (an admin, before the
  game starts) shifts the ring about 10 s after the client starts; the shift takes 6.5 s, so
  `--shot-after 18` catches the title card and 30 the stage formed. Players arrive in the forest
  outside the walls: add `--walk-to 62.5,66.5` to see the middle.
- **Your own shots:** the Nexus lets nobody shoot. Without `--aim`, `--hold f` sent no
  `PlayerShoot`; `--hold i:100` (autofire) with `--mouse` does. The `--hold` steps start at the
  first world joined, after `--shot-after`'s clock has started, so keep a leading `--hold -:<ms>`
  short (3000) and `--shot-after` late: a debug build can load for 18 s before joining (32 worked). Your Lil' Oryx pet fights the vault's dummy too (its grey blades fly from where
  you stand, its hits count in `EnemyHit`), so neither shows that you fired. A test stack gives
  every character a Lil' Oryx in each world (`TestStackStart`), so clearing `petId` doesn't take
  it away. Its readings on the dummy repeat from run to run (20,057, 21,683, 17,888...): for a
  weapon's damage a second, take a run without firing and subtract, or `--say "/removepet"` for
  that run. The pet heals about 12 MP a second as well, enough to hide a drain on mana: take it
  away to test one. Standing on the dummy every shot hits at once, so a shot's pattern (a flower,
  a wave, a wall) shows only cast into the open, away from it. To hit the Training Dummy with
  a sword: `--size 1280x720 --say "/vault" --mouse 320,530 --hold -:3000 --hold i:100` (read its
  place off a first `--shot`; `/position` says where you stand). Standing on it, every shot hits:
  `--say "/vault;;/tq Training Dummy" --aim auto --hold -:6000 --hold f:40000`.
- **`/autoaim` toggles, and stays on for the account between runs:** a second run with
  `--aim auto` turns it off, and `f` then fires nowhere near. Look for "Auto-aim on" in the log.
  Restarting the stack turns it off again.
  When the last run left it on, start `--say` with `/autoaim`: the flag's own turns it off, and
  yours turns it back on.
- **Health and mana for a test:** `/hp <n>` raises your most health without healing, so `/hp 9000`
  puts a maxed character under 30%; `/mp <n>` lowers your most mana, but what you have is cut down
  only at the next recalculation (an item moved in the inventory, a use).
- **Teleports:** `/tq <id>` lands beside the object; teleporting onto ground no one can walk on is
  refused by the client without a word. A random-layout dungeon's rooms differ each run, so reach
  one with `/tq <an object in it>` (`Lake Heart`, `Chasm Heart`, a keeper) and expect "There is
  no ..." when that run didn't pick the room. It finds characters, not scenery: a statue or
  monument says "There is no ...", so `/tq` someone beside it (the White Star Monument: `/tq The
  Warcaller`) and `--walk-to` the rest.
- **Two players on a fresh stack** (a card, the Scrying Glass): register a second account with
  `/account/register` (`newGuid`, `newPassword`, `name`) for the bot. The account server allows
  5 new accounts an hour from one address, in memory: past that it answers "Too many new
  accounts" (an HTTP error, which a script may take for no answer), and restarting the stack
  resets it, as does registering from 127.0.0.1 with another address in `X-Forwarded-For` (counted
  against that one, as the gateway's are). Edit a bot's character in Redis (`skin`, `petId`) only while it's offline, or its
  next save puts it back; a skin must also be in the account's `skins`
  (`HSET account.<id> skins "\x00\xe1"` through redis-cli's stdin for 0xE100). The glass's big
  view (`--npc ScryingGlass`) takes `--mouse-script` clicks only once it's open, about 5 s after
  joining.
- **What hides the player:** a monster `/spawn`ed in a vault stays across runs on the spot you
  arrive at (spawn it a step away, or test in the Nexus), and a pet can stand on you, in the vault
  too (Tester's Lil' Oryx, a black horned figure, covered a whole class sprite): step aside first
  (`--hold a:900` after the leading wait) so it trails beside you.
- **A class Tester has no character of:** the copied data's two slots are full ("Too many
  characters"; a new account has two as well). On the test copy, raise them
  (`HSET account.<id> maxCharSlot 20`) or `/char/delete` one (`guid`, `password`, `charId`), then
  `bsk-bot --char new --class <name or 0x type>` (`--skin <0x type>` dresses it in a skin the
  account owns); `--credentials` then plays it if it comes first in `/char/list`, which isn't
  newest first: on the test copy, take the others out of the account's `alive.<id>` set (its
  members are 4-byte little-endian ids; `redis-cli` from Git Bash can't send them, a short
  Python script over a socket can).
- **`--effect` repeats** every half second, so two or three overlap in a shot: judge how heavy an
  effect looks from a real cast (`--mouse` on the target, `--hold space:150`).
- **The Bard's lute** (`lute.rs`) is put together in the client from recordings
  built into it (`tools/lute_samples.py` writes them to `app/sounds/lute/`), so hear it without a
  server or a client:
  `LUTE_DEMO=<file.wav> cargo test -p bsk-client lute::tests::demo -- --ignored` (in
  `client-rs`, with an absolute path: tests run in `client-rs/app`) writes three songs (two
  flawless, the streak carrying over, then a sloppy one) from the committed MP3s. `--effect 277`
  plays over itself every half second, so it can't be judged by ear. A sample library's file
  names may not be the pitch it sounds (VSCO's glockenspiel sounds an octave higher): measure.
  A sound a change adds belongs in the client too: a pull request's Testing build signs in at the
  live account server, which serves only the released `sfx/` (the lute was silent there when its
  recordings were served).
- **The Marketplace's tabs:** the copied data has no listings, offers or orders: put some into the
  stack's Redis first (`market`, `market.offer`, `market.order`, `market.prices`, `market.sales.<type>`
  as `MarketStore.Deals.cs` describes, then `incr market.version`), from Python with `redis-cli` as a
  list of arguments (no shell quoting of the JSON); an auction's bids are `market.bids.<listing>`.
  The window takes neither `--mouse` nor `--mouse-script` (a Sell tab item wasn't picked, and a
  Browse row didn't even light up under them): check its clicks in `market.rs`'s unit tests
  (`hit`) instead, use `--type` for the price, and keep shots to what the window shows unclicked.
- **Website screenshots:** on the test account `--npc GuildBoard` shows "Not in guild" and an
  empty board, `/crucible` stays in the Nexus (Arena round 50 not reached), and
  `--npc ChampionsBoard` shows real players' names from the copied data: leave it out or rename
  them in the stack's Redis first.
- **Replay sync:** how a saved replay's hits line up with their shots (`app/src/replay/sync.rs`) is
  printed hit by hit by
  `BSK_REPLAY=<file> cargo test -p bsk-client lines_up_a_saved_replay -- --ignored --nocapture`,
  quicker than catching a hit in a `--shot`.
- **One client an account:** two clients signed in to the same account at once drop each other
  ("The connection dropped: you're back in the Nexus"), resetting the glass, open windows and
  `--mouse-script` steps under them. Run scripted clients one after another, never side by side.
- **A death saved:** put an amulet that resurrects in the ring slot (slot 3 of `items`, e.g. the
  Amulet of Mother Nature, 0xD0ED, below), then
  `--say "/vault;;/position;;/position;;/position;;/kill Tester Oryx"`. `/kill <name> <killer>`
  calls the death directly (no hit, so the save shows no blow); the `/position` lines keep you
  in the vault about 9 s first, as a `/kill` straight after `/vault` runs the moment the vault
  is joined and leaves an empty replay. The amulet is used up: put it back before each run.
  `/fame/saved` and `/fame/feed` show the save at once.

### The test copy's data

Binary values go in through `redis-cli -x` (the last argument from stdin), written whole from
Python or `printf`: a quoted `"\x01..."` argument or a typed line doesn't match. Never read one
with `--raw` and write it back: on Windows that turns each 0x0A byte into CR LF and shifts every
slot after it (check with `--no-raw`). The old Redis takes one field per `hset`.

- **Play another character:** take the others out of the living set and put them back after:
  `printf '\x01\x00\x00\x00' | redis-cli -p <port> -x srem alive.1` (`sadd` to put it back).
- **Change class:** `hset char.1.<id> charType <type in decimal>`, then give it that class's gear
  (`/gear` gives nothing at level 20, and the old weapon and ability are dropped). It's also the
  way to try another class's ability: an item written into a slot its class can't hold is moved
  to the inventory when the character loads, and the client won't drag it back (even for an
  admin, whom the server would let use it). `items` is 28
  little-endian ushorts (0xFFFF empty):
  `python -c "import sys,struct; sys.stdout.buffer.write(b''.join(struct.pack('<H', i & 0xffff) for i in [0x5810, 0x581b] + [-1] * 26))" | redis-cli -p <port> -x hset char.1.<id> items`.
- **Wear a skin:** the server resets `skin` to 0 at sign-in unless the account owns it, so add it
  to the account's `skins` first (2-byte little-endian types):
  `printf '\x14\xe2' | redis-cli -p <port> -x hset account.1 skins` (0xE214), then
  `hset char.1.<id> skin 57876`.

## Layout

| Part | What |
|---|---|
| `../assets/manifest.json` | What the client loads: every sheet, character, model, XML, font and translation, paths relative to `assets/` |
| `crates/assets` | Manifest types; loads from disk, or over HTTP in a browser |
| `crates/render` | wgpu renderer: instanced quads from shelf-packed atlas pages |
| `crates/proto` | All messages and framing, no I/O; golden byte tests from the server's C# layouts |
| `crates/session` | Connection state machine: Hello, Load/Create, acks, one Move per NewTick |
| `crates/net` | Account HTTP + XML, Hello's RSA, the game socket (TCP, or WebSocket in a browser) |
| `crates/data` | Ground and object XML, 3D models |
| `crates/world` | Map, objects, walking, projectiles and hits, the seeded `Random` |
| `app` | The winit app (`betterskillys` binary, also the wasm module) |
| `app/src/frame.rs` | A frame, part by part, in the order `App::frame` runs them |
| `app/src/hud/` | The HUD's parts |
| `app/src/windows.rs` | The windows over the game: a new one goes in its list, which says what stops behind it and what closes on leaving |
| `crates/world/src/apply.rs` | What a server message does to the world, for the game, replays, the Scrying Glass and the bot |
| `bot` | Headless client for tests |
| `gateway` | Web server and WebSocket bridge |
| `publish` | `bsk-publish`, the release tool |

- **Assets:** development reads the repository's `assets/`; packaged builds carry
  the files its manifest lists. Atlas pages are 4096² or the GPU's limit (WebGL2 may be
  2048); bigger sheets are cut on tile boundaries (`Sheet::rect`). The surface is non-sRGB and the
  atlas premultiplied, so blending matches Flash.
- **Signing in:** the client opens on its main menu (`Screen::Home`). The account server is
  `--account <url>`, else `BSK_ACCOUNT`, else `http://127.0.0.1:8080`; an address ending in `/api`
  is a gateway, and the game then goes over `wss://<site>/ws`. `BSK_CA=<pem>` trusts a test CA
  (SETUP-LOCAL.md, "Encrypted connections"). "Remember me" keeps the email and a sign-in token
  from `/account/token`, never the password, in `%APPDATA%\betterSkillys-rs\login.txt`
  (`~/.config/...`, or local storage in a browser); a password an older version kept there is
  swapped for a token at the next sign-in, and signing out ends the token (`/account/forgetToken`).
  Hello seals the email and password (or token) with the key `/char/list` gives (`<HelloKey>`,
  `bsk_net::login::seal`), else the legacy key, for older servers.
- **Look:** the website's. `theme.rs` holds the shared style: use its `color::` names, not new hex
  values. `sky.rs` draws the screens' night sky and the game's name.
- **Controls:** WASD move, Q/E turn, Z resets the view, mouse fires (I toggles autofire), Space
  uses the ability, 1-8 use an inventory slot, F/V drink a stacked potion, 0 enters a portal or
  opens the NPC beside you, middle mouse pings (held: the ping wheel, `pings.rs`), R goes to the
  Nexus, Enter or / chats, Tab whispers, G and P guild and party chat, O options, J the quest log,
  K the vault window, - and = zoom the minimap, Escape the menu; all rebindable in Options.
  Double-click equips or takes from a bag, shift-click uses, Ctrl+click moves to the other page,
  Ctrl+right-click breaks an item down. F11 or Alt+Enter toggles fullscreen (kept as
  `fullscreen=1`).
- **Touch** (`touch.rs`; phones and tablets in the browser): each finger gets an owner as it
  lands, kept until it lifts: the interface (the mouse: a tap clicks, held still for
  `HOLD_MS` it presses, dragged up or down where a list scrolls it scrolls, through
  `wheel_lines`), the move stick (low in the left of the world), the aim (the right of the world)
  or a button (ability, potions, autofire, Nexus, menu, chat, ping, fullscreen); on the minimap a
  sideways drag turns the view and a double tap turns it back; after Ping the next finger is the
  middle button. Windows size themselves with `Layout::window` (or `hud::page::fit`): by touch
  they keep their text readable and scroll like a page when taller than the screen, so a new
  window should too. The front screens are drawn on a taller sheet (`hud::page::sheet`) moved by
  `Renderer::set_offset` and `textedit::boxes::set_offset`, the fingers moved to match. It's on while
  `Settings::touch_mode` says (Automatic: from the first touch until a mouse moves; a phone
  starts on). The fire angle by touch goes through aim assist (`touch::assist`), never the
  mouse's. Text boxes register with `textedit::boxes` as they're drawn, so the phone's keyboard
  (`web.rs`, a hidden input) opens over them: call `boxes::shown` for a new one. A phone draws at
  most twice its CSS pixels (`web::render_scale`, `App::input_k`); size the renderer only through
  `App::fit_renderer`, which sets both, or fingers land beside what's drawn. Browser calls some
  phones lack (`navigator.vibrate`, fullscreen) are looked up with `js_sys::Reflect`, never called
  through `web_sys`: a missing one throws out of the frame and the game stops. Opening the phone's
  keyboard blurs the canvas, which must not drop the fingers (`web::keyboard_took_focus`).
- **HUD:** `hud::Layout` works everything out from the window size each frame: the world fills the
  window and the HUD is one bar down the right (minimap, bars, character card at the top; interact
  area, inventory, potions, equipment and the Nexus button at the foot). Played by touch on a
  screen under 560 CSS pixels tall (`Layout::fitted` by touch, `compact`) the bar is the bars and its
  foot, bigger; the minimap sits beside it at `mini_s`, and the card opens over the world when the
  bars are tapped (`HudState::card_open`), over the minimap and the counts, the touch buttons
  moved beside it (`Layout::card_over`). In the browser the canvas fills the whole screen, under a
  phone's notch and home bar: `Layout::safe` (from `web::safe_insets`, the page's `#safe`
  element padded with `env(safe-area-inset-*)`, the side away from the notch cut to its corners)
  is what the bar, the top-left lists, the chat and the touch buttons keep clear of; place a new
  piece by the screen's edge from `left()` and `bottom()`, not 0 and `h`. The pieces (`group`,
  `hud_box`, `grid_slot`, `status_bar`, `draw_card`...) take a rectangle, so they can go anywhere.
- **Swap-out row:** held back. The server keeps slots 20-23 for it (stats 144-147,
  `hud::SWAP_FIRST`, `InventoryConstants`); the client doesn't show them yet.
- **Messages the client asks for:** `FameStats` (93/94) for the Records tab; `QuestsData`
  (103/104) with `QuestProgress` (108), `QuestNotice` (107) and `QuestClaim`/`QuestResult`
  (105/106) for the quest log (`quests.rs`); `VaultContents` (114/115) for the vault window
  (`vault.rs`, which stops asking after 5 s without an answer); `QuestDamageFull` (91/92) beside
  `QuestDamage` (89/90) for boss damage (`Game::boss_history`, the last 3 bosses);
  `GuideSubscribe` (176) with `DungeonGuide` (177) for the Gilded pass's trail to a dungeon's boss
  (`guide.rs`; Options, Gameplay turns it off), `CommunityBoost` (175) to rally a goal
  (`community.rs`), and `ReplayKeys` (182): offered once in each world, and once the world
  answers `ReplayKeysWanted` (it keeps death replays) each change of the keys held goes
  (`Game::hold_keys`), for the replay's keys (`replay.rs`, `Record::Keys`).
- **Async loading:** everything touching files or the GPU at startup is `async` (the browser can't
  block); desktop runs it under `pollster::block_on`.

Not planned: the map editor, the tutorial, Kabam's payment, offer and news screens.
