# Rust client

The game's client, "Do Damage" to players, for Windows, Linux, macOS and the browser. Browsers, and
desktop clients built for `https://<site>/api`, reach the servers through the WebSocket bridge in
`gateway`. Read [../AGENTS.md](../AGENTS.md) first. To try a change in the game, with the scripted flags
and the bot: [../docs/testing.md](../docs/testing.md).

## Build and run

```
cd client-rs; cargo run -p bsk-client        # desktop, development layout (a bare `cargo run` can't pick a binary)
cargo test -p bsk-client                     # includes the translation checks
python tools\build_client_rs.py              # build\client-rs\native: exe + assets\
python tools\build_client_rs.py --web        # build\client-rs\web: index.html + wasm + assets/
```

The package is `bsk-client`, its binary `betterskillys`. A fresh worktree's first release build takes
about 5 minutes.

- **A build that fails to link** with `LNK2019` naming the client's own functions has a stale cache: delete
  `client-rs/target/debug/incremental/betterskillys-*` and build again.
- **A new flag** must also be listed in `app/src/args.rs` (`ALONE` or `VALUED`; a test looks for ones that
  aren't): the client refuses any other.
- **Window title** is "Do Damage", never "betterSkillys". Settings and the saved login stay in
  `betterSkillys-rs` folders.
- **Web** needs `rustup target add wasm32-unknown-unknown` and `wasm-bindgen-cli` at the `Cargo.lock` version
  (the script says). Every file is fetched with a content hash as `?v=`, so updates download only what
  changed; the gateway caches those for good and the page `no-cache`. The game reports assets
  (`window.bskAssetLoaded`) and readiness (`window.bskReady`) to the page.

### Versions and updates

- **Versions:** `[workspace.package] version` in `Cargo.toml`, or `[workspace.metadata] release` for a
  four-part one (it must extend the version). Every version needs a `CHANGELOG.md` section (a test checks),
  and `--publish` refuses while `## Unreleased` is left.
- **Publishing** is the deploy's job (docs/deploying.md): it builds with `--account https://<site>/api
  --package --publish`. Never publish without `--account`, which strands players on `127.0.0.1` (the script
  refuses). Desktop clients switch at their next portal or on the menu; browsers at the next page load.
- **Updates:** those builds carry the update key, check `<account>/client/` (`update.rs`), download changed
  files in the background and hand over at the next portal (`--resume`). Other builds never update. To try it:
  `--account http://127.0.0.1:8082 --publish --publish-to build/iso1/client`.

## Languages

English is written in the code (`app/src/i18n.rs`); the 17 others are tables in `app/lang/<code>.json`, built
in. The player picks one in Options, else the system's is used. For text players see:

- **Wrap it where it's drawn:** `tr("Play")`; `tf!("Level {level}", level)` for values; `tn!(count, "{n} day|{n}
  days")` for counts (Russian, Ukrainian and Polish give three forms, Turkish may give one); `mark("Move up")`
  in a `const` table with `tr` where it's drawn. Never build a sentence from pieces. Put the literal right
  inside the call (`if a { tr("Yes") } else { tr("No") }`), where the test finds it.
- **Add the English line as the key in every table**, translated as a native player would write it: the game's
  own words, the language's quotes and spacing, short enough for its button. Keep `{name}`s, `/commands`, key
  names and numbers. `cargo test -p bsk-client i18n` fails on a missing or unused line, a differing `{name}`,
  the wrong number of forms, or a character the language's font lacks.
- **One word with two meanings** needs two keys: `tr("metal::Gold")` shows as "Gold" in English.
- **Fonts:** Japanese, Korean, Chinese, Thai and part of Vietnamese use Noto Sans (`assets/fonts/noto/`),
  cut down by `tools/build_fonts.py`: when the font test names a missing character, run it on a folder of
  the full fonts from github.com/notofonts. `text.rs` (`thickened`) makes the bold for Korean, Japanese and
  Chinese. A font is loaded when its language is picked or its script turns up in chat.
- **Wrapping:** split text with `text::pieces` / `text::words`, never at spaces: Japanese and Chinese have none.
- **Thai:** draw through `Text`, never letter by letter (its marks stack, `text::shaped`). After changing a
  `th.json` run `python tools/thai_breaks.py`, which marks where lines may break.
- **Typing:** input methods work on the desktop only while a text box has the keys; a new kind of text box must
  count in `boxes::takes_keys`.
- **Length:** German and Russian run a third longer; `Ui::label_fit` and `button` shrink a line to fit. Check new
  windows with `--lang de` and `ru` in a `--shot`, and wrapped text with `ja`.
- **Not translated:** player names, their chat, the What's New window and the logs.

**The game's data and what the servers send** (`app/src/content.rs`) stay English in the XML and the servers,
and are translated from `assets/lang/<code>.json` (`names` and `lines`):

- **Names:** `GameData::rename` puts them in every `display_id`, so draw that. Compare with `desc.english` or
  `desc.id`, never `display_id`, and search with `desc.called(query)`. A name from an object's stats goes
  through `content::object_name`.
- **Text in the XML:** `content::line`. **Messages:** a new field players read goes into `content::localise`;
  code that acts on a server's wording must read it before.
- **New content or server lines:** `python tools/lang_content.py --missing` lists what the tables lack; add it to
  all 17 in the same commit, and `--prune` what's gone. Write a server line as one whole interpolated string:
  it's kept with numbered holes ("{0} has joined the guild!") and found again by its pattern. What can't be read
  out of the code goes in the tool's `JOINED`. Then run `tools/build_fonts.py` and the `content` tests. A new
  language's files are listed under `texts` in `assets/manifest.json`.

## Gateway (browser play)

`bsk-gateway` serves the web build and bridges to the servers on one port: `/api/<path>` to the account server,
`/ws/<host>:<port>` a WebSocket carrying the world server's TCP stream, only to `--allow`ed servers (`--allow
<public>:2051=127.0.0.1:2051` maps one to the other). `--world-state <dir>` routes each bridge to the world
server slot its Hello belongs to (`gateway/src/world.rs`). It binds 127.0.0.1 unless `--bind` says otherwise.
`/healthz` answers `ok <bridges>`, and SIGUSR1 makes it hand over: 503 there, and it exits once its bridges
close or after `--drain-limit` seconds.

## Layout

| Part | What |
|---|---|
| `../assets/manifest.json` | What the client loads: every sheet, character, model, XML, font and translation. An animated sheet's `sheet_w` and `sheet_h` are one character's block, not the whole sheet's |
| `crates/assets` | Manifest types; loads from disk, or over HTTP in a browser |
| `crates/render` | wgpu renderer: instanced quads from shelf-packed atlas pages |
| `crates/proto` | All messages and framing, no I/O; golden byte tests from the server's C# layouts |
| `crates/session` | Connection state machine: Hello, Load/Create, acks, one Move per NewTick |
| `crates/net` | Account HTTP + XML, the Hello's sealing, the game socket (TCP, or WebSocket in a browser) |
| `crates/data` | Ground and object XML, 3D models |
| `crates/world` | Map, objects, walking, projectiles and hits, the seeded `Random` |
| `crates/world/src/apply.rs` | What a server message does to the world, for the game, replays, the Scrying Glass and the bot |
| `app` | The winit app (`betterskillys`, also the wasm module) |
| `app/src/frame.rs` | A frame, part by part, in the order `App::frame` runs them |
| `app/src/hud/` | The HUD's parts |
| `app/src/windows.rs` | The windows over the game: a new one goes in its list, which says what stops behind it and what closes on leaving |
| `bot`, `gateway`, `publish` | The headless test client, the web server and bridge, the release tool (`bsk-publish`) |

- **Assets:** atlas pages are 4096² or the GPU's limit (WebGL2 may be 2048); bigger sheets are cut on tile
  boundaries (`Sheet::rect`). The surface is non-sRGB and the atlas premultiplied, so blending matches the
  original's.
- **Async loading:** everything touching files or the GPU at startup is `async` (the browser can't block);
  desktop runs it under `pollster::block_on`.
- **Signing in:** the account server is `--account <url>`, else `BSK_ACCOUNT`, else `http://127.0.0.1:8080`; an
  address ending in `/api` is a gateway, and the game then goes over `wss://<site>/ws`. "Remember me" keeps the
  email and a token from `/account/token`, never the password, in `%APPDATA%\betterSkillys-rs\login.txt`
  (`~/.config/...`, or local storage in a browser). Hello seals them with the key `/char/list` gives
  (`bsk_net::login::seal`), else the legacy key, for older servers.
- **Look:** the website's. `theme.rs` holds the shared style: use its `color::` names, panel, tabs, close button
  and centred labels, not new ones. `sky.rs` draws the screens' night sky and the game's name.
- **HUD:** `hud::Layout` works everything out from the window size each frame: the world fills the window and the
  HUD is one bar down the right. Pieces (`group`, `grid_slot`, `status_bar`...) take a rectangle, so they can go
  anywhere. By touch on a screen under 560 CSS pixels tall (`compact`) the bar keeps the bars and its foot,
  bigger, and the card opens when the bars are tapped (`HudState::card_open`). Place a new piece from `left()`
  and `bottom()`, not 0 and `h`: `Layout::safe` keeps a phone's notch and home bar clear.
- **Keys in the browser:** winit cancels key presses on the canvas; `web.rs` hands back the clipboard keys,
  reload, tabs, zoom and the developer tools, and clipboard text comes through the page's events (`textedit.rs`
  `clipboard`).
