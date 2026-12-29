# Running betterSkillys on this PC

The live game, Do Damage, runs on a Linux VPS at dodmg.com ("Running on a VPS" below). This part is for a copy on a Windows PC, which runs alongside another server (it uses ports 8888, 2050 and 843).

| Part | Port | Started by |
|---|---|---|
| Redis (database, `source/Redis/redis.local.conf`, data in `source/Redis/data/`) | 6379, this PC only | `Run Server.bat` |
| Account server (`source/App`) | 8080 | `Run Server.bat` |
| World proxy (`tools/world_proxy.py`) | 2051 | `Run Server.bat` |
| World server (`source/WorldServer`, settings in `wServer.json`), run from `build/live/a` or `b` | 12051 / 22051, this PC only | `Run Server.bat`, `tools/rolling_restart.py` |

## Play

1. `Run Server.bat`. It rebuilds the servers (needs the .NET 8 SDK) unless one is already running, then opens Redis, Account Server, World Proxy and World Server windows. Run again while they're up, it updates the world server without kicking anyone (see below); the account server keeps running its old build. Close those windows to stop the servers (or `python tools\rolling_restart.py stop` for the proxy and world servers).
2. `cd client-rs; cargo run --release -p bsk-client`. It connects to this PC's servers.

## Client

The client is in Rust (`client-rs/`, see its AGENTS.md) and also runs in a browser. For testing
changes without touching the live servers or your own client, `tools/testclient/iso_stack.py` runs
isolated test servers (ports 6380, 8081, 2052). To package it for other players, with the account
server's address built in:

```
python tools\build_client_rs.py --account http://188.141.12.3:8080 --package   # dist\Do-Damage-windows.zip
python tools\build_client_rs.py --account http://188.141.12.3:8080 --publish   # dist\client: players' clients update to it
```

Players only need the zip once. Its client keeps itself up to date from `dist\client`, which the account server serves at `/client/`: it looks every five minutes, downloads what changed in the background, and switches to the new version at the player's next portal (or straight away on the character list). `Run Server.bat` publishes on every start; to publish without restarting anything, run the `--publish` line above.

- **Versions:** the version is in `client-rs/Cargo.toml` (`[workspace.package]`). Every change goes under `## Unreleased` at the top of `client-rs/CHANGELOG.md` as it lands, in plain words for players. For each release, raise the version and rename that section to it: publishing refuses a version with no section or with an `Unreleased` one left, and the game's Changelog window shows the file.
- **Signing:** releases are signed with `build/client-update.key`, made on the first publish. Keep it (and back it up): clients only take releases signed with the key they were built with, so a new key means sending everyone a new zip.
- **Rolling back:** `cargo run -p bsk-publish -- rollback --to dist/client --version <x.y.z>` (in `client-rs`) makes an earlier published version the latest again; clients switch to it like any update.

## Updating the world server without kicking anyone

The world proxy owns port 2051 and forwards each player to one of two world servers on this PC,
slot a (port 12051) or slot b (22051), each run from its own build in `build/live/<slot>`.
To put a new world server build live, run `Run Server.bat` again: with the servers running it builds the
current source and switches to it (`rolling_restart.py update`), publishing the client first. By hand:

```
python tools\rolling_restart.py update          # start them if they aren't running, else deploy (what Run Server.bat runs)
python tools\rolling_restart.py deploy          # build source/WorldServer into the free slot and switch to it
python tools\rolling_restart.py status          # which slot is active, and how many players the old one still has
```

- **What players see:** nothing at first. The new server takes the Nexus and every new login at
  once; players in the old server's Nexus move there straight away (a short loading screen).
  Everyone else keeps their world, dungeon runs included, gets a chat message that an update is
  waiting, and switches at their next trip to the Nexus or a realm. After 60 minutes
  (`--minutes`) whoever is left is moved to the new Nexus, with warnings 5 and 1 minutes before.
  The old server then stops by itself.
- **The scheduled restart**, every 8 hours (`restartTime` in `wServer.json`; every 2 until
  2026-10-30), works the same way: the server asks
  the proxy, which runs `rolling_restart.py deploy --reuse` (the same build, copied to the other
  slot). Nobody is kicked any more. A request that comes while another deploy runs waits for it
  (`proxy.log` says so); one from a server that's already being replaced is dropped; a server
  that wasn't replaced asks again every 30 minutes; a scheduled restart still running after 2
  hours is stopped.
- **A world server that doesn't come up** (not listening within 10 minutes, or the tool stopped
  while it waits) is stopped again: it has no players yet. It's in `state.json` as `starting`
  from the moment it starts, so if the tool itself dies (killed, out of memory), the next deploy
  finds it and stops it rather than failing on "port ... is already taken". The proxy sends
  nothing to a starting server. (Until 2026-10-17 a failed start left the new server running
  untracked on its slot.)
- **A second deploy while the old server is still handing over** waits for it to empty;
  `deploy --now` moves its players to the new Nexus first.
- **Only the world server is deployed this way.** The account server can be restarted without
  kicking anyone in game. A message change still needs the client and server shipped together.
- **Logs:** `build/live/<slot>/logs/wServer/`, and the proxy's in `build/live/proxy.log`
  (at 5 MB it moves to `proxy.log.1`, in place of the one before).
- **Switching over the first time:** the world server started by the old `Run Server.bat` holds
  port 2051 itself. Stop it (this kicks everyone, so ask first), then run `Run Server.bat` again
  (or `python tools\rolling_restart.py up`). Restart the account server too, so it lists the two
  world servers of a hand-over as one.
- **Try it on a test stack:** `python tools\testclient\iso_stack.py --slot N start --rolling`,
  then `python tools\rolling_restart.py --iso N deploy`.

### How often it rolls, and what "uptime" means

Measured on the VPS for 2026-10-27 to 2026-10-30 (`/opt/bsk/build/live/proxy.log`): 57 rolls in
3½ days, 34 of them the scheduled restart, then every 2 hours (`restartTime: 2` in
`wServer.json`, the upstream default; every 8 since) and 23 deploys (`requested command: update`), up to 8 on a busy release day. No
crash, no OOM kill (`journalctl -k`) and no restart of `bsk-world` itself (up since 2026-10-18);
the last world server crashes were on 2026-10-16 and 2026-10-23. So a world server never runs
longer than 2 hours, but the game wasn't down: the website's per-day uptime (`/api/app/status`,
`StatusHistory`: a public world server listed, sampled each minute) and the Discord bot's
"Uptime (7 days)" read 100%.

The figure under 2 hours was the in-game `/uptime`, which counted the time since *this* world
server started (and wrapped at 24 hours). It now shows the game's uptime (`core/GameUptime.cs`):
each public world server refreshes `worlds:alive` in Redis every 15 s (gone 60 s after the last
one stops, at once on a clean stop that isn't a hand-over), and `worlds:upSince` is set again only
by a server that starts while `worlds:alive` is gone. A rolling deploy or scheduled restart starts
the new server before the old one stops, so it keeps the time; stopping `bsk-world`, or a crash
with nothing beside it, starts it again. `/uptime` also says how long ago the current world server
took over.

### Realm state across restarts

A rolling deploy or scheduled restart used to give the new world server fresh realms: new names,
event counts back to 0, a new Realm 2 map without its lands or waystones, and the running events
gone, while the old server's realms lived on only for the players still in them. Now each realm
the Nexus opens keeps a snapshot in the Redis hash `realms`, one JSON field per realm by a key
that stays the same from server to server (`core/worlds/RealmSnapshots.cs`,
`RealmManager.Snapshot.cs`):

- **What's kept:** the realm's name, the events defeated toward closing, the events running (by
  name and place, not their health), a realm's events still to come and who helped with which
  events (`Helped`, for the close's caches; while two servers hold the realm, each player's longer
  list wins). For Realm 2 also its
  map's seed (`Realm2Generator` makes the same map from it, `Map` saying which generator), every land drawn (theme, centre, size,
  its painter's seed, its bridge or pool, whether its Lost Sentry still stands), its waystones and
  the order of the events to come.
- **When it's written:** within 2 s of a change (an event spawned or defeated, a land or a
  waystone) and every 30 s, without waiting for Redis (fire and forget, from the realm's own
  thread), so saving the players at shutdown isn't held up, and a SIGTERM or Ctrl+C loses at most
  those seconds.