- **Messages the client asks for:** `FameStats`, `QuestsData`, `VaultContents`, `QuestDamageFull`,
  `GuideSubscribe`, `CommunityBoost`, and `ReplayKeys`, offered once in each world and sent once it answers
  `ReplayKeysWanted`. An older server doesn't answer: a window must do without (`vault.rs` stops asking
  after 5 s).
- **Swap-out row:** held back. The server keeps slots 20-23 for it (`hud::SWAP_FIRST`); the client doesn't show
  them.
- **Not planned:** the map editor, the tutorial, Kabam's payment, offer and news screens.

### Touch

`touch.rs`, for phones and tablets in the browser. It's on while `Settings::touch_mode` says (Automatic: from
the first touch until a mouse moves; a phone starts on).

- **Each finger gets an owner** as it lands, kept until it lifts: the interface (a tap clicks, held for `HOLD_MS`
  it presses, dragged over a list it scrolls), the move stick, the aim, or a button. On the minimap a sideways
  drag turns the view.
- **Windows** size themselves with `Layout::window` (or `hud::page::fit`): by touch they keep their text readable
  and scroll like a page, so a new window should too. The front screens are drawn on a taller sheet
  (`hud::page::sheet_height`), the fingers and text boxes moved to match.
- **Text boxes** register with `textedit::boxes` as they're drawn, so the phone's keyboard (`web.rs`, a hidden
  input) opens over them: call `boxes::shown` for a new one. The keyboard blurs the canvas, which must not drop
  the fingers (`web::keyboard_took_focus`).
- **Aim** goes through `touch::assist`, never the mouse's.
- **Size the renderer only through `App::fit_renderer`**, or fingers land beside what's drawn: a phone draws at
  most twice its CSS pixels (`web::render_scale`).
- **Browser calls some phones lack** (`navigator.vibrate`, fullscreen) are looked up with `js_sys::Reflect`, never
  called through `web_sys`: a missing one throws out of the frame and the game stops.