- **Opening again:** a new world server reads the hash at start-up (`WorldManager.Initialize`) and
  the Nexus opens those realms, then Realm 2, from their snapshots (`RealmWorld.Restoring`,
  `RealmManager.Restore`, after the realm's own set pieces), with the same names on their portals.
  Snapshots older than 10 minutes, or that can't be read, are removed and the realms start
  afresh; a snapshot that doesn't fit this version only leaves out what doesn't fit.
- **During a hand-over** the old server's realm and the new one's are the same realm. A server
  that's handing over writes only what its players change; every 10 s each realm reads its field
  and takes up a higher count written by the other server; a realm that closes on either marks its
  field `Closed`, which closes it on the other and is never written over (a Lua check).
- **Not kept:** the bosses' health, the ordinary monsters, loot on the ground, the realm's own set
  pieces (placed afresh), Oryx's Castle, dungeons and their portals, the Nexus's dungeon portals,
  and a Realm 2 opened with a key. Admin-only world servers keep nothing.
- **Tested** on isolated stack 7 (2026-10-30). Realm 2 at 4/13, with six lands and a waystone, and
  a realm at 1/8 came back the same after `rolling_restart.py --iso 7 deploy --reuse`. An event
  defeated on the old server during the hand-over was taken up by the new one. After the whole
  stack had been down for 70 s, the realms came back and `/uptime` started again. A closed realm
  didn't come back. `source/Tests/RealmSnapshotsTests.cs` covers reading, staleness and Realm 2's
  seeds.

## Letting other people play

- **World server address:** `source/WorldServer/wServer.json` sets `serverInfo.address` to the public IP (188.141.12.3). The account server sends 127.0.0.1 instead to clients on this PC.
- **Firewall:** right-click `Allow Remote Players.bat` and choose **Run as administrator**, once. It opens TCP 8080 and 2051.
- **Router:** forward TCP 8080 and 2051 to this PC.
- **If the public IP changes:** update `wServer.json` and rebuild the package.
- **Play on this PC with your own build** (above), not the friends' package. The package connects to the public IP, so all of your game traffic goes out through the router and back in (NAT loopback), which loads the router and makes the game lag for players connecting from outside. The account server now sends this PC's LAN address to clients that arrive that way, but the local client avoids the router altogether.

## Running on a VPS

The same servers run on a Linux VPS (Ubuntu 24.04, x86_64; 4 GB of RAM is enough, 8 GB is
comfortable), so this PC doesn't have to stay on. Merging a release into `main` deploys it: GitHub
Actions builds everything with `deploy/deploy.py` and copies it over ssh (see "Deploying from
GitHub"); the VPS only runs it. The same script still deploys from this PC as a fallback. Players open `https://<site>`, the
website, and play from there in the browser (`https://<site>/play/`), or download the desktop
client. A desktop client built with `--account https://<site>/api` goes the browser's way too:
sign-in over https and the game over wss, through Caddy and the gateway, so passwords and game
traffic are encrypted (see "Encrypted connections" below). Older desktop clients use
`http://<public_address>:8080` and TCP 2051, unencrypted; those stay open for them.

| Service (systemd) | What | Port |
|---|---|---|
| `bsk-redis` | Ubuntu's Redis 7, `deploy/remote/redis.conf`, data in `/opt/bsk/redis/data` | 6379, VPS only |
| `bsk-account` | Account server, `/opt/bsk/app` | 8080 |
| `bsk-world` | World proxy and world servers (`rolling_restart.py serve`), `/opt/bsk/build/live` | 2051 (slots 12051 / 22051, VPS only) |
| `bsk-gateway@a`, `@b`, `@c` | Browser client and its WebSocket bridge, `/opt/bsk/gateway/<slot>`: one slot takes new players, another may be handing over (see "Deploys that kick nobody") | 8095, 8096, 8097, VPS only |
| `caddy` | https for the site (its own Let's Encrypt certificate): the website from `/opt/bsk/site`, and `/play/`, `/api/` and `/ws/` to the gateway slot whose `/healthz` says ok. Caddy 2.7 or later, from Caddy's own apt repository | 80, 443 |

**The website** (`website/`, built by `python tools\build_site.py` into `build\site`):
- **What it shows:** the home page with the server's live player count, the 24-hour peak and a bar
  per day of uptime for the last 7 days (from `/api/app/status`, falling back to
  `/api/app/serverList` on an account server without it),
  the downloads, the controls and the two newest versions from `client-rs/CHANGELOG.md`, plus a
  full changelog page. The game's name on it is `site_name` in the VPS config.
- **Wiki** (`/wiki/`, `tools/wiki_site.py`, run by `build_site.py`; `python tools/build_wiki.py
  --out <folder>` builds it alone): 21 guides for players in `website/wiki/*.md` (front matter:
  `title`, `nav` order, `section` of the sidebar, `icon` an object id drawn as its sprite,
  `summary`, `head` its search title, `shot` its picture when shared), in its own look (`website/wiki/wiki.css`, `wiki.js`), and pages generated from the
  game's data. The data comes from `tools/build_wiki.py` (`Gen`, `{{v:...}}` numbers from the code,
  `DUNGEON_FIGHT_NOTES`, `BOSS_OVERRIDE`, `COMMAND_HELP`), `tools/wiki_data.py` (the XML,
  `Dungeons.xml`, behaviours' drops), `tools/wiki_gear.py` (items, pets) and `tools/wiki_quests.py`;
  `wiki_site.py` lays it out: `wiki/dungeons/<dungeon>.html` (getting in, the way through, the
  boss's fight, other bosses, every enemy, loot), `wiki/classes/<class>.html` (stats, its ability
  and damage a second by tier, special gear), the Bosses and Enemies lists,
  `wiki/equipment/<kind>.html` per kind of item, the Nexus's places and the pets with their stats
  on hover. A guide takes `{{gen:<name>}}` (`GEN` in `wiki_site.py`) and `{{v:...}}`.
  **Fights and routes** (`tools/wiki_behave.py`) are read from the behaviours: it parses each
  monster's `.Init` block in `source/WorldServer/logic/db` (helper methods, `ElderOr` and the rest
  as the server resolves them), groups its states into phases by their transitions (timed ones
  are one phase, health, hits, deaths and distance start the next) and words each phase's
  shooting, moves, invulnerability and summons, with the shots' damage and effects from the XML.
  A boss whose fight lives in its own C# class (`RuthvenFight`, the Duat's keepers) reads as
  nothing: write it in `DUNGEON_FIGHT_NOTES`. The way through walks the dungeon's map
  (`.jm`) from its spawn tiles round the walls and lists each kind of monster where it is first
  met, by its distance from the boss. Item and monster sprites are crops of the client's sheets
  (`assets/`, found through `assets/manifest.json`), copied into `wiki/sheets/` and
  named in `wiki/sprites.css`. Links to the old wiki's pages (`OLD_PAGES`) go to the new ones. Rebuild the
  site after a content change and the wiki follows. A new player command needs its words in
  `COMMAND_HELP` (the build names any that lack them); a boss a script spawns, which its dungeon's
  map doesn't place, goes in `BOSS_OVERRIDE`.
- **Screenshots:** the gallery's and the wiki's pictures are in `website/screenshots/`
  (`<name>.webp` at 1600x900 or the client's 1280x720, `<name>-small.webp` at 640x360). Take new
  ones with the Rust client's `--shot` on an isolated stack, with `--credentials` and a test
  character renamed there, so no real login or player shows. The wiki's NPC windows were taken
  with `--npc <class>` (`Forge`, `Enchanter`, `MarketNPC`, `PetPen`, `CommunityGoals`,
  `PotionStorage`), `--quests daily`, `--pass rewards`, `--options controls` and
  `--stay --screen home`, each `--size 1600x900 --shot-after 14`. A guide shows one with
  `image:` in its front matter or `![Title: caption](name)` in its text (tools/build_wiki.py).
- **Search engines:** `build_site.py --url` (the deploy passes `https://<site>/`) gives every
  page a canonical link and Open Graph tags (from its title and description, with a screenshot),
  and writes `sitemap.xml` (every page) and `robots.txt` (`/api/` and `/downloads/` kept out). The
  home page has JSON-LD naming the site (`WebSite`, with "dodmg" as another name) and the game
  (`VideoGame`); the wiki's pages have their breadcrumbs. Titles say "RotMG", which is what people
  search for, in 47 letters before " | Do Damage wiki"; descriptions stop at about 160.
  **A page that's renamed or dropped goes in `website/moved.txt`** with the page that took its
  place: the deploy's Caddyfile (`site_pages` in `deploy.py`) sends the old address on with a
  permanent redirect, so what Google and other sites link to keeps working. `build_site.py` stops
  if one points nowhere. Any other missing address gets `404.html`.
  Google lists the site faster once it's added in Google Search Console (a Domain property,
  verified with a TXT record at Register365) and `https://dodmg.com/sitemap.xml` is submitted there.
- **Deploying:** `deploy.py` builds it into the bundle on every deploy.
- **Downloads:** the site offers the zips in `dist\` (`Do-Damage-<os>.zip`). Build them for
  the VPS first: `python tools\build_client_rs.py --account https://<site>/api --package`.
- **Trying it on this PC:** `.claude/launch.json` has `site`, which serves `build\site` on port
  8097. The server status reads "unavailable" there, as nothing answers `/api`.

**First time:**

1. A VPS with Ubuntu 24.04, and a domain (or subdomain) whose A record points at its IP. Open TCP
   22, 80, 443, 8080 and 2051 if the provider has a firewall. Set up ssh with a key, so
   `ssh ubuntu@<vps>` works without a password; that user needs `sudo` without one (OVH's does).
2. On this PC, the build tools: the .NET 8 SDK, Rust with `wasm32-unknown-unknown` and
   `wasm-bindgen-cli` (as for the web client), and WSL with Ubuntu 24.04 and Rust inside it, which
   builds the Linux gateway (`curl https://sh.rustup.rs -sSf | sh` and `sudo apt install
   build-essential` in WSL).
3. Copy `deploy/vps.example.json` to `deploy/vps.local.json` (not tracked) and fill in `ssh`,
   `site` (the domain) and `public_address` (the same domain, or the IP).
4. Move the data. Stop the servers on this PC (that kicks everyone: tell them first), so nothing
   changes after the copy, then:

   ```
   python deploy\deploy.py --import-data source\Redis\data
   ```

   It builds everything, uploads it, installs Redis, the .NET runtime, Caddy and the services,
   copies `dump.rdb` and `appendonly.aof` in, and starts it all. Redis 7 reads the Redis 3.2
   files as they are: on its first start it moves `appendonly.aof` into `appendonlydir/` as the
   base of its new AOF (tried with a copy of the live data: all 139 keys loaded). It refuses to overwrite data already on the VPS; `--force-data`
   replaces it (the old folder is kept as `data.before-import.<time>`).
5. Point players at the VPS: publish the desktop client for the new address
   (`python tools\build_client_rs.py --account https://<site>/api --publish`, then run
   `deploy\deploy.py` again so the VPS serves it at `/client/`) and send the `--package` zip to
   anyone who needs it. Clients built for the old address keep updating from this PC until it
   stops, so publish the new-address build from this PC once as well.

**The live game moved here on 2026-10-16:** `dodmg.com` (Contabo, 169.58.244.146, ssh as root
with `~/.ssh/dodmg_ed25519`; the config is `deploy/vps.local.json`, not tracked). The servers on
this PC are stopped and `Run Server.bat` asks before starting them. Desktop clients from before
the move still look for updates at this PC's address: `python tools\update_relay.py` serves them
the releases (and nothing else) on port 8080, so they switch to `dodmg.com` by themselves. Leave
it running for a while; it doesn't survive a restart of this PC.

**Two machines (since 2026-11-07):** dodmg.com's host pauses the whole VM for up
to 300 ms at a time (a 1 ms sleep overshooting by 80-300 ms, CPU-bound work varying 3x between
runs; VMware shows no steal), which players felt as ping spikes. The game moved to a second VPS,
and the old one keeps what doesn't need speed:

| | Game machine: `play.dodmg.com` | Website machine: `dodmg.com` |
|---|---|---|
| Host | Contabo KVM, 91.90.80.8, 6 cores, 12 GB | Contabo VMware, 169.58.244.146 |
| Runs | Redis, account server, world proxy and **Europe 2** (the main world server), gateway slots, Caddy for `play.dodmg.com` (`/play`, `/api`, `/ws`; anything else redirects to dodmg.com), backups | Caddy for `dodmg.com`: the website; `/play` redirects to play.dodmg.com, `/api` and `/ws` are forwarded there (clients built for dodmg.com, the website's server status); the Discord bot; **Testing** |
| ssh | root, `~/.ssh/dodmg_ed25519` | the same |

- **Config:** `deploy/vps.local.json` names the game machine (`ssh`, `site` and `public_address`
  `play.dodmg.com`) and, under `website`, the other one (`ssh`, `site` dodmg.com, `testing`
  169.58.244.146, `game_address` 91.90.80.8): deploy.py's docstring has the keys. One deploy
  installs both, the game machine first (`install.sh`, as before), then the website machine
  (`install-site.sh`). `--status` shows both. The `VPS_CONFIG` secret is the same file, and
  `VPS_KNOWN_HOSTS` needs both machines' host keys.
- **Clients:** published releases have `https://play.dodmg.com/api` built in, so desktop players'
  game traffic never crosses the website machine. Older clients (built for dodmg.com) still work
  through its forwarding, slower, until they update at their next portal. Browser players follow
  the website's Play links to `https://play.dodmg.com/play/`. A browser keeps saved data per
  address, so the play page's first load there takes over what it kept for dodmg.com (the
  `betterSkillys-rs.` keys: settings, remembered login): it loads dodmg.com's
  `storage-handover.html` in a hidden frame (the same site, so it sees that storage), which posts
  them to `https://play.<its host>` only (`client-rs/web/index.html`, `takeOver`). The old
  settings replace any made there meanwhile; a login made there stays.
- **Testing** is the admin-only world server on the website machine ("Testing (admin)", listed
  last; `wServer.json` written by deploy.py: `adminOnly`, `realmsKey` "realms:Testing",
  `sendPlayersTo` "play.dodmg.com:2051"). Anyone but an admin signing in there is sent on to
  Europe 2's Nexus (a Reconnect naming that host), so no one is turned away. It uses the game's
  Redis through `bsk-redis-tunnel` (an SSH tunnel to 127.0.0.1:6380 there, as the `bsk` user with
  `/opt/bsk/.ssh/redis_tunnel`; on the game machine that key belongs to the `bsk-tunnel` user, no
  shell, whose `authorized_keys` line only allows forwarding to `127.0.0.1:6379`). Its world proxy
  trusts the game machine's gateway for players' addresses (`BSK_TRUSTED_GATEWAYS`), and that
  gateway allows Testing's address (`other_worlds`, added by deploy.py). It plays on the live
  data: test risky changes on an isolated stack, as always. Pull requests deploy their world
  server to it (see "Pull requests on Testing").
- **Server list:** admin-only servers come last, so a client with no choice saved (or a choice
  that's gone, "Europe") takes Europe 2. The account server gives a client on its own machine
  (everyone through the gateway) `127.0.0.1` only for world servers with its own address
  (`BSK_PUBLIC_ADDRESS`); Testing keeps its own.
- **Realm snapshots** are per server (`serverSettings.realmsKey`: "realms" for Europe 2, "realms:Testing").
- **The move itself** (once, players disconnected for its length): stop the old machine's
  `bsk-world` (it saves everyone), `bsk-account` and gateways; `redis-cli save` and stop
  `bsk-redis`; copy `/opt/bsk/redis/data` to the game machine; deploy with the two-machine config
  and `--retire-game` (which masks the website machine's Redis, account server, gateways and
  backups, so they never start again on old data; their unit files move to
  `/opt/bsk/retired-units`, since `systemctl mask` refuses while they're in `/etc/systemd/system`); then the Testing tunnel key (as above).

**Encrypted connections (desktop client):**
- **How:** a desktop client whose account address ends in `/api` treats it as a site's gateway:
  account requests go to `https://<site>/api/...` and the game to `wss://<site>/ws/<host>:<port>`,
  the WebSocket bridge the browser client uses (`client-rs/crates/net`: `tls.rs`, `socket.rs`).
  Caddy holds the certificate; nothing new listens on the VPS. Any other address (`http://...:8080`)
  is the account server itself, with the game over plain TCP, as before.
- **Switching players over:** publish with `--account https://<site>/api` (step 5 above) and run
  `deploy\deploy.py`. Older clients still update from `http://<public_address>:8080/client/`
  (releases are signed, so that's safe over http), and the new version has the https address
  built in, so they switch by themselves. Once nobody plays an old version, ports 8080 and 2051
  can be closed in the VPS firewall; until then they carry old clients' passwords in the clear.
- **Players' addresses:** through the gateway, the world servers would see every player as
  127.0.0.1, so IP bans and mutes would hit everyone at once. With `"forward_address": true` in
  the deploy config, the gateway sends the player's address (from Caddy's `X-Forwarded-For`) as a
  PROXY_INFO message, which `world_proxy.py` passes on in place of its own. Turn it on only after
  `bsk-world` has restarted with the world proxy from 2026-10-16 (that restart kicks everyone, so
  pick a quiet moment and tell players): the old proxy, still running until then, would route
  such connections to the active world server whatever their Hello asks for. Until it's on,
  players on https show as 127.0.0.1 in game, as browser players already do.
- **Trying it on this PC:** start a test stack, a gateway in front of it and
  `tools/testclient/tls_front.py` (a stand-in for Caddy with a test certificate), then point the
  client at it with `BSK_CA` naming the test CA (only for that run):

  ```
  python tools\testclient\iso_stack.py --slot 3 start --rolling --data-from <main>\source\Redis\data
  client-rs\target\debug\bsk-gateway --web build\iso3\web --account http://127.0.0.1:8084 --allow 127.0.0.1:2055 --bind 127.0.0.1:8198 --forward-address
  python tools\testclient\tls_front.py --listen 8443 --to 8198 --dir build\iso3\tls --forwarded-for 203.0.113.7
  set BSK_CA=build\iso3\tls\ca.pem
  client-rs\target\debug\betterskillys --account https://127.0.0.1:8443/api --credentials test-account.local.txt
  ```

  Without `BSK_CA` the client refuses the test certificate ("UnknownIssuer"), as it should.
- **The Hello key:** since 2.7.3 the Hello's email and password are sealed with a key the
  servers make for themselves (RSA 2048, OAEP), kept in Redis as `helloKey` and never in git;
  `/char/list` hands its public half to clients. Older clients use the legacy key in
  `source/WorldServer/networking/RSA.cs`, the well-known upstream pair that hides nothing, and the
  world server still opens those. Over wss it matters less (TLS covers the Hello), but the
  gateway's hop to another world server (`other_worlds`, plain TCP) and desktop clients built
  without `/api` aren't covered by TLS. The account server's port 8080 and the world server's
  2051 are still open to the internet for older clients, which send the password there
  unencrypted: close them once none are left.

**Updating:** merge the release into `main`; GitHub deploys it (see "Deploying from GitHub").
From this PC, as a fallback: `python deploy\deploy.py`. It replaces only what changed, and nobody
is disconnected (see below). It first fetches any client release files the VPS has and
`dist\client` lacks (GitHub publishes releases this PC doesn't have), then publishes the desktop
client (`--account https://<site>/api --package --publish`) when `client-rs/` or `assets/`
changed since the newest release, and stops instead when it can't: not the main checkout on
`main`, uncommitted client changes, or the version not raised; `--no-publish` skips that. Only
the release files the VPS lacks are sent. `--skip-build` uploads the last build again,
`--no-releases` leaves `dist\client` out, and `--status` shows the services, the world server slots and the gateway slots (each with
its open connections). `--dry-run` builds and packs without touching the VPS, and `--client-only`
publishes the client and installs only the releases and the website
(`deploy/remote/install-client.sh`), for a release GitHub couldn't sign. The upload and the
install hold `/opt/bsk/deploy.lock` on the VPS, so two deploys (this PC and GitHub) never
overlap: the second waits.

**Deploys that kick nobody** (`deploy/remote/install.sh`):
- **World server:** a rolling deploy, as on this PC: players switch to the new one at their next
  trip to the Nexus or a realm, an hour at most.
- **Gateway** (which nearly every player goes through: the browser, and desktop clients on
  https): a new build or a new web client starts in a free slot (`bsk-gateway@a`/`b`/`c`, ports
  8095-8097, each with its own copy in `/opt/bsk/gateway/<slot>`), and once it answers, the old
  slot gets SIGUSR1 and hands over. Caddy lists all three slots and checks each one's `/healthz`
  every second (`lb_policy first`, retrying another slot while none answers), so new connections
  go to the new slot without a reload. The old slot keeps its players' connections until they
  close: every world change opens a new one, which goes to the new slot. It exits by itself once
  it has none, or after 3 hours (`--drain-limit`), closing what's left. If both other slots are
  still handing over, the one that started first is stopped. `/opt/bsk/gateway/active` names the
  slot taking players; only it is enabled at boot. `curl 127.0.0.1:8095/healthz` (8096, 8097)
  says `ok <connections>` or `draining <connections>`.
- **Account server:** it restarts when its files or settings changed. Nobody in game notices;
  sign-ins and account requests pause for the few seconds it takes to start, and the gateway holds
  https ones (up to 20 s) until it answers. Older clients on port 8080 get an error meanwhile.
- **Caddy** reloads only when the Caddyfile changed, and keeps open WebSockets through it
  (`stream_close_delay 3h`). Ubuntu's Caddy 2.6.2 can't (it closes every WebSocket on a reload),
  so `install.sh` replaces it with Caddy's own package (dl.cloudsmith.io/public/caddy/stable),
  once: that restarts Caddy, which disconnects https players that one time.
- **Units and settings:** a changed `bsk-gateway@` unit or `bsk.env` means a new gateway slot; a
  changed `bsk-account` unit restarts the account server; a changed `bsk-world` or `bsk-redis`
  unit waits for their next restart, which is never done by a deploy (restarting `bsk-world`
  kicks everyone).
- **Package upgrades** (unattended-upgrades) never restart the game's services or Caddy:
  `install.sh` tells needrestart so in `/etc/needrestart/conf.d/bsk.conf`. They pick up new
  libraries at their next deploy or restart.
- **The first deploy with this layout** (from the single `bsk-gateway` service of before
  2026-10-17) disconnects https players once: Caddy is replaced and its new config loaded, and the
  old gateway can't hand over. Pick a quiet moment for it. Deploys after it kick nobody.
- **If a connection drops anyway,** the Rust client (from the release after 1.2.3) takes the player back to the
  Nexus by itself, trying for about two minutes; the bot follows Reconnects too.

**On the VPS:**

```
sudo systemctl status bsk-world                       # also bsk-redis, bsk-account, 'bsk-gateway@*', caddy
sudo journalctl -u bsk-world -f                       # the proxy and the world servers' console
sudo -u bsk python3 /opt/bsk/tools/rolling_restart.py status
sudo -u bsk python3 /opt/bsk/tools/rolling_restart.py request deploy --reuse   # a rolling restart
sudo systemctl restart bsk-world                      # kicks everyone (they're saved first)
redis-cli -p 6379 hget names MEAPY                    # Redis, as on this PC
```

- **Logs:** `/opt/bsk/build/live/<slot>/logs/wServer/`, `/opt/bsk/build/live/proxy.log` (at 5 MB it moves to
  `proxy.log.1`) and `deploy.log`, `/opt/bsk/app/logs/`, and the journal.
- **Stopping:** `systemctl stop bsk-world` sends the world servers SIGTERM; they save everyone and
  stop, as Ctrl+C does on Windows (`SignalListenerLinux`).
- **Deploys inside the service:** `bsk-world` runs `rolling_restart.py serve`, which starts a
  world server and then becomes the world proxy, so the world servers belong to the service. A
  deploy starts its new world server through the proxy (`rolling_restart.py request update`,
  `deploy.request` in `/opt/bsk/build/live`); the scheduled restart already went that way.
- **Ports and address** come from `/opt/bsk/bsk.env`, which `deploy.py` writes from the config.
  `rolling_restart.py` takes them from `BSK_WORLD_PORT`, `BSK_REDIS_PORT` and
  `BSK_PUBLIC_ADDRESS`. Changing the Redis port needs `systemctl restart bsk-redis` by hand.
- **The gateway** takes `--allow <public>:2051=127.0.0.1:2051`: the browser asks for the address
  in the server list and the gateway connects on the VPS itself. With `--world-state
  /opt/bsk/build/live` (in `bsk-gateway@.service`) it reads the world proxy's state and connects
  straight to the world server slot the player's Hello belongs to, routed as the proxy routes
  (`client-rs/gateway/src/world.rs`), so browser and https players don't pass through the Python
  proxy; it falls back to the proxy when the state can't be read. Only desktop clients on TCP 2051
  still go through `world_proxy.py`.
- **Backups:** `bsk-backup.timer` takes a snapshot of the database every 6 hours (`redis-cli --rdb`, checked with `redis-check-rdb`) and pushes it to the private repository `backup_repo` from the deploy config (Meapy/Do-Damage-data, about 300 KB a snapshot), with a deploy key made on the VPS (`/opt/bsk/backup/deploy_key`) that can write to that repository only (`deploy/remote/backup.sh`). `python deploy\backup.py --setup` installs it on a VPS and registers its key (needs `gh` signed in), `--now` backs up at once, `--status` shows the timer and the last runs. Keep that repository private: it holds players' emails and password hashes. Keep `build/client-update.key` on this PC as well.
- **Moving to a new VPS** (or restoring): set it up with `deploy.py`, then `python deploy\backup.py --pull build\db-backup` (`--at <commit>` for an older snapshot) and `python deploy\deploy.py --import-data build\db-backup --force-data`, then `backup.py --setup` for the new VPS's own key. A lone `dump.rdb` is loaded with AOF off and the AOF written from it (`install.sh`): with AOF on, Redis 7 ignores it and starts empty (tried in WSL: 0 keys before the fix, all 139 after).
- **Memory:** a world server uses about 800 MB, two run side by side during a hand-over, and the
  account server about 250 MB. `install.sh` adds a 2 GB swap file when the VPS has no swap.
- **Trying it on this PC:** `deploy/deploy.py` can install into a WSL distro instead of a VPS
  (`"target": "wsl"`). The test used Ubuntu-24.04 with ports kept clear of the live servers:
  `{"target": "wsl", "wsl": "Ubuntu-24.04", "site": "http://localhost:8444", "public_address":
  "127.0.0.1", "ports": {"redis": 6399, "account": 8099, "world": 2099, "gateway": 8191},
  "forward_address": true}` in `deploy/wsl-test.local.json`, then
  `python deploy\deploy.py --config deploy\wsl-test.local.json`. Keep `wsl -d Ubuntu-24.04 -- sleep
  14400` running meanwhile, or the distro shuts down. To check that deploys kick nobody, play the
  bot through it (`bsk-bot --account http://localhost:8444/api --gateway ws://localhost:8444/ws
  --credentials <main>\test-account.local.txt --seconds 600`) while deploying changed builds
  (2026-10-17: a Caddyfile change, a gateway, an account server and a world server in turn; the
  bot stayed in, and its connection after the world deploy went to the new gateway).

## Deploying from GitHub

Merging a release into `main` deploys it: `.github/workflows/deploy.yml` runs `deploy/deploy.py`
on GitHub's runners, with the same build, bundle and `install.sh` as from the main checkout, so it
kicks nobody (see "Deploys that kick nobody"). It's on since 2.3.2 (2026-10-29), the first release
it deployed, desktop client included.

**The servers' private part** is C# kept in a private repository and compiled into the servers
(`source/Directory.Build.targets`); this repository only has the hooks it fills in, which do nothing
without it. The `deploy` job checks it out into `private/` when it's set up; until then the servers
are built without it, and the run's summary says so. To set it up:
1. Make a key pair (`ssh-keygen -t ed25519 -N "" -f <scratch file>`) and add the public half to the
   private repository as a deploy key, read-only.
2. Here: the private half as the secret `PRIVATE_REPO_KEY` in the `production` environment, and the
   repository's name (`owner/name`) as the variable `PRIVATE_REPO`. Delete the key's files.

Pull requests' builds, CI and Testing never have it. A build on this PC takes it from
`do-damage-private` beside the main checkout. A compiler warning in it shows its file's name in the
run's log, which is public: keep it free of warnings.

**What runs:**
- **On a push to `main`** (the release's squash merge), or from the Actions tab ("Run workflow"
  on `main`, with "dry run" and "publish the client" boxes):
  1. `client` (Windows, since the desktop release is a Windows build): lists what the VPS has
     published and copies only its `latest.json` (`deploy.py --fetch-from-server`). When
     `client-rs/` or `assets/` changed since that release, it publishes the new one
     (`--publish-only`: the version must be raised and its changelog section named, or the whole
     deploy stops here). It first checks the key's public half against the
     `CLIENT_UPDATE_PUBLIC_KEY` variable, so a wrong key never signs anything. Only the blobs
     the VPS lacks are written (`bsk-publish --known`); they go to the next job as an artifact,
     with the website's new download.
  2. `deploy` (Linux): builds the servers, the gateway, the web client and the website, and
     installs them with the new release's files, which `deploy/remote/add-releases.sh` adds beside
     the VPS's own. Without a new release, the VPS's releases stay as they are.
  3. `deploy.py --status`: the services, the world server slots and the gateway slots.
- **On a pull request** (and on `main` while deploys are off): `deploy.py --dry-run` builds the
  whole bundle and sends nothing. Its world server also goes on Testing (see "Pull requests on
  Testing" below). `.github/workflows/ci.yml` checks pull requests and release
  branches besides: `cargo test`, the wasm build, `dotnet build` and `dotnet test`, the website,
  and the Docker images. A release's own pull request only builds the images, as each push to its
  branch has checked the rest; a push builds the images only when something they alone are made
  of changed.
- **Watching it:** `gh run watch --repo Meapy/Do-Damage <run id>` (`gh run list --workflow Deploy`
  lists them), or the Actions tab. The log shows each step as it happens. The first deploy took
  about 50 minutes, 37 of them fetching every published release, which it no longer does; a cold
  build of the client on Windows is about 5 minutes, less once its Rust cache is saved.
  Afterwards, `https://dodmg.com/api/client/windows/latest.json` names the new version, and the
  Discord bot posts it.
- **One at a time:** runs share a concurrency group and are never cancelled half way, and on the
  VPS the upload and install hold `/opt/bsk/deploy.lock` (also taken by deploys from the PC). A
  failed `client` job stops the deploy before anything reaches the VPS; a failed install stops as
  `install.sh` always has (a gateway that doesn't start leaves the old one running).
- **If it fails:** read the run's log, fix the cause on the next release branch, and release
  again. If players need the release before that, deploy it from the main checkout
  (`python deploy\deploy.py`, on `main`): it fetches the release files GitHub published that
  `dist\client` lacks first, so it never puts an older release back.
- **Turning it off:** `gh variable set DEPLOY_ENABLED --repo Meapy/Do-Damage --body false`. Merges
  then only dry-run, and the main checkout deploys as before. `true` turns it back on.

**Secrets and settings** (repository secrets and variables, Settings, Secrets and variables,
Actions). `deploy/ci_setup.py` writes them into the git-ignored files `deploy.py` reads
(`deploy/vps.local.json`, `deploy/discord.local.env`, `build/client-update.key`) and the runner's
`~/.ssh`; nothing prints them, and each job deletes them at its end. The logs are public, so a
change to the workflows must never print one either.

| Name | Kind | What it holds |
|---|---|---|
| `VPS_SSH_KEY` | secret | a private key just for GitHub (`$HOME\.ssh\dodmg_github` on the PC, `github-deploy` in the VPS's `/root/.ssh/authorized_keys`), so it can be revoked on its own |
| `VPS_KNOWN_HOSTS` | secret | the VPS's host keys, under both names: `ssh-keygen -F 169.58.244.146` with `dodmg.com,` added before the IP |
| `VPS_CONFIG` | secret | `deploy/vps.local.json` (its `-i` in `ssh_options` is replaced by the key above; the rest is kept) |
| `DISCORD_ENV` | secret | `deploy/discord.local.env`; without it the bot keeps the settings it has on the VPS |
| `CLIENT_UPDATE_KEY` | secret | `build/client-update.key`, the client signing key |
| `CLIENT_UPDATE_PUBLIC_KEY` | variable | its public half, `f2c62eb2...c9f9` (`cargo run -q --release -p bsk-publish -- key --key ..\build\client-update.key` in `client-rs` prints it) |
| `DEPLOY_ENABLED` | variable | `true`: merges deploy |

To replace one, pipe its file to `gh` from the main checkout in PowerShell, so nothing is on a
command line: `Get-Content -Raw deploy\vps.local.json | gh secret set VPS_CONFIG --repo
Meapy/Do-Damage`.

**The signing key in GitHub.** Clients only take releases signed with the key; whoever holds it
can ship code to every player's PC. It's in GitHub so that a merge publishes the client by itself,
and it's on a runner only for the `client` job. Two steps would narrow who can reach it, both in
Settings, Environments: create an environment named `production` (the deploy jobs already name it)
with deployment branches limited to `main`, optionally with yourself as a required reviewer (each
deploy then waits for a click), and move the secrets into it. As repository secrets, a workflow on
any branch pushed to this repository can read them. To keep the key on this PC instead, delete
`CLIENT_UPDATE_KEY`: GitHub then deploys everything but the client, its run's summary says when
the client changed, and `python deploy\deploy.py --client-only` from the main checkout publishes
it and installs only the releases and the website (`deploy/remote/install-client.sh`).

### Pull requests on Testing

Each pull request's world server goes on **Testing**, the admin-only world server on the website
machine (see "Two machines"), so it can be played before it's merged:
`.github/workflows/testing.yml` runs `deploy/deploy.py --testing-only`. That builds only
`source/WorldServer` and installs it with `install-site.sh --testing-only`, a rolling deploy of
Testing that kicks nobody (only admins play there). Europe 2, the account server, the gateway, the
web client, the website, the Discord bot and the desktop client stay as they are.

- **When:** opening a pull request, pushing to it, reopening it or marking it ready deploys its
  head commit. Drafts don't, nor pull requests from forks (GitHub gives a fork's run no secrets).
  Closing one without merging it into `main` puts `main` back on Testing; a merge into `main`
  deploys `main` everywhere, Testing included. "Run workflow" on the Testing workflow (Actions
  tab) deploys the branch it's run on. With several pull requests open, the last one pushed is on
  Testing. `deploy.py --status` says what Testing runs ("Testing runs: pull request #81, built
  ..."), and so does the run's summary.
- **Trying it:** each run also builds that commit's desktop client (the `client` job, on
  Windows): open the run (the pull request's checks, "Testing"), download the
  `Do-Damage-testing-pr<number>` artifact under Artifacts, unzip it and start `betterskillys.exe`,
  then sign in as an admin (the `admin` flag or rank 6) and pick "Testing (admin)" in the server
  list. It has the pull request's client changes (new messages, art, XML), so both halves are
  tried together. It isn't signed (the job has no secrets), so it never updates itself and no
  player's client takes it; the artifact is kept 14 days. It signs in at
  `TESTING_CLIENT_ACCOUNT` (a repository variable), by default `http://play.dodmg.com:8080`: the
  account server's plain port, whose clients play over TCP, straight to Testing (the password
  goes unencrypted, as with the oldest clients). Once 2.6.4's gateway is live, set it to
  `https://play.dodmg.com/api` to go through the gateway over https instead. The released client
  reaches Testing too (from 2.6.4), but with the server half only: items and monsters a pull
  request adds are drawn as it can. A character holding one carries it back into Europe 2, whose
  server doesn't know it.
- **Live data:** Testing plays on the game's Redis (its tunnel), so a pull request's code reads and
  writes the live database, players' accounts included. Keep changes to what's saved (new or
  renamed Redis keys, migrations, anything that rewrites accounts or characters) off Testing until
  they've been tried on an isolated stack (`tools/testclient/iso_stack.py`), and leave such a pull
  request a draft. Testing's own realm snapshot is `realms:Testing`.
- **One at a time:** Testing deploys share a concurrency group and are never cancelled half way
  (a newer one waiting replaces an older one waiting); on the VPS they take `/opt/bsk/deploy.lock`
  with every other deploy. A pull request's run also builds the whole bundle as a dry run
  (`deploy.yml`) and runs CI (`ci.yml`), as before.
- **Setting it up** (once): in Settings, Environments, create an environment named `testing`, with
  deployment branches left open (pull requests come from any branch), and give it the secrets
  `VPS_SSH_KEY`, `VPS_KNOWN_HOSTS` and `VPS_CONFIG` (the same `deploy/vps.local.json`; only its
  `website` part is used). Best with a key of its own, in `authorized_keys` on the website machine
  only, and `VPS_KNOWN_HOSTS` holding only that machine's host key: anyone who can push a branch
  here can change the workflow in a pull request and read this environment's secrets, so this key
  should reach nothing but the website machine (the `production` secrets, client signing key
  included, stay out of reach). A required reviewer on `testing` makes each deploy wait for a click.
  Then `gh variable set TESTING_DEPLOY_ENABLED --repo Meapy/Do-Damage --body true`; `false` turns
  it off again.

## Docker

`docker/Dockerfile` builds an image for each service (targets `account`, `world`, `gateway`,
`discord`), and `docker-compose.yml` runs them with Redis, for development and testing on one
machine. The live VPS doesn't use them (below).

```
docker compose up -d --build        # Redis, account server, world proxy + world servers, gateway
docker compose logs -f world
docker compose exec world python3 /opt/bsk/tools/rolling_restart.py status
docker compose down                 # the world servers save everyone first; -v also deletes the data
```

- **Ports:** account server 8180, world 2160, gateway (the web client) 8190, all on 127.0.0.1;
  Redis isn't published. They stay clear of the isolated stacks (6380 / 8081 / 2052 and up),
  the other server on this PC (8888, 2050, 843) and the old servers' ports. The data is the `redis-data` volume,
  empty at first: register an account (the client's register screen, or `/account/register`).
- **Playing:** the desktop client with `--account http://127.0.0.1:8180`, or a browser at
  `http://127.0.0.1:8190/`.
- **Settings** come from the environment at each start (`docker/configure.py` writes them into
  `server.json` / `wServer.json`): `BSK_REDIS_HOST`, `BSK_REDIS_PORT`, `BSK_ACCOUNT_PORT`,
  `BSK_WORLD_PORT`, `BSK_PUBLIC_ADDRESS`. `BSK_LAN_ADDRESS` tells the account server the address
  to give clients that reach it from a private network, which inside Docker is every client
  (unset, it gives them its own LAN address: the container's).
- **The world container** runs `rolling_restart.py serve` as `bsk-world` does, so a rolling deploy
  works inside it (copy a new build into `/opt/bsk/worldserver`, then `rolling_restart.py request
  update`), and `docker stop` runs `rolling_restart.py stop`: each world server saves everyone
  before it exits (`docker/world.sh`, `stop_grace_period: 240s`).
- **The gateway** bridges to the world proxy's port (`--allow 127.0.0.1:2160=world:2160`), without
  `--world-state`, which needs the world servers on its own machine.
- **The Discord bot** only starts when asked (`docker compose --profile discord up -d discord`),
  with its settings from `deploy/discord.local.env`, never baked into the image. It posts to the
  real Discord: try it with `docker run --rm dodmg/discord:dev --dry-run`.
- **Nothing secret** goes into an image: `.dockerignore` leaves out `build/`, `dist/`, the
  `*.local.*` files, keys, `deploy/` and `source/Redis/data`.
- **On Windows:** Docker Desktop, or Docker Engine in a WSL distro (`apt install docker.io
  docker-compose-v2 docker-buildx`, as root), whose ports Windows reaches at 127.0.0.1. Keep the
  distro running meanwhile (`wsl -d <distro> -e sleep 7200`), or it shuts down and the containers
  restart.

**Moving the VPS to Docker** (a recommendation, not done: it's the owner's call, and the switch
itself disconnects everyone once). What it would take:
- **The switch:** stop the systemd services (`bsk-world` saves everyone, which kicks them), start
  the containers on the same ports with Redis's data directory (`/opt/bsk/redis/data`) mounted,
  and point Caddy at the gateway containers. Caddy and the backups can stay on the host. Pick a
  quiet moment, as for the first deploy of the gateway slots.
- **Rolling deploys keep working** if the world container lives as long as the service does now
  and new builds come to it: mount `/opt/bsk/worldserver` from the host, copy the new build there
  and run `docker exec <world> python3 /opt/bsk/tools/rolling_restart.py request update`. The new
  world server starts inside the same container and players move over at their next Nexus trip.
  Replacing the world container instead (`docker compose up` with a new image) kicks everyone,
  exactly as restarting `bsk-world` does.
- **Gateway hand-over** needs two gateway containers side by side: start the new image as
  another container on the next slot port, wait for its `/healthz`, then `docker kill
  --signal=SIGUSR1` the old one, which keeps its players until they change worlds (3 hours at
  most) and exits. Caddy's health checks follow, as now. `--world-state` needs the gateway to
  read the world proxy's state and reach the world server slots' ports: share
  `/opt/bsk/build/live` as a volume and run both with host networking (or on one network with the
  slot ports reachable).
- **The account server** can be replaced like the systemd one (a few seconds' pause in sign-ins).
- **What it buys:** the same images in CI, on a PC and on the VPS, and no .NET or Python on the
  host. **What it costs:** `install.sh`'s logic (slots, the rolling deploy, the lock) rewritten
  for containers, and real players as the test. Until there's a reason to move, the systemd setup
  does everything the containers would.

## Discord

The game's Discord server is https://discord.gg/YTYWTFDRCD (since 2026-11-21; the invite is in `screens::DISCORD_INVITE`, `DiscordCommand.Invite`, `tools/discord/dodmg.py`, `tools/build_wiki.py`, the website's pages and `globalNews.json`). In game, `/discord` opens a window with the invite and an Open button (the Rust client answers it itself, `npc::Window::Discord`; older clients get the server's `DiscordCommand`, the invite in chat). Its bot (`tools/discord/`, the application "DiscMod", shown there as Do Damage with the crown icon) runs on the VPS as `bsk-discord` and:

- posts each release to #updates when it goes live: the version's changelog sections, a link to the changelog page, and a ping of the **Updates** role, which members turn on or off with `/updates`;
- keeps one message in #server-status up to date (players online, the 24-hour peak and 7 days' uptime, from `/api/app/status`, or the server list if that isn't there);
- posts every new Marketplace listing to #marketplace (who, what, the price and how long), as the game's chat announces it too ("Marketplace listings" below);
- posts every Hard Mode character that dies with 1,500 base fame or more (`HardMode.DiscordFame`; not staff's) to #hall-of-iron: the world server adds it to the Redis list `hardmode.deaths` (the last 50, ids from `hardmode.deaths.id`), the bot asks `discord/hardDeaths` every 30 seconds for those after the last it posted (`hard_after` in its state file; on its first start it only notes the newest). The channel is `DISCORD_HARDMODE_CHANNEL`, or else the channel named hall-of-iron, which `setup_server.py --apply` makes (read-only) and writes the id of;
- posts the server's notices for staff to a private channel, if `DISCORD_STAFF_CHANNEL` names one (`staff_loop`; `discord/staffNotices`, from the servers' private part, asked every 30 seconds; `staff_after` in the state file). It posts nothing in a channel that @everyone can see. Make the channel by hand, let the bot see it and post there, and put its id in `deploy/discord.local.env` and the `DISCORD_ENV` secret;
- answers `/status`, `/online`, `/wiki <term>` (the wiki's own search index, with links) and `/play`;
- links members' Discord accounts to their game accounts (`/link`, `/account`, `/resetpassword`, `/unlink`; "Linked accounts" below).

**Settings** are in `deploy/discord.local.env` in the main checkout (git-ignored, never committed): `DISCORD_TOKEN` (the bot's token, from the Discord developer portal), and the server's ids, which `setup_server.py --apply` writes in. `deploy.py` adds where the releases and the site are on the VPS and installs it as `/opt/bsk/discord/discord.env` (mode 600, owned by `bsk`). A deploy without that file (one from GitHub without the `DISCORD_ENV` secret) keeps the settings already on the VPS and still updates the bot's code; with neither, the bot is left as it is. To change the token, edit the file and deploy. The `.env` in the checkout's root is where the owner first put the token; nothing reads it now.

**The server's layout** (categories, channels, the Updates and Verified roles, nicknames that only the bot sets, the read-only info channels that only Owner, Developer and the bot can post in, the bot's name and picture there, and the welcome, getting-started and FAQ messages from `tools/discord/messages/`) comes from `tools/discord/setup_server.py`. It only adds and arranges, never deletes, and reuses channels that are already there (`ALIASES`). Without `--apply` it shows what it would do. After editing a message file, run it with `--apply --refresh-messages`:

```
python tools\discord\setup_server.py --env deploy\discord.local.env
python tools\discord\setup_server.py --env deploy\discord.local.env --apply --refresh-messages
```

**Release posts happen once per release, and only for real ones.** The bot reads `/opt/bsk/dist/client/windows/latest.json` every minute. Only a deploy changes that file: the one GitHub runs when a release is merged into `main`. A version newer than any it has posted gets posted, with the changelog the release was published with. The versions it has posted are kept in `/opt/bsk/discord/state.json`, and before posting it also looks through #updates' recent messages for that version. On its first start it counts everything up to `DISCORD_POSTED_UP_TO` (2.2.1) as already posted. Test publishes (`--publish-to`, the isolated stacks) and runs on this PC never post, because they write elsewhere and have no `BSK_RELEASES`.

**On the VPS:** the first deploy with `deploy/discord.local.env` makes a venv with discord.py (`tools/discord/requirements.txt`, `/opt/bsk/discord/venv`), then installs and starts `bsk-discord`. Later deploys restart it only when its code, settings or unit changed. It holds no player's connection, so restarting it kicks nobody, and it never touches the game's services.

```
sudo systemctl restart bsk-discord         # restart the bot
journalctl -u bsk-discord -n 50            # its log (what it posted, errors)
python deploy\deploy.py --status           # includes bsk-discord
```

**Linked accounts.** A player links their game account to their Discord account, for a Potion of Maxy the first time and a way back in when a password is lost. It's never required: the client's main menu shows a **Link Discord** button and a line under it to registered accounts that haven't (not to guests, and only where the account server has a secret, below).

- *The steps:* the client's Discord screen (`screens.rs` `draw_discord`; main menu, or Account) asks the account server for a code (`account/discordCode`, with the login): 6 characters, good for 10 minutes, a new one replacing the last. The player types `/link code:<code>` in the Discord server; the bot passes the code and the member's Discord id to the account server (`discord/link`), which links the two. The client asks for the character list every 4 seconds while a code shows, so its screen changes once the link is made.
- *What a linked member can do* (all answered privately): `/account` (name, fame, living characters, guild), `/resetpassword` (after a confirm button: a new 12-character password and the account's email; the old password stops working, the count of wrong passwords starts again, at most one reset per account in 10 minutes) and `/unlink`. The client's Discord screen unlinks too (`account/discordUnlink`).
- *The reward:* the first link puts a Potion of Maxy (`DiscordLinks.RewardItem`) in the account's gift chest, once per game account (its `discordReward` field) and once per Discord account (the set `discord.rewarded`), so unlinking and linking again, or one Discord linking account after account, gives no more.
- *Verified:* a linked member has the **Verified** role and their game name as their nickname in the server (`bot.py` `verify`); `/unlink` takes both away, and so does unlinking in the game, within a minute or so: the account server keeps those Discord ids in the set `discord.unlinked` and the bot asks for them every minute (`discord/unlinked`), saying which it has dealt with. `/account` puts both back for a member who left the server and came back (the bot has no members intent, so it isn't told when someone joins). Nobody renames themselves: `setup_server.py` makes the Verified role, writes `DISCORD_VERIFIED_ROLE` into the bot's settings and takes **Change Nickname** from @everyone and from any other role that gives it (the staff's, managed roles and administrators aside). The bot needs **Manage Roles** and **Manage Nicknames**, with its own role above Verified; the script says so when it lacks them. Discord lets no bot rename the server's owner or anyone ranked above it: they get the role, and are told the nickname couldn't be set. Without `DISCORD_VERIFIED_ROLE` the bot leaves roles and nicknames alone.
- *Gilded:* a linked member whose account's Realm Pass is Gilded in the season running now has the **Gilded** role (gold, shown apart in the member list; `bot.py` `gilded_loop`). Every 5 minutes, and 5 seconds after the season's end (the answer's `Ends`), the bot asks the account server for those members (`discord/gilded`: `DiscordLinks.GildedIds`, the linked accounts in `discord.accounts` whose `pass` field is Gilded for the season `PassData.At` gives now, `PassState.GildedIn`), gives them the role and takes it from the members it gave it to who aren't on the list: their season ended (the pass's own field changes only when its player next plays, so the season is what decides), or they unlinked. `/link` and `/account` give or take it at once (`<Gilded>` in the answer), and `/unlink` takes it. It keeps the members it gave it to in its state file (`gilded`), takes the role only from those (one given by hand stays), and changes nothing while the account server doesn't answer. Without the members intent it isn't told who rejoins, so every hour it looks at every Gilded member again. The role is `DISCORD_GILDED_ROLE`, or else the server's role named Gilded (`setup_server.py --apply` makes it and writes the id in); with neither, no role. The bot's role must be above it. Try it without Discord: `bot.py --env <file> --try gilded` prints who has it.
- *The rules:* one Discord account to one game account. Guests can't link (they register first). A member gets 5 wrong codes in 10 minutes.
- *The secret:* the bot's requests (`discord/link`, `unlink`, `account`, `resetPassword`; `source/App/Controllers/DiscordController.cs`) carry a secret the account server checks (`serverSettings.discordSecret` in its `server.json`, or `BSK_DISCORD_SECRET` in its environment, as in the containers). With none set there's no linking: those requests fail, the character list has no `<Discord>` and the client shows no reminder. Nobody sets it by hand: `deploy.py` makes it from the bot's token in `deploy/discord.local.env` (HMAC-SHA256, `dodmg.link_secret`; or `BSK_LINK_SECRET` there, if the owner wants one of their own) and writes it into the account server's `server.json`, and the bot makes the same from its token. A deploy without the bot's settings keeps the secret the server has (`install.sh`). A new token changes both at the next deploy. The requests go over https (`https://dodmg.com/api/discord/...`, forwarded to the game machine's gateway); the account server's port 8080 answers them too, to anyone with the secret.
- *In Redis:* `account.<id>` gains `discordId`, `discordName` (the Discord name when linked) and `discordReward` (when the potion was given); the hash `discord.accounts` maps Discord ids to account ids; the set `discord.rewarded` holds the Discord ids that have had the potion; the set `discord.unlinked` those unlinked in the game until the bot has taken their role away; `discord.code.<code>`, `discord.codeFor.<account>`, `discord.tries.<Discord id>` and `discord.reset.<account>` last 10 minutes each. To unlink someone by hand: `hdel account.<id> discordId discordName` and `hdel discord.accounts <Discord id>`.
- *Trying it without Discord:* start an isolated stack with `BSK_DISCORD_SECRET=<anything>` in the environment, give the bot an env file with `BSK_ACCOUNT=http://127.0.0.1:<account port>` and `BSK_LINK_SECRET=<the same>`, and run a command as a made-up member: `python tools\discord\bot.py --env <file> --as-member 111:alice --try "link ABC234"` (also `account`, `resetpassword`, `unlink`). The client's `--screen discord-code` shows a code (client-rs/AGENTS.md).

**Marketplace listings.** Each new listing (from the inventory or the vault; not a hidden admin's) is announced by the world server that took it (`Marketplace.Announce`): a `Marketplace` line in chat to every player on every world server (`ChatType.Market` over the inter-server chat channel, skipped by anyone who ignores the seller), and an entry in the Redis list `market.feed` (JSON: listing id, item name, price, seller, hours, time; newest first, the last 100). The bot asks the account server every 30 seconds for those after the last it posted (`discord/market`, with the linking secret) and posts them to #marketplace, up to 15 to a message. It keeps the last id it posted in its state file (`market_after`); on its first start it only notes the newest, so nothing old is posted. The channel is `DISCORD_MARKET_CHANNEL`, or else the server's channel named marketplace (`setup_server.py --apply` makes it, read-only, and writes the id in). Each purchase (`Marketplace.AnnounceSale`; not a hidden admin's) is announced the same way: the chat line, and a feed entry with `kind` "sold" and the buyer, its id taken fresh from `market.NextId` so the feed stays in order for the `market_after` cursor. So are an offer taken and a buy order filled ("sold"), an auction won ("won", when the sweeper settles it), a bid on an auction ("bid", `Marketplace.AnnounceBid`, with the bidder as `buyer` and a fresh id; offers on fixed-price listings aren't announced), a listing put up for auction ("auction", with `buyout` when it has a buy-now price) and a buy order posted ("wanted", with `qty` and the `buyer`); `tools/discord/dodmg.py` (`market_line`) words each kind. Without the linking secret it posts none.

**Testing:**
- `python tools\discord\bot.py --dry-run` prints the release post (`--release 2.2.0` for another one from the changelog) and the `/status`, `/online` and `/wiki` answers and two made-up #marketplace posts, without connecting to Discord.
- `bot.py --env deploy\discord.local.env --post-release <version> --channel <id>` posts one release to a channel. Use a private test channel, and delete it after.

Running the bot itself on this PC (`bot.py --env ...`) works for a quick check, with `DISCORD_STATE` pointed somewhere outside the repository. Don't leave it running beside the VPS's: both would edit the status message and answer commands.

## Gold store

Players buy gold at https://dodmg.com/gold.html (`website/gold.html`, `gold.js`) with PayPal or a card. The account server sells (`App/Controllers/GoldController.cs`, `App/PayPal.cs`, Redis side `Shared/database/GoldStore.cs`): the prices are set there, never by the page; it makes a PayPal order for the pack, and once the buyer approves it in PayPal's window it captures it, checks with PayPal that the capture completed for that order's amount, currency, account and pack, and pays the gold in (one Lua script, so an order is paid in once however often it's captured or announced). A player who's online sees it at once ("+N Gold" over the character and a chat line, `WorldServer/core/GoldNews.cs` on the Redis channel `Gold`).

**Setting it up** (until then the page says the store is closed):

1. A PayPal **Business** account for the address the money should go to (a personal account can be upgraded for free), with the email confirmed.
2. At https://developer.paypal.com, Apps & Credentials, make a REST app under that account: its client id and secret. The Sandbox tab has test keys and test buyer accounts; Live has the real ones.
3. Copy `deploy/paypal.example.json` to `deploy/paypal.local.json` in the main checkout (git-ignored) and fill in `mode` (`sandbox` first, `live` for real money), `clientId`, `secret` and `payeeEmail` (the PayPal account paid; empty means the account that owns the app). The store sells in euros (`PayPalSettings.StoreCurrency`; dollars until 2.6.9, and a `currency` left in the file is ignored). `packs` (id, gold, bonus included in gold, price in euros, best) can change; drop `packs` for the defaults (`GoldStore.DefaultPacks`: €1 = 100 gold, with bonus gold of 5% at €5, 10% at €10, 15% at €20, 20% at €50 and 25% at €100). For deploys from GitHub, put the same JSON in the `PAYPAL_CONFIG` secret of the production environment. A deploy without either keeps the settings already on the server (`install.sh`); `server.json` there is mode 600.
4. In the REST app, **Webhooks**, add `https://play.dodmg.com/api/gold/paypal-webhook` with the events `CHECKOUT.ORDER.APPROVED`, `PAYMENT.CAPTURE.COMPLETED`, `PAYMENT.CAPTURE.PENDING`, `PAYMENT.CAPTURE.REFUNDED` and `PAYMENT.CAPTURE.REVERSED`. It pays in orders whose page was closed after approval and payments PayPal held back, and takes refunded or charged-back gold back. Its body is never trusted: each event only names an order or capture, which the server looks up at PayPal with its own keys.
5. Deploy (the account server restarts; nobody is disconnected), and buy the smallest pack in sandbox with a sandbox buyer account before switching `mode` to `live`.

**Records** (Redis): `gold.order.<PayPal order id>` (unpaid ones expire after a day, paid ones are kept), `gold.orders.<account>`, `gold.capture.<capture id>`, `gold.sales` (gold, orders, refunds and `cents.<currency>` sold) and `gold.log` (every payment and refund, newest first, the last 1,000, with the buyer's PayPal address). The account server's log has a "Gold:" line for each order, payment, pending payment and refund. A refund takes back as much of the gold as is left and logs what was already spent (`missing`); a partial refund is only logged. Store sessions (`gold.session.<token>`) last an hour after the last request; an account may make 12 orders an hour.

**Discounts:** a `GoldDiscount` in `GoldStore.cs` (`GoldStore.BlackFriday`: 50% off for 24 hours) starts the first time an account server that has it starts with PayPal enabled, before its `LastStart`; `gold.discount.<id>` keeps when it ends, so it runs once. The store sells the packs at the cut price (to the cent, at least €0.50) while it runs, and the page shows a countdown and the usual prices struck through. In game, a player entering the Nexus gets a banner (`GlobalNotification` kind 1, the Rust client's `goldsale.rs`) and a chat line, at most once every 10 minutes an account (`gold.told.<account>`). To end one early, set its key to a past time and restart `bsk-account`.

**Testing** without money: `python tools\testclient\paypal_mock.py --port 18099` (a stand-in for PayPal's API), `python tools\testclient\iso_stack.py --slot N start --paypal http://127.0.0.1:18099`, then `python tools\testclient\gold_store_test.py --account http://127.0.0.1:<account port>` runs the whole flow (23 checks: paying once, pending, closed page, made-up webhooks, refunds, refusals); `dotnet test source\Tests --filter GoldStoreTests` tests the Redis side. The page itself, built with `tools\build_site.py` and served with `/api` forwarded to the stack, takes `?mockpay=http://127.0.0.1:18099` on localhost for a button that pays at the stand-in. Windows sometimes reserves port ranges (`netsh int ipv4 show excludedportrange protocol=tcp`; on 2026-11-19 8021-8120, every slot's account port): pick a slot whose ports are clear.

## Admin

Rank is the `rank` field of the account in Redis:

| Rank | Role |
|---|---|
| 0 | Regular |
| 1 | Donator |
| 2 | Supporter |
| 3 | Sponsor |
| 4 | Sandbox |
| 5 | Moderator |
| 6 | Admin |

```
source\Redis\redis-cli.exe hget names MEAPY      # account id for a name (upper case)
source\Redis\redis-cli.exe hset account.2 rank 6
```

The new rank applies from the player's next login. The commands are in `source/WorldServer/core/commands/`.

Full admin powers come from a separate `admin` flag. It passes every command check, and lets the player fire items from any inventory slot (for the admin class weapons) and visit other players' vaults. It is stored as a single byte:

```
echo HSET account.2 admin "\x01" | source\Redis\redis-cli.exe
```

### Staff dashboard

The private operations dashboard is at `https://dodmg.com/admin.html`; it is not linked from the public website or included in its sitemap. The Rust client's main menu shows an Admin dashboard button only for a signed-in account with the admin flag or rank 6. The button opens the page, where the admin must still sign in with the game's name or email and password. The account server verifies the account at sign-in and on every dashboard request. It issues an eight-hour, sliding, HttpOnly, Secure, SameSite=Strict cookie through the browser gateway; signing out revokes it. The page itself contains no account data until the API authorizes the session.

The Overview shows public-world health and uptime, player counts and capacity, the current week's server activity, popular dungeons, dungeon-clear leaderboard, the countries players played from in the window (and how many from each are online), how players found the game, gold-store totals and a redacted recent payment list. Online (also a click on Players online) lists who's in the game now: the class and level they're playing, how long they've been on, the world and server they're in, guild, living fame, Realm Pass, fame and gold, searched and sorted, refreshed every 15 seconds; admins and those using `/hide` are listed too, marked, and admins aren't in its count. Economy shows the recorded fame/gold adjustments by day and source; pointing at a bar, a total or a source (or tapping it, or reaching it with Tab) shows who: the top players, what each earned or spent it on, and for deaths the character, its killer and the world. Guilds lists every guild somebody is in (hall, members, who's online or played in 14 days, guild fame, places in the Hall of Champions); picking one shows its members, their fame and dungeons in the window, with the same pointing for who, its board, and its vault's contents and last 100 moves. It only shows: nothing there changes a guild. Players lists everyone, searched by part of a name, filtered and sorted, 50 to a page; picking one, there or in a guild, shows the guild and rank, account balances, lifetime earned counters, living and dead characters, recent tracked economy and dungeon activity, and gold-store purchase history. A player's page also shows their Realm Pass (tier, XP, what's unclaimed, whether it's Gilded, and in which seasons it was), and an admin can give them pass tiers or XP there; both lists show the tier and who is Gilded. An admin can revive a dead character from this view only while its account is offline; the character returns to the living roster with its saved progress and equipment, and its historical death record remains. Admin-only Testing worlds are excluded from public health counts.

Per-account economy adjustments and credited dungeon clears start collecting when this build is deployed. Those daily Redis records expire after 90 days; the dashboard does not invent earlier history. Fame and gold adjustments include the Marketplace, Realm Pass, Gold Store credits and refunds, shop purchases, and other tagged game rewards and spends. Paid gold orders also appear in the separate Gold Store totals. Admin accounts (the admin flag or rank 6) are left out of everything it shows, as their tests and commands would skew it: their fame and gold are not logged, and what was logged before is left out of the server-wide totals, item spending and recent payments (in a Marketplace sale only the admin's side); their dungeon clears are not logged (`QuestTracker.DungeonCleared`) and those logged before come off Popular dungeons; the account count leaves them out, players online count only those who aren't admins (`CoreService.PlayersOnline`, from the world servers' shared player lists; the status history the website shows counts the same, while the server list players see still counts everyone), the weekly dungeon board skips them, and the Gold Store's totals as shown take off admins' own credited and refunded orders (their last 50; the records stay as they are). The world servers leave them out of the week's activity counters (`WeeklyStats.Count(player, ...)`: deaths, level 20s, characters made, potions, forging, pets, event credits; a kill, a realm event or a completed chain counts only with someone who isn't an admin near or in the world, a dungeon only with one credited, a failed chain only one a non-admin went into; the Herald's week shows the same counts). Current balances and existing lifetime account totals remain available. The dashboard does not reveal PayPal addresses or payment identifiers.

Deploys the account server, world server, Rust client, browser gateway and website. No Redis migration is needed, and nobody is disconnected. The new daily analytics keys are `admin.economy.<yyyyMMdd>`, `admin.economy.<account>.<yyyyMMdd>`, `admin.dungeons.<yyyyMMdd>` and `admin.dungeons.<account>.<yyyyMMdd>`.

Who earned and spent comes from `GET admin-dashboard/economy-players?days=7|30|90` (`AdminAnalytics.ReadEconomyByAccount`, `EconomyBreakdown`), which reads every account's daily records, so the page asks for it only while the Economy tab is open. It covers the 90 days already kept. A new source passed to `UpdateFame`, `UpdateCurrency` or `GiveFame` needs its words in `SOURCES` in `website/admin.js`. Fame from deaths had no source before 2.7.10 (`fame.earned.other`) and is read as `death`; a death's world is kept since 2.7.10 (`DbDeath.World`).

The countries come with the Overview (`StaffCountry`): how many accounts, admins left out and guests counted, were last seen in the window or are in the game now, by the country of their latest game sign-in (`lastSignInCountry`, which the world server looks up locally as they come in; no address is read or sent anywhere). They need the GeoLite2 database on the game's server ("Admin dashboard and weekly pulse" below); without it, and for those not in the game since 2.7.0, a player counts as unknown.

How they found us comes with the Overview too (`FoundUsPoll`): the answers to the card the Rust client shows once an account in the Nexus (`client-rs/app/src/foundus.rs`), all time, with how many came in the window and how many closed the card instead; admins left out, guests counted. The world server asks as somebody enters the Nexus, at most once a day until they answer or close it; the client answers with `/foundus <id>`. The answers are in the Redis hash `poll.foundUs` (account to answer and time), with no expiry. The options are listed in `FoundUsPoll.Options` and `OPTIONS` in `foundus.rs`, which a server test keeps the same; an id that's been live must not be reused for something else.

Online comes from `GET admin-dashboard/online`: the lists of players the world servers share over Redis every two seconds (`ISManager`), each account once (`StaffOnline`), so a crashed server's players stay on it for up to 30 seconds. Since when they've been on is kept in Redis (`online.since.<account>`, `PlaySession`), as each world is a new connection: the world server renews it every 30 seconds and it runs out two minutes after the last time, so changing worlds, a hand-over to an updated server and a short break go on with the same session. The class, level and time are blank for players on a world server older than this. Guilds and Players come from `GET admin-dashboard/guilds`, `guild?id=&days=7|30|90`, `players?q=&show=&sort=&dir=&page=` and `player?id=` (or `?name=`), read by `StaffDirectory`, which never reads an account's email, IP or notes. Living fame and board places are the Hall of Champions' last ranking, so they are missing for some seconds after the account server starts. A guild's fame, gold and dungeons are those of the members it has now, from before they joined too, as joining and leaving aren't recorded; admins are listed but not counted. The vault's history has names, not accounts. Each view has its own address (`admin.html#guild/12`, `#player/345`), which still needs the sign-in.

Pass tiers and XP given there (`POST admin-dashboard/pass`, `accountId` and `tiers` or `xp`) wait in Redis (`pass.given.<account>`, `PassGifts`), as only the world server writes a pass: it puts them on at once for somebody in the game, told over the `Pass` channel (`PassGiftNews`), else as they next come into a world (`PassTracker.TakeGift`), and tells the player. They are exact (no Momentum), up to a whole pass at a time; tiers stop at the last one, XP goes on towards caches. One not taken before the season ends goes to the season they next play in. It can't be taken back. The account server's log names the admin, the player and what was given. Whoever is Gilded comes from the pass as it stands this season (`PassStanding`), so one Gilded last season doesn't count.

## Code history

The code is [Meapy/Do-Damage](https://github.com/Meapy/Do-Damage), a standalone repository. It began as a fork of HaloCelsius/betterSkillys (itself from runes02/betterSkillys and Slendergo's TK-Reborn), merged with [Aurusenth/betterSkillys](https://github.com/Aurusenth/betterSkillys), which adds item tiers and glow, an admin class, the Admin Arena and Shaitan dungeons, Battle for the Nexus, a new nexus and vault, and more. In `PlayerShootHandler.cs`, the merge keeps HaloCelsius's rate-of-fire and projectile-count checks for players who aren't admins.

On 2026-10-18 the history was condensed from 1,416 commits to one per milestone, each holding the exact files of the original commit that ended it:

- upstream: TK-Reborn's months in 2022, its 2023 cleanup, betterSkillys in 2024, and HaloCelsius's changes to March 2025, with the people who worked on each as co-authors;
- this setup and the Aurusenth merge, the playable dungeons, the Nexus Bazaar;
- then one commit per Rust client release, from 1.1.0 on.

Each commit's message lists the original changes and says which range of the full history it replaces. The full history is the local branch `full-history` (not pushed) and the old fork, Meapy/betterSkillys.

The remotes `upstream` (HaloCelsius) and `aurusenth` share no history with `main` any more: bring in a later change of theirs by hand (`git cherry-pick` or a copy), not with `git merge`.

## Changes

What each change did, why, and where it lives: [docs/changes/](docs/changes/), a file a month, newest first
(a bold title an entry; search them all for a name). Add yours at the top of this month's file.

## Classes, minigames and the economy

Where the newer classes, their items and pets, the minigames, the second behaviour engine and the
fame economy live. Edit these files directly.

- **Items, pets and classes:** `custom/DoomedRealms.xml` and `DoomedRealmsGrounds.xml` in
  `assets/xml`. Their type codes are 0xD000–0xDFFF: never renumber one, because
  characters store items by type code; give a new object an unused code. Their sprites are the
  sheets in `assets/doomed`, named with a `dr` prefix in `assets/manifest.json`. They stay out of the random
  tier drops, apart from the newer classes' slot types (`TierLoot.DoomedClassSlots`,
  `DoomedPoolItems`).
- **Classes:** Mechanic, Ascendant, Summoner, Druid, Sharklord, Blademaster, King, Palemaster,
  Father, Adept, Monk, Pirate and Snowman, and the Vaelith (its own XML in
  `Players.xml`, its wings in `CustomItems.xml`, its ability `Player.Judgement.cs`,
  its sprites `tools/draw_vaelith.py`). The Adept's quills are in `CustomItems.xml`, their ability
  `Player.Glyph.cs` and the class's sprites `tools/draw_adept.py`. The Bard is an original class, but its Ballad is
  `Player.Ballad.cs` and its sprite, skins and lutes' icons `tools/draw_bard.py`. Pirate and Snowman have the ids "Pirate (Doomed)" and
  "Snowman (Doomed)" (the plain names are monsters) and show as Pirate and Snowman. Their abilities
  are in `Player.UseItem.Doomed.cs` (PearlAbility, Summon, Forcefield, SamuraiAbility,
  TomeDamage, PartyAOE, MultiDecoy, MonsterToss, MiniPot; the forcefield is `Forcefield.cs`; the
  Father's censers' Ward is `Player.Ward.cs`; the Mechanic's BuildTower is `Player.Turrets.cs`
  and its turrets `Turret.cs`; the Monk's Chi and FlowStrike are `Player.Flow.cs`), and
  their summons and pearl substitutes are allies in `BehaviorDb.DoomedAllies.cs`. Their
  slot types 126 and 128 are 26 and 28 elsewhere, which betterSkillys uses for pet eggs and lutes;
  the clients name them in `ItemConstants`.
- **Pets:** `BehaviorDb.DoomedPets.cs` gives every pet a follow and its attacks (PetHeal, PetStrike,
  PetNova, PetShoot, which fires the owner's server shots so the damage is the owner's;
  PetOwnerEffect and PetOwnerBoost for the pets' abilities). Each pet has a size (Tiny, Small,
  Medium, Large, or Oryx for the Lil' Oryxes) that sets its healing (`Player.PetPen.cs`) and how big
  it's drawn (`<Size>`). Its generator's `PermaPet` carries what the Rust client's tooltip and the
  wiki show: `petSize`, `petDps`, `petHp`/`petHpMs`, `petMp`/`petMpMs` and `petEffects`; change
  them with the pet's attacks.
- **Worlds:** `custom/DoomedRealmsWorlds.xml` lists the minigames, the shop, Oryx's Inferno and
  Elysium, and the Elder dungeons; their maps are in `worlds/Doomed/`. Admins open any of them
  with `/dungeon <name>`.
- **Elder dungeons:** `tools/make_elder.py` builds them from the regular dungeon (`DUNGEONS`): the
  darker "Elder" grounds and walls with "Lit 1" to "Lit 6" floors, onto `ElderAssets8x8.png`, and
  an "Elder" copy of every monster and spawner that has none (`ElderGrounds.xml`,
  `ElderObjects.xml`; type codes in `tools/elder/types.json`), then `tools/elder/` gives them their own
  looks. Elder monsters have twice the
  regular one's health, its defense + 10, 1.3 times its projectile damage and twice the experience
  (`rebalance_elders`). `make_elder.py map <WorldClass> ["<file>.jm"]` writes an Elder dungeon's
  map: the regular map swapped for its Elder versions, with braziers whose light is baked into the
  floor; add or update its world in `DoomedRealmsWorlds.xml` (it prints the `<RandomLayout>`).
  Each regular behaviour file builds both versions (`PirateCaveBehaviours(db, elder)` and so on,
  helpers in `BehaviorDb.Elder.cs`): a quarter shorter cooldowns, Elder minions, and the regular
  loot plus the Elder drops.
- **Minigames:** `core/worlds/impl/doomed/DoomedWorlds.cs`, which `WorldManager.CreateNewWorld`
  asks first: the Arena (`DoomedBattleArena`; waves from `ArenaPools`, best runs in the Redis
  sorted set `doomed.arenaLeaderboard`), the Zombies Minigame (defend the tower), Sheep Herding and
  Zombies (endless waves), and the `/shop` world. Monsters report to their world through the
  WorldEvent behaviour.
- **The second behaviour engine:** `logic/doomed/DoomedRuntime.cs` runs the monsters defined in
  `logic/doomed/DoomedMonsters.cs` (composites, attacks, movement, spawning, events and loot),
  registered in `BehaviorDb.DoomedMonsters.cs` with `InitDoomed`, which steps aside for a
  hand-written `Init` of the same monster. `DoomedExtraLoot.cs` adds drops where theirs are thin;
  `DoomedAliases` (`BehaviorDb.Initialize`) lets an Elder monster share its regular version's
  behaviour.
- **The realm's lines and the Realmforge:** `Shared/resources/RealmLines.cs` (the lines, prices
  and tempering), `tools/build_realm_lines.py` (the items, written into `CustomItems.xml`; its art
  `tools/realm_line_art.py`), `Player.Realmforged.cs` (the forms' powers and looks) and
  `commands/doomed/Realmforge.cs` (the materials and the Realmforge's actions).
- **Economy:** `core/commands/doomed/DoomedEconomyData.cs` holds the forge's special recipes, the
  sell prices and the `/shop` lists; `ForgeRecipes.cs` adds the two-of-the-tier-below recipes;
  `DoomedEconomyCommands.cs` and `ForgeHandlers.cs` (messages 95-99 and 102) run the Divine Forge,
  selling for fame, `/shop` and `/gear` (once per character: the Redis set `doomed.gearClaimed`).
- **Commands:** `DoomedRealmsCommands.cs`: everyone `/swho`, `/getquest`, `/rules`, `/stats`,
  `/nothing`; supporters `/d`, `/say`, `/stars`; admins `/level`, `/summon`, `/god`, `/ci`, `/fame`,
  `/gold`, the stat setters (`/hp` to `/wis`), `/addeff`, `/remeff`, `/osay`, `/kill`, `/rank`,
  `/ip`.
