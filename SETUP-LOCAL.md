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
2. `Play Client.bat`. This runs the client with the AIR runtime from `tools/airsdk`.

## Client

The client is an Adobe AIR app built from `client/src` with the AIR SDK 32 compiler. Unzip `AIRSDK_Compiler.zip` from airdownload.adobe.com into `tools/airsdk/`.

```
python tools\build_client.py                            # client\bin\client.swf for this PC
python tools\build_client.py 188.141.12.3 --package     # dist\betterSkillys-Client.zip for other players
```

For testing changes without touching the live servers or your own client, `tools/testclient/` has isolated test servers (ports 6380, 8081, 2052) and a separate test client; see `client/AGENTS.md`.

The account server address is compiled into `LocalhostSetup.as`, so the script copies the sources to `build/src` and sets it there. The package is a self-contained Windows app (AIR captive runtime) signed with a self-signed certificate in `build/`.

The Rust rewrite of the client (`client-rs/`, see its AGENTS.md) does everything the AIR client does and also runs in a browser. Its package is built the same way:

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
- **Logs:** `build/live/<slot>/logs/wServer/`, and the proxy's in `build/live/proxy.log`.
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
- **Play on this PC with `Play Client.bat`**, not the friends' package. The package connects to the public IP, so all of your game traffic goes out through the router and back in (NAT loopback), which loads the router and makes the game lag for players connecting from outside. The account server now sends this PC's LAN address to clients that arrive that way, but the local client avoids the router altogether.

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
  (`client/src`, found through `client-rs/assets/manifest.json`), copied into `wiki/sheets/` and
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
client (`--account https://<site>/api --package --publish`) when `client-rs/` or `client/src/`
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

- **Logs:** `/opt/bsk/build/live/<slot>/logs/wServer/`, `/opt/bsk/build/live/proxy.log` and
  `deploy.log`, `/opt/bsk/app/logs/`, and the journal.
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
     `client-rs/` or `client/src/` changed since that release, it publishes the new one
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
  and the Docker images.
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

## Changes from upstream

- **Oryx's Sanctuary, Inferno and Elysium redrawn** (2026-12-28, 2.7.10; `tools/oryx_worlds/`): in the
  Elder dungeons' style, looks only. `looks.py` paints the `OryxWorlds*.png` sheets (`floors.py`,
  `walls.py`, `things.py` and `grove.py` for props, `shots.py`, `court.py`, `horde.py`, and `mad_god.py`,
  `infernal.py` and `celestial.py` for Oryx 3, 4 and 5; `actors.py` says who is painted by what) and points both copies of the
  three worlds' XML at them; `build_hash_cellar.py` and `build_elysium.py` run it last.
  - The Inferno and the Elysium are recoloured from the Sanctuary's looks of before, which its XML no
    longer has: `stock.json` keeps them, and `looks.stock` gives them back to those two scripts. A new
    piece of any of the three needs a painter in `FLOORS`, `WALLS`, `THINGS` or `ACTORS`, or it keeps its
    old look; one that's named there and isn't in the XML stops the script.
  - The Inferno's monsters throw their own copies of the common shots (`INFERNO_SHOTS` in
    `build_hash_cellar.py`, looks only), so repainting them leaves everyone else's alone.
  - `O4 Lava`, `Elysian Grass`, `Elysian Palm` and `Elysian Pillar` are copies of the realm's, so theirs
    didn't change with them.
- **The servers' private part** (2026-12-28, 2.7.10; `source/Directory.Build.targets`,
  `Player.Watch.cs`, `Watching.cs`): code that isn't in this repository can be compiled into the
  servers and their tests from a private one ("Deploying from GitHub"). The world server tells it
  what clients say they did (partial methods, empty without it: moves, shots, hits, escapes), and it
  may turn one down. The staff dashboard has a **Watch** tab when the account server has the part
  (`admin-dashboard/watch`), with all its words from there, and the Discord bot a private channel for
  its notices. What it does, its settings and its Redis data are described in that repository only.
- **XP ducks for level 1 characters** (2026-12-27, 2.7.10; `NexusGuide.NewcomerArrived`,
  `NexusWorld.AddToWorld`): each time a level 1 character enters the Nexus, the pond is filled back up
  to 100 ducks at once, the ones left staying. For anyone else a new flock still waits for the
  five-minute check that finds every duck shot.
- **The Elder Mad Lab, its two bosses' Necromantic revival and their items** (2026-12-27, 2.7.10;
  `tools/make_elder.py`, `tools/elder/lab.py`, `BehaviorDb.Lab.cs`, `logic/behaviors/LabFights.cs`,
  `MadLabWorld.cs`, `MadLabLayout.cs`): both labs are one builder, `LabBehaviours(db, elder)`, and one
  world, laid out by the same rules and turned Elder (`MadLabLayout.ToElder`); the Elder's numbers are
  the other Elder dungeons'. Its work lamps light the floors round them; the vats stay unlit.
  - The way in: the regular Dr Terrible leaves the portal half the time, a realm's Empowered boss in
    place of the regular one (`ElderPortals`), and the key costs 30 gold.
  - Elder-only phases at 30%: Dr Terrible's Meltdown (`GasFlood`: "Lab Gas Warning", then "Lab Gas
    Flood", over three of the room's quarters) and the Horrific Creation's Overcharged (its AltTexture
    8; a leap into a blue vat shorts it out for 7 s).
  - Raised: Chain Reaction and Critical Mass, Wild Growth and Short Circuit (`EmpoweredSignatures.cs`).
    The raised Creation can be hurt outside the vats. 34 bosses leave remains now.
  - Items, 1.5% from the raised boss: **The Terrible Coil** (Mechanic; `Player.LiveWire`, a current
    between its turrets) and **Hands of the Horrific Creation** (Monk; punches leap for 5 s after a
    strike with five Chi). `build_resurrection.py --new` adds a new boss's objects, sprites and config
    and leaves the hand-tuned rest; then run `tools/elder/looks.py` and `shots.py`.
  - A floor or wall missing from `FLOORS` or `WALLS` (`tools/elder/drawn/`) raises no error: it keeps the
    regular one's look, darkened. `TheRaisedCourtsShotsAndTheElderFloorsPictures` holds the lab's in.
  - The scripts in `tools/elder/` write the same XML files: run them one after another, never at once
    (`make_elder.py`, `looks.py`, `monsters.py`, `shots.py`). `make_elder.py` moves the cells of
    `ElderAssets8x8.png`: `ManorVault.xml` (both copies) names three of them by hand, its shelves, so
    look at them after a run.
- **Graded monsters grow in proportion** (2026-12-28, 2.7.10; `Enemy.GradeGrowth`): a Rare, Epic or
  Legendary monster gains its `RollSize` (25 unless its XML says) once, twice or three times, at most
  a quarter of its own `Size` each, whether it rolled the grade itself or the Arena or `/spawn` gave
  it. The Arena used to add a flat 100 to 300, which made an 80 pixel boss at Size 56 four times as
  big. `ArenaRoundsTests.GradedMonstersGrowInProportion` holds every Arena monster to it.
- **Monsters' pictures drawn faster** (2026-12-28, 2.7.10; `client-rs/app/src/redraw.rs`): the client
  draws a sprite's scaled, outlined and glowing picture on the processor the first time it's needed,
  one for each frame, size and glow, and keeps it. A crowd arriving at once needs dozens in one frame, so
  a monster's `Size` should come from a few values, not at random. The filters work a row at a time,
  the blur with running sums; the first, plain ones stay in the tests to compare with.
- **Fewer stat potions and less gear from the realm** (2026-12-28, 2.7.10; `MobDrops.cs`, the realm's
  `BehaviorDb.*.cs`): the Godlands' gods, `R2Mob`, `R2Quest` and `R2Camp` drop them at half the
  chance (gods 2% to 7.5%). A realm event brings about 0.5 to 0.9 a player before boosts, however
  many bosses it takes: `EventPots` for one killed whole, `EventPartPots` for each of the statues,
  guardian bees and the Thief's coffers, `PentaractPots` for each tower; the Thief with all three
  coffers 1.4. `BasicPots` is for dungeon and Arena bosses. `GodlandsTests` holds gods and events
  to these; a new event uses `EventPots` and `EventDrop`. Tiered gear is halved the same way:
  `MountainDrop` (gods, `R2Mob`; the Hive's queen has the old rates written out), `R2Quest`,
  `R2Camp`, and events on `EventDrop`, `EventPartDrop` and `PentaractDrop` (0.28 to 0.42 of a piece
  an event, the Thief up to 0.7), `BasicDrop` staying the dungeon bosses'. So are the
  tiered drops of `BehaviorDb.Shore.cs` to `Highland.cs`, the golems, and the heroes and their
  minions (`DoomedExtraLoot` `Hero`, `Minion`); health and magic potions aren't. The Arena's
  rounds with the same monsters drop less too.
- **Potions of Max for a maxed stat** (2026-12-28, 2.7.10; `Loots.cs` `MaxPotionStats`,
  `MaxPotionRate`; `Player.IsStatMaxed`): each drops at half its chance, from any monster, for a
  character whose stat is at its highest; Life's and Mana's always at the full one. This and
  the realm's lower drops are left out of the changelog on purpose.
- **Half the fame from quests, achievements and the Warcaller** (2026-12-27, 2.7.10; `quests.json`
  `quests`, `bonus`, `tierRewards`; `community.json`): every fame reward halved and rounded (to 10s
  below 100, but 75 stays; 25s up to 500; 50s above). Login rewards and First Steps are as they
  were. Amounts are read at the claim, so unclaimed rewards pay the new ones.
- **The Elder Abyss's way over the lava** (2026-12-27, 2.7.10; `PATHS` in `tools/make_elder.py` and in
  `tools/elder/drawn/floors.py`): pale stone slabs, `Elder Partial Red Floor`, in place of the regular
  Abyss's red squares, which couldn't be told from the Elder lava. What's laid over a hazard has to
  differ from it in colour and brightness both.
- **The King earns assist credit** (2026-12-27, 2.7.10; `Enemy.Condemn`, `Player.Decree.cs`
  `GainTribute`; `Tests/KingTests.cs`): his decree is no condition effect, so it missed the hooks
  that credit helpers ("Assist credit" below). Condemning an enemy is now a debuff on it (25% of
  what others hit it for while the decree holds, spread ones too), and Tribute a buff on whoever
  else carries it (50% of what they hit for 10 s after each stack), under the usual caps.
- **The Elder Ice Tomb, its Court's Necromantic revival and their three items** (2026-12-27, 2.7.10;
  `tools/build_elder_ice_tomb.py`, `tools/ice_tomb/elder.py`, `BehaviorDb.IceTomb.cs`,
  `logic/behaviors/IceTombElder.cs`, `IceTomb.cs`, `IceCourt.cs`): the Ice Tomb and its Elder are one
  builder, `FrozenTombBehaviours(db, elder)`; the Elder's rules are the other Elder dungeons' (health
  x2, defense +10, damage x1.3, attacks at 3/4 of their cooldown).
  - `build_elder_ice_tomb.py` writes `ElderIceTombGrounds.xml` and `ElderIceTombObjects.xml` (both
    copies), the `ElderIceTomb*` sheets and `worlds/Doomed/Elder Ice Tomb.jm` from the regular tomb's;
    type codes are kept in `tools/ice_tomb/elder_types.json`. Run it again after
    `build_ice_tomb.py`, then `gen_rs_manifest.py`. It isn't one of `make_elder.py`'s dungeons.
  - Its looks: `court.POSE["lively"]`, set by `elder.py`, draws a pose before each strike (cell 4 of a row)
    and a second step; the regular tomb leaves it off, so its sheets don't change. Floors and walls are
    `tools/ice_tomb/elder_tiles.py`'s, with the other Elder dungeons' tools; `lit_floors` lights them
    with `<Light>`. The raised three's bodies are `grave()`'s and their shots "Raised ..." objects.
  - The way in: the last of the regular Court to fall leaves the portal half the time
    (`DropPortalOnDeath`'s `lastOf`), an Empowered Rime Herald leaves it instead of the regular one
    (`ElderPortals`), and the key costs 50 gold.
  - Elder-only phases, each at 30%: Kaldrun's Avalanche Siege, Ysolde's Stolen Dawn (`StolenDawn`)
    and Hrimgar's Great Hunt (`HuntTrail`), then the last one's Long Night (`LongNight`: its own last
    stand and the fallen two's by turns). Encounter cues 95-98, floor number 12.
  - After the other Elder dungeons: the 45 frost braziers light the floors round them (`lit_floors`:
    "<floor> Lit 1" to 3), the Court's tiered loot is T13 weapons and T14 armor, and each keeper has a
    last stand below 12% (`Landslide`, `Last Light`, `Last Howl`), as the Elder Cemetery's bosses do.
  - Raised, each fights in the same hall at Skuld's softer tuning (`Empowered.Tunings`), drawn on
    `ElderIceTombRaised80x80.png`. Signature phases: Falling Vault and Wall of Lances, Falling Stars
    and Eclipse, Ghosts of the Pack and Breaking Ice. 32 bosses leave remains now.
  - Items, 1.5% from the raised boss: **Star of the Rime Warden** (Ninja; an avalanche follows the
    throw), **Quill of the Stolen Dawn** (Adept; glyphs take light, the Grand Glyph looses it as rays)
    and **Lute of the Great Hunt** (Bard; the Finale marks a quarry for the hounds). Powers in
    `Player.RelicPowers.cs`. Their entries are in `tools/build_resurrection.py`; only the new objects
    and sprites were taken from its run, as a full run still rewrites older hand-tuned items.
- **The 16 by 16 skins redrawn, their blows made small** (2026-12-27, 2.7.10; `tools/great_skins/`,
  `tools/pass_skins/`, `tools/clear_set_skins.py`): the ten great skins the Armoire sells, the
  Realm Pass's eleven and five old set skins (`great_skins/rose.py`, `sets.py`) are new drawings, each
  with one or two big things nobody else has. The Armoire's are posed by `great_skins/pose.py` and put
  on their sheets by each class's `tools/draw_*.py`. A blow is `Skin.strike`
  (`pass_skins/rig.py`): at most 7 by 7 pixels, held in the hand, turned the way the skin faces. A
  frame two cells wide is still used, so the body stays put in the game. `clear_set_skins.py`
  puts in the set skins and retouches three more from the originals kept beside it (`--preview` shows before and
  after). Client only.

- **The Nexus's scenery in 3D** (2026-12-25, 2.7.9; `tools/nexus_garden/scenery3d.py`, `pieces3d.py`,
  `solid.py`, `look.py`; the Rust client's `ModelLook` in `crates/data/src/object.rs` and `ModelView`
  in `view.rs`): the trees, bushes, rocks, lanterns, garden pieces and Christmas things of both
  Nexus maps are models, not billboards, wherever they stand (guild halls, vaults, Oryx's Chamber at
  Christmas too). Still flat: ground flowers, grass, lily pads, frogs, smoke, people, portals, chests.
  - Each keeps its sprite as `<Texture>` (the wiki's picture, and what older clients draw) and has
    `<Model>`s, `<ModelTexture>`s of its own (one picked for each copy, or shown in turn if they have a
    `time`), `<ModelTurns>` (how many ways round a copy may stand), `<ModelContrast>`,
    `<ModelShadow>` and `<ModelDepthSort/>`. What a copy gets comes from its square (`ModelLook::pick`).
  - To change or add one: its builder and its line in `garden()`, `islands()` or `christmas()`, look at
    it (`python tools/nexus_garden/scenery3d.py out.png "nx fir"`), then `build_nexus_garden.py`,
    `build_nexus_islands.py` (which runs the Christmas one) and `gen_rs_manifest.py`.
  - A tree's builder ends with `m.thin()`, which leaves out the faces its clumps hide from every side.
    Much more than its default share opens holes between the clumps: compare before and after.
  - The camera looks down as steeply as across and can stand anywhere: a front eave hides the wall
    under it, a flat disc looks round, and a sign needs its picture on both sides.
- **Key & Pet Storage** (2026-12-23, 2.7.8; `Shared/database/keypets/KeyPetStore.cs`,
  `core/keypets/KeyPetStorage.cs`, the Rust client's `keypets.rs`): a cabinet beside the Potion
  Storage in the vault and guild halls 3 and 4 (`Key and Pet Storage`, 0x4991), holding 1 of each
  dungeon key and 1 of each pet stone.
  - Each half is upgraded by itself, 1 more of everything in it: `UnlockPrices.StorageFame` (1000,
    500 before 2.7.10; doubling every five bought with fame, as chests and slots do) or `StorageGold` (100, flat).
  - `KeyPetStore.KindOf` says what goes in; the client's `keypets.rs` `half_of` must agree. Since
    2.7.9 that includes what unlocks the way to a dungeon (every consumable `ChangeObject` item: the
    Vial of Pure Darkness, Oryx's incantations and the three runes), kept with the keys. A key must
    open its portal with `CreatePortal`, not `Create`: the storage and the wiki know it by that.
  - Redis: `keyPets.<account>`, a hash of item type to a JSON list of each copy's `ItemData` (null
    for a plain one), and the account's `keyStorageLevel`, `petStorageLevel`, `keyStorageFame` and
    `petStorageFame`. Moves are one script with the character's inventory, under the account's lock.
  - Hard Mode characters may only upgrade it (`HardModeRules.NoKeyPets`).
- **Shiny items, switched off** (2026-12-23, 2.7.8; `Shared/resources/ShinyRolls.cs`,
  `logic/loot/ShinyDrops.cs`, `Player.Shiny.cs`, the Rust client's two `shiny.rs`; design in
  `SHINY-PLAN.md`): an untiered weapon, ability, armor or ring a monster drops may come out Shiny,
  with rolls of its own kept in its `ItemData`.
  - `serverSettings.shinyChance` in `wServer.json` is the chance, 0 for now; 0.025 is 1 in 40. A
    timed event's `shinyChance` multiplies it. While it's 0 the achievement and the wiki's section
    are hidden. Turn it on only once every world server on that Redis has 2.7.8 or later: older
    ones erase the rolls when they save.
  - A roll may be worse than the plain item, the whole never is (`ShinyRolls.Better`). The amounts
    are stored, so changing the ranges leaves the items found as they are.
  - A Shiny never comes back from a death (`Player.MayComeBack`).
  - Redis: `shiny:count` (how many of each item), `shiny:best` and `shiny:found` (`/shinies`).
- **Gear back after a death keeps what's its own** (2026-12-23, 2.7.8; `Player.DeathSpin.cs`): the
  Gift Chest stores only item types, so imprinted, corrupted and Realmforged items go to the
  account's Marketplace box instead.

- **Only Realm 2 has a portal in the Nexus** (2026-12-18, 2.7.7; `PortalMonitor.cs`,
  `GodlandsCommand`): `RealmPortalMonitor` still keeps the ordinary realms open and renews them as
  they close (`RealmGone`, told by the realm rather than by its portal going), but puts no cavern
  in the shrine for them. `/godlands` outside a realm goes to the Nexus's Realm 2, as `/realm`
  does, and lands in its Godlands. Nothing leads players to the ordinary realms (since 2.7.10 Realm
  Portals don't either, "Dungeon exits"); admins get into one with `/realm classic`. The shrine keeps its four `Realm Portals` tiles (a spare spot for Realm 2's) and the caverns'
  objects stay in the XML, unused; `<RealmPortalNorth>` is gone.

- **The Realm Pass's Emberwake and Starfall** (2026-12-15, 2.7.6; `pass.json`, `Shared/pass/`,
  `PassTracker.cs`, the Rust client's `pass.rs` and `auras.rs`): January's and February's seasons,
  each with four Gilded skins (tiers 1, 10, 22, 60) and a season pet (tier 56).
  - A season may set its own `xpPerTier` (Emberwake 1,500, Starfall 1,350: about 2,900 XP a day to
    finish, as Frostfall's 2,000); set it before the season starts (`PassData.TierCost`).
  - When a season ends, `PassBook` pays what was reached and not claimed, at the old season's cost,
    and keeps a summary in the `pass` JSON (`ended`) for the new season's opening, until the client
    says it was seen (`PassAct` 8). It happens to players online too, with no relog; unlocking is
    refused for 10 s after it (`PassCode.SeasonChanged`). In the last 7 days `PASS_DATA` carries the
    next season (the Coming next tab) and the Nexus reminds once a day.
  - Skins: a standing drawing each way in `tools/pass_skins/` (`frostfall.py`, `emberwake.py`, `starfall.py`), posed by
    `rig.py` (the First White Star's way), each with a weapon class of its own there that draws its
    wind-up and its blow, small and in the hand (`Skin.strike`); run `tools/draw_pass_skins.py`. A new skin needs a `SkinLook` in `auras.rs`
    and a line in `SKIN_TEXT` (`tools/wiki_pass.py`).
  - Pets: `tools/draw_season_pets.py` (`SeasonPets16x16.png`, both `SeasonPets.xml`); `<SeasonPet/>`
    (`Item.SeasonPet`) marks them as the pass's prizes and keeps them out of mystery boxes.

- **The White Star Monument** (2026-12-14, 2.7.5; `tools/build_white_star_monument.py`,
  `tools/build_nexus_islands.py` `WHITE_STAR`, the Rust client's `monument.rs`): a statue of Shoop
  (account 451), the first player to reach the white star (every class quest of every class), in
  the middle of the Nexus islands' Arena court, where the samurai statue stood (moved out to
  `SAMURAI`, by the path in from the bridge). The object is `White Star Monument` (0x4990, class
  `Monument`, both `CustomObjects.xml` copies), a 3D model like the Great Christmas Tree
  (`whiteStarMonument.obj`, texture `WhiteStarMonument128x128.png`, both registered in
  `gen_rs_manifest.py`): a marble knight (his best character is a Paladin of 25,185 fame) with a
  gilded greatsword on a stepped plinth, SHOOP and FIRST WHITE STAR painted on its panels in raised
  gold letters, turned (`<Rotation>180</Rotation>`) to face the path in from the bridge along the
  court's north side; the 3 by 3 squares under it blocked. Its parts overlap at the same heights, so
  `<ModelDepthSort/>` (new) has `view.rs` `draw_model` draw its faces back to front for the view
  instead of lowest first. `monument.rs` draws the white star over the statue and sparkles off the
  plinth, at the heights the tool prints (`PLINTH_TOP`, `STATUE_TOP`); older clients don't draw
  models. The wiki's Nexus card shows the Paladin (a 5th, optional field of `NEXUS_PLACES`).
  The Hall of Champions' statues now face out (`Sprites::front_row`): they showed the champions'
  backs before.
  `NexusPlaces` marks it on the minimap (class `Monument`). Another monument is another object of
  that class with its own name. Moved back to (159, 97), halfway between the leaderboards (the Crucible's now at (156, 92)), on 2026-12-15 (2.7.6): the leaderboards'
  cards float over the world and covered it at the default camera angle, so keep them five squares
  from it; the weapon racks behind it went to the court's west edge.
- **Exclusive skins, and the First White Star** (2026-12-15, 2.7.5; `tools/draw_white_star_skin.py`):
  a skin whose XML has `<Exclusive/>` is never sold (`/account/purchaseSkin` and the Armoire
  refuse it) and the Rust client lists it only to accounts that own it; the account server gives
  it, as it starts, to each account its `<GivenTo>` tags name (`Database.GiveExclusiveSkins`,
  after `TakeBackGivenSkins`; an account that has it is left alone, so take the tag out before
  taking a skin back by hand). The first: **The First White Star** (0xE2F0, `WhiteStarSkin.xml`
  in both XML folders, sheet `WhiteStarSkin16x16.png` registered as `whiteStarSkin16`), a 16 by
  16 Paladin skin of the White Star Monument's knight (its moving frames redone for 2.7.6, posed from parts of the standing drawing; since
  2.7.10 he strikes with a small thrust, held and aimed), given to
  Shoop (account 451) and, from 2.7.6, Pillow (account 6; `GIVEN_TO` in the tool); its `<SkinLook>whitestar</SkinLook>` (auras.rs) is the
  white star turning in a ring of gold under him, small stars rising off him and left in his steps. `bsk-bot --skin <0x type>` makes its new
  character in a skin.
- **The Blademaster reworked: the Blade Arts** (2026-12-18, 2.7.7; `Player.BladeArts.cs`,
  `tools/draw_blademaster.py`, the Rust client's `particles/blades.rs`): the jackets (slot 37, class
  0xD246) were a buff aura with a dash. They now cast `BladeArts` (`impactDamage` an art's,
  `totalDamage` Thousand Cuts', `maxDistance` the Gale Cut's flight, `radius` Thousand Cuts', `look`,
  `carry`) on a 0.45 s `<Cooldown>`. The art follows the walk against the aim (`ArtOf`): within 60
  degrees the Gale Cut, past 120 the Parting Cut (Speedy), between them the Whirl Cut (Armored),
  standing the Still Cut (160%). The client says which in `UseItem`'s use type (4 and the art);
  any other value (older clients, the bot) and the server goes by its last Move (`BladeMove`).
  `ChainStep`: three different arts, each within `ChainMs` (4 s) of the last, open Thousand Cuts
  where the third is aimed (eight cuts of a tenth, then the rest); the same art again starts the
  chain from it. Everything ignores defense. The jacket's *other* `<Activate>`s, the Realmforged coats'
  powers and the Coat of Stolen Hours' wait for Thousand Cuts (`BladesHold`), so an aura on a jacket
  isn't cast every 0.45 s: put a new one after `BladeArts` and it does the same. `carry="true"` (the Jacket of
  Balance, which lost its Teleport) takes the wearer along.
  Stat 236 (`Blades`, packed by `BladesStat`: the arts done, the look, time left) shows the chain to
  everyone; looks 130 (an art) and 131 (Thousand Cuts) draw the cuts. `--effect 330` shows the arts
  by turns, `331` Thousand Cuts. Sprites: the class's block in the doomed `players.png` (index 19),
  `BlademasterCoats16x16.png`, and five skins (0xE290-0xE294, `BlademasterSkins.xml`), all from
  `draw_blademaster.py`. World and account servers and client together.
- **The Adept reworked: the arcane quill** (2026-12-12, 2.7.4; `Player.Glyph.cs`,
  `tools/draw_adept.py`, the Rust client's `particles/glyph.rs`): the Adept (0xD251) had a Wizard's
  spells. Slots now: dagger (2), quill (138, new), leather (6), ring (9). The quills (0x582C-0x5834,
  T0-T8, both `CustomItems.xml` copies between "the Adept's quills" comments; slot 138 is in
  `MobDrops.AbilityT`) cast `DrawGlyph` (`duration`, `impactDamage`, `maxDistance` the line's
  longest) on a 6 s `<Cooldown>` the server holds them to: Speedy, and a line where the Adept walks
  (`GlyphMove`, from each Move). Crossing it with `GlyphMinLine` (7) tiles or more in the loop
  closes a glyph, striking every enemy inside for `impactDamage` (the second +30%, the third +60%)
  and Slowing it; the third (the Grand Glyph) Armor Breaks for 3 s and ends the line. None closed
  in time: the line ties back to its start for 60%. A teleport or changing world breaks it.
  `GlyphArea` is never more than the loop's bounding box and `GlyphHolds` counts windings, so
  spinning on the spot closes nothing.
  *Untiered quills* (0x5835-0x5838, same place) change how it's drawn by attributes of `DrawGlyph`
  (listed in `Player.Glyph.cs`): the Quill of the Plumed Serpent (Mixcoatl 0.3%, Elder 0.6%; five
  glyphs of +15%, each adding 0.8 s, 9 s cooldown), The Devil's Signature (Elder Malphas 0.6%; the
  ground walked burns 3 s for 90 every 0.5 s), Nevermore (the Ghost of Skuld 0.4%, Elder 0.6%;
  glyphs stay 3 s as ink, 50 every 0.5 s and Slowed) and the Quill of the Last Archivist (Avalon
  the Archivist 0.5%; a glyph heals 70 within 6 tiles, twice that inside it). `AdeptTests` keeps
  what a perfect cast of each does per second near the Quill of the First Word's.
  Stat 235 (`Glyph`, packed by `Player.GlyphStat`: glyphs closed, the quill's look, reach, whether
  the next is the Grand Glyph, time left) shows the line to everyone;
  its points aren't sent: each client draws it from where it saw the Adept walk, and finds the loop
  again from look 125's crossing point and length (126: the line ended with nothing in it). The
  stars drawn in the glyphs have 5, 7, 9 or 11 points: odd ones only, the owner's call. Glyphs chime
  on the Bard's recorded harp (`lute.rs`, `Cue::Glyph`). `--effect 325` and `326` show the Grand
  Glyph and a first one, the untiered quills' by turns. *Adepts from before:*
  `QuillForSpell` (`Player.Inventory.cs`) swaps an equipped spell for the quill of its tier (an
  untiered one's: T6) on loading, the spell going to the first free slot with its imprints; with no
  free slot it waits for a later load. Sprites: the class's block in the doomed `players.png`
  (index 29), `AdeptQuills16x16.png`, and five skins (0xE205-0xE209, `AdeptSkins.xml`), all from
  `draw_adept.py`. World and account servers and client together.
- **Empowered bosses' Potions of Max and keys** (2026-12-12, 2.7.4; `resurrection.json`,
  `tools/build_resurrection.py` `MAX_POTION`, `MAX_POTIONS`, `KEY_MOST`): the second roll gives a stat's
  Potion of Max 10% (5% each where a boss drops two), Mana's 7.5% and Life's 5%; it was 20-25% for most,
  as it hadn't followed the Elder bosses' own halving of 2026-11-19. Its keys are as likely as from the
  Elder boss, 2% at most (they were twice that, Stheno's and Limon's 20%). The first roll, the Elder
  boss's own drops, is as it was. World server only.
- **White bags at half the chance** (2026-12-12, 2.7.4; the drops in `BehaviorDb.*.cs`,
  `DoomedMonsters.cs` and `DoomedExtraLoot.cs`, `resurrection.json`, `DuatLoot.WhiteChance`): every
  named item that drops in a white bag (`BagType` 6, pets too) at 1% or more has half the chance, each
  written in its own drop; those under 1% are as they were. Seven Elder drops the halving left level
  with the regular version's have 1.5 times its chance (the Void Entity's Bow of the Void, Quiver of the
  Shadows, Armor of Nil and Sourcestone 0.9%, Skuld's Soul's Guidance 1.2%, the Great Coil Snake and
  Sea Slurp pets 0.75%). A pet counts by its chance after
  `Loots.PetDropRate`. Tier drops and Christmas Oryx's untiered pool aren't touched (each item of
  theirs is under 1%), nor are the death spin and community rewards. Older notes here give the chances
  from before. The Empowered bosses' second rolls are pinned in `tools/build_resurrection.py`
  (`WHITE_CHANCES`, `UT_CHANCE`), whose other numbers no longer match `resurrection.json`: check what a
  rerun changes.
- **Pirates open the Pirate Cave** (2026-12-12, 2.7.4; `BehaviorDb.Shore.cs`): the beach's Pirate
  and Piratess leave its portal 3% of the time, in both realms. Before, only the Gelatinous
  Cubes, some lowland monsters (1%) and four Realm 2 quest monsters (30%) did. World server only.

- **The wiki's loot calculator** (2026-12-28; `tools/loot_tables.json`, `source/Tests/LootTablesTests.cs`,
  `tools/wiki_loot.py`, `website/wiki/loot.js`, `loot-calculator.md`, `tools/check_loot.js`): the
  chance of any drop from any monster, kills needed, a bag simulator and a wish list. The server's
  own code writes every drop table to `loot_tables.json`, and a test fails when the game's loot no
  longer matches it (how to write it again: source/AGENTS.md, "Build and test"). `loot.js` rolls as
  `Loot.Handle` does, so a change to its rules goes in both; `check_loot.js` compares them drop by
  drop. It replaces the Loot Simulation of 2026-10-25, which knew three Oryxes. `SeasonalThreshold`
  names its season and drops for the test; what drops is unchanged. Website only.
- **The wiki's DPS calculator** (2026-12-28; `tools/wiki_dps.py`, `website/wiki/dps.js`,
  `dps-calculator.md`): damage a second for any class, weapon and target, from the server's rules
  (`StatsManager`, `Player.ShotProjectile`, the client's half-tile hit box). The rules are in both
  files, so a change to them goes in both. The wiki no longer names an item nothing gives (the Rain
  Bow, T18) as a kind's highest tier (`Wiki.tiered`). Website only.
- **The website and wiki for search engines** (2026-12-28; `website/moved.txt`, `website/404.html`,
  `deploy.py` `site_pages`, `build_site.py` `share_tags`, `wiki_site.py`): Google Search Console
  showed 28 of the 38 pages Google had ever listed answering 404 since the wiki was remade, and 17
  pages indexed of 101. The old addresses are redirected; the classes have their own pages again
  (`class_page`), at their old addresses, and the damage a second by class is back on Classes
  (`wiki_balance.py`). Every page has a title and description of its own naming RotMG, and the tags
  for shared links. The home page links into the wiki and no longer tells phones they can't play.
  Files asked for with `?v=` are kept by browsers for a year. Website and the gateway's page title only.
- **The wiki remade** (2026-12-11; `tools/wiki_site.py`, `tools/wiki_behave.py` (new),
  `website/wiki/`): a smaller, plainer wiki in its own look. 21 guides in four sections (Start
  here, Dungeons and enemies, Equipment, The Nexus) replace the old 26; the old pages' facts went
  into them and the pages themselves (Progression, Endgame, Items, Gear, Gear statistics, Loot
  Simulation, Imprints, Forge, Crucible, Community goals, Realm 2, the Necromantic Relic, FAQ) are
  gone, their links sent on (`OLD_PAGES`). New: a page per dungeon with the way through it from
  its map, its boss's fight phase by phase and what each enemy does (read from the behaviours), a
  Bosses list by health, the realm's Enemies land by land, Equipment by kind, an Endgame guide
  (the Godlands, realm events, the Oryx chain, the Necromantic Relic and the Empowered bosses'
  items, `gen_empowered_items`), and the Nexus (each place and keeper with its sprite, the vault
  and shops, crafting with every imprint, the Marketplace, quests, the Realm Pass, the Arena and
  the Crucible, pets with their stats on hover, guilds, the Hall of Champions, commands).
  `old_links` also sends the old dungeon list's `dungeons.html#d-<id>` anchors to the dungeon
  pages. `wiki_quests.py`: achievement headings' ids have no spaces ("Hard Mode"
  made `ach-hard mode`). `wiki_loot.py` and `wiki_community.py` built the old
  pages and are no longer called. Website only.
- **Hard Mode characters** (2026-12-10, 2.7.3; `HARD-MODE-PLAN.md`; `Shared/resources/HardMode.cs`,
  `WorldServer/core/HardModeRules.cs`, `DbHardModeWeek.cs`, `Command.HardMode.cs`, client-rs
  `stars.rs` and the class page in `screens.rs`):
  - `DbChar.HardMode` (`hard`), set at creation by CREATE's optional flags byte (bit 0). Trading,
    buying on the Marketplace (`Marketplace.Refusal`; it sells there at a 50% tax, below) and buying items (`HardModeRules.MayBuy`: but vault chests,
    guild upgrades, the Backpack and, since 2.7.6, the Loot Drop Potion) are refused; it takes only from bags tied to it (`Container.BagChar`: its
    loot, Duat bags and what it drops) and nothing out of storage but what it sealed itself (`CanTakeFrom`, `InvSwapHandler`,
    `InvDropHandler`, `UseItem`, potion storage).
  - What it puts in its own vault chests is sealed (`ItemData.Sealed` = its id), 8 at most
    (`HardMode.VaultSpace`); while that id is in `alive.<account>` nobody takes
    a sealed item out but that character (`HardModeRules.Own`, since 2.7.6; by a swap into its
    inventory, not by using it in the chest), and the seal comes off as it leaves storage. Stacks
    sealed by different characters don't join in the vault (`SealsDiffer`), so a dead one's can't
    come out as a living one's. `VaultContents` ends with whether each seal is the player's own.
    One loot boost at a time (2.7.6): an `<LDBoosted/>` item is refused, unspent, while
    `LDBoostTime` runs (`Player.UseItem`), and `/gear`'s starts it again (`LootBoosts.Started`). The forge (`ForgeVault.Usable`) and the
    Marketplace (`FromVault`) leave them too.
  - Those chests are the vault's Hard Mode section (`HardVault.cs`; `DbAccount.HardVaults`, their
    numbers): `Hard Mode Vault Chest` (0x0513) in the court east of the garden (the map's 28
    `Hard Vault` tiles). `HardVault.Arrange` moves sealed items there as the vault opens, the first
    chest is free (`VaultWorld.OnPlayerEntered`), and an empty chest changes sides from the vault
    window (message 186, `VaultWorld.MoveChest`). `ItemData.SealedBy` (class, level, fame, alive)
    is for the tooltip.
  - It forges and imprints with its inventory alone: nothing of the vault (`ForgeVault.Read`), the
    forge storage (`ForgeStorage.Usable`) or the potion storage. The Realmforge's materials are
    only in the forge storage, so that still works.
  - Fame at death x1.5 (`FameStats`' last line), white-bag items' own chance x2 and the
    Necromantic Relic's x1.5 (`HardModeRules.DropRate`, in `Loots`), pets at half (`Pet.RateOf`), no
    resurrection, the death spin a tier up, a server-wide death notice.
  - Marks: `DbClassStatsEntry.HardBest` (base fame), counted live; the account's marks and the
    star's stage go out as stat 234 (`HardMode.StatValue`) and the char list's `<HardBest>`.
  - The weekly top 10 (`hardmode:week:<week>`, the champions' week and clock), paid once by the
    account server's `ChampionsService` (`hardmode:paid:<week>`) 100, 75, 75, 50, 50, 40, 30, 20,
    10, 10 gold; winners kept in `hardmode:winners:<week>` for `/hardmode`. The Hall of Champions'
    13th board, `HardModeWeek` (`ChampionSweep.HardModeWeek`), ranks the same set per character.
  - Quests and achievements: a `hardMode` filter in `quests.json` (`QuestEvent.HardMode`, from
    `QuestTracker.Event`), the `hardMarks` event; a quest with the filter is drawn only when
    `QuestBook.HardMode` (a mark, or a Hard Mode character at the reset).
  - The star's metal is worked out by the client from the marks (`stars::metal_for`: 0, 10, 30,
    60 and 100% of every mark there is, so platinum needs every class finished and moves up with a
    new class); the server has the same (`HardMode.Metal`) for the wardrobe, `/hardmode dye`,
    which sets the character's Tex1/Tex2 to the metal's solid dyes (`HardMode.MetalDyes`). Chat
    carries the speaker's stat 234: `Text.HardMarks` (trailing) and `ChatMsg.Hard` across servers.
  - The Crucible and the Battle Arena (`HardModeRules.DiesIn`) don't send a Hard Mode character
    home when it falls (`Player.HandleDefeat`): it dies as anywhere else; it's warned on arrival.
  - Legends' Hard Mode board: `legends:hard:byFame` (all time, the top 20, `DbLegend.Hard`),
    added to with every Hard Mode death; it makes no account a legend and keeps no replay. The
    website's Hall of Iron reads the top 10 as JSON from `GET /fame/hard`. Discord: #hall-of-iron
    (the Discord section).

- **The Duat's keepers and Kheperu retuned; no health potion spent while Sick** (2026-12-10, 2.7.3;
  `tools/build_duat.py`, `DuatKeepers.cs`, `DuatMap.cs` `Motif`, `Duat.cs` `NarrowWay`,
  `DuatForms.cs` `ManyForms`, `DuatRebirth.cs`, `BehaviorDb.Duat.cs`, `Player.UseItem.cs`
  `OnlyHeals`; regenerated: both copies of `DuatObjects.xml`, `The Duat.jm`, `DuatLayout.cs`):
  - The Hour Keeper: aimed volleys 153 every 2.4 s, the pendulum 136 every 0.3 s, no inner loop
    (projectiles 3 and 4 gone); the Orrery's radius `ORRERY_R` 12, its clock inlay measured in from
    the rim; `Swap` reverses every turn (`S.Dir`) 8 to 12 s apart outside its strikes,
    after a silver flash; 120,000 health.
  - The Mirror 25% softer (128, 143, 86, 128; the rain 165, the strikes 173) with 262,500 health;
    the Starwright 10% harder; the Warden's rays live 1550 ms, to its rim.
  - Kheperu 792,000 (`KHEPERU_HP`, his forms too); Invulnerable in the Narrow Way until `Step.Way`;
    the Many Forms open with the Crossfire, `Guard` keeping him and his forms Invulnerable until its
    streams fly or a form falls; Dawn's fans are projectile 22, 5 without Sick.
  - `Player.UseItem` refuses a consumable whose every effect is `Heal` while Sick ("You can't heal
    while Sick."), leaving it where it was.
- **No password kept by "Remember me", and Hello's own key** (2026-12-09, 2.7.3; reported by a
  player: the Hello key's private half was in the repository, and the client kept the password in
  plain text). `Shared/database/LoginTokens.cs`: `/account/token` gives a sign-in token
  (`bsk1.` and 32 random bytes) for the password, which the client keeps in its place; Redis keeps
  only its SHA-256 (`loginTokens.<account>`, 90 days from its last use, 20 an account), and
  `Database.Verify` takes it wherever it takes the password except `changePassword` and
  `/account/token` (`allowToken`). `Database.ChangePassword` (the client, a guest registering,
  the Discord bot's `/resetpassword`) ends all of an account's tokens; `/account/forgetToken`
  ends one (signing out). The client swaps a password an older version kept for a token at the
  next sign-in, forgets a kept login the server turns down ("You've been signed out"), and keeps
  the guest login (`guest.txt`) as before, its password being a random one of the server's.
  `Shared/database/HelloKey.cs`: the servers make an RSA 2048 key once into Redis (`helloKey`),
  `/char/list` gives its public half (`<HelloKey>`) once every world server running reports
  `ServerInfo.helloKey` (a rolling deploy's old slot holds it back), and the client seals Hello's email and
  password with it (OAEP SHA-256, marked `k2:`); the world server still opens the legacy key's
  (`RSA.cs`) for older clients, and answers any Hello that won't open as a wrong password.
- **Every item's tooltip in one standard** (2026-12-09, 2.7.3; the Rust client's `itemtip.rs`,
  `hud.rs` `slot_type_name`, `forge.rs`; every item XML in both copies; `tools/wiki_gear.py`,
  `tools/build_wiki.py`, `website/style.css`; the content generators `build_ascended_items.py`,
  `build_black_between.py`, `build_crucible.py`, `build_duat.py`, `build_realm_lines.py`,
  `build_resurrection.py`): the tooltip lays out every item in nine parts, in order: name and
  tag; numbers (blue where the reader's stats, imprints or corruption change them, ▲/▼ against
  what's worn); keywords; MP cost and cooldown; powers, each led by its trigger (On Use, On Hit,
  When Hit, On Kill, On Ability Use, While Held, When Released, Passive, "Every 2nd Shot");
  On Equip; imprint and corruption bands; Details (short, all of it with Shift); flavour and the
  footer (Soulbound, Untradeable, who uses it, how, Sprite by). The XML's `<Description>` is
  flavour only; what it said of an item's workings is in its `<ExtraTooltipData>` (`EffectInfo`
  with `name` a trigger and `when` its power's name, chance, condition or cooldown; rows; `Details`;
  `<Keyword>`), sprite credits are `<SpriteBy>`, times read "3s" or "15 min" and distances
  "N tiles". The format is in source/AGENTS.md, "Content". The wiki's gear cards show the same
  rows, keywords and powers, and tag Oryx's top gear Enthroned as the game does. Client and
  website only: the world server reads none of this text.
- **A ghost's effects are cleared** (2026-12-25, 2.7.9; `Player.ArenaPowers.cs`): `Player` had a
  `RemoveCondition` of its own that a ghost refused, so it kept what it died with (Slowed,
  Paralyzed). `Entity`'s is the only one now.
- **A ghost earns nothing after its death** (2026-12-09, 2.7.3; `DamageCounter.Death`,
  `Client.Save`): a kill near a ghost at its grave no longer gives it experience, fame, assists,
  quest or quest book progress, and a ghost moving on doesn't save its dead character again (the
  death was saved and paid as it died). Before, the ghost's gains were written onto the dead
  character, so its death's page in Legends showed more base fame and records than its paid total
  counted. Not changed: Enemy and Slayer of the Gods count killing blows, and accuracy counts every
  hit (abilities, piercing shots) against the player's own shots, so it passes 100%; see the 2.7.3
  pull request.
- **Poisons hit harder** (2026-12-09, 2.7.3; both copies of the prod equipment XML,
  `DoomedRealms.xml` and `Resurrection.xml`, `tools/build_resurrection.py` `scale_item`,
  `tools/wiki_gear.py`): every
  `PoisonGrenade`, used (`<Activate>`) or thrown when hit (`<OnPlayerHitActivate>`), does
  `impactDamage` × 1.2 and `totalDamage` × 1.3, each rounded half up to the nearest 10; durations
  and radii as they were, so each second's tick is 30% more. That's the Assassin's poisons, the
  Tome of Poison and the Orb of the Time Capsule (the same cloud), and the Alien Core: Corrosion's,
  the Entropy Reactor's and the Virulent Venom's throws when hit (their hand-written tooltips
  too). Not the Vial of Cascading Dusk (the owner's call): it stays at 400 and 3,000 over 6 s
  where it lands, halved and halved again round it. The Pestilence of Skuld is `build_resurrection.py`'s Grimhydra × 1.3, its poison damage
  now rounded the same way (700, 3,380); only its line was changed in the XML, since the
  generator's full output also rewrites items edited by hand since it last ran (carry those into
  the script before rerunning it). Not changed: the Blight Mother's spores, bleeds, a plague's
  contagion (half its poison), and the Tyrant's Toxin's cluster bombs, which do no damage. The
  wiki's gear pages show a poison's splash and condition.
- **The Priest heals a quarter less** (2026-12-10, 2.7.3; both copies of the prod equipment XML,
  `DoomedRealms.xml` and `Resurrection.xml`): every tome's (slot type 4) `HealNova` `amount` and
  `ConditionEffectAura` Healing `duration` × 0.75, the amounts rounded half to even. The Healing
  condition's rate is shared with seals, pets and the Nexus, so the tomes give it for less time
  rather than it mending slower. The Tome of the Night Sky was changed by hand in
  `Resurrection.xml`; `build_resurrection.py` derives it from the Tome of Sacred Thought, so a
  rerun keeps its heal (234) and gives its Healing 6.9 s rather than 6.75.
- **The Duat's whites retuned, the Vial's poison stacking, the Sharklord walking** (2026-12-09,
  2.7.3; `tools/build_duat.py` `ABILITIES`, `Player.DuatPowers.cs`, `Player.cs` `Mana`,
  `Player.UseItem.cs` `ActivateHealMp` and `HealDiscrete`, `HealPlayerMP.cs`, `PetHeal.cs`,
  `Player.BetweenPowers.cs` `Splash`, `Enemy.cs` `Bleed`, `tools/build_black_between.py`,
  `tools/draw_sharklord.py`, `tools/draw_pass_skins.py` `block`; regenerated: both copies of
  `DuatObjects.xml` and `BlackBetweenObjects.xml`, the Sharklord's sheets in `custom/images`, block
  20 of `doomed/images/players.png` and its mask):
  - The Star of the Turning Hours pours `HourStreams` 6 streams of its 5 waves, 30 sparks (was 4,
    20). The Cannon of the Star-Forge's Forge Sparks do 90 (were 64).
  - The Shield of the Broken Wall's wall holds back 800 (`WallHolds`, was 500), each shot taking
    off its damage less `WallDefense` 40, as a player's defense does (`WallHit`: never under a
    tenth, all of it from a shot that pierces armour). Broken (not timed out), `WallShatters` finds
    the enemy within 15 of its middle with the most health (not Invincible) and fires the shield's
    new Projectile 0 (a Seal Slam, 500 through armour, speed 140 for 1.1 s, Attack and Wisdom as
    an ability's) from half a square out of each square towards it, three volleys 120 ms apart,
    each down its own straight line; only in the world the wall stood in, so a wall broken after
    its owner left fires nothing.
  - While the Scroll of the Ka's clones are out (`ManaHeld`), the `Mana` setter never raises mana
    (`KaHoldsMana`), whatever sets it: pets, potions, heals, leveling. `ActivateHealMp`,
    `HealDiscrete` and `HealPlayerMP` skip such a player rather than show a gain that isn't, and
    `PetHeal` shows what it really gave (none). Before, a pet's mana heal kept the clones out for
    good.
  - The Vial of Cascading Dusk's splashes poison through `PoisonEnemy`, as every `PoisonGrenade`
    does: each splash's poison its own timer and its own tick a second, so splashes and throws add
    up. It was a pet's bleed (`Enemy.Bleed`): a throw's splashes added up through its `stack`
    (gone), but the next throw started the bleed again and what the last still owed was lost. The
    Vial no longer shows the Bleeding icon, as poisons show none. Pets' and other bleeds still
    start again rather than stack.
  - The Sharklord's 8 by 8 figures move as the King's do (`king.animate`, its `staff` poses naming
    the hand): a hand swinging in and a shoulder turning as they walk, the staff held or dropped a
    row, and leaning into their blows; before, only their feet moved. The Megalodon (16 by 16)
    swings an arm a row each step, its trident bobbing, and its tail sweeps facing right (`walk`,
    with `block`'s new `step_holds`: where the held weapon is on each step).
  - The whites of the Black Between and the Duat are UTs on the wiki and in the Collection:
    `wiki_data._load_behaviours` reads a loot chance given as a named `const double` (the Black
    Between's `FamilyGear`), and `build_wiki.bosses_of` counts `duat_spoils` for the Duat; the
    Collection (`collection.json`, rebuilt by `tools/build_collection.py`) gains them, and
    whatever else the game gained since it was last built.
  World server and client (the XML and the Sharklord's sheets) deploy together; an older client
  shows the old tooltips and walk. Nobody is disconnected; nothing in Redis.

- **Christmas Oryx replaces Oryx 1 through December** (2026-12-08;
  `OryxChain`, `World`, `Wmap`, `BehaviorDb.OryxChamber.cs`, `BehaviorDb.DoomedPets.cs`,
  `Player.UseItem.cs`, `ActivateEffect.cs`, `DoomedRealms.xml` in both copies,
  `ChristmasOryxTests.cs`, `tools/build_oryx_chamber_christmas.py`, and its generated
  `Dungeons/Oryx's Chamber Christmas.jm`): Oryx's Chamber swaps its boss to Oryx the Christmas
  God in December (UTC), using the full Oryx 1 fight and still opening the Wine Cellar. Its
  December map is snowbound under a winter sky, with an icy arena ring and Nexus-style firs,
  presents, snowmen, holly and candy canes kept to the outer paths; the boss is larger and the
  pet model is follower-sized. The old weighted,
  top-tier-heavy drops are replaced by Oryx 1-tier gear, stat potions, curated Christmas weapons
  and ornaments, plus a 1% single-item roll from all equippable untiered gear; gear whose existing
  drop rate is 0.5% or lower has half the selection weight. It also drops the soulbound Lil'
  Christmas Oryx generator: its base chance is 3% until the first successful personal drop that
  season, then 0.5% for the rest of December; the Huge pet it grants starts at level 30. He has
  200,000 health (`BossStats` and `MaxHitPoints`), twice Oryx 1's. On
  1 January the usual Oryx 1 returns; existing characters and pet data are kept.
  The world server, client and website; nobody is disconnected and no Redis migration is needed.

- **Revive dead characters from the staff dashboard** (2026-12-08; `website/admin.html`,
  `website/admin.js`, `source/App/Controllers/AdminDashboardController.cs`,
  `source/Shared/database/Database.cs`, `source/Shared/database/character/CharacterRevival.cs`,
  `source/Tests/CharacterRevivalTests.cs`): Players now lists dead characters with a Revive button.
  The account must be offline; revival takes the account lock, restores the character with its saved
  progress and equipment, returns it to the living roster, and takes its death out of the graveyard.
  Since 2.7.10 it also leaves the Legends (`DbLegend.Remove`: week, month, all time, Hard Mode) and
  Recent Deaths with the Scrying Glass's replays (`DbRecentDeaths.Remove`), in the same transaction;
  the account server takes off those revived before as it starts (`CharacterRevival.ForgetRevived`).
  The death's own record and replay stay in Redis, and so does the fame it earned. Account
  server and website; nobody is disconnected and no Redis migration is needed.

- **Death bonuses for dungeons, events and maxed stats** (2026-12-07; `Shared/FameStats.cs`,
  `FameCounter.cs`, `DamageCounter.cs`, `Player.Leveling.cs` `SendDeathFame`,
  `client-rs/app/src/hud.rs` `draw_death_fame`, `tools/wiki_data.py` `fame_bonuses`,
  `tools/build_wiki.py` `gen_fame_bonuses`): Ancestor, Pacifist, Thirsty and Mundane are gone.
  New, after Tunnel Rat: Spelunker (+10%), Pathfinder (+10%) and Conqueror (+15%) for every one
  of the realm's lesser, greater and hardest dungeons past the classic ten; Elder Delver (+10%,
  10 Elder clears, `ElderDungeonsCompleted`, stat id 28); Elder Tunnel Rat (+10%) and Elder
  Conqueror (+15%) for the classic ten's Elder versions and every other Elder dungeon; Event
  Hunter (+10%, 50 realm event bosses helped, counted as the quests count them,
  `EventBossesHelped`, id 27); Maxed (+10%, all 8 stats, `CharacterModel.Maxed`, from the
  character's base stats). The dungeon sets are lists in `FameStats` (the wiki's table reads
  them); a character keeps which it has cleared as bits, ids 29 to 31, by each dungeon's place in
  `FameStats.Tracked`, to which dungeons are only ever added (the classic ten go by their old
  counts). The Records' Death fame adds how far along a bonus is ("(3/14)") and, for an unmet
  set, a second line of the dungeons still to clear, which the client shows when hovered (an
  older client shows both lines in the row). `FameStats.Read` passes over an id it doesn't know
  whole, and reads by the stream's position (`PeekChar` read an id from 0x80 on as text and
  threw). Dungeons and events count from this update on. World server, account server (the
  death screen's bonuses) and client together; the server first, as an older server misreads the
  new ids.

- **`/commands` in groups, admins out of the staff dashboard** (2026-12-07;
  `UnrankedCommands.cs` `HelpCommand`, `WeeklyStats.cs`, `Player.IsAdmin`,
  `AdminDashboardController.cs`, `CoreService.PlayersOnline`, `StatusHistory.cs`,
  `tools/wiki_data.py` `commands`): `/commands` lists everyone's commands, then those of the ranks
  between (supporters, moderators), then for an admin the Admin-rank ones (`/passadmin`, `/spawn`
  and the rest, which no list showed), a line each. `/deltatime`, `/imnotguest`, `/nothing` and
  `/skipcrawl` (the client's) are `ListAsCommand => false`, and the wiki's command list follows
  that flag. Admins are left out of the dashboard's and the Herald's numbers (Staff dashboard,
  above). World server and account server.

- **The King and the Vaelith move as they fight** (2026-12-07; `tools/draw_king.py` `animate`,
  `tools/draw_vaelith.py`, `tools/draw_mechanic_skins.py` `paint_small`): their 8 by 8 frames
  (the class and its four Armoire skins each) only ever moved the weapon, so walking showed only
  their dark feet and shooting on the move froze the body. `animate` gives each frame a pose of
  the whole figure, as the classic Warrior and Rogue move: on a step a hand swings in, a shoulder
  turns away and the weapon is held in a column or dropped a row; attacking, the weapon is drawn
  back over the shoulder and swung through (thrust facing right, cut across the front facing us,
  past the side seen from behind, which fixes the King's north attack), the free hand swings with
  it and, facing right, the feet step in and the head leans back and into the blow. A Vaelith's
  wings (each figure's `wings` letters) beat on a step and the draw. `paint_small` takes the
  poses as an opt-in `poses` key, so the Druid's, Bard's and Mechanic's sprites are unchanged. The
  Apex Sovereign's north strike points down past her side (it was lost on her gold wing). Only
  blocks 24 and 31 of the client's `doomed/images/players.png` (and its mask), the 8 by 8 skin
  sheets and `VaelithSkins16x16.png` change. Client only.

- **Imprint colours, corruption in the ring, icons in the Forge** (2026-12-07;
  `client-rs/crates/data/src/imprint.rs`, `app/src/hud.rs` `draw_item_marks`, `draw_data_marks`,
  `app/src/theme.rs` `split_ring`, `five_cuts`, `app/src/forge.rs`, `forge/imprints.rs`,
  `collection.rs`, `glass.rs`, `screens.rs`, `tools/build_wiki.py`): Misc imprints are orange
  (`#f7941d`, were purple). Corruption is a part of the slot's ring in purple (`hud::CORRUPTED`,
  `#a040ff`), after the imprints' colours, so up to five parts (it was a black edge, unseen on the
  dark slots); five parts meet at fixed points on the straight sides (`theme::FIVE_CUTS`), and a
  gold line crosses the band at each. Every ring shows it: the inventory, the Enchanter and the
  Cosmic Anvil, other players' cards and the Scrying Glass, trades, the character list, the
  graveyard and the death summary (`hud::draw_imprint_marks`, which left it out, is gone). The Forge's
  slot kinds and the Enchanter's "fits" are outline icons of an item of the kind (an Ascended one first),
  as the Collection's (`forge::kind_outline`, `kind_item`, `kind_tip`). Client only.

- **Death fame on the Records tab, and fame for Oryx chains** (2026-12-07; `Shared/FameStats.cs`
  `Expected`, `FameCounter.cs`, `World.cs` `BossDied`, `Player.Leveling.cs` `SendDeathFame`,
  `DeathFameHandler.cs`, `outgoing/DeathFame.cs`; `client-rs/app/src/hud.rs`, `game.rs`,
  `main.rs`, `crates/proto`): message `DEATH_FAME` (185) both ways: the client asks while the
  character card's Records tab shows (every 5 s, 2 s with the breakdown open) and the server
  answers with the base fame, the total and every bonus (name, description, amount, earned),
  worked out as a death works them out. New bonuses after Oryx Slayer: Chain Breaker (a chain
  completed, +10%) and Bane of the Mad God (five, +10%), counted in `FameStats.ChainsCompleted`
  (stat id 26) for everyone in the world when its stage boss is Oryx the Ascended God; characters
  from before count from none. World server and client together; an older client never asks.

- **Admins: every cosmetic, a maxed pass, and out of the lists** (2026-12-07;
  `DbAccount.OwnsSkin`, `PassBook.OwnsAll`, `PassTracker.cs`, `Command.PassAdmin.cs`,
  `DbSavedDeaths.cs`, `AdminAnalytics.AdminsAmong`, `Player.Death.cs`, `DiscordLinks.cs`): an
  admin (the flag or rank 6) may wear every skin, aura, name colour and pet effect without owning
  it (nothing is added to what they own). `/passadmin max` raises the pass to its last tier and
  gilds it free. Admins' deaths cheated aren't saved to the Legends' Deaths Saved, and those saved
  before are taken off the list when it's read (`deaths:saved:hidden` keeps the count right); an
  admin's Gilded pass doesn't give the Discord Gilded role. Recent Deaths still list admins.
  World server and account server.

- **No item takes Speed** (2026-12-07; `EmbeddedData_EquipCXML.xml` and the client's `Equip.xml`,
  `Player.UseItem.cs`): the Book of Geb, the Botany Book and Holy Water had a Speedy-clearing line
  that a broken check kept from ever firing, though their tooltips showed it; the lines are gone
  and the check (`checkExistingEffect`) fixed. Nothing else used it.

- **The lowest tiers drop again** (2026-12-07; `BehaviorDb.PirateCave.cs`, `BehaviorDb.Shore.cs`,
  `BehaviorDb.Lowland.cs`): the tier 0 ring (Ring of Minor Defense) dropped from nothing and the
  T2 abilities and rings, the Spiral Shuriken and the Firebrand Staff were rare. The Pirate Cave
  (and its Elder form) drops them; the shore's pirates, snakes and scorpions drop tier 0 gear, the
  Bandits tier 1 and 2 abilities and tier 1 rings, and the lowland mages, the Sandsman King
  and the Giant Crab tier 2 abilities and rings. The shore and lowland monsters are Realm 2's low
  lands' too, so every tier 0 to 4 item drops in Realm 2. World server only.

- **Objects stay in sight once seen, in dungeons** (2026-12-07;
  `core/objects/player/Player.Update.cs`, `StaysInSight`): where walls block sight
  (`VisibilityType` 1 and 2, nearly every dungeon), an enemy, loot bag or portal the client has is
  kept while it's within the player's sight radius, rather than dropped as soon as no line reaches
  its tile (the end of a wall, a corner or a pillar between): the client keeps the floor it saw,
  so they seemed to vanish from a room still on screen. Coming into sight still takes a line to
  the object, so unexplored rooms stay hidden. Worlds without line of sight (the realms, the
  Nexus) are unchanged. World server only; nothing in Redis.

- **The chat's Show in chat list** (2026-12-07; `client-rs/app/src/hud.rs` `ChatKind`,
  `draw_show_button`, `draw_show_menu`; `options.rs` `chatHidden`; `game.rs` `asked_at`): a menu
  button (three bars) at the chat box's right end, while typing, opens a list of the kinds of
  line to show: the four channels (`channel_of`), Whispers (a recipient that's a player's name)
  and System, the game's own lines in Local (named "", "&", `*Client*`, `*Help*`, `*Error*`,
  `#...` or `@...`: notices, NPCs, bosses, the Support Bot). All shown to begin with; the kinds
  unticked are saved as a bit mask, so one added later shows. A line among "", "&", `*Help*` and `*Error*` within 3 s of a
  command we sent is its answer (`ChatLine::reply`) and shows whatever is hidden. The channel
  tabs above the box still pick where a line goes. Client only.

- **The vault's sea** (2026-12-07; `tools/build_vault.py` `SEA_MARGIN`, `pad`): the vault map has 24
  squares of sea round the island (it had 2), so its shores show sea to a 1920-pixel-wide screen
  at the furthest zoom, not the void. Only the map changed (`Vault Garden.jm`, 94x106);
  `VaultWorld` finds its chests and spawn by region.

- **The Black Between's gear, the owner's changes** (2026-12-07; `tools/build_black_between.py`
  `ITEM_SPECS`, `Player.BetweenPowers.cs`, `Enemy.Bleed`, `BehaviorDb.BlackBetween.cs`
  `FamilyGear`; the Rust client's `World::land_at`): the Trinity Trap's three stages do twice as
  much (600, 600, 400 and a 900 bleed), +6 Dexterity. The Quiver of the Solar Cyclone: twice the
  damage (arrow 680, burst 4,000, sunsparks 600), no `Cooldown`, `<PassesCover/>` on the arrow, and
  `<ToCursor/>` on the item: the client cuts the arrow's flight to end at the cursor (`land_at`),
  and `BetweenShot` takes where the ability was used (`_cycloneTarget`, set by `BetweenAbility`
  just before the shot comes) and the first square that stops a shot (`StopsShot`, as
  `TurretShots.Blocked`) to know where it comes down. The Prism's dusk bolts pierce armour, +8
  Dexterity. The Cloak gives Invulnerable 1.5 s (an `<Activate>`; its cooldown is still 1.5 s). The
  Vial: no ground marks before its splashes, the four round it 1.3 tiles out and the four more 2.2
  out (were 3.5 and 6.5; each 3 across, so both rings cover the middle), and one throw's bleeds add
  up (`Enemy.Bleed`'s `stack`; since 2.7.3 each splash is a poison of its own, `PoisonEnemy`, and
  throws add up too). The six drop at 1 in 75 each (was 1 in 100). World
  server and client (XML and the quiver's flight) deploy together; nothing in Redis.

- **The Black Between's gear redrawn** (2026-12-07; `tools/black_between/items16.py`,
  `tools/build_black_between.py`, the Rust client's `particles/between.rs`,
  `Player.BetweenPowers.cs` `BetweenFx`): the six icons are 16x16 on `blackBetween16x16` and the
  gear has its own shots (Cyclone Spark, Veil Bolt, Dawnblade; the bosses and pets keep Sunspark,
  Dusk Bolt and Dawn Sword). Each power sends a `ShowEffect` Relic look (104 the quiver's burst,
  105 the Trinity Trap by `ObjectType`: 3 its flight, 0 lightning, 4 a bolt on an enemy, 1 veil, 2
  rift; 106 the cloak's landing, 107 the helm, 108 a Prism decoy's cast) before the plain throw,
  bursts and lightning, which the new client then leaves out. Try them with the client's
  `--effect 304` to `308`.

- **Kheperu's end, undone into the void** (2026-12-07; `tools/duat/figures.py` `void_form`,
  `tools/build_duat.py`, `BehaviorDb.Duat.cs`, `logic/behaviors/RelicLook.cs`, the Rust client's
  `particles/between.rs`): his last form (AltTexture 2 on `duatChars32x32`, a scarab before) is
  `figures.kheperu` drawn in the void's colours (`VOID_COLOURS`, swapped for the module's own
  while it draws), with the eclipse's pink rim, a third eye, a galaxy over his apron and mist off
  his edges. After "Come and find it." he no longer shrinks back into the scarab: `Unravelling`
  (2.6 s) grows him to 300% and flashes him violet, `Pop` shakes the screen, then `Gone` as
  before. Each sends a Relic look by `RelicLook` (new: a look on its host as the state starts,
  `detail` its `ObjectType`, `shake` an Earthquake with it): 109 the swell (the void pooling under
  him, his mist drawn in, cracks of light splitting out of him) and 110 the pop (a flash, rays, a
  shell of the void, his mist thrown wide); their `ObjectType`, 32, is his sprite's width, for how
  tall he stands. Older clients see the flash and the shake. Try them with `--effect 309` (both,
  at his size) and `310`. World server and client deploy together; nothing in Redis.

- **Kheperu's bow and dagger, the Duat's first whites** (2026-12-07; `tools/build_duat.py`
  `whites`, `tools/duat/items16.py`, `ProjectileDesc.cs`, `ValidatedProjectile.cs`, the Rust
  client's `data/src/object.rs` and `world/src/combat.rs`): their icons and shots are 16x16 on
  `duat16x16`, drawn as big as 8x8 ones. The Bow of the Rolling Sun (slot 3) shoots as the Admin
  Bow does: six arrows 6 degrees apart, `Amplitude` 0.27, speed 180 for 600 ms, `MultiHit` and
  `PassesCover`, 100 each, rate 1.04, +8 Attack +10 Dexterity. Standing on the Training Dummy, a
  maxed Archer does 9,070 a second with it (the Enthroned Bow 4,550 there). The Dagger of the Two
  Eternities (slot 2) fires two shots from the same point (`ArcGap` 0, `VolleyProjectiles` 0,1:
  the Fang of Djet and the Fang of Neheh), 165-195 each, rate 1.15, speed 140 for 400 ms (a tiered
  dagger's 5.6 tiles), `Amplitude` 0.55, `Frequency` 2.5 and the new `<ZigZag/>`, +8 Attack +10
  Dexterity. A maxed Rogue does about 6,000 a second with it (the Enthroned Dagger about 3,300,
  the Corruption Cutter 4,000). `<ZigZag/>` makes a shot's sideways sway go in straight strokes
  (a triangle wave) instead of a sine, `ProjectileDesc.Sway` on the server and the same in
  `combat.rs`. The pair start on opposite sides, as a staff's do, so they cross and cross again
  in sharp turns. Types 0x8F2E-0x8F32. The Duat's whites drop at 1 in 100 each (1 in 50 until 2.7.4) (see below). World
  server and client deploy together: an older client draws a `<ZigZag/>` shot as a wave, and the
  server checks its hits along the zig-zag.

- **The keepers' whites and the Essence Stabilizer, the rest of the Duat's drops** (2026-12-08;
  `tools/build_duat.py` `ABILITIES`, `ability()` and `stabilizer()`, `tools/duat/items16.py`,
  `Player.DuatPowers.cs` and `core/objects/DuatGear.cs` (new), `Duat.cs` `DuatLoot`,
  `Corruption.cs`, `DbAccount.cs`, the Rust client's `particles/between.rs` and `view.rs`): each
  player passing a keeper's trial has 1 in 50 at that keeper's white; from Kheperu, 1 in 50 each at
  his bow and dagger, three or four Greater Potions (never of Life or Mana), five Unstable Essence
  and, once to each account, the Essence Stabilizer. `DuatLoot.Give` takes a `Spoils` and drops
  each kind of bag on its own (white, cyan, potions), side by side. What each white does past its
  numbers is in `Player.DuatPowers.cs`, by its `<RelicPower>`; `DuatRefusal` turns a use away
  (with a reason in chat), `DuatAbility` runs on a use:
  - **Star of the Turning Hours** (the Hour Keeper's; a Ninja's star, 100 MP, 3 s): the keeper's
    flower poured out where it's cast, staying there as you move: six streams of five Golden
    Hours (four before 2.7.3), 200 each through armour, speed 110 for 1.4 s, each turning 257 degrees a second
    (`<TurnRate>`, now on a player's shot: `ProjectileDesc.Turned`, and `ValidatedProjectile`
    checks hits along the circle; the Rust client already turned the Hour Keeper's). About 9,000 a
    cast on the Training Dummy with four streams, where every spark hits.
  - **Cannon of the Star-Forge** (the Starwright's; a Pirate's cannon, 110 MP): you're paralysed
    0.5 s while its cone glows on the ground ahead, then four waves of Forge Sparks, 90 each (64
    before 2.7.3) through armour, roll out 80 degrees wide, 11 and 10 by turns so each wave's are between the
    last's: 5,124 a cast on the dummy for a maxed Pirate at 64. The Realmforged Vile Spirit Cannon's
    stats, with 60 health and mana to its 61.
  - **Seal of the Weighing** (the Weigher's; a Paladin's seal, 100 MP): its Feather is the finest
    seal's (Damaging, Speedy, +10 Wisdom and a 165 heal round you, as `<Activate>`s); used under
    30% of your health with the heart ready, its Heart heals you to full and gives +20 Vitality and
    +200 health, Damaging and Armored for 6 s, then rests 30 s. +10 Dexterity (the Seal of
    Righteous Victory's +5) and its 60 health and mana.
  - **Shield of the Broken Wall** (the Warden's; a Knight's shield, 100 MP): three squares of the
    new Warden's Wall across the aim, the middle one 1.5 squares ahead, a whole square a step
    straight across or on the diagonal, so they always join. `<Static/>` and
    `<EnemyOccupySquare/>`: every client stops shots on it, monsters' and players', and players
    walk through. It holds back 800 of monsters' damage, with 40 defense (500 and none before
    2.7.3; `WardenWall`; the `OtherHit` of a shot on a `WallStone` counts once however many clients
    saw it) and stands 8 s; broken, its squares fire on the strongest enemy near (`WallShatters`);
    the shield refuses until 3 s after it falls.
  - **Scroll of the Ka** (the Mirror's; a Summoner's scroll, 0 MP, +30 health +90 MP +15
    Wisdom): two Ka of the Mirror (`KaClone`, wearing the player's look as a reflection does) keep
    close beside you and fire each weapon shot of yours at half its damage (`KaShoot`), at the
    enemy your shot is going for (`KaTarget`: the nearest within 1.5 squares of its line). They
    drink 10 MP a second and none regenerates while they're out (`CanRegenerateMana`), nor comes
    from anything else since 2.7.3 (`ManaHeld`); used again, the scroll sends them back; at 0 MP
    they fade and it rests 8 s. The Rust client draws a
    `<KaClone/>` object pale violet and see-through.
  - **Essence Stabilizer**: used from the inventory, the account's Cosmic Anvil is stable for
    good (`anvilStable`): `Corruption.Roll` takes each value up 2 times in 3 (3 in 4 below zero),
    not 1 in 2 (0.6). `stabilizerDropped` keeps Kheperu from dropping another, used or not.
  Their looks are `ShowEffect` Relic 111-117 (`relic::look::FORGE_CONE` to `ANVIL_STABLE`): the
  cone heating and its waves, the heart beating over you, a wall square rising, struck (cracking)
  and falling, a ka stepping out and back, the Stabilizer's orb and rings; `--effect 311`-`317`.
  Types 0x8F33-0x8F3C (the ka, Golden Hour, Forge Spark, the five, the Stabilizer, the wall).
  World server and client deploy together: an older client draws no looks and the ka as plain
  copies of the player. Nobody is disconnected; accounts gain `anvilStable` and
  `stabilizerDropped`, nothing to migrate.

- **The Duat, the Black Between: Part II** (2026-12-07, open to players since 2.7.3;
  `tools/build_duat.py`
  with `tools/duat/` (tiles, figures, music), `BehaviorDb.Duat.cs`, `logic/behaviors/Duat*.cs`,
  `core/objects/DuatReflection.cs`, `Player.Unmade.cs`, `commands/admin/Command.Duat.cs`,
  `core/worlds/SealedDungeons.cs`): Kheperu, the Many-Formed, and his five keepers, on a temple
  hung over a river of stars that builds itself as the run goes. The way in: when the Mysterious
  One fades, he leaves `The Duat Portal` on the Black Between's north rim, where his Rift was
  (`BehaviorDb.BlackBetween.cs`; it was the locked `Rift of the Between: Part II`, "Part II:
  Coming Soon", whose object stays so its type stays taken). It stays open as long as the Black
  Between does (`ElderPortals.Open` closes portals only in realms). Admins can still go in by
  `/dungeon The Duat` or put down its portal with `/spawn the duat portal`. Until 2.7.3 only
  admins went in (`SealedDungeons.AdminsOnly`, now empty: its portal, `/visit`, `/summon`,
  `/back`, a party join and a help call turned everyone else away, and `World.CanEnter` refused
  them however they were sent); an entry there closes a dungeon to all but admins again. The
  numbers it holds: messages `FLOOR_TILES` 183 (its map built as the run
  gets there, `World.SetFloorTiles`); `ShowEffect` 42 (the opening crawl); sky 12
  (`voidsky::SKY_DUAT`; 11 is the Christmas Nexus); Crucible banner floor 11 and cues 47-63;
  grounds 0x8E00-0x8E37 and objects 0x8F00-0x8F2C (`tools/duat/types.json`; 0x8E00-0x8E4F are the
  realm lines' objects). Health is set by `BossStats` with `solo` (60% for one player, 45% more a
  player after). World server and client (XML, sheets, music) deploy together; nothing in Redis.
  On the wiki it has its own card on the Dungeons page: `build_wiki.py` takes Kheperu as its
  boss (`BOSS_OVERRIDE`) and its fight note, and `wiki_data.duat_spoils` reads `DuatLoot` (the
  keepers' and Kheperu's whites, the Essence and the Stabilizer), as no loot table holds them.
  It repaints its arenas' squares hundreds of times a run, so a square's update count
  (`WmapTile.UpdateCount`, a byte) now goes round past 255 to 1, and `Player.Update`,
  `ReplayRecorder` and `SpectatorHub` resend a square when its count differs, not only when it
  is higher: before, a square repainted past 255 was never sent again (in any world). The
  opening crawl's text is drawn with `Ui::label_smooth` (`Filter::Smooth`: `sprite.wgsl` samples
  between texels, within the glyph's own rectangle), so it glides and shrinks without stepping a
  pixel at a time.

- **Behaviour building blocks from Exalted Sanctum** (2026-12-06; `logic/behaviors/AimedLaser.cs`,
  `BombPattern.cs`, `ShootTurning.cs`, `OrbitSlots.cs`, `CornerHop.cs`, `HpRaise.cs`,
  `EnemyShot.cs`): ported from [Exalted Sanctum](https://github.com/raymondbweaver/exalted-sanctum)
  (AGPL-3.0, as this repository) for the dungeons and realm events to be ported from it, and for
  our own bosses. `AimedLaser` fires a harmless warning shot at a player and the hurting one along
  the same line a set time later (a fan with `offsets`); `BombPattern` throws rings of bombs round
  the monster that burst after a delay, each spot marked by a filling `GroundMark` circle, the ring
  turning each volley or aimed at a player; `ShootTurning` is a spiral or sweep kept per monster
  and restarted with its state (as Shoot's `rotateAngle` is now, but from a fixed angle rather
  than the aim), with random bursts, a shotgun's `aimCone` and `unseen` room hazards;
  `OrbitSlots` spaces minions of one kind evenly round a centre on one turning ring; `CornerHop`
  runs between the corners of a square round an anchor; `HpRaise` lifts a phase's health to a
  floor when the state starts. `EnemyShot` sends one volley from any point, as Shoot does. Their
  movement speeds follow Follow's and MoveTo's (1 is 5 tiles a second); Exalted Sanctum's speeds
  are in its own units, so convert them when porting a monster. Not taken, as we have them:
  PassDamageOnDeath (`TransferDamageOnDeath`), LayGroundOnDeath (`ChangeGroundOnDeath`), HpBelow
  (`BelowHealth`), AnyHitTransition (`DamageTakenTransition`), ChatTransition
  (`PlayerTextTransition`), PickUnusedTransition (`FreshRandomTransition`), ShootVolleys (several
  `Shoot`s) and ShootTurning's lanes (`ShootFormation`). The Elder Septavius and Malphas fights
  (below) use them; nothing for Redis.

- **Heroic fights for Elder Septavius and Elder Malphas** (2026-12-06;
  `logic/db/BehaviorDb.ElderHeroic.cs`, `BehaviorDb.UndeadLair.cs`, `BehaviorDb.Abyss.cs`,
  `logic/behaviors/CircleSpawn.cs`, `DashAcross.cs`, `OrbitSlots.cs`, `DoomedRealms.xml` (both
  copies)): Exalted Sanctum's Heroic Undead Lair and Infernal Abyss fights, rebuilt from our
  building blocks for the Elder bosses only: `UndeadLairBehaviours` and `AbyssBehaviours` take
  `HeroicSeptavius()`, `HeroicMalphas()`, `HeroicTrap()` (the Lair Burst and Blast Traps) when
  `elder`, and the Elder Malphas Protector orbits on `OrbitSlots`. The regular bosses keep their
  fights. Existing monsters stand in for Exalted Sanctum's: the Elder Lair Ghost heroes for its
  guards, the Elder Ghost Warrior/Mage/Rogue of Septavius for its summons, the Elder Malphas
  Flamer for its hounds. New: the **Spirit Orb of Septavius** (0xD308, the Lost Soul's art), which
  rings its spawner (`OrbitSlots` with no target circles the `ParentEntity`) and follows his
  phases by `Order`; `CircleSpawn` (circle the spawn point) and `DashAcross` (dash through the
  spawn point, shooting out of both sides). The bosses' projectiles are unchanged, so
  `Resurrection.xml` needs no rebuild; the Empowered forms and Arena Season 2 fight them the same
  way. The heroic dungeons' other monsters are in too (`ElderHeroic.xml`, both copies, 0xD309 to
  0xD38C): Living Armor and Living Skeletons (alt textures 1-3: still, stirring, standing), the
  Spectral Skeleton miniboss, the boomerang, silence, spiral and split traps, the Malphas Hound
  (in place of the flamers) and the Red Demon, Magus and Sorceress of the Abyss. The maps are
  unchanged: `Ctor.Becomes` puts a `BecomeSome` first in an Elder monster's root state, which on
  its first tick turns it into one of the new ones by chance (some giants, skeletons, burst and
  blast traps, demons and mages; at most one Spectral Skeleton a dungeon, from the skeleton
  kings). Their art (`ElderHeroicChars16x16.png`, `ElderHeroicChars8x8.png`,
  `ElderHeroicTraps8x8.png`, registered in `gen_rs_manifest.py`) is drawn by
  `tools/draw_elder_heroic.py` from Exalted Sanctum's sheets (`--from` its client's `Sheets`
  folder), redrawn in our look: three flat tones a material, brighter, no dithering; the Red Demon
  is our own Red Demon in the abyss's colours. The AIR client doesn't have them.

- **Shoot's `rotateAngle` per monster and phase** (2026-12-06; `logic/behaviors/Shoot.cs`,
  `new/allies/AllyShoot.cs`): the volley count `rotateAngle` turns by was a field of the
  behaviour, so every monster of a kind shared it and it never reset; it now lives in the
  monster's state storage with the cooldown and starts again with the state.
  `BehaviorStatesTests.ShootersKeepNothingSharedBetweenMonsters` keeps the shooters from holding
  anything that changes. `PlayerTextTransition` (`logic/transitions/`) likewise keeps the player
  whose line matched in the monster's state storage (it was a field, shared by every monster of
  a kind), cleared by any other line and once it fires.

- **The Manor and Davy Jones' Locker from Exalted Sanctum** (2026-12-10;
  `logic/behaviors/ManorFights.cs`, `LockerFights.cs`, `logic/db/BehaviorDb.Manor.cs`,
  `BehaviorDb.DavyJones.cs`, `tools/build_manor.py`, `custom/ManorVault.xml` (both copies, 0xD390
  and 0xD391), the four maps, `Dungeons.xml`, `DoomedRealmsWorlds.xml`): Exalted Sanctum's
  fights for both dungeons, regular and Elder (the Elder ones a quarter quicker, `pace` 0.75; the
  Empowered forms share the Elder trees), written as behaviours of their own rather than state
  trees, as Exalted Sanctum has them. *The Manor:* `RuthvenFight` replaces Lord Ruthven's three
  phases: woken (9.5 tiles) he throws four Coffin Creatures 8.5 tiles out north, east, south and
  west of his rug's middle (taken as half a tile south-west of where he stands; the vault and
  other maps put him elsewhere and the coffins land where they may), then rings 20 Ruthven Shots
  and flies unseen (alt 1, Invincible, Vampire Bats left in his wake every 0.2 s, now gone after
  2.5 s) to a corner 6 tiles out; 3.2 s after leaving he can be hurt, throws seven volleys of
  daggers in four shapes and flies on. At half health he flies to the middle (three Vampire Bat
  Swarmer 1s), his coffins arm (aimed shots) and then open (hurtable) while he is Invulnerable;
  with them broken he circles the middle (4.5 tiles) and can be hurt again. At 3% he goes
  Invulnerable, flies to the middle, says so and dies 2 s later with five swarmers (the portals
  and loot as before). `CoffinLid` gives every Coffin Creature its star of five shots every 2 s;
  his are ruled by him (`RuthvensCoffinTransition` keeps their Lil Feratus in), the map's still
  open on a player. Coffin Creatures leave three or four bats. Armor Guards turn (eleven shots a
  quarter turn apart, four crosses, a rest) while no player is within 10 and burst when one is,
  and leave their Helmet Head (`Pulse`: 30 a blast round itself every 0.4 s, 45 Elder), which had
  no behaviour. Hellhounds charge. The map gains the **Vault** north of the Chapel: shelves on
  its walls and in two rows, and a closet of 16 `Gothic Bookshelf Destructible` (3,000 health,
  looks like the Gothic Bookshelf; Elder 4,500) round the **Coffin**, which had no behaviour
  since it stopped being Ruthven's death: `CoffinOpen` lets out two Nosferatu and six waves of
  three bats at three quarters of its health; its loot is Holy Water, Attack and Dexterity
  potions, the Manor's whites at 0.5 to 1% and `BasicDrop` (the Elder Coffin 0.5% Potion of Max
  Attack), and Lord Ruthven keeps his. (The layouts are generated since, below; what follows
  was the fixed map's, now only used should generation fail.) The shelves are in the worlds' `<RandomLayout keep=>`, or
  the generator would cut the sealed closet out as wall. The closet stands a row off the Vault's
  walls, so a corridor joined on any side opens onto floor and the Vault can be walked round (a
  layout may put it on the way to Ruthven). It turns up in 27 of 40 layouts;
  `ElderDungeonsTests.ManorLayoutsKeepTheVaultWhole` checks 40 of each Manor's layouts: one
  Ruthven, the whole closet, and every monster but the Coffin reached from the spawn without
  breaking anything (`BSK_LAYOUT_DUMP=<folder>` writes the first six as JSON). *The Locker:*
  `DavyFight` replaces Davy Jones' states: hidden (Size 0, Invincible) until a player is within
  7, he rises (alt 4) and chases the nearest player at 6 tiles a second (alt 3) with fans of
  slashes. The map's eight lanterns start dark now (`Ghost Lanturn Off`, both maps): a dark one
  mends 80 health every 0.4 s (`LanternMend`, 110 Elder) and lights below a tenth (killed outright,
  it lights too); a lit one goes dark after 23.2 s while any within 30 tiles is still dark. With
  any lit he walks (2.75 a second, alt 2), firing more as his health falls (a spinner below 75%,
  doubled fans below 50%), and keeps four Ghost Pirate Srs, one every 2 s, rising out of the deck
  in his cabin 4.5 to 8.5 s later (`PirateRise`; they had no behaviour; below Davy's half health
  they fire three); with every lantern by him lit they go, he breathes (alts 5 and 6) for 2.4 s and
  can be hurt down to the next quarter of his health or for 10 s, then puts every lantern out,
  each with a ring of six Lanturn Blasts, and chases again. Four windows kill him. Lil' Ghost
  Pirates lie hidden and wake at random while a player is within 6 tiles (about 5% a second,
  `SleeperWake`, rising in mist, `SmokeRise`); Violent Spirits stand at once; either, killed,
  leaves one hidden copy (`ComesBack`; a copy leaves none), a Lil' Ghost Pirate's waking the same
  way and a Violent Spirit's once no player has been within 16 tiles for 5 s. Lost Souls (which
  can't be hurt) chase and burst in a ring beside a player; Ghost of Roger keeps up to six.
  Zombie Pirate Srs stand armoured (alt 1) until a player is within 2.3 tiles. Zombie Pirate Jrs,
  rats and ghostfish fire as Exalted Sanctum's do. A Violent Spirit the map had in the void
  outside the hull at (55, 35), where nobody could reach it, now stands on the deck at (55, 38). **Sunken Treasure** (it had no behaviour or
  spot) stands on five floor spots of both maps, each kept with a 35% chance
  (`AppearsByChance`); below 37.5% it is armoured and spills up to twelve Lost Souls, and drops
  Wisdom and Attack potions, the Locker's whites at 0.6%, its gems and `BasicDrop`. The keys and
  doors are ours as before (Exalted Sanctum generates the ship). Shared: `FightShots` (aimed and
  ring shots by a monster's own projectile, as `EnemyShot`), and a pitfall now in
  source/AGENTS.md: a monster that has left its world still has its `World` (`LeaveWorld` only
  marks it `Dead`). No new art: the Coffin, Sunken Treasure, Helmet Head and Ghost Pirate Sr have
  sprites already, and the shelves reuse the Gothic Bookshelf's. World server and client (the
  shelves' XML); nothing for Redis.
- **The Rock Dragon from Exalted Sanctum** (2026-12-10; `logic/behaviors/RockDragonFights.cs`,
  `logic/db/BehaviorDb.RockDragon.cs`, `RealmManager.cs`, `Encounters.xml` and
  `lairOfDraconisObjects.xml` in both copies): the realm's Dragon Head fights as Exalted
  Sanctum's Rock Dragon (AGPL-3.0). It roams untouchable until a player is within 20 tiles, then
  lays out Body Segments A to G and the Tail (`DragonBody`), each trailing the piece ahead
  (`DragonTrail`) and pulsing its contact shot. The head flies (`DragonFlight`: 2.4 s lines
  curving 75° a second, home beyond 14 tiles, 9 to 12.5 tiles a second as the body dies, fire
  ahead every 0.4 s). With the body broken it fights in place; at half health it lays seven
  `LOD Rock Dragon Body Eye`s (`DragonEyeSides`), then fights to the end. Bats come from its
  ground's corners (`DragonBats`). Its health stays ours, half theirs, so the segments take half
  of theirs (2,500 and 4,000) and scale with the players near as the head does. The bats'
  spinners are theirs (80, Slowed 1.6 s). Oryx's lines for it are theirs. World server and
  client (the XML); nothing for Redis.
- **The Puppet Master's Theatre from Exalted Sanctum** (2026-12-13; `core/worlds/impl/TheatreWorld.cs`,
  `WorldManager.cs`, `logic/behaviors/TheatreFights.cs`, `logic/db/BehaviorDb.Puppet.cs`,
  `Shared/terrain/TheatreLayout.cs`, `Shared/terrain/rooms/TheatreRooms.cs`,
  `custom/PuppetTheatre.xml` (both copies), `TheatreChars8x8.png` (`tools/draw_theatre.py`),
  `tools/gen_rs_manifest.py`, `Dungeons/Puppet Master's Theatre.jm`; `TheatreTests`): their map
  generator, rooms and fights (AGPL-3.0). Rooms laid out anew each visit, halls of breakable
  walls; a puppet of every class (new Druid and Summoner Puppets; no Kensei here, so Samurai);
  the Puppet Master's rounds, clones and final act; the Oryx Puppet's treasure room. Our loot and
  the Encore portal. World server and client.
- **The Deadwater Docks from Exalted Sanctum** (2026-12-13; `core/worlds/impl/DocksWorld.cs`,
  `WorldManager.cs`, `logic/behaviors/DocksFights.cs`, `logic/db/BehaviorDb.DeadwaterDocks.cs`,
  `Shared/terrain/DocksLayout.cs`, `Shared/terrain/rooms/DocksRooms.cs`, `custom/DeadwaterDocks.xml`
  and `DeadwaterDocksGrounds.xml` (both copies), `EpicPirateCave.xml` (both copies), the four
  `Docks*.png` sheets (`tools/draw_docks.py`), `tools/gen_rs_manifest.py`, `Dungeons/Deadwater
  Docks.jm`; `DocksTests`): their map generator, rooms, sheets (redrawn in our look), crew and
  fights (AGPL-3.0). Islands and ships laid out anew each visit; Jon on his own ship, breaking it
  up as he fights; Bartholomew; the Calamity Crab; explosive barrels; cannons; the booty. Our
  crew sprites, health and loot. Bilgewater's Grotto is no longer reached. World server and client.
- **The Crawling Depths from Exalted Sanctum** (2026-12-14; `CrawlingDepthsWorld.cs`,
  `CrawlingDepthsSpots.cs`, `CrawlingFights.cs`, `BehaviorDb.CrawlingDepths.cs`, `custom/CrawlingDepths.xml`,
  `tools/draw_crawling.py`): their map, art and five new spiders; the Son of Arachna's four rounds
  opened by breaking her giant egg sacs, her web's spokes (AGPL-3.0). Our health and loot. World
  server and client.
- **The Mad Lab from Exalted Sanctum** (2026-12-14; `MadLabLayout.cs`, `RoomDungeon.cs`,
  `rooms/MadLabRooms.cs`, `MadLabWorld.cs`, `LabFights.cs`, `BehaviorDb.Lab.cs`, the Tesla Coil in
  both Mad Lab XMLs): laid out anew each visit; Dr Terrible's rounds and bubble, the vats' hex, and
  the Horrific Creation behind a secret wall that opens once every Tesla Coil is broken, hurt only
  as a pet in a green vat (AGPL-3.0). Our health and loot. World server and client XML.
- **The Arena's bosses that need their room** (2026-12-16): the Horrific Creation (green vats) and the
  Nightmare Colony (barrels) can be hurt without them outside `MadLabWorld` and `ParasiteWorld`.
  `DoomedBattleArena.ClearStuck` ends a wave of which nothing left can be hurt for a minute, and
  names it in the log as an error.
- **The Woodland Labyrinth from Exalted Sanctum** (2026-12-15): `WoodlandLabyrinthWorld` lays it out each visit
  (`WoodlandLayout`, its rooms in `terrain/rooms/WoodlandRooms.cs`): 20 to 26 rooms, the Epic Larva
  five or six away, a Swarm Tree in a treasure room down a dark passage. The fights are in
  `BehaviorDb.Woodland.cs` and `WoodlandFights.cs`: each form is raised by the last one's death
  (`WoodlandNextForm`), her puke is put back as it was when the last dies (`WoodlandClear`), and
  larvae and moths killed near a boss come back grown (`EvolveOnDeath`). The passages are covered: a
  ground with `<Roof/>` has its `<Top>` drawn a tile up over whoever is under it (Rust client only;
  other grounds' tops aren't drawn). Its art is the Crawling Depths' sheets and
  `tools/draw_woodland.py`'s; `WoodlandLabyrinthTests` checks 40 layouts.
- **The Magic Woods from Exalted Sanctum** (2026-12-14; `MagicWoodsLayout.cs`,
  `rooms/MagicWoodsRooms.cs`, `MagicWoodsWorld.cs`, `MagicWoodsFights.cs`, `BehaviorDb.MagicWoods.cs`):
  laid out anew each visit, glades of fairies through a forest; every fairy's fight, the Fountain
  Spirit asleep under her fountain, then rising from it (AGPL-3.0). Our health and loot; the boss
  spawner is gone. World server only.
- **The Parasite Chambers from Exalted Sanctum** (2026-12-13; `ParasiteLayout.cs`,
  `rooms/ParasiteRooms.cs`, `ParasiteWorld.cs`, `ParasiteFights.cs`, `BehaviorDb.ParasiteChambers.cs`):
  laid out anew each visit; barrels players roll break the colonies' and the Nightmare Colony's
  shields, and it fights in seven phases (AGPL-3.0). Our health and loot. World server.
- **The Fungal Cavern's war bands from Exalted Sanctum** (2026-12-13; `BehaviorDb.FungalCavern.cs`,
  `FungalFights.cs`): the mushrooms, cave crawlers and the six leaders fight as theirs (AGPL-3.0),
  each leader turning at a share of its health. Our health and loot. World server.
- **Boss fights from Exalted Sanctum** (2026-12-13; `BehaviorDb.ForestMaze.cs`, `.PirateCave.cs`,
  `.UndeadLair.cs`, `.SnakePit.cs`, `.EsSpeeds.cs`; `KeepChildren.cs`, `HealOthers.cs`,
  `ChooseRandom.cs`, `Broadsides.cs`; the Forest Maze, Pirate Cave and Undead Lair XML,
  `DoomedRealms.xml` and `Resurrection.xml`, all in both copies): Mama Megamoth, Dreadstump,
  Septavius (not the Elder's) and Stheno fight as theirs (AGPL-3.0); new projectiles for the first
  three. No ship in our Pirate Cave: `Broadsides` stands Dreadstump's cannons at his room's walls.
  Our loot. World server and client.
- **The Forest Maze from Exalted Sanctum** (2026-12-27): `ForestMazeWorld` lays it out each visit
  (`ForestMazeLayout.cs`, `rooms/ForestMazeRooms.cs`; AGPL-3.0); `Forest Maze.jm` is one layout, for the
  wiki and as a fallback (`tools/layout_jm.py`). The forest floors' `<Top>`s are `<Roof/>`s in both
  copies of `Ground.xml`. Monsters' numbers are theirs but for Mama Megamoth's health; the loot rates
  are ours, with the Bramble Bow and the Cocoon Quiver (`custom/ForestMazeItems.xml`,
  `tools/draw_forest_maze.py`). Seven of the realms' monsters leave its portal at 5%
  (`BehaviorDb.Lowland.cs`, `.Midland.cs`). `ForestMazeTests`. World server, account server and client.
- **The Beachzone, a party dungeon** (2026-12-18; `core/worlds/impl/BeachzoneWorld.cs`,
  `logic/behaviors/BeachzoneFights.cs` and `PartyGodFights.cs`, `logic/db/BehaviorDb.Beachzone.cs`,
  `WorldManager.cs`, `World.BossDied`, `Player.Leveling.cs`, `Command.Beachzone.cs` (`/beach`), both
  copies of `Beachzone.xml` and `BeachzoneGrounds.xml`, `tools/build_beachzone.py` (the map),
  `tools/draw_beachzone.py` (the art), `BeachzoneTests`): ours, on an island after Exalted
  Sanctum's. The world places three hosts and the god. A host's death lights its torch (`Fell`),
  the third ends the god's dance (`TorchesLit`). The giant ball (`RollBall`) is pushed by shots,
  nudged towards a crab near its way, and looks for the states "Up" and "Flipped" by name. `Court` is
  where it rolls, and where the crabs arrive and stay, so it can reach them all.
  `DanceFloor` calls a colour and burns everyone off it; away from his own floor (the Arena, the
  Empowered god) it marks circles to stand in instead. `KeepHealth` stops each stage at its share of
  health; `LastSong` gives 25 seconds, then he's back to a quarter. The map's floor colours and the
  court are the world's constants: change both, the tests compare them. The Elder Beach Zone is the
  same class and builder; its map and monsters come from `make_elder.py` (`PLAIN_FLOORS`, as the world
  swaps tiles).
- **Belladonna's Garden in full** (2026-12-18; `logic/behaviors/BelladonnaFights.cs`,
  `logic/db/BehaviorDb.Belladonna.cs`, `Command.Belladonna.cs` (`/bella`), both copies of
  `Belladonna.xml` and `BelladonnaGrounds.xml`, `tools/build_garden.py` (the map),
  `Player.MysteryBoxes.cs`, `BehaviorDb.Realm2Quests.cs`, `BelladonnaTests`): not in Exalted Sanctum;
  after the original's fight. A plain `World`: her behaviours run it all, from her spawn point, so the
  Arena's works too. `SeedRing`, `GrowFlowers` and `BudGuard` sit on parent states and last through
  the stages under them; `BudGuard` reads the state's name ("Locusts", "My Children") to know what
  the buds do. The grove's radius and beds are `Garden`'s constants and the map builder's: change
  both, the tests compare them. No Elder version.
- **The Machine from Exalted Sanctum** (2026-12-23; `core/worlds/impl/MachineWorld.cs`,
  `logic/db/BehaviorDb.TheMachine.cs`, `logic/behaviors/MachineFights.cs`, `RealmManager.Glitch.cs`,
  `WorldManager.cs`, `Command.Machine.cs` (`/machine`, `/glitch`), both copies of
  `theMachineObjects.xml` and `Equip.xml`, `Dungeons.xml`, `Dungeons/The Machine.jm`, the client's
  `machinesky.rs`, `TheMachineTests`): AGPL-3.0, as this repository. The data was here, unused. The
  fight's states are Null's; the world keeps its `Stage` and works the floor: Exposed Code, a quarter
  that flashes and is gone (tile 0xff, which clients draw as sky and nobody can walk), and `Fall`, ours,
  which throws whoever stood there clear. `FloorBack` ends whatever was planned for the floor. A mark of
  Null's health is held by `KeepHealth` until his next state takes over, so no burst skips a call. The
  firewall spawners and the Glitch's corpse are `Character` in the XML, not `GameObject`, so that
  `Interregnum.Alive` finds them. The Glitch is ours: 15% of the events that fall bring it (`GlitchChance`),
  as a side quest beside the Lost Sentry; it isn't in the realm's snapshot. The items were jokes with
  joke numbers: they are balanced against the T13 to T15 and untiered ones of their kind, and the six
  weapons' second versions (0x932D-0x9332) are forge-only (`ForgeRecipes.ForgeOnly`). Not brought over:
  the Inner Workings, the puzzle after Null.
- **The Lair of Draconis: Limoz's shields, the miasma seen** (2026-12-23; `DraconisFights*.cs`,
  `DraconisWorld.Limoz.cs`, `BehaviorDb.LairOfDraconisLimoz.cs`, `client-rs` `ground.rs` and `view.rs`,
  both copies of `lairOfDraconisGround.xml`): Limoz's first phase ends once four shields are gone
  (`DraconisWorld.Here`, not `World`, says what is), by a flag (`LodPhase.StartWhen`) rather than by his
  health. The Rust client draws a ground's `<Top>` flat on it where the ground hurts or has
  `<TopOnGround/>`; `<Roof/>` ones a tile up, as before; others not at all.
- **The Hidden Interregnum from Exalted Sanctum** (2026-12-18; `core/worlds/impl/InterregnumWorld.cs`,
  `logic/db/BehaviorDb.Interregnum.cs`, `logic/behaviors/InterregnumFights.cs`, `WorldManager.cs`,
  `World.BossDied`, `Command.Interregnum.cs` (`/inter`), both copies of `Interregnum.xml` and
  `InterregnumGrounds.xml`, `Dungeons.xml`, the `Interregnum` sheets, `InterregnumTests`): AGPL-3.0, as
  this repository. The fight moves on by the world's `Stage`, which only goes up, and three flags (Izel
  down, Nefret down, who is down in the finale). `LastPoint` keeps every boss at 1 health; their states
  end them with `Suicide`. Gates are one object put into the state they serve (`Interregnum.Switch`).
  The bosses' comings and goings are short-lived objects playing their `<Animation>` once while the boss
  is hidden (`Arrive`, `Depart`, `Whirl`). Exalted Sanctum's `TurnRate` is degrees over a shot's life;
  ours is a second's, so the XML has twice theirs over the life in seconds.
- **Shots that circle or change speed** (2026-12-18; `ProjectileDesc.cs`, `ValidatedProjectile.cs`,
  `client-rs/crates/data/src/object.rs`, `crates/world/src/combat.rs`, `ShotPathTests`): projectile tags
  `CircleTurnAngle`, `CircleTurnDelay`, `Acceleration`, `AccelerationDelay`, `SpeedClamp`. The server's
  and the client's sums must stay the same.
- **The Nexus freeze** (2026-12-18; `NexusVillagers.cs`): after a long tick a villager on a bridge
  could end on no floor, and its path-finding threw every tick, which stopped the whole Nexus.
- **The Lair of Draconis from Exalted Sanctum** (2026-12-18; `core/worlds/impl/DraconisWorld*.cs`,
  `logic/behaviors/DraconisFights*.cs`, `logic/db/BehaviorDb.LairOfDraconis*.cs`, `WorldManager.cs`,
  `UsePortalHandler.cs`, `World.BossDied`, `Enemy.HpFloor`, `Command.Draconis.cs` (`/lod`), both
  copies of `lairOfDraconisObjects.xml`, `Dungeons.xml`, the `lairOfDraconis` sheets,
  `DraconisTests`): the regular lair is rebuilt after theirs (AGPL-3.0). Its 256x256 map holds the
  hall and four 33x33 rooms. The world runs the hall: hitting a statue to its last point
  (`LodStatue`, `HpFloor` 1) chooses its dragon, `Choose` sets the teleporter (a `Portal` the
  handler passes to `DraconisWorld.Teleport`), `DragonDown` leaves the Death Statue, `SoulToLoot`
  drops the dragon's loot from its soul for the dragon's hitters. `Killed` is the order the fights
  read (`First`, `Second`, `Third`, `Fourth`): the tables' `If` conditions pick the variants. Floor
  changes go through `SetGround`/`PutObject`, and everyone's view updates at the tick's end. "The
  Ivory Wyvern" is the same class opened on the Wyvern, the order random. Only the Wyvern's death
  clears the dungeon; the Altar then returns for a moment and breaks, half the time into the Elder
  lair's portal. The Elder lair and the Elder Wyvern are the same class (`Elder`): `Id` swaps every
  tile and monster for its Elder copy (`tools/make_elder.py` `ElderDraconisHall`, no braziers: the
  world compares floors), `IdOf` gives the regular id back, and `LodFight.Volley` fires a third more
  often. The Elder Wyvern's id is `Elder Ivory Wyvern`: ids ignore case, and `Elder lod Ivory Wyvern`
  is the Arena's. An Elder boss leaves the remains of the old one named beside it in
  `resurrection.json` (`fallen`); the Empowered dragons and the Arena keep `BehaviorDb.Draconis.cs`
  and `BehaviorDb.Wyvern.cs`.
- **The Nest from Exalted Sanctum** (2026-12-13; `core/worlds/impl/NestWorld.cs`, `WorldManager.cs`,
  `logic/behaviors/NestFights.cs`, `logic/db/BehaviorDb.Nest.cs`, `Shared/terrain/NestLayout.cs`,
  `Shared/terrain/rooms/NestRooms.cs`, `Command.Nest.cs`, `Dungeons.xml`, `Dungeons/The Nest.jm`,
  `epicHiveObjects` (both copies); `NestTests`): their map generator, rooms, world and fights
  (AGPL-3.0). Laid out anew each visit (`tools/build_nest.py` is gone): a way of five rooms to the
  Queen behind two rows of breakable seals, branches, the Beekeeper's laboratory opening as a
  player reaches it. The Queen floods her room with venom (a ring of `EH Fake Partial Floor`,
  now `Static` so it protects, closes and opens), hives, eggs, larvae and Beehemoths, eight
  phases; the Beekeeper in four; his computer's password. Our bees' loot. World server and client.
- **The Tomb of the Ancients from Exalted Sanctum** (2026-12-13; `core/worlds/impl/TombWorld.cs`,
  `WorldManager.cs`, `logic/behaviors/TombTraps.cs`, `logic/transitions/InTombTreasureTransition.cs`,
  `logic/db/BehaviorDb.Tomb.cs`, `Shared/terrain/TombLayout.cs`, `Shared/terrain/rooms/TombRooms.cs`,
  `Dungeons/Tomb of the Ancients.jm` and `... Rooms.jm`, `tools/layout_jm.py`, `tools/make_elder.py`;
  `TombTests`): their map generator and rooms (AGPL-3.0). Laid out anew each visit from the gods'
  hall out to five sarcophagi (one may be the treasure room's); breaking three wakes the gods. Our
  gods, sarcophagi and priests as they were; new: the treasure sarcophagus with canopic jars, bomb
  traps (they go off when stepped on, theirs never did) and their switches, centre turrets. The
  Elder Tomb is unchanged (its rooms are now `Tomb of the Ancients Rooms.jm`). World server only.
- **The Cursed Library from Exalted Sanctum** (2026-12-13;
  `core/worlds/impl/CursedLibraryWorld.cs`, `WorldManager.cs`, `logic/behaviors/LibraryFights.cs`,
  `logic/transitions/InLibraryTransition.cs`, `logic/db/BehaviorDb.CursedLibrary.cs`,
  `Shared/terrain/LibraryLayout.cs`, `Shared/terrain/rooms/LibraryRooms.cs`,
  `Dungeons/Cursed Library.jm`, `tools/layout_jm.py`; `CursedLibraryTests`): its map generator,
  rooms, world and fights (AGPL-3.0), over the monsters and art already here, health and shots
  ours. *Map:* laid out anew each visit, a hub and a run of seven rooms (one a maze) to Avalon's,
  four branches ending in switch rooms; the `.jm` is a sample for the wiki and the fallback.
  *World:* switches pressed by standing on them; Avalon's death leaves a Realm Portal and marks the
  switches left; with both done the corrupted Realm Eye calls everyone back, the spawn room's
  secret wall goes and the Corruption Phantom rises; its death frees the Eye (two lines in place of
  their lore chat), which leaves a Realm Portal, and the Portal of Cowardice turns into one.
  *Fights:* their monsters (Beholder, Poltergeist, Scribe, Bookwyrm, maggots; the Hand's rock,
  paper and scissors), Avalon on her grid of squares with Book Bombs, the Phantom's wisp waves.
  Where the Arena brings Avalon or the Phantom, they fight their older way (`InLibraryTransition`).
  Loot ours. World server only; nothing for Redis.
- **The Secluded Thicket from Exalted Sanctum** (2026-12-12;
  `core/worlds/impl/SecludedThicketWorld.cs`, `WorldManager.cs`, `ArenaRounds.cs`,
  `logic/behaviors/ThicketFights.cs`, `logic/db/BehaviorDb.SecludedThicket.cs`,
  `Dungeons/Secluded Thicket.jm`, `EmbeddedData_secludedThicketObjectsCXML.xml` and the client's
  `secludedThicketObjects.xml`; `SecludedThicketTests`): its map and three fights (AGPL-3.0), over
  the monsters and art already here, health and shots ours. The map is the same each visit.
  *World:* a class of its own: Tezcacoatl (64,96), El Dorado (64,69) and Xolotl (64,36), a door
  between each (shut while the fight is on, players in the doorway put inside, open again when
  nobody is inside, then shut 12 s later), the wall masks (placed from `Masks`, as the map holds
  none), El Dorado's floor marks, the flood round Xolotl, and four Lightning Totems once El Dorado
  falls. *Tezcacoatl:* eight phases ordering six Adult Basilisks, unhurt until they go to his web's
  points at a quarter of his health. Without him (the Arena) they fight in "loose". The Arena
  starts him at "wake". *El Dorado:* a tribesman at 80, 60 and 40%, in random order, whose masks
  shoot from then on. *Xolotl:* lightning crosshairs (`LightningCrosshair`) kill him in a "huff"
  state (their names must start so) by sending him to "struck"; until then his last phase only
  repeats. *Loot:* split between the three, Potion of Life certain, the realm portal from Xolotl
  only. The Storm Generator's swirl lost its Stasis (pets only in the original; our clients don't
  read `target`). The Thicket Brazier is decoration now. World server and client (the XML);
  nothing for Redis.
- **The Forbidden Jungle from Exalted Sanctum** (2026-12-12; `Shared/terrain/JungleLayout.cs`,
  `rooms/JungleRooms.cs`, `RoomLayouts.cs`, `logic/db/BehaviorDb.ForbiddenJungle.cs`,
  `BehaviorDb.SecludedThicket.cs`, `BehaviorDb.OryxDoomed.cs`, `Dungeons.xml`,
  `DoomedRealmsWorlds.xml`, `tools/make_elder.py` and what it writes, `custom/ManorVault.xml`): its
  layout, monsters and boss (AGPL-3.0), for the Elder Jungle too. *Layout:* the spawn's clearing
  near the middle of a 256 by 256 map, nine more in a chain, Mixcoatl's, and five side ones, each
  turned over at random and joined by a trail four wide at any angle (`generator="Jungle"`). A belt
  of trees and solid plants 15 deep goes round; plants marked `Jungle Plant Solid` break. Its
  `Hallway Dirt` is our `Dirt` (the same art). Both `.jm` maps hold a sample layout, for a failure
  and for the wiki. *Monsters:* Basilisk and Baby (moved here from the Thicket's file, whose brood
  they also are), Jungle Fire (no longer Invincible), Jungle Totem (`KeepMinions`, five spirits),
  Totem Spirit and the Mask men, with its speeds turned into ours. *Mixcoatl:* asleep until hit,
  Dance (4 s, Invulnerable, totems call spirits), Fight (10.3 s of wheels or fireballs), Rally at
  half health (4 s, totems' walls), Charge. He orders the Boss Totems (`Order`), throws out four if
  none stand within 15 tiles, and they go when no Mixcoatl is within 40. Ours stay: his health,
  `ScaleHP2`, portals, Dexterity, his Mark and the Elder drops, and the Mask Shaman's
  Hallucinating (theirs is Hexed). World server and client (the Elder XML and sheet); nothing for
  Redis.
- **The Candyland Hunting Grounds from Exalted Sanctum** (2026-12-10;
  `core/worlds/impl/CandylandWorld.cs`, `WorldManager.cs`, `logic/behaviors/CandylandFights.cs`,
  `logic/db/BehaviorDb.Candyland.cs`, `Shared/terrain/CandylandLayout.cs`,
  `rooms/CandylandRooms.cs`, `RoomLayouts.cs` (`ToTiles(crop: false)`), `Dungeons.xml`,
  `EmbeddedData_CandyLandCXML.xml` and the client's `CandyLand.xml`; `MarkWorldOnDeath` and
  `World.Marks` removed): Exalted Sanctum's Candyland (AGPL-3.0), world, layout and monsters. Its
  world is a class of its own now. *Layout:* nine glades (its `CandylandPrefabs`) joined door to
  door, each turned and mirrored as it fits: a side glade off the spawn's south door, the Pond,
  Wafer and Small glades in a chain to the Hub, the Boss glade and a side glade off the Hub, and a
  third beyond the Boss glade. Round them are a ring of peppermint trees and a forest of big ones
  (256 by 256; 60 attempts, then every glade where it was drawn). The Portal of Cowardice stands
  on the spawn, and the .jm map is only for a failure. *World:* each glade but the spawn's and the
  boss's starts with a group on each of its spots: Unicorns 17, Spilled Icecream 13 (three), Big
  Creampuff 12, Hard Candy 11 (four), Rototo 10, Beefy Fairy 9, Gumball Machine 6 and Wishing
  Trolls 3 (two), by weight. Every 20 s without a player in it, however far off they are, a
  glade gets a group on a spot no one can see (Exalted Sanctum's refill only within 50 tiles of a
  player); within 50 tiles it swaps out its oldest unseen group (never a Gumball Machine) when it
  has one more group than spots. A kin's death (`CandylandKill`) brings
  its boss 11 times in 28, one of each kind waiting at a time. The gnome (`Candyland Boss
  Spawner`, now only a speaker) says the boss's taunt, and the boss comes to the Boss glade, at
  once if the last has just died, else after up to 4 s. It is Invulnerable for 6.2 s from the
  call (`CandyArrival`). With all five kinds killed, the gnome taunts 6.8 s later, and 2.8 s after
  that the Cupcake replaces the Portal of Cowardice. Its death says "You're no fun!..." and opens
  a Realm Portal there (`World.BossDied` adds none). The world logs its seed, calls, the Cupcake
  and its end. *Monsters:* each takes Exalted Sanctum's tree (`CandyWobble`: aimed shots with a
  normal spread; `CandyArms`: the Cupcake's three arms; `CandyKeepOne`: the Spoiled Creampuff
  keeps a Big Creampuff; `CandyRun`: random stretches in 200 ms ticks; its blasts as `Grenade`),
  with its speeds turned into ours. Walking is (5.55 x + 0.74) / 5 and charging and orbiting
  5.55 x + 0.74, as our `Follow`, `Wander` and `StayBack` move five times their speed a second,
  and `Charge` and `Orbit` their speed. Our health (a third over theirs for the bosses) and loot
  stay. The Big Creampuff's Small Creampuffs come by `Spawn`, as our `Reproduce` waits for
  players to leave. *XML:* the Swoll Fairy's sparkles as theirs: 45 speed, 4.4 s on the
  boomerang, Unstable rather than Confused; the old 44 s was a typo. Fairies' stars are Unstable,
  and the Cupcake's shots are happy magic. World server and client (the XML); nothing for Redis.
- **The Manor and Davy Jones' Locker laid out anew each visit** (2026-12-10;
  `Shared/terrain/RoomLayouts.cs`, `ManorLayout.cs`, `LockerLayout.cs`, `rooms/RoomPrefab.cs`,
  `rooms/ManorRooms.cs`, `rooms/LockerRooms.cs`, `RandomLayoutDesc.cs`, `DungeonGenerator.cs`,
  `Dungeons.xml`, `DoomedRealmsWorlds.xml`, `custom/ManorVault.xml` (both copies, 0xD392 and
  0xD393), `BehaviorDb.Manor.cs`, `BehaviorDb.DavyJones.cs`, `LockerFights.cs`,
  `tools/make_elder.py` (regenerated `ElderGrounds.xml`, `ElderObjects.xml`, `ElderAssets8x8.png`,
  `tools/elder/types.json`, the manifest)): Exalted Sanctum's room-by-room generators (AGPL-3.0)
  and its prefab rooms, ported to C#. `<RandomLayout generator="Manor"|"Locker">` (`elder="1"`
  for the Elder worlds) has `DungeonGenerator.Generate` hand over to `RoomLayouts.Generate`,
  which builds the layout by name, turns it Elder (each ground and object with an Elder version
  takes it, then braziers and lit floors as `make_elder.py`'s `place_braziers`) and crops it; the
  .jm maps stay as the fallback. *The Manor:* from the spawn room a route of 8 or 9 rooms runs
  north to Ruthven's (Boss1), with branches of 3, 2 and 4 rooms off its first three, a fork a
  third of the time and, a third of the time, the treasure room (a Coffin and three Lesser Bald
  Vampires) behind four breakable shelves in a room's north wall; closets of breakable shelves
  hold a Nosferatu or, one in six, the new **Coffin Deux** (the Coffin's look, 10,000 health,
  `CoffinOpen` with one Nosferatu, half the Coffin's loot; Elder 20,000). Rooms are drawn by how
  seldom they've been seen and each gets one of its sets of monsters. *The Locker:* halls 8
  wide in stripes, a tree over a 4 by 4 grid, with rooms docked on straight walls by a two-square
  door: the boss room (yellow doors), the start room (purple; the spawn and the Purple Key) and
  15 or 16 others in purple, green, red and yellow; each key lies in a room of the colour before
  it, a Sunken Treasure in a room without a key four times in 27 (so `AppearsByChance` is gone),
  the walls are dressed and hall monsters spread, none near the start. Our keys open their
  colour's doors within 200 tiles, so they need no change; the doors stay regular in the Elder
  Locker. The Elder versions now have Elder copies of every ground and wall the rooms use
  (Gothic Floor Slabs, Gothic Bricks, Black Water and others; 22 grounds and 6 objects new, no
  type changed, sprites on the Elder sheet moved, so the Elder shelves' indices in
  `ManorVault.xml` were moved with them). `ElderDungeonsTests.GeneratedLayoutsAreWhole` replaces
  the map tests. World server and client (the XML and the Elder sheet); nothing for Redis.

- **Realmforged items at the Cosmic Anvil for Christmas** (2026-12-10; the same files as the untiered gear below, and `ImprintShot.Corrupted`): `Corruption.UntieredGear` counts Realmforged items (`Untradeable` only as Realmforged), so the anvil takes them in December too. `Player.WeaponImprints` gives a Realmforged weapon its Realm shot with its corruption on top (`ImprintShot.Corrupted`; the client's `combat.rs` likewise, reversed staffs too), and `Player.ImprintStats` counts a corrupted Realmforged item's stats. The Realmforge's tempering and form switch copy the `ItemData`, corruption with it; forging from a UT starts new data.
- **Untiered gear at the Cosmic Anvil for Christmas** (2026-12-09; `Shared/resources/Corruption.cs`, `CorruptHandler.cs`, `Imprints.cs`, `Player.Imprints.cs`; the Rust client's `forge/corrupt.rs`, `hud.rs`, `combat.rs`): while it's Christmas (`Corruption.UntieredSeason`: `MapEvents.Current` is `Christmas`, so all December in UTC, or `serverSettings.mapEvent` `Christmas`; `none` turns it off), the Cosmic Anvil also takes untiered gear (`Corruption.UntieredGear`: no `<Tier>`, not Enthroned, Realmforged, `Untradeable` (admin and OP items) or consumable, in a weapon, ability, armour or ring slot; `CorruptHandler.Takes`). Out of season the anvil refuses one with a message saying it's for Christmas. Corruption works on any gear but Realmforged now, not only Enthroned (`ImprintShot.Of` drops a non-Enthroned weapon's imprints but keeps its corruption, `Player.ImprintStats`, the client's tooltip and `combat.rs`), so a UT corrupted in December keeps it for good, through trades and the Marketplace, as `ItemData` travels with it. The client brightens UTs at the anvil by its own clock's month (UTC); the server decides.
- **The Christmas Nexus** (2026-12-06; `tools/build_nexus_christmas.py`, `tools/nexus_garden/christmas.py`, `Shared/resources/MapEvents.cs`, the Rust client's `aurorasky.rs`, `petals.rs`, `islands.rs`): through December the Nexus loads `Exalt/Nexus Islands Christmas.jm` and its floors, a copy of the islands written by `build_nexus_christmas.py` (run by `build_nexus_islands.py` after the islands, so it follows every change to them): grass to snow, the pond to ice, every other ground and the garden's objects frosted or snowcapped (`NX ...`), the trees firs (some lit), the flowers and pond life gone for drifts, presents, snowmen, holly and candy canes by the paths, and the elder cherry the Great Christmas Tree, a model (`nexusChristmasGreatTree.obj`, ten whorls of snowy boughs over a scalloped skirt, baubles, tinsel, lights and a star) with blockers `GREAT_TREE_BLOCKS` round it. Grounds 0xD400 up, objects 0xD500 up (`tools/nexus_garden/christmas_types.json`). *Server:* `MapEvents.Current` picks the event: `serverSettings.mapEvent` when set (`none` turns events off), else by the month in UTC (`MapEvents.Seasons`: `Christmas` in December); `World.MapEventFor` loads the event's copy where one exists, stacked floors too, and a sunset sky (7) becomes the winter one (`SKY_WINTER`, 11). Behind the world proxy, `GameServer` checks once a minute whether the Nexus's event is still the month's and, when not, asks for one rolling restart (`restart.request`), which kicks nobody; so the Nexus turns Christmas on 1 December and back on 1 January by itself. Without the proxy it changes at the next restart. In the Christmas Nexus a player arriving is greeted with where to find the tree. The Support Bot's XP ducks (`NexusGuide.SpawnGifts`) go on the frozen pond's `NX Ice` while the event is on, as `NX XP Duck` (the garden's duck with its numbers and loot, `BehaviorDb.Nexus.cs`, drawn in a Santa hat and scarf with its feet on the ice, `christmas.xp_duck`); until 2026-12-10 none came, the pond having no water (`Sink`) left. `wServer.json`'s `mapEvent` is empty now (it said `Halloween`, which has no maps left, and would have overridden the month). *Client:* background 11 is a winter night (`aurorasky::draw_winter`: deep blue bands, the aurora's curtains higher, a moon, a sleigh crossing every 75 s), the islands' undersides in `islands::WINTER`, snow falling everywhere instead of petals (`petals.rs`'s snow mode), and model faces with a `GlowTwinkle0`-`3` material twinkle (`bsk_data::model::twinkle`). A client before this one shows no sky behind the Christmas Nexus (it doesn't know background 11) until it updates. Checked on an isolated stack: the winter sky, snow, the frosted islands, the frozen pond, the greeting and the tree.

- **Wisdom in ability damage** (2026-12-06; `Player.WisDamage.cs`, the Rust client's
  `bsk_data::wisdom`): every damaging ability's damage is multiplied, when it's used, by
  `1 + min(wis / class max wis, 1.25) × 0.30` (`WisAbilityDamage`, `WisAbilityPastMax`), and
  `Shoot` abilities' shots (`Player.PlayerShoot`, `slot == 1`, already × Attack) by half of it, as
  the client's `shoot_ability` works it out. Summons and turrets take it in `AllyDamagePercent`
  (`WisAllyPercent`). Relic and Realmforged item powers aren't abilities and don't take it. The
  ability tooltip's "Wisdom bonus" line shows it. Client and server constants must match.

- **The realm's signature lines and the Realmforge** (2026-12-03; `Shared/resources/RealmLines.cs`,
  `tools/build_realm_lines.py`, `Player.Realmforged.cs`, `commands/doomed/Realmforge.cs`, the Rust
  client's `forge/realmforge.rs` and `particles/realm.rs`): the realm as the place to grind. Each
  of 18 events (`RealmLines.All`: its bosses, UT, Realmforged item, core, weapon or ability, two
  forms) has a core; `Realmforge.Materials` (from `DamageCounter.Death`; only `RealmLines.OfBoss`
  bosses, not one a behaviour spawned) drops Realmstone and the core as items in the own loot bag
  (`Loot.DropOwn`) of each player past `Threshold` (0.5%) of the boss's health, damage and
  assists, and using one stores it (`ForgeStorage.Store`) (`PerKill`: an event of several kills
  shares them; the day's `Bounty` doubles the cores, Realm 2 gives a realm's; the Lucky gods and
  other quest monsters give none; no chat line), and `CloseCaches` (from `RealmManager`'s close, `EventHelped`) gives
  everyone there `RealmLines.CloseCache` for the events they helped with (`HelpedEvents`, an
  event of several kills counted once): `CacheStone` (5) Realmstone and `CacheCores` (3) cores
  of those events from `CacheEvents` (3), a rounded share of that for fewer (nothing below 3
  until 2026-12-05). The forge storage
  (`ForgeStorage.Shards`) appends `RealmLines.Materials` after the 8 shards: never reorder.
  Items (0x8E00-0x8E4F, `CustomItems.xml` both copies between its BEGIN/END marks, sheets
  `RealmLines8x8`/`16x16` drawn by `tools/realm_line_art.py`): Realmstone and the cores
  0x8E00-0x8E0F (`<RealmMaterial/>`, used into the forge storage), 13 new UTs 0x8E10-0x8E1C (the
  Dirk of Cronus and Kageboshi are the other two lines'), the Realmforged items 0x8E20-0x8E2E
  (`<Realmforged/>`, untradeable, `<RealmLine>` and two `<RealmForm>` with what they do), and the
  summons' and turrets' objects and shots 0x8E40-0x8E4E. Each event boss drops its UT at 0.5% and
  its Realmforged item at 0.05% past 0.5% (the two older lines only the latter; split between a multi-boss event's bosses). The
  Realmforge (`RealmforgeHandler`, messages 181 `REALMFORGE` and 182 `REALMFORGE_RESULT`; the
  Divine Forge's Realmforge tab) forges a UT (`UtCores`/`UtStone`/`UtFame`), a Realmforged item
  from a carried UT in a form (`Forged*`, `ItemData.Form`, `Forger`), re-forms it (`Reform*`) and
  tempers it to rank V (`TemperCost`, `TemperShard`: an Infernal and an Ascended shard at IV and
  V; `ItemData.Temper`); prices are final (raised 1.5 times in Realmstone and cores on 2026-12-04; the
  Rust client's `bsk_data::realm` repeats them), `PriceScale` doesn't touch them. Rank III awakens the
  form (`AwakenedAt`). A Realmforged weapon's shots take `WeaponDamagePercents` (temper, then the
  Realm Bond in the realm and Realm 2) through `ImprintShot.Realm`; a tempered ability
  `AbilityPercent` and `MpCost`; every form's power `Power` with the Bond. The powers hook into
  each class's ability file (`Player.Flow.cs`, `Player.Forcefield.cs`, `Player.Judgement.cs`,
  `Player.Ward.cs`, `Player.TidePearls.cs`, `Player.Turrets.cs`, `Player.Ballad.cs`,
  `Player.Projectiles.cs`, `Player.UseItem*.cs`, `Forcefield.cs`, `Turret.cs`), and their looks
  are relic looks 81-103 (`RealmLook`; `RealmShoot` shots use projectile 1). The Chronicle
  (`ItemData.Chronicle`, `RealmChronicle`) counts event bosses, gods and realm closes, with
  `Milestones` as titles. Quests `w_realmstone`, `w_temper`, `m_signature` (events
  `realmMaterial`, `temper`, `realmforge`), achievements `empowered` (event `empoweredKill`,
  fired by `Realmforge.Materials`), `realmstores`, `realmforged`, `tempered` (max rank), Realm Pass XP `realmEvent` 20 a realm event's boss,
  weekly stats `eventCredits`, `realmforged`, `tempered` (admin dashboard). `RealmLinesTests`
  checks the data, drops, prices and item data; the Rust client's `bsk_data::realm` repeats the
  sums for its shots and tooltips. World server, client and account server ship together; an
  older client can't use the Realmforge and doesn't draw the new items. Redis: the forge storage
  array grows (old ones read as zeros), item data gains `Form`, `Temper`, `Forger`, `Chronicle`
  (left out when unset). A tempered ability's summons and turrets hit harder by its
  `AbilityPercent` too (`Entity.AllyDamagePercent`, set as they're made, through `AllyDamage`
  in the ally behaviours and the turret's `DamageMult`). Who helped with a realm's events is
  kept in its snapshot (`Helped`), so a rolling deploy's hand-over keeps the close's caches.
- **Empowered realm events** (2026-12-03; `core/worlds/RealmManager.Empowered.cs`,
  `core/resurrection/EmpoweredRealmPhases.cs`, `tools/realm_empowered.py`): a realm event's
  counted part (its heart, `EventParts`' first) arrives Empowered at
  `RealmLines.EmpoweredChance` (5%, half a percent more per player past 6, at most 12%), or when
  asked (`ComeEmpowered`, 15 s: `/realmevent <word> [here] empowered`, `/realm2 next <land>
  empowered`, a snapshot's `RealmSnapshotEvent.Empowered`). Only the 18 lines' events
  (`EmpoweredLines`, event to its line), not the Lucky gods. The realm event itself is Empowered,
  not a generated copy, so ids and behaviours stay: `Empowered` gained `EmpoweredRole`. The heart
  (`Heart`) takes the souls, the shared phases and a signature phase of its own below half
  (`EmpoweredRealmPhases.For`, one per heart), all following the share of the whole event's
  health (`EventShare`, never rising), and its souls go free when it dies or the event ends
  (`Empowered.SoulsFree`). Its other monsters within 30 tiles (`Part`: towers, the other statue,
  guardian bees, satellites) only glow, swell, fight faster and hit harder. Neither takes
  `EmpoweredHealth`: the realm's own scaling stays, its `BaseHealth` raised by
  `EmpoweredHealth.ScaleFor`. Each heart carries its shots in its own XML all the time (enemy
  shots name no object, so they can't come from another): projectiles 90-93 (the souls', damage
  0.9 of its middling shot) and 100-101 (its signature shots), written into the prod XMLs and the
  client's copies between marks by `tools/realm_empowered.py`, Realm 2's four by
  `tools/build_realm2.py` through `realm_empowered.shots`. Kills give double cores
  (`EmpoweredCores`, `Realmforge.Materials` through `EmpoweredKill`: an Empowered monster, or its
  line's bosses near an event running or over for a minute, such as the Pentaract's tower
  corpses) and three times the Realmforged chance (`EmpoweredForged`, `Loots`), on top of every
  Empowered monster's loot boost. Announced in chat and by a banner (`ArenaRoundMessage` kind 4
  `EmpoweredEvent`, its title and a monster of it; an older client shows it as a wave banner);
  its event-list entries are kind 3 (`EntryEmpowered`, pink in the Rust client). The client
  draws souls round any enemy glowing the Empowered colours (`particles::EMPOWERED_GLOWS`). World
  server and client ship together; nothing in Redis beyond the snapshot's new flag.
- **The Bard's Ballad** (2026-12-03; `Player.Ballad.cs`, `tools/draw_bard.py`, the Rust client's
  `particles/ballad.rs`): every lute (`slotType` 28) casts `Ballad` (`duration`, `range`,
  `radius`, `pulseDamage`, `noteDamage`, `maxDistance`, `harmony`, `impactDamage`, `amount`,
  `condDuration`): a song with a beat every `BeatMs` (750), each Inspiring the party within
  `range` and pulsing `pulseDamage` within `radius`. Using the lute again during its song is a
  note (`PlayNote`, ahead of the MP check in `Player.UseItem.cs`; `NoteMp` 10), judged on the
  nearest beat from `C2STime(clientTime) - RoundTrip` (`PerfectMs` 90, `GoodMs` 170): in time, a
  sound wave, a step of the Crescendo (up to `CrescendoMax` 4) and Harmony (`harmony` Att and Dex
  a step, 2.5 s, noStack); a miss a step down. Inspired's `SpeedMult` is `InspiredSpeed` 125 +
  `ResonanceStep` 5 a step (`Player.Effects.cs`); the Rust client reads it off stat 142
  (`combat.rs` `inspired_speed`). In time at the top, the Finale: a blast, heal, Berserk, full
  reach held `LingerMs` or more; then the song ends. Stat 233 (`Song`), relic looks 77-80. The
  tiered lutes lost their aura and self boosts (the T7/T8 Dex boost under "Tiered ability
  balance" is gone) and cost 55-95 MP on a 0.5 s cooldown; the untiered ones gained a T7-like
  Ballad; Vaelith's Final Aria is a Ballad whose Finale runs its verses (`FinalAria`). The Bard
  is redrawn (players.png block 32, the sheet from 768 to 792 rows; `drPlayers` 32 in both
  `Players` XML), the lutes' icons are `BardLutes16x16.png`, and the Armoire sells five skins
  (0xE280-0xE284, `BardSkins.xml`, sheets `BardSkins8x8`/`16x16` with dye masks, looks in
  `auras.rs`). `BardTests` checks the lutes, the judging, the Crescendo and the stat. World
  server and client ship together; an older client can't play notes. Redis: nothing.
  The song is heard (2026-12-09; the Rust client's `lute.rs`): harp, glockenspiel and percussion
  recordings from VSCO 2: Community Edition (CC0), trimmed by `tools/lute_samples.py` into
  `client-rs/app/sounds/lute/`, built into the client and pitched to the song there;
  the beat under our own Bard, notes heard as pressed, fuller with each Perfect note in a row.
- **The newer Godlands gods** (2026-12-03; `logic/db/BehaviorDb.Godlands.cs`, drawn and written by
  `tools/build_realm2.py` with the realm events' monsters: `tools/realm2/drawn/gods.py`, flag `o` for the
  group Gods, `OWN_SOUNDS`): five gods from the old myths in RealmManager's Mountains table, at
  5.5% each beside the older gods' 6.5%, each spawning alone. Loki (id `Trickster Loki`, as
  `Loki` is a player skin) picks a random trick every few seconds, one of them a backfire that
  stuns him; his `Loki Illusion`s are `ThiefBlink` decoys. Chronos sweeps two turning streams and
  tolls (a `Starfall` round himself, then a ring). Raijin's lightning is a `Starfall` on players
  with `lightning: true`. Apollo brings `Huntress Artemis` once (a real spawn: loot and
  experience) and each turns wrathful when the other is gone (`EntityNotExistsTransition`).
  Fenrir uses `LeapStrike` and keeps up to three `Fenrir Pup`s (no loot; they vanish when he
  does). The same day the Godlands' drops were evened out in `BehaviorDb.Mountain.cs`: each god's
  potion chance follows its health (half of what it was then since 2.7.10: 2% at 1,000, 3% at 2,000,
  5-7.5% for the new gods, 7.5% for the Headless Horseman's Wisdom), the potions spread across the six stats, and every pet generator
  inside the god's damage threshold. `LootTemplates.MountainDrop` is unchanged (Realm 2 and the
  Hive share it). `GodlandsTests` checks the table adds up to 1 and that every god has a
  behaviour. Client and world server ship together; nothing in Redis.
- **The Summoner's skins** (2026-12-03; `tools/draw_summoner_skins.py`): the Armoire sells the
  Summoner two skins, types 0xE270-0xE271 in `SummonerSkins.xml` (both copies): the 8 by 8 Ashen
  Acolyte at `<Cost>0</Cost>` and the 16 by 16 Pactbinder at 800 (`<Size>65</Size>`), with dye
  masks; sheets `SummonerSkins8x8.png` / `SummonerSkins16x16.png` and their masks, registered in
  `tools/gen_rs_manifest.py` ("summonerSkins8", "summonerSkins16"). The Summoner's own sprite is
  unchanged. Their effects are `<SkinLook>` `ashen` and `pactbinder` in the Rust client's
  `auras.rs`. A free skin: the Armoire (`npc.rs`) and the class page (`screens.rs`,
  `Target::FreeSkin`) show "Free" and take it at a click with no question; the account server and
  `ReskinHandler` already sold a 0-gold skin, and `Database.PurchaseSkin` now skips the gold and
  the analytics for one ("Skin unlocked." in chat). Client and world server ship together (an
  older client asks "Buy ... for 0 gold?" first and works); nothing in Redis.
- **Player cards, the Scrying Glass's zoom and pets** (2026-12-02; Rust client `hud.rs`
  `draw_player_card`, `pet_of`, `pet_stone`, `draw_pet_slot`; `glass.rs`; world server
  `StatsManager`, `Player.ExportOther`): a player's card shows their character as they look
  (`draw_character`, skin and dyes, `fit_char` keeping 16-pixel skins the size of 8-pixel ones)
  left of the name, and their pet (the object whose `PetOwner` is them) in a fifth slot whose
  tooltip is its stone's (the item whose `PermaPet` names it; looked up once per pet type). On a
  card kept open, hovering a stat chip shows its whole value ("55 DEX", the new line
  "{value} {stat}"). The world server now sends everyone the six stats' whole values (Attack to
  Wisdom; the boosts stay the player's own) and their changes (`StatsManager`'s stat values were
  self-only but for health and magic); an older client ignores them, and a new client on an older
  server shows no value. The Scrying Glass's big view zooms between 7 and 22 tiles tall (15 at
  first; − and + over the picture's top right, the wheel over the picture; kept across
  reconnects), shows the watched player's skin by their name and their pet after their gear.
  World server and client ship together; nothing in Redis.
- **/pause and /afk tightened** (2026-12-02; `DoomedPause` in `DoomedEconomyCommands.cs`,
  `Mysterious One Apparition` in `tools/build_black_between.py` and `BehaviorDb.BlackBetween.cs`):
  both are refused with an enemy within 10 tiles (`DoomedPause.RADIUS`; was 6 for /pause and 8
  for /afk), except in the Nexus, where nothing hurts (the garden's XP Ducks are enemies and
  would block the spawn). In the Black Between they are never allowed: the Mysterious One Apparition (the
  father's look, not an enemy, invulnerable, gone after 3.5 s) appears beside the player, who is
  paralysed for 2 s, and he says "<name> attempted to take privileges in my realm that he did not
  have" in the world's chat. A second try while he stands there paralyses again without another
  apparition. World server and client (the new object in both `BlackBetweenObjects.xml`) ship
  together; an older client draws nothing where he stands but still shows his line.
- **Auction bids announced, who's bidding, an auctions filter** (2026-12-02; `Marketplace.AnnounceBid`, `tools/discord/dodmg.py`):
  each bid on an auction, not a hidden admin's, gets a Marketplace chat line on every world server
  and a `market.feed` entry (`kind` "bid", the bidder as `buyer`), which the bot posts to
  #marketplace. Offers on fixed-price listings stay private. World server and Discord bot. The
  Rust client's Browse tab gains a sale filter (`market.rs` `Sale`: Fixed price or Auctions
  chips at the search row's right, only where the server has auctions). Who's bidding: the bid
  script also pushes each auction bid onto `market.bids.<listing>` (`{b, a, t}`, the last 50, 14
  days after the last bid); `MarketDeal` action 9 asks for them and `MARKET_BIDS` (180) answers.
  Clicking an auction's row in the Rust client opens a panel with them (bids from before 2.7.1
  weren't kept: it names the top bidder instead). World server and client ship together.
- **The Unforgotten Scepter and the Royal Guard** (2026-12-02; `Player.RoyalGuard.cs`,
  `Player.Decree.cs`, `AllyTargets.cs`, `BehaviorDb.DoomedAllies.cs`, `BehaviorDb.Shatters.cs`):
  the Elder Forgotten King's white bag for the King (0x58C4 in both `CustomItems.xml`, 0.4% in his
  Elder loot, icon cell 9 of `KingScepters16x16.png` from `tools/draw_king.py`). A Royal Decree
  (520 within 4, 7 s, 16 MP, 100 MP, `color="0xE04040"`) with `guard="20"`
  (`ActivateEffect.GuardMs`): each cast calls `Royal Guard Tom` (0x7c15) and `Royal Guard Jerry`
  (0x7c16, both `CustomObjects.xml`, the Royal Guardians' sprite at 120 and 75) as allies of the
  King if they aren't there, and keeps both until `guard` seconds after the last cast
  (`DismissLater` checks again when that time is up). As the seal lands, Tom leaps onto it if
  within `TomLeapReach` (14) and slams (`TomSlamDamage` 420 within `TomSlamRadius` 2.5, Armor
  Broken 3 s). Both go for the Condemned first (`AllyCharge`/`AllyShoot` `condemnedFirst`); Tom
  charges (rings of stone, bursts of fire), Jerry orbits the King (`AllyOrbit`). Looks reuse
  relic looks 25 (Pillar) and 24 (the Forgotten mist) as they rise and go, and 20 (Earthshaker)
  for the slam: no client code. World server and client.
- **The Vaelith, a class for everyone** (2026-12-02; `Player.Judgement.cs`, `tools/draw_vaelith.py`,
  the Rust client's `particles/judgement.rs`): the Vaelith (0x5719) is no longer `<AdminOnly/>`.
  Slots: sword (1), wings (136, new), leather (6), ring (9); she starts with the Fledgling Wings.
  The wings (0x58BB–0x58C3, T0–T8, in `CustomItems.xml` between the "the Vaelith's wings"
  comments; slot 136 is in `MobDrops.AbilityT`) cast `Judgement` (`duration`, `invuln`,
  `guardPercent`, `reflectPercent`, `blades`, `impactDamage`, `radius`, `lanceDamage`,
  `maxDistance`) on a 5 s `<Cooldown>` the server holds them to (`Player.UseItem.cs`, as the
  forcefields): the wings fold for `duration`, Invulnerable for the first `invuln`, then every hit
  taking `guardPercent` less (`WingsGuard`, after Frontline, from `Player.Projectiles.cs`,
  `Player.cs` `Damage` and `Player.Ground.cs`). Every blow (a shot or a touch, not the ground,
  hurt or not) is caught (`WingsCatch`: its damage before defense and who dealt it; `ReturnMax`
  12, the hardest kept); then a burst, `blades` lances fanned towards the cast's aim, and each
  blow caught thrown back as a lance at its dealer for `reflectPercent` of its damage (at most
  `ReturnCap` 4 x `lanceDamage`; 2026-12-03, replacing a lance per blow up to three and the
  recast that opened them early). Stat 232 (`Wings`: lances + 16 x tier + 256 x percent) shows the folded wings to everyone,
  and the client takes the same share off the damage it shows (`game.rs`); Relic looks 74–76 are
  the folding, the opening and the lances. The Vaelith's sprite is redrawn (players.png block 31,
  the sheet grows from 744 to 768 rows) and the Armoire sells five skins (0xE260–0xE264,
  `VaelithSkins.xml`, sheets `VaelithSkins8x8`/`16x16` with dye masks, auras in `auras.rs`). Being
  a sword class she has Frontline. World server and client ship together; an older client
  ignores the stat and the looks. Redis: nothing.
- **Realm announcements during disconnects:** realm chat skips a player whose connection has
  already cleared its player reference while the world thread is processing cleanup. World server.
  Crucible's `Bubble` and `Undertow` projectiles now have unique IDs, so they no longer shadow
  existing game objects. World server and client; regenerated both `CrucibleObjects.xml` files.
- **Time played** (`source/WorldServer/logic/FameCounter.cs`): time spent in the Nexus no longer
  counts toward a character's Played record. World server only; existing playtime is kept.
- **Guild ranks at a glance** (Rust client): the player card shows the guild-rank badge next to
  their guild name, using the five existing rank icons. Client only; no server or protocol change.
- **Admin dashboard and weekly pulse** (`website/admin.html`, `source/App/Controllers/StatsController.cs`,
  `source/Shared/database/leaderboard/DbWeeklyStats.cs`, Rust Herald): the private admin dashboard
  shows weekly unique players and daily player, dungeon-clear and monster-kill trends; both weekly
  reports include fame earned and spent, pet growth and level-ups, and food fed (food XP and fame).
  The Herald also counts characters created and reaching level 20, and ranks the most-cleared
  dungeons and most-hunted monsters. The dashboard also breaks down Gold spent by item and skin,
  both server-wide and for an individual account; purchases are tracked from deployment forward.
  Player lookup shows the registration country and most recent game sign-in country, derived
  locally from their IP addresses using MaxMind's GeoLite2 Country database. To enable it, install
  `GeoLite2-Country.mmdb` at `/opt/bsk/GeoLite2-Country.mmdb` on both VPSes and keep it updated
  under MaxMind's GeoLite2 terms; the database is not stored in git or bundled with deploys. IPs
  are not sent to an external lookup service. Install the database before deploying this change:
  older accounts have no stored registration IP to backfill, and registrations made without the
  database keep an Unknown registration country. Existing accounts' last-sign-in country fills in
  on their next game sign-in. Without the database, countries show as Unknown.
  These counters collect forward-only;
  weekly Redis keys expire after 35 days. The account
  server, world server, website, browser gateway and Rust client ship together; nobody is disconnected.
- **Marketplace offers, auctions, buy orders and prices** (2026-12-02; `MarketStore.Deals.cs`,
  `Marketplace.Deals.cs`, `MarketHandlers.cs`, Rust client `market.rs`): offers below a fixed price
  (held, accepted or declined by the seller, withdrawn; `noOffers` listings refuse them), auctions
  (`auction`, `buyout`, `topBid`...; 5% bid steps, a bid in the last 5 minutes pushes the end out,
  the sweeper settles the top bid), buy orders (`market.order`, paid up front, filled from
  inventories into the buyer's box, refunded at the end) and price history (`market.sales.<type>`,
  `market.prices`; unsold expiries kept at their asking price, outside the averages; seeded once
  from the sellers' histories). New messages `MARKET_DEAL` (178) and `MARKET_PRICES` (179), only
  after the client said `deals` in `MarketBrowse`; older clients aren't sent auctions. The feed
  gains `auction`, `wanted` and `won` entries for #marketplace. World server, client and the
  Discord bot.
- **Hard Mode characters sell on the Marketplace** (2026-12-28, 2.7.10; `Marketplace.HardModeTaxPercent`):
  they list, auction and fill buy orders, from the inventory or what they sealed in their own Hard
  Mode chests, and still can't buy, bid, offer or post orders. The tax is 50% in fame and gold, kept
  on the listing (`DbMarketData.Tax`), so it holds whichever character is played when it sells;
  `HardChar` is who listed it. Unsold or taken back, the box entry keeps `hardChar`, and only that
  character collects it while it lives (`HardModeRules.MarketHolds`): otherwise listing and taking
  back would hand its items to the account's others for nothing. `MarketListings` ends with the tax on
  each of our own listings.
- **Marketplace tax totals** (2026-11-30; `MarketStore`, `MarketListings`, Rust client `market.rs`): each
  completed sale atomically adds the withheld tax to persistent fame or gold totals. The Browse
  tab shows both totals, counted from when tracking was introduced; earlier sales aren't included.
  The extra packet fields are sent only to clients that request tax-total support, preserving older
  gold-aware clients.
  World server and client.
- **The Frozen Court's bosses, now larger** (2026-11-30; `tools/ice_tomb/art.py`,
  `tools/ice_tomb/pixels.py`, `tools/build_ice_tomb.py`, both copies of `IceTombObjects.xml`):
  Kaldrun's crown and shield, Ysolde's aurora ribbons, and Hrimgar's twin axes distinguish them;
  the bosses are 30% larger, and the keepers, tomb creatures and hostile shots are larger too.
  Attack patterns, damage and loot are unchanged. World server and client.
- **Cooldowns over abilities and passive gear** (2026-11-30; `Player.ItemEffects.cs`, `Player.cs`,
  `StatDataType.cs`, Rust `proto`, `world` and `hud.rs`): the world server sends the remaining
  cooldown for each equipment slot to its owner; the Rust client counts it down over the gear,
  alongside the ability's own cooldown, with a timer and circular progress ring. Client and world
  server.
- **Ascendant halos shield more, over a shorter reach** (both copies of `DoomedRealms.xml`,
  `CustomItems.xml` and `Resurrection.xml`): each forcefield reduces 50% more damage, rounded to
  the nearest whole percentage, and each field's range is 0.5 tiles shorter. The Halo of the
  Archangel reduces damage by 15% (was 10%), and the Ghost Bride's halo by 18% (was 12%). World
  server and client.
- **The Frozen Court's floors slower and easier to see** (2026-11-28; `BehaviorDb.IceTomb.cs`
  `Court Heart`, `tools/ice_tomb/art.py`, `tools/build_ice_tomb.py`): the moving floors travel
  about 30% slower. Rings (`FloorWave`) 5 to 3.5 squares a second (Calving's 4.5 to 3.2), arms
  (`SweepingArms`) 15 to 10.5 degrees a second (Calving's 14 to 10), the `TideSweep` 3.5 to 2.5
  (its turn 16 s, was 14), `ClosingWalls` 1.4 to 1.0, `SafeIsland`'s drift 1.0 to 0.7 and a
  vein (`LavaVeins`) a square every 100 ms (70); each repeating pattern comes round that much
  later (`everyMs`), so its spacing stays. Avalanche, Blizzard and Permafrost are recoloured
  (violet, cobalt, teal; minimap colours too). World server and client.
- **Health and Magic Potions picked up from bags** (2026-11-28; `Player.AutoPickup.cs`, called
  from `Player.Tick`): within a tile of a loot bag the player may open (`CanTakeFrom`), its Health
  and Magic Potions move onto the potion stacks up to `MaxStackablePotions`; plain loot bags only
  (not vault, gift, special, guild or Nexus chests), not in the Marketplace, while trading or dead.
- **The Elder Ice Cave and Esben's Necromantic revival; the Scroll of the Unwilling; Snow Bats
  fixed** (2026-11-28; `BehaviorDb.IceCave.cs` as one builder `IceCaveBehaviours(db, elder)`,
  `tools/make_elder.py` `DUNGEONS` (`ElderIceCave`, `ElderInnerSanctum`), `worlds/Doomed/Elder Ice
  Cave.jm` and `Elder The Inner Sanctum.jm`, `DoomedRealmsWorlds.xml`, both `CustomObjects.xml`
  (0x7c10-0x7c14), `MerchantLists.ElderKeyPrices`, `community.json`, `tools/build_resurrection.py`
  (`BOSSES`, `SIGNATURE_SHOTS`, `LATE_UTS`, `ALSO_ELDER`, `ITEM_ART`), both `Resurrection.xml`,
  `resurrection.json`, `Resurrection8x8.png` cell 37, `EmpoweredSignatures.Esben`,
  `Player.Unwilling.cs`, `Enemy.Death`, `BehaviorDb.DoomedAllies.cs`, the Rust client's
  `particles/relic.rs` looks 72-73, `tools/build_wiki.py`, `tools/wiki_data.py`
  `drops_index`, `Tests/ElderDungeonsTests.cs`): the regular Esben drops `Elder Ice Cave Portal`
  at 50%; `Elder Ice Cave Key` (30 gold) drops from the Elder Esben (1%). Both worlds are built
  from the regular maps (Elder copies of every monster, the spawner, the boss manager and the
  purifier generator; braziers in the sanctum only), and the Elder spawner opens `Elder Inner
  Sanctum Portal`. Elder-only phases (`Elder(...)`: null children in the regular fight):
  **Frostfall** while the crosses stand (`Starfall` on players, 120, Slowed 1.5 s, every 2.6 s,
  2.2 s in the second round), **Unbound Rend** in his 12 s vulnerable window (icicle fans, a
  turning ring of Ice Bursts, a boomerang), and **the Cornus Unbound** at 10% instead of `die`
  (2.5 s Invulnerable in mist back to his spawn, then 16 s Armored: counter-turning Ice Burst
  arms, rings of 16 piercing bolts, Frostfall, up to two shielded kings; killable, else the
  regular `die`). The fight's states are under a `fight` parent so the 10% transition doesn't
  restart the multi-state end. Raised (`Empowered Elder ic Esben the Unwilling`, 29 bosses leave
  remains now) the crosses' generator has decayed, so `idle` goes to the **Risen** cycle
  (`risen1`-`risen3`: Rend 9 s, Armored icicle crosses and Frostfall 7 s, rings 6 s); his
  signature phases are **Frozen Crosses** (70%: four arms of slowing blasts landing outward, each
  throwing icicles across its arm, twice) and **Whiteout** (40%: shielded 2.5 s, three slow
  spiralling arms of frost orbs, ice twice on every player); signature shots Grey Boomerang and
  Ice Burst. Only the three new objects, the new boss and cell 37 were taken from a
  `build_resurrection.py` run (a full run still rewrites older hand-tuned items); new Empowered
  items go in `LATE_UTS` so older items keep their cells. **Scroll of the Unwilling** (0x8C68,
  slot 128, the Summoner's): built on the Scroll of the Mad God at 1.2 (+9 Wis, +5 Vit, +72 HP, +92
  MP, MP 110), its sprite hand-drawn (`ITEM_ART`); summons `Unwilling Shade Summon` (Esben's
  sprite, 132 s, five-icicle fan of 100 every 0.9 s and a 250 boomerang every 2.4 s, about 660 a
  second against no defense; the Mad God scroll's Oryx is 475). Its power `Unwilling`
  (`Player.Unwilling.cs`, from `Enemy.Death` for every player in the world): an enemy dying
  within 4 tiles of one of its Summoner's summons rises as an `Unwilling Thrall` (an ally, 140
  slashes every 0.6 s) for 8 s, then shatters for 250 past defense within 2.5 tiles, Slowed 2 s;
  3 at a time (a fourth shatters the oldest), one every 0.5 s. Drops: Elder Esben 0.5%, Empowered
  3%. **Snow Bats** fired six stationary 5 s spinners every 25 ms (`Speed 0`): now a turning ring of
  six every 1.6 s and an aimed one every 0.9 s, the spinner 60 damage, speed 45, 1.4 s, Slowed 1 s
  (`EmbeddedData_iceCaveObjectsCXML.xml` and the client's `iceCaveObjects.xml`), and they follow
  players. The wiki's drop index keeps a monster's better chance when it rolls an item twice (an
  Empowered boss's own drops, then its second roll), so Empowered items show their 3%. World
  server and client (XML, sprites, looks) deploy together; Redis unchanged.
- **The Void Entities' health** (2026-11-27; `EmbeddedData_lostHallsObjectsCXML.xml`, both `ElderObjects.xml` and `Resurrection.xml`, `BehaviorDb.Void.cs`, `Empowered.cs` `Tunings`): the Void Entity 250,000 health, the Elder 400,000 (the Empowered 550,000 from it), each `ScaleHP2(10)` (5% in the Elder Void, `GroupScaling`); the Empowered Void Entity's shots at 0.9 times the default tuning (1.17, 1.305 enraged). World server and client.
- **The Platinum Sword reworked as Rimebrand** (2026-11-27; `custom/DoomedRealms.xml`, both copies;
  shown as Rimebrand through `<DisplayId>`, its id `Platinum Sword` kept for loot, prices and listings;
  `BehaviorDb.IceTomb.cs`, `DoomedMonsters.cs`): the Ice Tomb's sword now, in `IceTombTreasure()`
  at the bows' and wands' 0.25%, and no longer dropped by Oryx 4 (50%) or the Christmas Oryx (10%).
  A volley of three (`<VolleyProjectiles>1,0,1</VolleyProjectiles>`, `<ArcGap>14</ArcGap>`, rate
  100%): a cleaving silver slash (`Oryx Champion Slash`, pale trail), 180-220 `<MultiHit/>`, range 7, flanked by two Iceblast shards,
  35-50 with `Slowed` 1.5 s, speed 120, range 6. Point-blank on one target about 285 a second
  (between the T14's 278 and the T15's 346), the slash alone 200 at range (a T9's, for twice a
  sword's reach); was 170-190 at 150% and range 8, 270 a second. Its type code is kept; its icon,
  once a gold sword (`drLofiObj4` 0xaa), is the tomb's own now: platinum with a teal guard, drawn
  in `tools/ice_tomb/art.py` (`PLATINUM_SWORD`) onto `IceTomb8x8.png` at 0x00 by
  `tools/build_ice_tomb.py`, which stops if the cell moves (`PLATINUM_SWORD_CELL`).
- **The Ice Tomb harder, taller, busier and guided** (2026-11-27; `Dungeons.xml`, `tools/build_ice_tomb.py`,
  `tools/ice_tomb/art.py`, `custom/IceTomb*.xml`, `BehaviorDb.IceTomb.cs`, `IceTomb.cs`
  `SealedDoor`, `CrucibleRules` cues 44-46 and the client's `crucible.rs`, the Rust client's
  `draw_wall` and `ObjectDesc.wall_base`): the tomb's `<VisibilityType>` is 0 (everything in
  sight radius, `MinSightRadius` 22): with line of sight (1) walls behind walls were sent late and
  the floor beside them hung the sky's cliffs (`islands::ICE`) until they came. Its corridors are
  5 wide (`corridor="5"`, 3 before: with tall walls the narrow ones read as canyons of stacked
  walls), and each room has a second band of monsters (`PATROLS`, 79 to 131 in the source map).
  Its three walls are `<WallHeight>2</WallHeight>` (3 stacked badly) with a `<WallBase>`
  texture under the frosted brow (cells after
  the Platinum Sword's on `IceTomb8x8.png`); the Rust client draws a tall wall's sides top-down,
  skips a side against a wall as tall, and draws it at `TALL_WALL_SEEN_THROUGH` (38%) while it
  stands over the player on the screen (`tall_wall_cover`), any world's tall walls but stacked
  floors'. Quests: the seals are `<Quest/>` like their keepers, and with all three broken the
  Sealed Door puts a `Court Gate` (invulnerable, the unused `rime_gate` art) there, removed as the
  Court rises; `Player.FindQuest` skips a dead quest monster, which stayed the quest until it left
  the world (a broken seal kept the arrow). Keepers' last phases: the Rime Colossus `Calving` (25%: Armored, two Glacier
  Golems), the Aurora Matron `Eclipse` (25%: Invulnerable while her four wisps live, 20 s at most,
  then `Deep Night`), the Frostfang Alpha `Blood Moon` (30%: a howl for four hounds and three
  pounces). The Court Heart's rotation adds Calving Glacier (Kaldrun: `FloorLayers` of turning
  avalanche arms and waves), Frozen Hours (Ysolde: a six-hour `SectorChime` of Aurora Light) and
  Wolf Moon (Hrimgar: three Frostfang Hounds and `LavaVeins` of Frost Fissure); calms 4.5 s (5.5).
  The Court drops two white bags at 0.3% each (`IceTombTreasure`, both `CustomItems.xml`, icons
  on `IceTomb16x16.png` at `EDICT_CELL`/`RIMEJAW_CELL`): the King's **Edict of the Frozen Court**
  (0x58B9: a Royal Decree with `spread="3.5"`, `Player.SpreadDecree`: a Condemned enemy that falls
  Condemns the enemies round it for the rest of the decree, and `condEffect="Slowed"
  condDuration="2"` on all it Condemns; 560 within 4, 7 s, 16 MP, 100 MP) and the Sharklord's
  **Rimejaw** (0x58BA: a Deep Maw with `frostbite="1200"`, Paralyzed for the Bloodied bitten or
  all from a Megalodon, `Player.Frozen`, and Slowed 2 s on all; 360 / 620 within 3.25, 55 HP).
  An untiered scepter or spell takes the top tier's look and its Activate's `color`. World server
  and client together (the cues, walls and items' icons are the client's).
- **The Elder dungeons and the Necromantic bosses redrawn** (2026-12-25; `tools/elder/`): the bosses, living and
  raised, and their fights' states from their own 16x16 pictures (`looks.py`: `RAISABLE` and `OTHERS` name
  each one's painter, `FALLEN` one for remains that need their own, `STEADY` those that don't turn to their shots, `QUICK` those whose arm is out as the shot leaves, `originals.json` its pictures; `drawn/lift.py` makes a pose twice as fine and lights
  it, `drawn/bosses.py` adds its eyes, fire and a small flash as it strikes: never paint the attack
  itself, since the picture only faces right or left and shows after the shot; all-new 80x80 drawings were turned down as too far
  from the bosses players know), a shot for each stock shot of each dungeon (`shots.py`,
  `drawn/shots.py` `THEMES`, `raised()` for the Necromantic one, `custom/ElderShots.xml`: 32x32 in a 48x48 cell,
  with the wake `drawn/charge.py` draws round it), and their floors and walls at 16x16 a square (`tiles.py`;
  `drawn/floors.py` `FLOORS`: pictures up to eight squares wide on `ground.py`'s toolkit; `drawn/walls.py`
  `WALLS`: looks, frames and the time each is up). They're kept quiet on purpose (a louder version was turned
  down): `REACH` and `SPREAD` in `charge.py`, `CALM` in `ground.py`, `SOFT` in `walls.py`. Each script draws its sheet and points
  the XML at it; `make_elder.py` and `build_resurrection.py` run them last. A new Elder monster goes in
  `dungeons.json`, and a stock shot its dungeon doesn't have yet in `THEMES` (the build stops and says so).
  The smaller monsters, traps and scenery are `monsters.py`'s, made the same way from their own 8x8 and 16x16
  pictures (`originals_small.json`): `drawn/small.py` `WHAT` gives each its move, when it has only one picture
  (`MOVES`), and its steps (eyes, glow, fire, motes, and where its strike flashes: `tip`, `mouth`, `feet` or a `nova` round it); one not named there takes the steps of the one
  whose picture it wears, and one with neither stops it. A new Elder monster needs an entry in both, or it
  keeps the stock picture.
  `<Detail>` on an object says how many times finer its picture is than its `Size` counts on, so a boss whose
  behaviour or shots use its `Size` keeps it (`object.rs`, `view.rs`).
- **Realm 2's monsters redrawn** (2026-12-24; `tools/realm2/drawn/`, `tools/build_realm2.py`,
  `custom/Realm2Objects.xml`): all 167, the small ones and helpers at 48x48 (`realm2Chars48x48`), the
  bosses and gods at 80x80 (`realm2Chars80x80`), each a function of its pose: `lands1.py` to
  `lands3.py`, `camps.py`, `gods.py`, `events.py`, and the lands', camps' and newest events' bosses in
  `bosses1.py` to `bosses5.py`, on the body parts of `kit.py`. The waystones stay 32x32
  (`waystone.py`, `big.py`). The pets and allies that borrow a picture are pointed at it by the
  builder's `LOOKALIKES`, with a `Size` of their own there. Running the builder also rewrites the
  models and `types.json` with LF endings: check `git diff --ignore-cr-at-eol` before staging those.
- **Realm 2's shots, scenery, floors and walls redrawn** (2026-12-25; the same builder,
  `tools/realm2/drawn/`): shots at 32x32 (`shots.py`, `shots2.py`, sheet `realm2Shots32x32`), scenery at
  48x48 (`props.py`, `props2.py`, `realm2Scenery48x48`), floors and walls at 16x16 (`floors.py`,
  `realm2Env16x16`). A shot with no `<Size>` is drawn at its shooter's `Size`, so the builder gives every
  one its own (`shot_size`). `ground.rs` blends floors finer than 8x8 at the finest one's detail.
- **The Realm Pass's effects in soft light, Frostfall's skins remade** (2026-12-25; `auras.rs`,
  `petfx.rs`, `tools/pass_skins/frostfall.py`): what circles a player is drawn in two halves, the far one
  in `ground` (behind them), the near one in `air`. A 16x16 skin's head tops out about 0.8 of `t`
  above its feet, its eyes at 0.53.
- **The Ice Tomb redrawn** (2026-12-24; `tools/ice_tomb/court.py`, `dead.py`, `props.py`,
  `shots.py`, `tools/build_ice_tomb.py`, `custom/IceTomb*.xml`): the Court and the Seal Keepers at
  80x80, monsters, relics and scenery at 48x48, shots at 32x32 with three frames, all drawn with
  `tools/crucible/forge.py`; `art.py` keeps the 8x8 floors and walls and three item icons. A
  character's or a prop's `Size` goes down as its cells grow (80px at 53 stands as tall as 32px at
  130); a shot's doesn't depend on its cell. A quest
  monster's rare roll adds 25 to `Size` a step, at most a quarter of its own, so one on big cells looks better with a
  smaller `<RollSize>` (`ObjectDesc`, `Enemy.GradeGrowth`; the Crucible's champions have one too). The icons other XML names by cell (Platinum Sword,
  Edict, Rimejaw) come first on their sheets, so they never move. Realm 2 and the Ringborn use some
  of the shots and props by name. World server and client together.
- **The Ice Tomb remade** (2026-11-27; `tools/build_ice_tomb.py`, `tools/ice_tomb/`,
  `Dungeons/Ice Tomb.jm`, `custom/IceTomb*.xml`, `Dungeons.xml`, `BehaviorDb.IceTomb.cs`,
  `IceTomb.cs`, `IceCourt.cs`, `Tests/IceTombTests.cs`): a random layout of twenty shaped rooms
  (thin-ice lakes, chasms with freezing bridges, crypts with sarcophagi) and three seals behind
  keepers; the Sealed Door raises the Hall of Judgement's causeway and hall (`TombCourtPlan`) for
  the Frozen Court, three bosses fought at once with the Crucible's floors, caches and cue
  banners (cues 29-43, encounter "floor" 10 in `crucible.rs`). The old trio (Defender, Support,
  Attacker) only fights in the Arena now (`BehaviorDb.IceTombArena.cs`). The tomb hangs in a polar
  night (`<Background>10</Background>`, the client's `aurorasky.rs` and `islands::ICE`), its chasms
  open onto it, its passages wind and its rooms come mirrored (`<RandomLayout winding="1"
  mirror="1">`, `DungeonGenerator.AttachBent` and `Flip`; any random-layout world may use them;
  look at layouts with `tools/ice_tomb/draw_layout.py`), and its lake ice is slippery (`<SlideAmount>` with `<Slippery/>`, which the Rust
  client honours since 2026-11-27; other grounds' SlideAmount stays unused). Rebuild the map, XML and
  sheets with `python tools/build_ice_tomb.py` (`--preview` draws the map), then
  `python tools/gen_rs_manifest.py`.
- **The Hive after its maker's design** (2026-11-26; `tools/build_hive.py`, `Dungeons/The Hive.jm`,
  `Dungeons.xml`, `BehaviorDb.Hive.cs`, `Tests/RandomDungeonTests.cs`): the Hive follows its
  original player-made files (Suestwo's UGC1, github.com/Suestwo/UGC1). The map is 20 round rooms
  drawn from HiveGen.xml's numbers and joined anew each visit (`<RandomLayout>`, the Queen five
  rooms from the start); the behaviours are TheHive.xml's (the Queen's sting / rest / daze / rest
  cycle with honey bombs and thrown eggs, Fat Bees coming back angry, Mini Hives swarming,
  eggs cracking at a hit, larvae growing into bees). What hatches in the fight is the
  no-experience `TH Fat Bees 2` / `TH Red Fat Bees 2`, without loot; the Queen Bee Summoner, Bee
  Egg and Wine Cellar Incantation drops aren't used. Rebuild the map with
  `python tools/build_hive.py`.

- **Death replays** (2026-11-25; `WorldServer/core/replay/ReplayRecorder.cs`,
  `Shared/database/DeathReplays.cs`, `App/Controllers/FameController.cs` `/fame/replay`, the Rust
  client's `app/src/replay.rs` and `crates/net/src/replay.rs`): every player outside the Nexus is
  recorded as the Scrying Glass streams them (tiles, objects, ticks with their public stats and
  defense, the shots and effects they're sent, their own shots), with each hit the server accepted
  (source, damage before and after defense, health left, flags), in 5 s segments opening with a
  snapshot, about 20-25 s kept. A real death saves it gzipped to `replay.<account>.<char>` for 30
  days (for good in the all-time Legends). The death screen's Watch replay plays it; Download
  saves a `.bskreplay` file (the stored bytes), which plays again dropped on the window or with
  `--replay <file>`. Since the server hears of the player late, the client lines them up
  (`app/src/replay/sync.rs`, 2026-11-25): the player is shown along their recorded places a
  lead early (fitted per replay, 0-400 ms), each shot's hit when and where its shot meets them,
  and monsters' other shots fly through them.

- **Deaths saved and replay comments** (2026-11-28; `Player.Death.cs` `TryResurrect` and
  `RecordSave`, `ReplayRecorder.Finish(killer, saver)` and `LastHit`,
  `Shared/database/leaderboard/DbSavedDeaths.cs`, `Shared/database/ReplayComments.cs`,
  `FameController` `/fame/saved`, `/fame/feed`, `/fame/comments`, `/fame/comment` and
  `/fame/replay`'s `saved`; the client's `screens.rs` (Deaths Saved), `replay.rs` (gold ending,
  Comments tab) and `glass.rs` (Replays tab)): a killing blow taken wearing an amulet that
  resurrects or a ring with Guardian Angel keeps its replay, ending with a record of kind 3 (the
  would-be killer, the item's type and name) in place of the death (older clients pass it over).
  Each save takes a number from `deaths:saved:next` (the count shown), its replay goes to
  `replay.saved.<n>` for 30 days and its line to the capped list `deaths:saved` (30, JSON: who,
  what, where, the item, the last hit's damage and the health it met). Comments are named as the
  client names a replay (`d.<account>.<char>`, `s.<n>`), kept in `replay.comments.<name>` (the
  newest 50, 140 characters each, one per account every 5 s, not for guests or muted IPs), and
  expire with their replay (made permanent with an all-time legend's). `/fame/feed` is the
  Scrying Glass's Replays tab: the 20 latest of the recent deaths and saves together, each with
  whether its replay is kept and its comment count. In the game the replay viewer plays over the
  world (`App::replay_over_game`), taking the keys and mouse until Back.

- **The Hall of Judgement** (2026-11-25; `WorldServer/core/resurrection/TombCourtPlan.cs` (the
  layout, pure geometry) and `TombCourt.cs` (building it and the walk), called from
  `BossResurrection.RaiseAt`; `Empowered.Marching`; `WmapTile.ForgetObjectDef`; `Orbit`'s
  `alsoTarget` and the artifacts in `BehaviorDb.Tomb.cs`; `RandomLayoutDesc.Margin`, used by
  `DungeonGenerator.Render`, and the Elder Tomb's `<RandomLayout margin="56">`;
  `Tests/TombCourtTests.cs`): the first god of the Elder Tomb raised with a Necromantic Relic
  opens five squares of the boss room's wall and builds, over about 9 s, a causeway 5 wide (walled
  each side, braziers on its edges, straight runs with square turns, 35-45 squares) across the dark
  the margin keeps round the tomb, to a round hall (floor radius 19.5, a 2-thick wall, six 2x2
  pillars, twelve braziers, a sun in bands of the Elder lit grounds round its middle, and a still
  copy of the boss anchor there). Each raised god walks there Invulnerable with its phases paused
  (5 squares a second, never ahead of the floor), then fights, circling the middle with the others;
  their artifacts circle the Empowered god too. A tomb with no room for the hall (none in 40
  layouts) leaves the god where it rose. `iso_stack.py` makes Tester an admin on test stacks.
  World server only.

- **The Sharklord reworked** (2026-11-26; `WorldServer/core/objects/player/Player.Maw.cs`, the
  `DeepMaw` activate, `StatDataType.Frenzy` (227), hooks in `Player.Projectiles.cs` and
  `Enemy.Death`; the nine oceanic spells rewritten in place, both `CustomItems.xml` copies
  0x581c-0x5823 and Tidal Wave 0xD115 in both `DoomedRealms.xml` copies, ids kept and new names as
  `DisplayId`; the Rust client's `particles/maw.rs` (relic looks 70-71), the bonus in
  `crates/world` `combat.rs`, the skins' looks in `auras.rs`, the tooltip in `hud.rs`): an enemy
  under half its health is Bloodied to a Sharklord (`ObjectType` 0xD24E): their shots do 20% more
  to it (`BloodiedPercent`, after defense and Condemned, before Tribute). Frenzy (0-5) comes from
  every 4th weapon shot on a Bloodied enemy, every enemy they hurt that dies, and the Maw's bites
  (1 per enemy, at most 2); each stack is +4 Speed and +4 Dexterity (an `ActivateBoost` offset),
  fading one a second from 5 s after the last. The Maw: a fin from the Sharklord to the target
  (`maxDistance` 8, 24 tiles a second, 120-420 ms), `totalDamage` to enemies within 1 tile of its
  way; then `impactDamage` within `radius`, doubled on the Bloodied, `amount` healed for each
  bitten (at most 3). At full Frenzy it spends all on a Megalodon: 150% radius and bite, twice the
  healing, bitten enemies Bleed for half the bite over 3 s and are Slowed 2.5 s. T0-T8: fin
  90-390, bite 160-680, radius 2.5-3.5, heal 15-60, MP 50-95. The Sharklord is redrawn and the
  Armoire sells five skins (`tools/draw_sharklord.py`: the Sharklord's block (index 20) of
  `players.png`/`playersMask.png`, `SharklordSkins8x8.png`, `SharklordSkins16x16.png` and masks,
  `SharklordMaws16x16.png`, both `SharklordSkins.xml`, types 0xE250-0xE254): the Hammerhead, the
  Tiger Shark, the Lanternshark and the Whale Shark at 200 gold, the 16 by 16 Megalodon at 800.

- **The King reworked** (2026-11-26; `WorldServer/core/objects/player/Player.Decree.cs`, the
  `RoyalDecree` activate with `tributeMp`, `Enemy.Condemned`, `StatDataType.Tribute` (225); the
  nine scepters in both `CustomItems.xml` copies, 0x58B0-0x58B8, slot type 134; the Rust client's
  `particles/decree.rs` (relic looks 67-69), the bonus in `crates/world` `combat.rs`, the skins'
  looks in `auras.rs`, the tooltip in `hud.rs`): the King's tomes give way to scepters. The seal
  falls 260 ms after the cast where aimed (`maxDistance` 9), `impactDamage` within `radius`, and
  the enemies there are Condemned for `duration` (5% more damage from every hit,
  `CondemnedPercent`, stat 226 for the client; a crown over each). A Condemned enemy
  that dies while the King is alive and in its world gives a stack of Tribute to every player in
  its `DamageCounter` and to the King: +10 on each shot that damages an enemy, after defense, at
  most 10 stacks, fading one a second 10 s after the last; the King gets `tributeMp` for the first
  3 of each decree. T0-T8: radius 3-4.5, seal 160-680, 4-8 s, mana 8-18, MP 50-95. Existing Kings'
  tomes are moved to the inventory (`MoveMisfits`). The King is redrawn and the Armoire sells it
  five skins (`tools/draw_king.py`: the King's block (index 24) of `players.png`/`playersMask.png`,
  `KingSkins8x8.png`, `KingSkins16x16.png` and masks, `KingScepters16x16.png`, both
  `KingSkins.xml`, types 0xE240-0xE244): the Sun Pharaoh, the Frost Sovereign, the Usurper and the
  Hollow King at 200 gold, the 16 by 16 Eclipse King at 800.

- **The Monk reworked** (2026-11-26; `WorldServer/core/objects/player/Player.Flow.cs`, the
  `FlowStrike` activate, `StatDataType.Chi` (224); the nine fountains in both `CustomItems.xml`
  and `DoomedRealms.xml` copies; the Rust client's `chi.rs`, `particles/flow.rs` (relic look 66),
  the skins' looks in `auras.rs` and the tooltip in `hud.rs`): every third fist shot (a weapon of
  slot type 200) that strikes an enemy builds a Chi, up to 5, fading one a second after 4 s
  without a punch landing; the stat goes to everyone and the client draws it as orbs circling the
  Monk. A fountain's Flowing Strike moves the Monk to where they aim (`maxDistance`, stopping
  before a wall or a shut Oryx-chain gate), strikes every enemy within 1.2 tiles of the way for
  `totalDamage`, then bursts where they land: `impactDamage` within `radius` and `amount` healed
  within `range` (players and turrets), +20% each for every Chi spent, all of which it spends;
  with 5, the enemies there are Armor Broken 3 s and the Monk Berserk 4 s. The Monk is
  Invulnerable while flowing (`FlowGuardMs`, 300 ms), and gets back a Chi for each enemy struck
  on the way, at most 2 (`ChiEcho`), 380 ms after the burst (`FlowEchoMs`); the look's
  ObjectType carries it (tier + 16 a Chi spent + 128 a Chi given back, `FlowLookCode`), and the
  client flies an orb home for each. T0-T8: reach 6-8,
  way 120-440, burst 180-630 in 2.5-3.5, heal 110-380 (as before) in 6-10; MP unchanged. The
  Monk is redrawn and the Armoire sells it five skins (`tools/draw_monk.py`, as the Druid's:
  the Monk's block (index 30) of `players.png`/`playersMask.png`, `MonkSkins8x8.png`,
  `MonkSkins16x16.png` and masks, `MonkFountains16x16.png` (the fountains' icons by tier) and
  both `MonkSkins.xml`, types 0xE220-0xE224): the Iron Lotus, the Stormfist Disciple, the Ember
  Fist and the Jade Wanderer at 200 gold, the 16 by 16 Celestial Grandmaster and Thousand-Palm
  Avatar (0xE225, the second row of `MonkSkins16x16.png`) at 800, each with its `<SkinLook>` drawn
  round it. The fists T0-T15 fire their tier's chi strike (`MonkStrikes8x8.png`, `monkStrikes8x8`;
  both `MonkStrikes.xml`, projectiles 0xE228-0xE237, "Monk Chi Strike <tier>", also from
  `draw_monk.py`) instead of the Bone Proj; the Enthroned Fists keep their own shots and Fists
  of Broken Bones its bone.

- **The Druid's pearls** (2026-11-25; `WorldServer/core/objects/TidePearl.cs`,
  `Player.TidePearls.cs`, the `TidePearl` activate with `pulseDamage`, `pulseHeal` and `pearls` in
  `ActivateEffect.cs`; the nine pearls in both `DoomedRealms.xml` copies; the Rust client's
  `particles/tide.rs`, relic looks 61-65, and the tooltip in `hud.rs`): a pearl is thrown where
  aimed (8 tiles, refused onto a wall before the mana is spent), splashes `impactDamage` within 2
  tiles where it lands, and lies in a tide pool of `radius` for `duration`, pulsing every 500 ms:
  `pulseDamage` past defense and Slowed 0.7 s to the enemies in it, `pulseHeal` to the players and
  turrets in it (quietly: no potion sparkle each pulse). Then it's recalled (its time up, or a pearl
  thrown with `pearls` already out: the oldest) and flies home to the Druid, striking every enemy
  within 1.1 tiles of its way once for `totalDamage` (as it passes, `TidePearl.OnWay`), and heals
  the Druid `amount`, 20% more per enemy struck up to double. T0-T8: splash 120-380, pulses 30-120
  and 5-20, recall 180-600, heal 50-250, pool radius 2.5-3.5 for 3-5 s, 1/1/1/2/2/2/3/3/3 out at
  once; MP unchanged (50-95). The pearls' projectiles and the old `PearlAbility` and its Substitute1-9
  (objects and behaviours) are gone. Nerissa's Tidepearl (`tools/build_crucible.py`) is a pearl above
  the T8 whose three tide waves roll out where it lands (`NerissaTide`); its Tidal Substitute is
  gone. New pearl sprites, 16x16, `druidPearls16x16` (`tools/draw_pearls.py`, registered in
  `tools/gen_rs_manifest.py`). The client draws the pool (water, the tide's arms, a ripple each
  pulse, the hovering pearl), a lane from it to its Druid showing where the recall will strike
  (blinking in its last second), the throw, the recall and the homecoming; the older clients see a
  ring at the pool's edge (Trap), which the new client leaves out.
  The Druid is redrawn (an antlered hood, a sashed cloak, a pearl wand) with a dye mask, and the
  Armoire sells it five skins (`tools/draw_druid.py` writes the Druid's block of `players.png` and
  `playersMask.png`, `DruidSkins8x8.png`/`DruidSkins16x16.png` with their masks in the client's
  `custom/images`, and both `DruidSkins.xml`, types 0xE210-0xE214): the Deepwater Oracle, the
  Autumn Warden, the Moonbloom Druid and the Mosshide Hermit at 200 gold, the 16 by 16 Archdruid at
  800. Each skin has its own mask, so dyes work on it (`gen_rs_manifest.py`'s `RS_ONLY_CHARS`
  takes an optional mask path). A skin's `<SkinLook>` names the effect the Rust client draws round
  it (`auras.rs`, as a Realm Pass skin's `<PassSkin>`, which also marks a skin as the pass's): the
  Oracle's bubbles and ripple, the Warden's falling leaves, the Moonbloom's moonlight and motes,
  the Hermit's fireflies, the Archdruid's glowing eyes, circling leaves and grass in its steps.
  Only 16-pixel skins are drawn at double scale (`SkinLook::sixteen`).

- **The Crucible's caches** (2026-11-23; `logic/behaviors/CrucibleCaches.cs`, `BehaviorDb.Crucible.cs`,
  `tools/build_crucible.py` `CACHES`, `tools/crucible/small.py` `caches()`, the Rust client's
  `particles/cache.rs`): while a champion can be hurt, `CrucibleCaches` drops a cache beside a
  climber (every 18 s, the first at 10 s, two with 3+ climbers, 3 standing at most); broken, its
  `CacheCharge` launches the charge at the champion, which lands for a share of its max health from
  the breaker (no defense) and afflictions forced past its immunities (`Entity.ForceConditionEffect`).
  Six kinds (`CrucibleCache.Kinds`, in the same order in the script and the client): Powder Keg,
  Stormglass Jar, Frost Cask, Rending Crate, Hex Urn, Gilded Reliquary. Drawn by relic looks 58-60;
  the callouts over the champion are translated by the client (`cache::callout`).

- **`/resetcrucible`** (2026-11-23; `commands/admin/Command.ResetCrucible.cs`,
  `Shared/crucible/CrucibleReset.cs`, `CrucibleAccess.ResetAll` and `OnReset`): an admin gives
  everyone their Crucible climbs back for the UTC day. Every account that began a climb today
  (`crucibleDay`) gets `crucibleClimbs` 0 in Redis, online or not, and the admin is told how many;
  then an inter-server message (`Channel.Crucible`, `CrucibleMsg`) has every world server on that
  Redis reload the field for the players it holds (their accounts keep their own copy) and tell
  those who had climbed. Climbs begun after it count again as usual.
- **An admin's `/summon` gets past everything** (2026-11-25; `World.CanEnter`, `RemoteVisits.Ask`,
  `CrucibleWorld.GetPlayerSpawnPosition`): its invitation (`Invite(free: true)`, on this world
  server or from the other) lets the player in for 60 s even into an instance under way (`Begun`,
  a Crucible climb) and past `AllowedAccess` (no climbs left, the climb full), costing no climb.
  Someone arriving mid-climb lands beside a climber on solid ground (an admin first), else on the
  floor's south side, not on the fallen Threshold. Players' own `/summon`, `/visit` and `/help` still
  can't bring anyone into a climb under way.
- **Grown pets catch up, Huge floor, tuning** (2026-11-24; `PetLevels.cs` `Grown`, `Floor`,
  `Retune`, `Player.PetPen.cs` `TunePet`, the client's `petlevels.rs`, `petpen.rs` and `hud.rs`):
  a grown pet's damage and healing climb, level by level through each size it grew to, towards
  what that size's kits do (`SizeDps` 50/125/250/500/2,000 and `SizeHeal`, the same norms as
  `tools/pet_healing.py`), at 85% of the ratio (Huge 55%; healing 85%), folded into
  `DamageScale` and `HealScale`. A Huge stone's kit counts as at least `HugeFloor` (1,400) a
  second (`Floor`, applied in `PetPower`, the window, the tooltips and the wiki), so every Lil'
  Oryx and boss pet (1,512 at 30) stays ahead of any grown pet (Bes 1,426, Thessal 1,307, a
  typical one 1,188). A Huge pet at level 30 can be tuned (Pen Keeper act 14, `slot` = from x 3
  + to): 5% a step from damage, HP or MP healing to another, up to 25% either way, 1,000 fame a
  step; kept on the character (`petTune`, int[3]) or the generator's data (`ItemData.PetTune`),
  sent at the end of `PetPenData`. `PetLevelsTests.OryxAndBossPetsStayAheadOfGrownOnes` checks
  the order on every stone.
- **Realm Pass to 60 tiers, pet effects, pet food, the Burning Amulet** (2026-11-23; `pass.json`,
  `Shared/pass/`, `PassTracker.cs`, `Shared/pets/PetFood.cs`, `Player.PetPen.cs`, the client's
  `petfx.rs` and `pass.rs`): 60 tiers of 2,000 XP (was 1,000: a season's `xpPerTierWas` scales the XP earned at the old cost once, `PassBook.Rescale`, so nobody's tier moves), a reward on every free tier, the Burning Amulet
  and the season's grand pet effect at tier 60 Gilded. Pet effects are a cosmetic like auras
  (`pass.json`'s `petEffects`, ids never renumbered; the account's `pass` JSON `pets` and `pet`),
  worn through `PassAct` 7 and sent on the pet as stat 223 `PetEffect`; the Rust client draws them
  by id (`petfx.rs`). A season's `filled` lists the free tiers filled while it runs, whose old
  claim marks are cleared once per state (`filled` in the JSON). Pet food (Pet Biscuit, Hearty
  Pet Stew, Royal Pet Feast) feeds without fame (`PetFood.Free`); a Growth Tonic grows a Tiny,
  Small or Medium pet a size for free (Pen Keeper act 13). Art by `tools/draw_pet_treats.py`.
  `/passadmin petfx <id>`.
- **Growing a pet, Huge pets, 100% for the rest** (2026-11-23; `PetLevels.cs` `GrowPrice`,
  `GrownSize` and `Power`, `Player.PetPen.cs` `GrowPet`, the client's `petlevels.rs` and
  `petpen.rs`): a pet at its last level can be grown to the next size at the Pen Keeper (acts 11
  fame, 12 gold: Tiny to Small 1,000 or 100, Small to Medium 3,000 or 200, Medium to Large 8,500 or
  450, Large to Huge 25,000 or 1,000), keeping its kit and food, its last level now the new
  size's, drawn the new size's height (`SizeHeights`); the pen must take the new size to feed it.
  The sizes grown live on the character (`petGrown`) or the generator's data
  (`ItemData.PetGrown`). Only Huge pets (the size once called Oryx: `petSize="Huge"` in the XML,
  the Lil' Oryxes and the boss pets) go past 100%: every other size climbs 60% to 100% damage
  (140% healing) to its stone's last level, a grown pet stays at 100% until it's Huge, then climbs
  to 120% at 30 (`PetLevels.Power`), so growing never weakens it. `PetPenData` sends the size as
  grown and the price at its end (2.6.5).
- **Pet levels, food, the pen and each pet's own healing** (2026-11-22; `source/Shared/pets/`
  `PetLevels.cs` and `PetFood.cs`, `Player.PetPen.cs`, `tools/pet_healing.py`, the client's
  `petlevels.rs` and `petpen.rs`): every sized pet starts at level 1 and grows as the Pen Keeper
  feeds it, to its size's last level (Tiny 10 to Oryx 30); damage 60% to 120% of its kit's,
  healing up to 160%, drawn up to a quarter bigger. Food: treats, gear (untiered by its bag's
  rarity, Ascended highest), potions, shards and other pets' generators (`PetFood`). Feeding costs
  fame (`PetLevels.FameCost`: 6 per 100 food at level 1, 15% more a level; 3 before 2.7.4), and the account's pen
  (`DbAccount.PenSize`) feeds only the sizes bought, Tiny free, then for fame or gold
  (`PetLevels.PenPrice`). The pet's food lives on the character (`petXp`) or its generator's data
  (`ItemData.PetXp`); pets raised before levels were turned into food once
  (`PetLevels.MigratedXp`). Every stone's healing is its own, written by `tools/pet_healing.py`
  (rerun it after adding a pet stone; the boss pets get theirs from `boss_pets.py`), with MP about
  half of HP. His window feeds several things picked together (act 15, `Player.FeedMany`, from
  2.7.3), only after a second click on Confirm; treats in the mix cost no fame. The client works out the same numbers for its window and tooltips: change
  `PetLevels.cs`, `PetFood.cs` and `petlevels.rs` together (`PetLevelsTests` and the client's tests
  check both). On top of the level, every pet (sized or not) does `PetLevels.EffectivePercent`,
  90%, of its damage (`Pet.Hit`), its heals and its bleeds (`PetLevels.Effective`); the Pen
  Keeper's window, the client's tooltips (`petlevels::effective`) and the wiki's pet cards
  (`tools/wiki_gear.py`) show what pets really do. The XML's `petDps`, `petHp`, `petMp` and
  "Bleeds" lines stay the kit's numbers before it.

- **Boss pets of the Black Between and the Crucible** (2026-11-22; `tools/boss_pets.py`,
  `PETS` in `tools/build_black_between.py` and `tools/build_crucible.py`, the pets' behaviours
  beside their bosses' in `BehaviorDb.BlackBetween.cs` and `BehaviorDb.Crucible.cs`
  (`ChampionPet`), `PetShoot`'s `rotateAngle`): each of the eight bosses drops a Lil' copy of
  itself (its generator `ItemLoot` at 0.02, so 1% once `Loots.PetDropRate` halves it; the five
  champions' at 0.01, 0.5%, since 2026-12-04; Vesper and
  Aurel had no loot before). Each is drawn with its boss's own row of the dungeon's 32x32 character
  sheet (and its last form as AltTexture 1, for the champions), its generator's icon the boss
  shrunk to 16x16 (`black_between/small.pet_icon`, on the dungeon's 16x16 sheet), and fires its
  boss's shots in its patterns: fans, rings that turn (`rotateAngle`: the first volley aims, each
  after turns on), `PetNova`s for mines, lightning, meteors and the black hole, and for the
  champions every 10 s their last form and spiral for 4 s. All are `petSize="Huge"` (once "Oryx"; out of the
  Mystery Pet Stones; level 1 to 30), healing their own way (`tools/pet_healing.py`); damage a
  second at 100% (60% at level 1, 120% at 30), written into each generator (`petDps`) and worked out in `PETS`'
  comments as `boss_pets.py` explains: Ferrogrim 988, Nerissa 1,104, Pyrrhax 1,196, Chronarch
  1,301, Vaelith 1,817, Vesper 2,217, Aurel 2,590, the Mysterious One 3,002 (the Lil' Oryxes are
  1,000 to 3,000). The champions also buff their owner now and then (`PetOwnerEffect`: Armored,
  Healing, Berserk, Speedy, Damaging). The numbers live in both the script and the behaviour:
  change them together.

- **The Mechanic reworked** (2026-11-22; `Turret.cs`, `Player.Turrets.cs`, both
  `DoomedRealms.xml` copies, `tools/draw_turrets.py`, `client-rs/app/src/particles/turret.rs`):
  a turret blueprint (`BuildTower` with `allyMs`) throws a crate to where it's aimed (`range`, on
  walkable ground) and puts down a `Turret`, a static object that fires its projectile 0 as the
  Mechanic's server shots (`allyShots` every `allyMs`, two thirds of that within 7 tiles of its
  Mechanic), leading its target, and blows up at the end of `duration` (`totalDamage` within
  `radius`); `amount` (3) at once, the oldest blowing up for a newer one; the blueprints hold a
  1 s cooldown. Tower1-9 and SpecialTower have no behaviours any more. The Rust client turns
  each turret's `TurretHead` sprite to its shots and draws the ShowEffect Relic looks 54-57
  (throw, build, seen, blast), its plate, rings and the cable to its Mechanic. Ferrogrim's
  Bastion Turret (the Crucible's white bag, `tools/build_crucible.py`) is one of them too, its
  base and head in `draw_turrets.py`'s row 3, with his slam (`Turret.Slam`, the numbers in
  `Player.CruciblePowers.cs`; `AllyBastionSlam` is gone). The Mechanic's
  Armoire skins (`tools/draw_mechanic_skins.py`, `MechanicSkins.xml`, types 0xE200-0xE204) cost
  200 gold, the 16 by 16 Titan Artificer 800 (`<Cost>`).
- **The Mechanic's turrets have health** (2026-11-24; `Turret.cs`, `Player.Turrets.cs`,
  `Player.UseItem.cs`, `Player.UseItem.Doomed.cs`, `Player.CruciblePowers.cs`,
  `Player.Projectiles.cs`, `ActivateEffect.TurretHp`, both `DoomedRealms.xml` copies,
  `tools/build_crucible.py`; Rust client `particles/turret.rs`, `view.rs`, `hud.rs`, `bsk-world`
  `combat.rs`): instead of standing for a fixed `duration`, a turret has the blueprint's `hp`
  (400 at T0 to 1,000 at T8, War Turret 700, Bastion Turret 1,100) and wears all of it down over
  `duration` (so, unhealed, it lasts as long as before), blowing up at 0. Allies' abilities that
  reach players reach turrets standing there too (`Turret.TurretsNear`, `HealTurrets`,
  `BuffTurrets`, `BoostTurrets`): HealNova, VampireBlast and Nerissa's tide heal it;
  ConditionEffectAura, a tome's shared conditions and Disco Lights give it their condition
  (Healing 20 HP a second, Damaging x1.25 damage, Berserk x1.25 fire rate, Armored two thirds the
  wear, Invulnerable none); StatBoostAura and a tome's shared boosts raise its maximum health (and
  its health with it), attack (+1% damage a point), dexterity (+1% fire rate) or defense (-1% wear,
  at most half); RemoveNegativeConditions cleanses it. Pets heal only their owner, as before
  (monsters attacking turrets: the next entry). It sends `MaximumHealth` and `Health` (the client draws a health bar
  under it and its plate's ring by them), and looks 55/56 carry how long its health lasts at its
  plain wear. The turrets' shots fly 680 ms (was 560: about 10.9 tiles, from 9; the Bastion's 960,
  11.5 tiles) and fall off: full damage to 3 tiles, then down to half at the end of their reach
  (`Turret.Falloff`, which `EnemyHit` applies through `ServerPlayerShoot.FalloffReach` and the Rust
  client's `turret_falloff` matches). Player shots no longer reach a turret as a vulnerable static
  object.
- **Monsters attack turrets** (2026-11-24; `Turret.cs`, `TurretShots.cs`, `World.cs`,
  `EntityUtils.GetAttackTarget`, the behaviours below, `DoomedRuntime.cs`; Rust client `bsk-world`
  `combat.rs`): players first. Where a hostile monster aims or chases (`Shoot`, `Grenade`,
  `Follow`, `Chase`, `Charge`, `ShootFormation`, `RingAttack`, `TossObject`, `TossObject2`,
  `Swirl`, `NewFollow` and `NewCharge` through `World.FindAttackTarget`, and the second engine's
  `GetNearestEntity` when not `gate`) and finds no player, it takes the nearest turret in that reach
  (`Turret.NearestFor`; allies' summons never do). Checks that move a fight on (transitions,
  `gate`) still look for players only, so a turret wakes no boss. Turrets stay in the enemies'
  collision map (not the players', where much code walks players) and implement `IPlayer`.
  Clients report only hits on their own player, so the server follows hostile monsters' shots fired
  within reach of a turret (`TurretShots`, made per world on the first shot, ticked after the
  static objects): along `ValidatedProjectile.GetPosition` in 20 ms steps, stopped by walls,
  objects that take up their square and missing ground (not in open air), hitting within 0.5
  tiles (the client's `HIT_RADIUS`), through it if `MultiHit`; at most 2,000 followed a world.
  `Turret.Hurt` takes its defense off (none on the towers), applies the shot's conditions and sends
  a `DamageMessage` (the client's damage number). `Grenade` and the second engine's `ThrowAttack`
  hurt the turrets in their blast (`Turret.HurtAround`). The Rust client ends a monster's shot on a
  turret (`hit_target`), sending OtherHit as for a shot that hits another player. Not covered:
  `Aoe` (enemies only), the Black Between's blasts, contact damage.
- **Pull requests on Testing** (2026-11-21; `.github/workflows/testing.yml`, `deploy/deploy.py
  --testing-only`, `deploy/remote/install-site.sh --testing-only`): each pull request's world
  server is rolled onto Testing, the admin-only world server, and closing one unmerged puts `main`
  back (see "Pull requests on Testing"). `deploy.py --status` says what Testing runs
  (`/opt/bsk/testing.txt`). The gateway sends a bridge straight to a world server slot only when
  its target is this machine's own proxy (a loopback host); before, any target on port 2051 was,
  so browser and https players picking Testing landed on Europe 2 (`client-rs/gateway/src/world.rs`,
  `is_local_proxy`). Testing lets in rank 6 as well as the `admin` flag (`DbAccount.IsAdmin`, in
  `HelloHandler` and `MessageHandlers.IsEnabledOrAdminOnly`).
- **The Crucible's upper floors** (2026-12-24): the tower grows past the Apex; the first five floors fight as
  they did, their champions and shots redrawn to match. `CrucibleRules.Floors` has them all; `ExitFloor` (5) is where a way home first opens (a
  Nexus Portal four south of the middle, `CrucibleWorld.OpenExit`, after each floor from there on).
  - **The board:** each floor cleared banks it for everyone standing (`_banked`), and
    `CrucibleRules.Standings` makes the climb's entries: falling below the fifth loses the climb,
    from there up you keep the floors you cleared. Since 2.7.10 they're saved as each floor from the
    fifth falls (`CrucibleWorld.Save`, `DbCrucibleRuns.Save`: the climb's new entries in place of its
    earlier ones, in one transaction) and once more as the world empties, so a crash loses nothing
    cleared; an admin coming in, or `/crucible floor`, takes them off again. A floor somebody left at
    or fell above lists everyone who cleared it, those who climbed on too.
  - **Places** (2.7.10): `CrucibleRules.Places` picks the climbs that show, best first: each has to bring
    a player no better one has. The leaderboard window and sign, `/crucible status` (the best solo and
    the best group climb) and the Hall of Champions' two boards all use it; `crucible.climbs` keeps
    every climb. `/crucible/leaderboard` without `players` gives `count` solo and `count` group ones.
  - **Floor numbers sent:** 10 and 11 were taken by the Ice Tomb and the Duat, so the tenth floor goes
    as 20 (`CrucibleRules.WireFloor`, the client's `crucible.rs` `step`). Cues 64 and up are theirs.
  - **Art:** `tools/crucible/forge.py` (the drawing engine: shapes shaded by a light, outlines in a
    darker shade of their own colour), `first.py` and `upper.py` (the champions, 80x80, strikes 160x80, and the first five's shots) and a module a
    floor (`stormspire.py`: shots, props, scenery, tiles), built by `tools/build_crucible.py` into
    `CrucibleTiles16x16`, `CrucibleShots32x32`, `Crucible48x48`, `CrucibleChars48x48` and
    `CrucibleChars80x80` (the first five on `CrucibleFirst80x80`). The client puts black under every
    see-through pixel of a character or shot, so a glow shows only on what's solid (`Figure.halo`). The map grows northward: a floor's middle is counted up from the south edge
    (`RISE`); the size in Dungeons.xml has to match `W, H`.
  - **What the Rust client reads for them:** `<Mosaic w h/>` on a ground (its pictures are one, laid by
    position), `<Lit/>` (bright on a darkened floor), `<Animation>` on a shot's object
    (it plays its frames), `<Restless/>` (a character that moves while standing). Older clients
    draw all of it plainly.
  - **And for the Elder dungeons:** on a ground, `<Mosaic w h run="true"/>` with one `<Texture>` (the rest follow
    it in the sheet), also inside its `<Top>`; either may flow (`<Animate>`, `<TopAnimate>`) without a seam.
    `<Light>r,g,b</Light>` multiplies its colours, and `<TopOnGround/>` draws its `<Top>` over a floor you walk on
    (a floor that hurts always has it). On a shot's object, `<Body>` (how big the shot is in its picture, the
    rest being its wake), `<Glow>` and `<ParticleTrail>`, whoever fires it. A wall plays its `<Animation>`, the
    stock torches' and candles' too.
  - **What the champions sound like:** `tools/crucible/boss_sound.py [name]` writes each champion's
    music (`web/music/crucible_<name>.mp3`), sounds and wordless voice (`web/sfx/crucible/`) from
    `sound_<name>.py` and `boss_voice.py`, all with the instruments in `synth.py` (needs numpy, scipy
    and ffmpeg). The world plays the track as the champion comes (`CrucibleRules.Music`,
    `SwitchMusic`) and the tower's once they fall; the client fades between tracks (`audio.rs`) and
    picks sounds by effect, cue and spoken line (`bosssound.rs`, whose test wants every file used and
    every sound there). Older clients hear the music and their hit and death sounds. The upper five's
    sounds go with effects of their own; the first five's come from `ChampionSounds.cs` (a `ShowEffect`
    that shows nothing, look 137): `.Heard(strikes, warns)` on a `CrucibleFloor`, `heard:` on a
    `Starfall` or `LeapStrike`, or a `ChampionSound` in a state.
    `/crucible up` (admins) walks you up every way, to test a whole climb.
  - **VI, Tavrex** (`BehaviorDb.CrucibleUpper.cs`, `behaviors/Stormspire.cs`): `BaitedBolts` (a ground
    mark that follows its target, `ShowEffect` GroundMark with pos2.y -10, then an ordinary one),
    the rods' charge kept as their `AltTextureIndex`, `LiveWires`, `FlashSweeps`; forms `dynamo`,
    `thunderhead`, `eye`. Look 132 (`particles/storm.rs`) draws his lightning, and the client darkens
    the floor from cue 65 to the next (`Climb::darkness`, `Particles::gloom`). Tavrex's Conductor:
    `Player.CruciblePowers.cs`.
  - **VII, Nocthul** (`behaviors/Gallery.cs`; the canvas's rules, tested, in `InkCanvas.cs`): the Gallery
    Heart's `InkFloor` paints the canvas for the whole fight, its state's name saying what the ink does,
    and his own behaviours (`BrushStrokes`, `InkBlots`, `TurnOver`, `UnfinishedPortraits`) change it
    through `Gallery.Of(world)`. Forms `palette`, `blot`, `iris`. The bar is `CrucibleMessage` kind 10
    (`CanvasLit`; older clients ignore it), his looks 133 (`particles/ink.rs`), and cue 74 darkens the
    floor as 65 does. Nocthul's Brush paints from `Player.Effects.cs` while it's held (`BrushPaint`).
  - **VIII, Ouroveth** (`behaviors/Wyrmcoil.cs`; its rules, tested, in `WyrmRules`): he is the head, and
    `Serpent.Of(world)` lays his body (`Wyrmcoil`, `Wyrmcoil Tail`: enemies of their own, Invincible
    unless open) along the way the head came. A state gives him a course (`Flies`: `Weave`, `Round`,
    `Lie`), and bites and dives go first as errands. He bites slices out of the floor as the form has
    it (`FloorMorph.Cut` / `Mend`), so the heart's `ArenaForm` has `moveFoes: false`. Forms `gullet`
    (there at once, `FloorMorph.AtOnce`: it changes behind his jaws), `bitten`, `ring`; `WyrmFloor`
    paints the marks and the acid. In the client: `<Heading>n` on an object (seen from above, art
    pointing right, drawn turned the way it goes, for its looks up to `AltTexture` n), look 134
    (`particles/wyrm.rs`), and from cue 78 to 79 his jaws over the screen and his throat for a sky
    (`crucible.rs` `draw_jaws`, `cruciblesky::THROAT`). Older clients draw him unturned. Ouroveth's Fang:
    `Player.CruciblePowers.cs`, its wyrmling fed from `Enemy.Death`.
  - **IX, Mirabel** (`behaviors/Wager.cs`; its rules, tested, in `WagerRules`): `House.Of(world)` holds
    what's in play. `TheDeal` lays three `Dealt Card`s (their `AltTextureIndex` the face, in the order of
    `Card`, `tools/crucible/table.py` `FACES` and the client's `wager.rs` `DECK`: change all together) and
    settles them by who stands where; `CardsInPlay` does what each card does, so a new one is a line in
    `Card`, there, the art and the client's table; `DealerShots` fires all her shots, so that a card can
    change their pace and count. `Roulette` runs the wheel (form `roulette`, twelve pockets), `TableFloor`
    paints it and the running felt (`<Push/>`), and Short Stack cuts the edge off the form
    (`FloorMorph.Cut`). Forms `club` (a leaf under each card) and `chip`. `Enemy.HitsTaken` counts hits for
    Blackjack. In the client: `CrucibleMessage` kinds 11 to 13 (`Deal`, `Hand`, `Votes`; older clients
    ignore them and see only the cards on the floor), the panel in `wager.rs`, look 135
    (`particles/wager.rs`), Blind Bet darkening the floor as a Blackout does. Mirabel's Marked Deck:
    `Player.CruciblePowers.cs`.
  - **X, Caedryn** (`behaviors/Summit.cs`; its rules, tested, in `SummitRules`): `FirstClimber` calls the
    crafts (`Craft`, from the party's ability slots: a new class's slot goes in `SummitRules.Of`), each
    marked, counts whom it hit and puts him off balance when it hit nobody. `FiveRelics` and
    `Remembers` bring back the nine floors under him; the last four reuse those floors' own behaviours
    (`BaitedBolts(grounded: true)`, `TheDeal`, `CardsInPlay`). `LastAscent` runs the stair: the whole of it is
    the form `ascent`, cut and mended a window at a time as it moves on. Forms `compass`, `rose`, `ascent`,
    `crown`. In the client: look 136 (`particles/summit.rs`), `Particles::shown` hides him in his smoke,
    and the Summit's sky takes the sun's height from his phase's cue (`Climb::dawn`,
    `cruciblesky.rs` `summit`). The First Climber's Band: `Player.CruciblePowers.cs` (`ClimbTick`).
- **The Crucible** (2026-11-21): a boss-only tower over the Arena, at first five floors of one map
  (`Dungeons/The Crucible/The Crucible.jm`, 72 wide, `<World id="The Crucible">` in Dungeons.xml:
  Background 9, DefeatToNexus, Capacity 4 (`CrucibleRules.MaxClimbers`), music `the_crucible`). Everything of its own is made by
  `tools/build_crucible.py` (the map, `CrucibleGrounds.xml` and `CrucibleObjects.xml` in both
  copies, the sheets `Crucible8x8`, `Crucible16x16`, `Crucible32x32`, `CrucibleChars16x16`;
  art in `tools/crucible/small.py`, the champions' in `first.py`, type numbers kept in `tools/crucible/types.json`,
  0xC600-0xC73F) and `tools/crucible/sound.py` (the tower's music, between the fights; needs numpy). Rules in
  `Shared/crucible/CrucibleRules.cs`: open at Arena round 50 (`DbAccount.arenaBest`, kept as rounds
  begin and filled once from every season's leaderboard) or a Gilded pass, admins always; one climb
  a UTC day, two Gilded (`crucibleDay`, `crucibleClimbs`, spent as a climb begins). The world
  (`worlds/impl/crucible/CrucibleWorld.cs`) runs lobby, the walk up, arrival, fight and clear: the
  map's floors above the Threshold and its ways up between them (`Crucible Way` squares,
  `TileRegion.Crucible_Way`, `WAYS` and `way()` in the script: each winding from a floor's
  northern edge to the next's southern edge in that floor's ground, a line of its light down the
  middle and its pillars on ledges) are taken away as the world opens (`_held`) and built as the
  climb gets to them: a way in steps out from the floor below, `Ahead` steps ahead of the
  furthest along it, the floor above outwards from where the way lands once it nearly reaches it;
  behind the last climber the way falls (`Behind`), and the floor below once all are on it;
  whoever stands on fallen ground is put back on the way, stragglers are brought up 20 s after the
  first arrives (and everyone 150 s after it opens). Message `CRUCIBLE` kind 8 (`Way`) tells the
  clients how far along the leader is (the sky blends and drifts with it, the tracker names the
  floor); the Rust client's `crucible_ground` (`particles/relic.rs`) throws light up into ground
  built near us and breaks ground that falls into pieces. Admins' `/crucible floor <n>` still
  jumps (the floor built at once). The Apex is the biggest floor (reach 23, `FloorReach` 25) and
  reshapes itself through Vaelith's fight, as every floor does through its champion's
  (`ArenaForm` and `ArenaForms` in `logic/behaviors/CrucibleArenas.cs`, on each Heart's `Fight`
  state: a form for each of its states, the change spreading out from the
  middle, ground that goes cracking first, pillars rising and falling with their squares, anyone on
  fallen ground or cut off from the rest thrown onto the nearest of it, anyone in a corner the
  clients won't step out of set in the middle of their square; turning forms move on; the map's
  floor back when the fight ends; `CrucibleTests.EveryArenaFormIsWholeAndInTheGame` prints each).
  `Crucible.Shake` shakes a world at most every 4 s. Its champions'
  health grows half as fast with players as elsewhere (`GroupScaling`, as the Black Between). The
  Rust client asks before entering the Crucible Portal (`Game::enter_portal`, `crucible::draw_ask`).
  Shots fly over squares with no ground in this sky (`Background`
  9, `bsk_world::BACKGROUND_OPEN_AIR`, `combat.rs`) instead of stopping there;
  each floor's invisible Heart changes its floor (`logic/behaviors/Crucible.cs`: `CrucibleFloor` and
  its painters, `Rampart`, `Crumble`, `Transmute`), ordered by its champion
  (`BehaviorDb.Crucible.cs`); the ground is put back from a snapshot whenever a floor is quiet. Its
  portal (sunk into the floor, four tiles across, `Crucible32x32.png`) stands on the islands' `Crucible
  Portal` tile (`TileRegion.Crucible_Portal`, `build_nexus_islands.py` `CRUCIBLE_PIT`, across Realm 2's
  vortex from the Arena's pit; elsewhere across the vortex from the Arena's portal, else the nearest
  clear floor: `DoomedWorlds.AddCruciblePortal`), `UsePortalHandler` turns
  away those it's closed to, `/crucible` (`Command.Crucible.cs`: `status`; admins `floor <n>` and
  `equip <item>`). Message `CRUCIBLE` (175) drives the Rust client's tracker, title cards, phase
  banners and victory (`crucible.rs`) and its sky (`cruciblesky.rs`); climbs that clear a floor go
  on the Redis sorted set `crucible.runs` (`DbCrucibleRuns`). No fame is paid. The champions'
  white bags (1% each) are ability items with a `<RelicPower>` (`Player.CruciblePowers.cs`, the
  turret a Mechanic's turret with its slam, `Turret.Slam`), drawn by the Rust client's looks 48-53 (`particles/relic.rs`),
  which also gives each champion its own aura, building with the health it has lost, each phase a
  burst and the portal its embers (`champion_auras`, `champion_cue`). Each floor has a shape of its
  own (`SHAPES` in the script, within 17 squares of its middle: `FloorReach`). A climber's pet and
  allies (enemies with their `AllyOwnerId`) come up with them and a floor's reset leaves them
  (`CrucibleWorld.BringAllies`). Tests: `CrucibleTests`.

- **The Crucible's joining and leaderboard** (2026-11-23): at most four climb together
  (`CrucibleRules.MaxClimbers`); a full lobby isn't `Joinable`, so the portal and `/crucible` open
  the next climb. Once a climb begins (`World.Begun`) `/visit`, `/summon`, `/help` and the Scrying
  Glass are refused (`VisitRules.Place.Begun`) and invitations no longer let anyone in
  (`World.CanEnter`). The board is the Redis sorted set `crucible.climbs` (`DbCrucibleRuns`; the
  climbs before 2.6.5, in `crucible.runs`, are kept and not read): floors cleared, then the time to
  the last of them, members `<ms>|<seconds>|solo or group|<players>`, the players those there when
  the last floor fell who never fell (`CrucibleWorld.Fell`, from `Player.HandleDefeat`); a climb an
  admin was in (`_staff`) isn't added. The account server's `/crucible/leaderboard`
  (`CrucibleController`) serves it to the Nexus's **Crucible Leaderboard** (0x498f, class
  `CrucibleLeaderboard`, beside the Arena Leaderboard in the Arena court: `CRUCIBLE_LEADERBOARD` in
  `tools/build_nexus_islands.py`), whose window and sign are the Arena's (`npc.rs`, `signs.rs`).
  The Hall of Champions has **Crucible Solo** and **Crucible Group** boards (`ChampionTab` 10 and
  11, statues on the tower's balcony: `STATUE_BOARDS`), rewarding `CrucibleLoot`, more loot from
  the Crucible's monsters outside the boards' loot cap (`Loots.cs`).
- **The Crucible's last stands** (2026-11-23): each champion's last phase (12%, Vaelith 8%),
  cues 24 to 28 (`CrucibleCues`, the client's `crucible.rs`). Ferrogrim's Last Bastion: the `keep`
  form and `ClosingWalls` (square walls closing on the middle, gates that keep their place);
  Nerissa's Tsunami: the `lagoon` form and a one-lane `TideSweep`; Pyrrhax's Molten Sea:
  `SafeIsland` (the floor flooded but for a drifting island) in the crucible; Chronarch's Zero
  Hour: a `SectorChime` in thirds under slow `ClockHands` on the petals; Vaelith's Final Aria:
  three arms of `Sovereign Flame` and `Starfall` on the halo (`BehaviorDb.Crucible.cs`,
  `Crucible.cs`, `CrucibleArenas.cs`).
- **Calmer Crucible floors** (2026-11-23): a reshaping floor cracks everything that will fall at
  once; moving forms step every 4 s (`ArenaForm`'s `beatMs`); the hazards are slower and wider.
  Ground hits on squares a Crucible painter has just painted over count for 1.5 s
  (`World.GroundPaintedOver`, `RecentDamagingGround`). The Apex moves monsters off the sky too, so
  Vaelith no longer sticks over it.
- **Skins sold at the Armoire** (2026-11-20): a `Reskin` for a skin the account lacks buys it
  (`ReskinHandler`): the same rules as `/account/purchaseSkin` (not a Realm Pass skin, the class
  at the skin's `<UnlockLevel>`, counting the character's own level, and `<Cost>` gold, 200 by
  default) through `Database.PurchaseSkin`, then puts it on. The Rust client's Armoire (`npc.rs`)
  lists every skin of the class with its price, level or "Realm Pass", and asks before buying.
  Older clients only send skins they own, so nothing changes for them.

- **World watchdog** (2026-11-20): on 2026-11-20 at 17:13 the live Nexus's thread stopped for good
  (0% CPU, waiting on something) while the rest of the server ran on: nobody could enter the
  Nexus, and players in it, its vaults and its Arenas were frozen until a rolling restart by hand
  at 17:20. The dump showed the thread had ended on an exception: a Marketplace stall turned to a
  gold listing sent its currency as a `CurrencyType`, which `ObjectStats.Write` threw on, outside
  the world loop's `try`. Fixed (`SellableObject` keeps an `int`; enum stats are written as numbers;
  a message that can't be written is dropped; `RootWorldThread` catches and logs everything a pass
  throws), and `WorldServer/core/WorldWatchdog.cs` replaces a world that stops coming round by
  itself after a minute, saving a dump (source/AGENTS.md, "Stuck worlds").

- **The Realm Pass** (2026-11-20): a monthly season pass, 1,000 gold for its Gilded track. All of
  it is data in `Shared/resources/data/pass.json` (its `_about` says how: price, tiers, XP per
  tier and per source, `pace` and `momentum`, the Wayfarer's Cache, auras, name colours, dated
  seasons and the `rotation` after them); give a new season a new id, and never renumber an aura
  or colour (accounts own them by id, and the Rust client draws auras by it). Rules in
  `Shared/pass/` (`PassData`, `PassState`, `PassBook`; `PassBookTests`), the game side in
  `WorldServer/core/pass/PassTracker.cs` (one per player, fed by the quest hooks; pays fame and
  gold to the account, items to the vault's gift chest), state in the account field `pass`
  (JSON). 40 tiers since 2.6.2 (30 at launch): `tiers` can grow mid-season, as the claims are bits
  of a `long` (63 at most), but only while nobody is past the old last tier, or they'd get the new
  tiers on top of Caches already opened. Messages 171-174 (`PassAct`, `PassData`, `PassXp`, `PassResult`), player stat 222
  `Aura`, relic looks 46 (a tier) and 47 (Gilded). A Gilded pass rolls the community goals' loot
  `community.luck` Overdrive levels luckier and `community.rolls` more times
  (`CommunityGoals.cs`), and has two more perks (2026-11-21): **rallying** a community goal,
  and a **dungeon guide**. A rally (`COMMUNITY_BOOST` 175, `CommunityGoals.Rally`; `pass.json`'s
  `community.rallyMultiplier`) is once per account a community week (since 2.7.3; it was once per
  goal run): the account goes into the week's Redis set `community:rallied:<week start yyyyMMdd>`
  (15 days) and the run's `community:<run>:rallied` first (the client greys its Rally buttons
  once the week's is spent: `CommunityData`'s last byte, `RallySpent`), then a Lua script in the run's hash
  (`community:<run>`) sets `boostUntil` to the run's end (the first rally's name in `boostBy`) and
  counts `boosts`; `CommunityGoals.Count` multiplies every contribution to a
  rallied run, in its total and in the helper's share, until then, and each refresh reads
  `boostUntil` back so the other world server counts it too. The rallier also shares the run's
  top prize whatever their rank (`Claimable`: rank in the top `TopCount` or rallied, with the
  goal's minimum share). The rally travels as a section after the goals in `COMMUNITY_DATA`
  (older clients stop before it) and as `COMMUNITY_NOTICE` kinds 6 (everyone: "X rallied the
  realm") and 7 (the rallier's answer). The guide (`GUIDE_SUBSCRIBE` 176, `DUNGEON_GUIDE` 177,
  `Player.Guide.cs`, `core/guide/GuidePath.cs`) runs for a Gilded player in a dungeon (not a
  realm, the Nexus, a vault, a minigame or stacked floors): an A* over the map, eight ways with
  no corner cutting, which crosses a door (an object filling its square) only when no other way
  is open, from the player to the dungeon's boss, their `Quest`; it is made again when either
  moves 3 tiles or every 6 s, and sent as every second tile (the Rust client's `guide.rs` draws
  the trail and a chip; Options, Gameplay switches it off). The skins are drawn by `tools/draw_pass_skins.py` (`PassSkins16x16.png`,
  both `PassSkins.xml`, `<PassSkin>` naming the effect the Rust client adds; the account server
  never sells them); the Wayfarer by `tools/draw_quest_npcs.py`, placed by `QuestGivers.cs`
  east of the Warcaller. Rust client: `pass.rs` (the window, Y, the HUD's Pass button) and
  `auras.rs` (auras and the skins' effects). `/pass`; admins `/passadmin xp|tier|gilded|reset|
  time|look`. The wiki's Realm Pass page comes from the data (`tools/wiki_pass.py`).
  Two more Gilded perks (2026-12-03): **`/back`** (`Command.Back`, `Player.GoBack`) takes the
  player into the last instance they left (`Player.NoteLeft` from `World.RemoveFromWorld`,
  kept in memory by world id), once a world (`World.UseBack`), apart from `/visit`'s and
  `/summon`'s trips; an empty instance a gilded player left with it unused stays open
  `World.BackHoldMs` (5 min) instead of closing at a minute old. And in the Arena a gilded
  player's own combine pick may be +5 at any wave (`ArenaPools.MaxCombineAt(wave, gilded)`,
  each player's `MaxCombine` in their own `ARENA_VOTES`); the majority rule is unchanged.
- **Slots and vault chests for gold, the Marketplace in gold, a bigger vault** (2026-11-19):
  character slots and vault chests cost fame doubling every 5 bought with fame (1,000 and 500 to
  start; `Shared/database/UnlockPrices.cs`, counted in the account fields `charSlotsFame` and
  `vaultChestsFame`, which only `AccountController.PurchaseCharSlot` and `ClosedVaultChest.Buy`
  write) or a flat 500 / 250 gold that doesn't count. `/account/purchaseCharSlot` takes
  `currency` (0 gold), the character list sends `NextCharSlotGoldPrice`, closed chests send stat
  221 (`MerchandiseGoldPrice`) and `Buy` may end with a currency byte. Marketplace listings can
  be priced in gold (`Marketplace.GoldTaxPercent` 10%; listings' `currency` 0): `MarketBrowse`
  ending in 1 asks for them (older clients get only fame listings), `MarketSell` ends with the
  currency, `/sell <slot> <price> gold`. The vault garden (`tools/build_vault.py`) has 120 chest
  tiles, 12 rows longer.
- **Elder keys for gold** (2026-11-19; `MerchantLists.ElderKeyPrices`, `DoomedShop`,
  `ShopCommand`): every Elder dungeon's key (20) is sold only for gold: the Nexus's Store 12
  (now a gold shop; 4 stalls, so they rotate) and `/shop elderkeys` (`/shop donorkeys` still
  opens it). 10 gold (Pirate Cave, Spider Den), 15 (Snake Pit, Sprite World, Manor), 20 (Beach,
  Jungle), 25 (Undead Lair, Davy, Ocean Trench), 30 (Abyss, Mad Lab), 35 (Cemetery), 40 (Draconis, Ivory
  Wyvern), 50 (Tomb), 75 (Shatters), 100 (Lost Halls). They're gone from Store 12's fame list
  and `/shop keys` (whose `KeyShopOnlyPrices` went), and the seven old `donorkeys` entries
  (50-500 gold) from `DoomedEconomyData`; the Doomed keys moved to Store 11. Drops are unchanged.
  The `<Shop><Name>donorkeys</Name>` blocks on the keys in `DoomedRealms.xml` are old data nothing
  reads. Players can still sell keys they found on the Marketplace for fame. The wiki reads
  `ElderKeyPrices` (`wiki_data.elder_keys`). `KeyShopTests` checks no Elder key is sold for fame
  anywhere and each is sold for 10-100 gold.
- **Every dye in `/shop dyes`** (2026-11-20; `MerchantLists.DyeShopPrices`, `DoomedShop.Entries`,
  `ShopCommand`): the dyes shop is built from the game data instead of 34 hand-written
  `DoomedEconomyData.ShopItems` lines (17 colours): every `Class` Dye item but the removers
  (texture 0xFFFFFFFF), 544 in all. A dye whose texture is a solid colour (`0x01RRGGBB`, the 141
  colours of `EmbeddedData_DyesCXML.xml` in clothing and accessory) costs `DyeShopPrice` (20)
  fame, a patterned cloth (the 256 of `EmbeddedData_TextilesCXML.xml` and the Twilight, Demonic
  and Oryx cloths) 20 gold. `DoomedShop` now keeps a currency per item, not one per shop. Words
  after the shop's name (`/shop dyes dark blue`) keep only the items whose names have them all,
  for any shop; the world is named `Shop: dyes (dark blue)`. The Bazaar's clothing and accessory
  pavilions are unchanged (every dye and cloth, for fame). `DyeShopTests`.
- **The Gold Store** (2026-11-19; "Gold store" above): gold, which nothing in game pays out, is
  bought with PayPal on the website. Account server `GoldController` (`gold/store`, `signin`,
  `me`, `signout`, `order`, `capture`, `paypal-webhook`, JSON) and `PayPal.cs` (Orders API v2:
  token, create, capture, look up; `PayPal-Request-Id` on each so a retry is the same request);
  `serverSettings.paypal` (`Shared/PayPalSettings.cs`, or `BSK_PAYPAL_*` in the environment);
  `GoldStore.cs` (orders, sessions, the hourly order limit, `Credit` and `TakeBack` as Lua
  scripts); world server `GoldNews` refreshes an online player's gold on the `Gold` channel
  (`GoldMsg`) and tells them. The page (`website/gold.html`, `gold.js`, styles at the end of
  `style.css`, `coin` and `coins` sprites in `site.js`) is linked from the site's and the wiki's
  menus. The gold shops (`/shop donor`, `donorpets`, `america`) were already there; the Elder keys
  became gold-only (next entry).
  Old clients need nothing: the gold arrives as a stat change.
- **Frontline, the sword classes' passive** (2026-11-18; `Player.Frontline.cs`, called from
  `Player.Projectiles.cs`, `Player.cs` `Damage` and `Player.Ground.cs`; the Rust client's
  `combat.rs` `frontline`, `frontline_class`): a class whose first slot type is 1 (swords: the
  Warrior, Knight, Paladin, Pirate and Vaelith) takes `FrontlineCutPercent` (5%, 15% until 2.6.2) off every hit after
  defense and a forcefield, rounded to the nearest point, which the client predicts for the
  numbers it shows. Weapon hits on enemies feed a `FrontlineLeech`: 1.5% of the damage, at most
  40 health a second, paid about once a second as a green "+n" (not while Sick or a ghost). A
  Paladin's payout also heals every other player within 4 tiles. The Pirate dodges 10% of shots
  (`PirateDodged`: no damage, no effects, conditions resent, a "Lucky!" notification the client
  translates). Data: the tiered swords and the Sword of Ascension and Enthroned Sword gained
  `<MultiHit/>`; the swords that waved, looped or came back fly straight over the same reach
  (Doctor Swordsworth, the Arcane Rapier, Henchman's Claymore, the Sword of the Colossus, the
  Keychain Cutlass, the Apocalypse Feather, the Sword of the Rainbow's End, the Swashbuckler's
  Sickle and the Unstable Anomaly, whose ring of ten stays); tiered helms (and the Enthroned
  Helm) add Armored on self, tiered shields add Armored on self and Exposed on their shots, tiered
  seals add a `HealNova`; caps: Knight Attack 60, Paladin Vitality 60, Pirate Life 770 and
  Defense 30. The player's Armored effect adds 50% of their defense (1.5x total), while mobs and
  bosses keep 2x; it holds against armor piercing and Armor Broken on both. The client's
  `damage_with_defense` matches.

- **Lingering at the grave** (2026-11-18; `Player.Grave.cs`, `GraveHandler.cs`,
  `packets/outgoing/GraveInfo.cs`; the Rust client's `grave.rs`): a player who dies stays in the
  world as a ghost instead of being disconnected, if their client said it can (168 `GRAVE` 255,
  once in each world). `Player.Death` records the death exactly as before (the character, fame,
  gravestone, announcement), then `TryLinger` sends `DEATH` and 169 `GRAVE_INFO` (the ms the ghost
  may stay, `GhostMs`, 10 minutes) and keeps the connection: `Dead` is cleared so the world keeps
  the player, `Ghost` set, conditions and any ward removed, and stat 220 `Ghost` sent to everyone.
  A ghost's incoming messages are dropped unread except moves, chat, pings and the acks
  (`GhostMessages`, in `HandleIO`); its chat commands are limited to `GhostCommands`, its local
  chat is pale blue, and its words don't reach monsters' chat triggers. It moves through walls
  (the Move handler skips the passability check), ticks nothing but its time, and is invulnerable,
  invisible to enemies (even Empowered ones), left out of damage, loot and assist credit, the
  Scrying Glass, forcefields, wards, trades and teleports. Any `Reconnect` (a world closing, a
  hand-over, a summon) disconnects it instead, as does its time running out; the client closing
  the connection (Continue) saves the dead character as a death's disconnect always did. Clients
  that never send 168 (the AIR client, older Rust clients, `bsk-bot`) are disconnected at death as
  before. The Rust client keeps reading after a death, rises at 3 s (`GRAVE_RISE_MS`), draws the
  world through a new `ScreenFilter::Spirit`, every ghost pale, glowing and floating
  (`view.rs`, no shadow or health bar), lets its own ghost drift through walls or after a player
  (`World::ghost`, `ghost_to`, `movement.rs` `drift`), blocks its shots, items, portals, trades and
  teleports (`Game::haunting`), and shows the banner with the follow arrows and Continue. Options,
  Gameplay, "Stay as a ghost when you die" (`lingerAtGrave`) goes straight to the summary instead.

- **Super elixirs keep their doses** (2026-11-26; `Player.UseItem.cs`, `ItemData.Doses`,
  `client-rs/app/src/hud.rs` `slot_doses`): a consumable with more than one `<Doses>` and no
  `<SuccessorId>` counts its doses down in its item data and stays until the last (it used to go
  after one). The `Super Elixir of Health` (0xD13E, `custom/DoomedRealms.xml`) joins the magic one
  in the arena community goal.
- **Health and magic potion stacks** (2026-11-16; `Shared/resources/data/init.xml`,
  `MaxStackablePotions`, and `client-rs/app/src/hud.rs`, `MAX_STACKED`): each stack holds up to
  10 potions instead of 6. The client and world server both enforce the limit. Existing counts
  are kept.
- **The Scrying Glass** (2026-11-14; new `core/spectate/SpectatorHub.cs`,
  `net/handlers/SpectateHandler.cs`, `packets/outgoing/Spectate.cs`, `Command.Glass.cs`; the Rust
  client's `glass.rs`; the Nexus map's `Scrying Glass`, object 0x498d, placed by
  `tools/build_nexus_islands.py`): a glass north of the Nexus spawn shows a player out adventuring,
  live. Its messages: 162 `SPECTATE` (client: 0 stop, 1 watch, it's in view, 2 open the big view,
  3 next, 4 previous, 5 close it, 6 stay on the one shown, 7 let the glass pick), 163
  `SPECTATE_INFO` (who and which map: a new serial each time), 164 `SPECTATE_FEED` (a serial, an
  inner message id and its body: the watched player's `Update`, `NewTick`, `Goto`, shots,
  `ShowEffect` and `Aoe`), 165 `SPECTATE_STATUS` (n of count, watchers, picked by you), 166
  `SPECTATE_CHAT` and 167 `SPECTATE_SAY` (the watchers' chat). The hub, ticked by the main Nexus
  once a second, picks a channel at random every 45 s among players outside the Nexus, vaults,
  guild halls and test worlds (falling back to the Nexus's own players), not hidden and not
  `/glass off` (`DbAccount.HideFromGlass`, `hideFromGlass`; since 2.7.2 a Gilded pass perk,
  counted only while the pass is Gilded: `SpectatorHub.HidesFromGlass`). Each viewer's feed is built on the
  watched player's own world thread right after their `UpdateState`, from what that player sees
  (`SightTiles`, `KnownObjects`): tiles only when their sight changed (`SightStamp`), one shared
  `NewTick` per watched player with their own stats cut down to the public ones, and the packets
  `Client.SendPacket` sends them forwarded while `Player.Spectated`. Nothing is built for a player
  nobody watches. The client keeps the feed as a second `World` and draws it with its own camera
  in the glass (clipped by the renderer's new scissor runs) and in the big view, beside the chat.
  Older clients never send 162 (the glass only asks in the Nexus with the object in view), and an
  older server simply ignores a new client's.
  - **Ask to join and their gear** (2026-11-20, 2.6.3): `SPECTATE` 8 asks the one shown in the big
    view to let the viewer in (`SpectatorHub.AskToJoin` → `Player.AskToVisit(glass: true)`), the
    `/visit` request with its box, cooldowns and `/yes`/`/no`; `VisitBook.Request.Glass` carries
    that it came from the glass, so `VisitRules.Refusal(realm: true)` lets a Yes take them into a
    realm too (refused when the realm is closing, full, or they're already there;
    `VisitRules.Place.Closed`), without counting a trip. The client hides the button while the
    glass shows the Nexus, and shows the server's reply lines (`""` and `*Error*` chat since the
    ask) under the picture. The watched player's four equipment slots, with imprints and
    tooltips, come from the public stats the feed already carried (`Inventory0`-`3`,
    `InventoryData0`-`3`), drawn in a box at the picture's foot. An older server ignores 8.

- **Visits between world servers** (2026-11-14; new `core/RemoteVisits.cs`, `Channel.Visit` and
  `VisitMsg` in `Shared/isc`; `Command.Visit`, `SummonCommand`, `Player.Visits.cs`,
  `VisitBook.Request.Server`/`RemoteId`, `ConnectionManager.AddTicket`, `Reconnect.SetKey`;
  `Tests/CrossServerVisitTests.cs`). During a hand-over (a rolling deploy or the scheduled
  restart) friends end up on different world servers, and `/visit`, `/summon` and `/swho` only
  saw their own. Now a name not found here is looked up in the other servers' player lists (the
  ISC pings' `playerList`; hidden players and, for non-admins, admin-only servers left out), and
  the request goes over Redis to the server the player is on. Each side keeps it in its own
  `VisitBook` (the asker's 3 s longer, for the answer to come across), so cooldowns, the Yes/No
  box, `/yes`, `/no`, `/visit cancel` and running out all work as before. The server whose world
  the player goes into checks `VisitRules` (been in, full, made for one), invites them, marks them
  as having been in, shields their arrival and makes a reconnect ticket (`ReconnectInfo` with a
  key of its own); the mover's server sends their client a `Reconnect` with that key: `Host` ""
  when both servers share a public address, so the world proxy routes the world id to the slot
  that owns it, else that server's address (Testing). Admins go, or summon, straight away. A
  server that predates this (`ServerInfo.crossVisits` false, so only the first deploy's old slot)
  is named rather than asked. `/swho` lists every world server's players (the hand-over partner's
  under the same name, merged, by world display name: `PlayerInfo.WorldDisplay`; other servers'
  lines start with their name; Testing for admins only), `/online` names a server once, and the
  "A new server has come online" / "Server, X, is no longer online" announcements are only made
  for a public world server of another name (not the hand-over partner, Testing or the account
  server).
- **Earthquake shake stops** (2026-11-13; `client-rs/app/src/particles.rs`, `jitter`). The Rust
  client's Earthquake effect (`ShowEffect` 14) shook the camera for good, building to half a tile
  until the world changed, as the AIR client's `Camera.startJitter` did. It now rises to a quarter
  of a tile and settles over 2.5 s; each Earthquake starts it again.
- **Bosses drop their own loot** (2026-11-13). Every boss that left its loot in a balloon or chest
  now drops it itself, and the chests are gone: the Lair of Draconis' four dragons
  (`BehaviorDb.Draconis.cs`: each dragon's list, `BlueLoot()` and the rest, with `Common()`; on
  death it turns into its `NM <colour> Dragon Dead` marker and orders its corridor open, as the
  balloon did; the altar no longer waits for balloons), the Ivory Wyvern (`lod Ivory Loot`), the
  Shatters' Bridge Sentinel, Twilight Archmage and Forgotten King (their `shtrs Chest Spawner`s
  stay on the maps but only decay), the Puppet Master (the Encore portal moved to him), Esben (`ic
  Loot Balloon`), Shaitan's head (it steps onto the floor at (32.5, 36) before it dies;
  `md1 LeftHandSmash` drops the Realm Portal that the balloon did, on the floor), Lord Ruthven (his
  Coffin, with its bats and Nosferatu, is gone; its loot and the Elder Manor portal moved to him)
  and the Ice Tomb (`IceTombTreasure()`: each of the three bosses drops the old `Ice Tomb Chest`'s
  loot at a third of its chances; `Ice Tomb Boss Anchor` drops the Realm Portal). All of these
  bosses, regular and Elder. The Elder lair's dragons carried no loot of their own, so
  `Loot.ExtraLootTables` never ran for them and they never dropped the Necromantic Relic though
  they leave remains; they do now, and their Empowered forms (and the Wyvern's) drop the balloon's
  loot too. `BossResurrection`'s `lootFrom` (the Shatters' balloons for their Empowered bosses) is
  gone, from `tools/build_resurrection.py` and `resurrection.json` (only those three lines taken
  out by hand: a full run drifts, see the 2.5.5 notes). `wiki_data.py` follows helper lists that
  call others and a shared `static MobDrops X()`. Thessal's riddle Coral Gifts and the Pentaract's
  corpse stay (not a boss's loot chest). Tests: `ElderDungeonsTests` (every boss that leaves
  remains has loot of its own; nothing turns into or spawns any of the old chests).

- **Unfinished dungeons finished** (2026-11-13). **Magic Woods** (`BehaviorDb.MagicWoods.cs`): the
  map had no `MW Boss Spawner`; it's placed in the fountain (132, 112) and runs three fairy waves
  (`FairyWave`: tossed to the four small fountains, beaten when none is left within 22 tiles or
  after 40 s), opens the fountain and raises the Fountain Spirit, with RealmEye's loot; Radph's
  heal named "MW Vurv". **Candyland** (`BehaviorDb.Candyland.cs`, both `CandyLand.xml`): its five
  bosses came from `Spawn` ticks, so `SpawnedByBehavior` cost them all their loot; they now spawn
  with `spawnedByBehav: false`, taunt, and drop RealmEye's table. `MarkWorldOnDeath` (new) marks
  the world as each falls; all five wake the Cupcake (a boss now: 9,750 HP, Quest), and
  `World.BossDied` waits for the Cupcake before the Realm Portal opens there. **Fungal Cavern**
  (`BehaviorDb.FungalCavern.cs`; `Worm.cs`, `CountOnDeath`, `WorldCountTransition`,
  `KilledSinceEntryTransition` new): 34 Cavern Crystals (25 charge the drill), the drill wall,
  drill and Dwarf Miner and the Crystal Worm Mother placed on the map; the Mother is a segmented
  worm (`SpawnWorm`, `WormSegment`, `CircleArena`) in seven phases with her Father and Children;
  the mushroom leaders lost the Charger Leader's old boss loot and portal. **The Nest**
  (`BehaviorDb.Nest.cs`, map then by `tools/build_nest.py`, world in `Dungeons.xml`): it had no map or
  world; the Killer Bee Queen in eight phases; `RealmManager.OpenHive` opens it beside the Hive;
  The Nest Key sold in the Bazaar (400). **Breath** (`Player.Breath.cs`, replacing
  `HandleOxygen`): 16 s in the Ocean Trench, 14 in the Elder one, 9 in the Cnidarian Reef, refilled
  within a tile of an Ocean Vent; at 0 the player loses 10 HP every 100 ms ("suffocation"); the
  Rust client draws the bar (`view.rs`). **Cnidarian Reef** (`BehaviorDb.CnidarianReef.cs`): the
  Royal Cnidarian in RealmEye's six phases (Gold Cnidarians 1/3/5 shield it), its minions'
  formations by `Order`. **Deadwater Docks**: its breakable walls were `Destructible Brown Wall 1`,
  an id the game lacks, so they were missing. `tools/dungeon_placements.py` places (and renames)
  the map objects, and is safe to run again (`--check`).
  **Random layouts and the rest** (2026-11-13, later): `<RandomLayout>` takes `keep` (objects
  such as a drill's wall that stay in their room, joining the rooms on both sides) and
  `entrance` (a marker: the kept room is entered only by the doors nearest it), in
  `RandomLayoutDesc` and `DungeonGenerator`; `source/Tests/RandomDungeonTests.cs` checks 30
  layouts of each. The Fungal Cavern (20 crystals now, as RealmEye says, or as many as the layout
  kept: `WorldCountTransition` with `of`), the Nest (`tools/build_nest.py`, since replaced by `NestWorld`, drew a pool of
  set pieces after RealmEye's screenshots, with Killer Honey and the Beekeeper's laboratory behind
  `EH Destructible Wall`s; `<Goal path="5">` keeps the Queen five rooms from the start), the new
  **Crystal Cavern** (`tools/build_crystal_cavern.py`, `BehaviorDb.CrystalCavern.cs`: caves,
  drill and the Crystal Entity in six phases with its guardians and Pulse Locks; the Worm Mother
  drops its portal) and Candyland are laid out anew every run. `FloodArena` (new) floods the Worm
  Mother's chamber with Crystallised Water as she weakens. The Beekeeper fights in four phases;
  his `<Quest/>` is off in the server's XML so the arrow points at the Queen. Left hand-made:
  the Mountain Temple (fixed boss positions), the Magic Woods (loses its fairies), the Secluded
  Thicket (too few rooms), the Parasite Chambers, Deadwater Docks and Cave of a Thousand
  Treasures (lose traps or treasure). Not done: the Killer Honey flooding the Queen's room.
- **Three new realm events** (2026-11-12; `logic/db/BehaviorDb.RealmEvents.cs`,
  `logic/behaviors/RealmEvents.cs` (`ThiefBlink`, `Vanish`), `core/setpieces/RealmEventGrounds.cs`,
  `RealmManager` (`_events`, `EventParts`, `CriticalEnemies`, `ScaledEventMonsters`, `SpawnLines`,
  `ForceEvent`), `Realm2Themes`, `Realm2EventPainter`; art and XML by `tools/build_realm2.py`):
  the Gilded Thief (a chase: it flees, blinks leaving decoys, drops coffers at 75/50/25%, a third
  of them mimics, and leaves without dying after 3 minutes, which the realm counts as no kill), the
  Starborn Colossus (moons that give it Armored until all are down, then ArmorBroken for 9 s; a
  supernova at 50%) and the Blight Mother (spore pods that heal her 350 every 2 s each and burst
  into Sporelings after 14 s; she uproots at 60% and ripens every pod at 25%). In the realm each
  comes with a ragged patch of its land's ground (`RealmEventGrounds`); in Realm 2 each brings a
  land (the Thieves' Bazaar, the Starfall Crater, the Blightwood) with three monsters, a small one
  and two quests. Realm 2 now needs 2 + `Realm2Themes.LandsToClose` (11) events, not every land's,
  so a Realm 2 shows 11 of its lands (18 now); its lands spread along the Godlands by that count.
  Their drops are UTs that had no source: the Heart of Gold Prism, Keychain Cutlass, Dueling Daggers,
  Comet of Calamity, Starlight Recurve, Moonbeam Blade, Gaseous Glaive, Corrosion Cutter and Sewer
  Cocktail (0.6% each). A fourth, the Rime Herald (2026-11-27), opens the Ice Tomb (its portal
  always): it raises four Herald's Sarcophagi at 65% (`TossObject`) and is Armored while any
  stands, each `TransformOnDeath` into a Herald's Dead; it raises them again 20 s after they fall
  (or 30 s on); below 30% a whiteout, then it stalks and charges under `Starfall` hail. Its land,
  the Frozen Barrow (`frost`), has Barrow Mummies (with Ice Mites), Rime Wraiths and Frostfang
  Wolves (`tools/realm2/drawn/lands3.py`, the Ice Tomb's own dead), and quests the Barrow
  Colossus and Frostfang Packmother (Ice Cave Portal, 0.3); it drops the Ice Tomb's Frozen Wand,
  Arctic Bow and Tome of Frigid Protection (0.4%). Admins: `/realmevent <word> [here] [empowered]` starts one of the realm's events nearby (with `here`, 8 tiles east of you;
  with `empowered`, Empowered), `/realm2 next <land> [empowered]` brings that land next.

- **Three more lands and events** (2026-12-17; `BehaviorDb.Realm2NewLands.cs`, `Realm2Themes`,
  `RealmEventGrounds`, art `tools/realm2/drawn/bosses5.py`, `land_scenery2.py` (15 models, 3 floors)): the Plague
  Doctor (`plague`, the Plaguebound Church; Toxic Sewers Portal), the Possessed Pumpkin (`hollow`, the Haunted
  Hollow; Haunted Cemetery Portal) and the Ancient Kaiju (`primal`, the Primeval Jungle; Secluded Thicket
  Portal), after Exalted Sanctum's bosses of those names (AGPL-3.0; art, shots, health, loot and the lands'
  monsters are ours). Most scenery is solid. They come in both realms. The Doctor's
  `Plague Cure` boils over after 17 s, or broken `TransformOnDeath` into a `Spilt Cure` that heals 70 every
  0.8 s for 7 s; the pumpkin is shielded at 60% until its six `Possessed Pumpkinling` fall or 22 s pass. They
  have lines of their own since (below).
  `LandsToClose` stays 11, of 18.

- **The three new events' Realmforge lines** (2026-12-17; `tools/build_realm_lines.py` and
  `realm_line_art.py`, `RealmLines.cs`, `Player.Realmforged.cs`, `Player.UseItem.cs`, `Trap.cs`,
  `EmpoweredRealmPhases.cs`, `RealmManager.Empowered.cs`, `tools/realm_empowered.py`, client
  `particles/realm.rs` and `relic.rs`): the Plague Doctor's Plague Phial and **Flask of the Last Cure**
  (Assassin poison; forms Side Effects: Slowed, then Exposed, then at rank III Cursed, each 2 s, and
  Bedside Manner: a pool healing 40 every half second within 3 tiles for 4 s, 6 s at III), the
  Possessed Pumpkin's Grinning Seed and **Jack-o'-Lantern Trap** (Huntress trap; Trick: it bursts
  again a second later for 300 past defense, twice at III; Treat: a sweet of 20 health and 5 mana to
  each player within 8 tiles per enemy caught, up to 5, 8 at III) and the Ancient Kaiju's Kaiju Scute and
  **Titan's Backplate** (Knight shield; Atomic Breath: every third bash a 10-tile beam for 900 past
  defense, 1,300 at III; Aftershock: 150 within 3.5 tiles, then 5.5, Slowed 2 s, a third within 7.5
  at III). Either of a line's items gets its looks (`RealmFlaskLands`, `RealmTrap`; `Trap.Landed`,
  `Sprung`). Cores 0x8E50-0x8E52 (`material_code`: the first block was full), UTs 0x8E1D-0x8E1F,
  forged 0x8E2F-0x8E31; looks 127 Cure, 128 Lantern, 129 Titan (`--effect 327`-`329`). Drops in
  `BehaviorDb.Realm2NewLands.cs` (`R2Event`, spelled out per boss: the wiki and `build_collection.py`
  read them as literals). Signature Empowered phases: Quarantine, Trick or Treat, Meltdown.
  `draw_king.py`'s `animate` skips a way with no hand (the Bard), which stopped
  `build_realm_lines.py` at import.

- **Realm 2's camps** (2026-12-17; `core/worlds/realm2/Realm2Camps.cs` what each is and how it's drawn,
  `RealmManager.Camps.cs` where and when, `BehaviorDb.Realm2Camps.cs` the fights, art
  `tools/realm2/camps_art.py`, XML `tools/build_realm2.py`). The ideas and fights follow the heroes' camps
  of Exalted Sanctum's realm (AGPL-3.0); the art, names, health and loot are ours. Eleven camps are
  placed on a realm's first tick: one of each of the eight kinds and three more of the Godlands'.
  Each stands on dry, open ground of its area, 42 tiles from the others, 40 from the start, clear of
  the Lucky gods. Within 26 tiles of a player it's "found": it joins `RealmEvents` as a side quest (kind 1,
  so older clients show it). `PickSite` keeps a new land off a camp someone is at or fighting; one nobody
  is at goes when a land covers it. Below 8 standing, another comes every 4 minutes, out of sight. Bosses
  scale 30% a player (`BossStats`); loot is tiered by area (`R2Camp`), the Godlands' a land quest's.
  The snapshot keeps each camp (`RealmSnapshot.Camps`: kind, place, ground's seed, found), so a deploy's
  hand-over brings it back at full health; one written before has none, and the realm gets fresh ones.
  **Sealed waystones** (`Realm2Camps.Waystones`, `OpenSealed`): three camps of the Godlands placed first, 90
  tiles apart, whose boss guards a waystone in chains (`Seals` is its name). When the guardian falls the
  `R2 Sealed Waystone` gives way to a waystone like those earned from events. One a land covers is tried
  again elsewhere every 4 minutes; those opened (`RealmSnapshot.Opened`) don't come back. They don't count
  towards the 8 camps. Open waystones heal 40 HP and 20 MP every 2 s within 6 tiles (`BeaconsHeal`), not
  while Sick or Quiet. `/realm2 camp marshal|magistrate|prophet` goes to one, sealed or open.
  **Lairs** (`Realm2EventPainter.MakeLairs`, `Realm2Theme.Lair`): each of a land's two quests has a round
  lair 9.5 tiles in radius (8.5 where that doesn't fit), 24 apart, with the land's emblem, its landmark and what stands
  round it; the quest is put there unless a player is within 12 tiles or a later land was drawn over it
  (`Realm2Layout.LairOf`). Each land follows the quests it placed (`Realm2Area.Quests`), wherever they
  go, and brings another only once that one is gone. They come from the land's seed, so
  the snapshot needn't keep them, but a change to the painter must raise `Realm2Generator.Version`. The
  fights are `BehaviorDb.Realm2Quests.cs`, the art `tools/realm2/drawn/bosses1.py` to `bosses3.py` and
  `land_scenery.py`. Admins: `/realm2 lair [land] [1|2]` goes to one.
  **Everything counts** (`RealmManager.Score.cs`): an event is 200, a waystone's guardian 50, a camp 40, a
  land's quest 12, a god or a land's monster 1, the rest capped at 5 events' worth (`BonusEvents`) and
  never below 8 events beaten (`LeastEvents`). Each kill also takes time off the wait for the next
  event. `RealmEvents` counts whole events' worth, with the hundredths of the next in a last byte `Part`
  (older clients don't read it); the snapshot keeps it as `Bonus`. Oryx's words on each event, in both
  kinds of realm, are `OryxLines.cs`, at most one every 75 s while events stand.
  Admins: `/realm2 camp` lists them, `/realm2 camp <kind>` goes to one, raising it if none stands.

- **The Necromantic items' looks** (2026-11-12; server `Player.RelicPowers.cs` `Fx`/`RelicFx`,
  `ShowEffect.cs` `EffectType.Relic` (41), `Enemy.cs`; client `particles/relic.rs`,
  `particles.rs`, `crates/data` `Trail`; `tools/build_resurrection.py` `TRAILS`, `SHOTS`,
  `--shots`): each of the 25 Necromantic powers sends `ShowEffect` 41 when it works (pos2.y the
  look, pos2.x its radius, `Duration` ms; the Phylactery's the souls released), beside the older
  effects, which clients before 2.5.4 still show. The Rust client draws each look as particles
  (new motions: thrown with gravity and bouncing, circling a moving object, flying to one),
  pictures on the ground drawn with the ground marks (shockwaves, puddles, a turning brand,
  whirlpools, cracks, a pentagram drawn line by line, a black hole, frost, scorch, a golden ward,
  a ring of stars) and auras that keep giving off particles round an object for a while. Per-hit
  looks (Stone Gaze, Bloodthirst, Ignition) go out at most every 250-350 ms per player. The
  client draws `<ParticleTrail>` (its colour, `intensity`, `lifetimeMS`), which it skipped until
  now, for every projectile that has one, hidden with the shots it follows. Ten Necromantic items
  fire shots of their own (types 0x8C55-0x8C5E, sprite cells 64-73 of `Resurrection8x8.png`,
  drawn from shapes by `build_resurrection.py`; `--shots` writes only those into the files as
  they are), each with a trail of its colour. `--effect 101`-`128` shows each look on you.
  The Azure Tempest Seal's Stormcall was reworked on 2026-12-11 (`Player.RelicPowers.cs`
  `Stormcall`, `Storm*`): a salvo of 400 on the 4 enemies nearest the target, then a storm (4 tiles,
  4 s) with a bolt every 0.5 s on the enemy in it struck least (160, leaping to 2 more for 80, all
  through defense) and a closing thunderclap (450); a recast moves the storm. Its looks are 122 to
  124 (storm, arc, thunderclap; 118 to 121 are the Arena's), `--effect 322`-`324`.

- **The Chaotic Scripture's Chaos Beam** (2026-11-13; server `AllyAOE` `fx`,
  `BehaviorDb.Allies.cs`; client `particles/relic.rs` look 29 `CHAOS`, decal `Rift`): the beam
  sends `ShowEffect` 41 look 29 before its old lightning and ring, which clients before 2.5.8
  still draw. The Rust client draws a column of light slamming down, a shockwave and a rift with
  the eight arrows of chaos, and leaves out the lightning and ring that follow on the same object.
  `--effect 129` shows it on you.

- **Test stacks start maxed** (2026-11-12; `ServerSettings.testStack`, `Player.TestStackStart`,
  `tools/testclient/iso_stack.py`, `tools/rolling_restart.py --iso`): with `testStack` (which only
  the test stack tools set), every character that enters a world is maxed as `/max` does, at full
  health and mana, and given a Lil' Oryx pet (60 health and mana every 1.5 s) in place of any
  other.

- **Realm monsters' spots have a limit** (2026-11-12; `RealmManager.FreeSpot`, `Spawn`,
  `EnsurePopulation`, `SpawnEvent`; `Tests/RealmSpawnSpotTests.cs`): a realm's terrain top-up
  (every 60 s, under 75% of a terrain's quota) picked random tiles until one was of that terrain,
  passable and with no player within 30 tiles, without end. Realm 2's starter land has lowland
  patches of a few hundred tiles that players by the spawn keep all in sight, and the realm's
  thread then spun for good (everyone in it frozen, still connected). Now it looks at 4000 tiles
  at most, leaves that terrain until the next pass, and logs once per terrain per realm
  (`no free <terrain> tile for <n> more monsters ...`). The old realm's event spot search has the
  same kind of limit (`no spot for the event <name>`).

- **Out of combat speed** (2026-11-12; `Player.Combat.cs`, `BoostStatManager.ApplyOutOfCombat`):
  +20 Speed (`Player.OutOfCombatSpeed`) as a stat boost, flat after the Apotheosis scaling, while
  the player has neither been hurt by an enemy (a `PlayerHit`, or `Player.Damage` from an `Enemy`)
  nor hurt one (`EnemyHit`, or `Enemy.Damage` credited to them, which includes their bleeds and
  pet hits credited to them) for 10 s (`CombatMs`). `Player.Tick` flips it back and recalculates
  the stats; the client just sees a Speed bonus. A new world starts out of combat.

- **Sprite Editor** (2026-11-12; client `sprite_editor.rs`, account server `SpritesController.cs`
  and `Shared/database/SpriteSubmissions.cs`, `tools/community_sprites.py`): players draw item
  sprites on the main menu and send them in; admins (the `admin` flag or rank 6, see "Admin")
  approve or turn them down in the editor's Review tab. Approved ones reach the game through the
  repository: in a worktree rebased onto the release branch, run
  `python tools\community_sprites.py list` to see what's waiting and
  `python tools\community_sprites.py apply --commit` to take it in (the community sheets
  `CommunitySprites8x8.png` / `16x16.png`, the item XML's `<Texture>` and `<SpriteBy>`, the catalog
  `Shared/resources/data/community_sprites.json`, the changelog and PR-BODY.md), then bring the
  commit in as any other work. Every release runs `python tools\community_sprites.py check` first
  (AGENTS.md, "Releasing", step 1): it fails while approved sprites wait on the server or the
  sheets, catalog and XML are out of step, so none is forgotten or lost to a regeneration. Once
  that release is deployed the account server reads the catalog and shows those submissions as in
  the game. Limits against floods: a sprite at most every 20 s,
  5 waiting and 15 a day per account, 10 an hour per address, 400 a day and 300 waiting in all,
  16 KB a request; finished submissions leave Redis after 30 days. Redis keys `sprites.*` (new;
  nothing migrated). Redeploy the client, the account server, the world servers and the website.
- **Potion of Maxy sprite** (2026-11-11): the supplied 8×8 art is added to unused tile `0x7A` of
  `drLofiObj2`, and both generated XML copies reference it. Redeploy the client and world server; no
  Redis change.
- **Single-stat max potion sprites** (2026-11-12): each of the eight Potions of Max now uses its own
  supplied sprite in order from Life to Wisdom, appended to `drLofiObj2` at tiles `0x100`–`0x107`.
  Both generated XML copies reference their matching tile. Redeploy the client and world server; no
  Redis change.
- **Wiki command** (2026-11-11; `WorldServer/core/commands/player/Command.Wiki.cs`):
  `/wiki` sends players a link to `https://www.dodmg.com/wiki`. Added its description to the
  generated website command list. Redeploy the world servers and website; no client, protocol or
  Redis change.
- **Candyland waves and bosses** (2026-11-11; `WorldServer/logic/db/BehaviorDb.Candyland.cs`):
  each room now spawns six Candy Creatures at a time instead of ten. After the wave is cleared,
  players must leave for a boss to appear; another wave waits until that boss is defeated.
  Redeploy the world servers; no client, protocol or Redis change.
- **Raid Night and Elder dungeons** (2026-11-11; `Shared/resources/data/community.json`): the
  Elder Shatters and both Tombs of the Ancients now count towards the Raid Night community goal,
  alongside Elder Draconis and the Elder Ivory Wyvern. Redeploy the world servers; no client,
  website or Redis change.
- **Updates of 11 November** (2026-11-11, release 2.5.1): Oryx's Inferno's Gate (`O4 Wall Gate` rows
  and `O4 Gate Deleter 1` from `tools/build_hash_cellar.py`, opened by `BehaviorDb.HashCellar.cs`
  once the Infernal Court is dead); Infernal shards at 14% each; the `damageEvent` off in
  `wServer.json`; the Doom Poison's `StasisBlast` swapped for a 4% `ArmorShred` and the Sword Shield
  retuned (the XML edited to match); the Drowned Tide's Undertow without `ArmorBroken`; mana potions
  from the Tomb's bosses; no pD Armor from the Nightmare Colony; Ambrosia for the Pen Keeper's Large
  raise and his 25-shard trade (`PetPenAct` 6); the Account Fame champions board
  (`ChampionTab.AccountFame` 9); the statues event counted when the second statue falls;
  invulnerable arrivals (`Player.ShieldArrival`); forging below T10 not counted; imprints keep
  `Corruption` and `Unique`; `NearObject` finds spawned objects. Client: the white bag's chime and
  flash (`whitebag.rs`, `tools/make_white_bag_sound.py`), the black corruption edge, Options'
  balloon kinds (`speechBalloons`), others' damage numbers (`othersDamageNumbers`) and spells,
  auto-drink only from loot bags and with Potions of Oryx, no death spin for others' deaths,
  searches cleared on a world change, a refused teleport's cooldown given back; held abilities (the
  ninja stars, `<MultiPhase/>`) send `END_USE` on release and throw; the quest cleared on a world
  change. Data: no Soul Mask invisibility, no Speedy clear on the Tome of Purification.
- **Discord account linking** (2026-11-11; `Shared/database/DiscordLinks.cs`,
  `App/Controllers/DiscordController.cs`, `AccountController` `discordCode` and `discordUnlink`,
  the `<Discord>` element of the character list's `<Account>`; `tools/discord/bot.py` and
  `dodmg.py`; the client's `Screen::Discord`): a player links their game account to their Discord
  account with a code from the client's main menu and the bot's `/link`, gets a Potion of Maxy in
  the gift chest the first time, and can then have the bot reset a lost password
  (`/resetpassword`), show the account (`/account`) or unlink (`/unlink`). In the Discord server a
  linked member is Verified and goes by their game name; nobody there changes their own nickname
  (`setup_server.py`). Never required: the
  main menu reminds registered players who haven't linked. The bot proves itself to the account
  server with a secret the deploy makes from the bot's token. See "Discord", "Linked accounts".
- **Candyland waves and boss respawns** (2026-11-10; `WorldServer/logic/db/BehaviorDb.Candyland.cs`):
  each room's spawner brings back ten Candy Creatures after a player enters. The local wave must
  be cleared, then players must leave the room before its boss appears; this repeats after each
  boss. Candyland bosses no longer leave a realm portal when defeated. Redeploy the world servers;
  no client, protocol or Redis change.
- **Empowered Elder boss items in the Collection** (2026-11-10; `tools/build_collection.py`,
  `source/Shared/resources/data/collection.json`): the vault Collection's Dungeons view has a
  **Drops from Necromantic Boss** group for the 19 unique items from Empowered Elder bosses.
  Hovering one shows that source. Redeploy the world servers and website; the existing Rust client
  already displays source groups. No protocol or Redis change.
- **Expiry flashes** (2026-11-10; `WorldServer/core/objects/ConditionEffectManager.cs`,
  timed portal creation and `client-rs/app/src/view.rs`): the server sends each timed condition
  effect's remaining duration (including temporary stat boosts) and each scheduled portal's
  lifetime as integer stats; loot bags' existing health stat is already their remaining lifetime.
  The Rust client flashes condition icons during their last two seconds and loot bags and timed
  portals during their last five seconds. Permanent effects and portals without a timer do not
  flash. Older clients ignore the added stats; no Redis migration.
- **Stacked shots hit as one** (2026-11-09; `Player.StackedShots` in
  `core/objects/player/data/StackedShots.cs`, `Player.PlayerHit`; the client's `combat::stacked_on`):
  monsters' shots that look the same (projectile `ObjectId`), were fired within 40 ms of each other
  (the same tick, by the ShootAck times), point within 4 degrees of each other and are within 0.4
  tiles of each other when the later one hits, hit the player within 250 ms of each other, are one
  shot: the stack deals its strongest bullet's damage (after defense), once; the others only add
  their condition effects. Two `Shoot`s of one monster firing the same bullet on one tick (the
  Mini Yeti) and monsters on one spot (`/spawn 5`, the Rock Dragon's bats and body segments) had
  dealt every bullet's damage. The client works it out the same way, for the damage numbers and
  hurt sounds it shows, and still sends every PlayerHit.
- **Wider party buffs** (2026-11-08; `tools/rework_buff_auras.py`, `build_resurrection.py` and
  `build_ascended_items.py` run after writing their XML): on the party abilities (slot types 16
  helm, 12 seal, 4 tome, 28 lute, 37 jacket, 130 fountain; the 126 halos until their forcefields,
  2026-11-16), each ConditionEffectAura, StatBoostAura, HealNova, cleanse and player-aimed
  GenericActivate gets `range` = max(its range, a floor by tier): 6 to 8 tiles (T0 to T8, 7
  untiered) without `useWisMod`, 5 to 7 (6.5 untiered) with it, before wisdom. Edits the server's
  and client's XML in place; running it again changes nothing. The Snake Charmer Pungi's self Speedy
  and Dex become party auras. `Player.OtherHit` takes Inspired's 1.25 speed (`SpeedMult / 100` was
  whole-number division, so 1), and the lute's Inspired flash is drawn at the lute's range rather
  than 4.
- **The update of 6 November** (2026-11-06; the client and the servers ship together for the
  character list's `<LastSeen>`, which an older client ignores and an older server leaves out):
  - **Character list search, filter and order** (`screens.rs` `CharFilter`, `CharSort`,
    `shown_chars`, `maxed_stats`, `search_matches`, the field `SEARCH`, `Front::chip`,
    `field_text`; `bsk_net::account::CharSummary` `stats` and `last_seen`, `STAT_TAGS`; the
    account server's `Character.LastSeen` in `App/XmlModels.cs`): `<Char>` now carries
    `<LastSeen>` (Unix seconds from `DbChar.LastSeen`, saved at every character save, 0 when
    never set). The list has a search field (always focused on that screen, so typing goes to it;
    a class's or skin's display name, any part, any case; Enter plays the first match, Escape
    clears it before leaving), filter chips (All, 8/8, Not 8/8: the character's own stats from
    `<MaxHitPoints>`..`<MpRegen>` against its class's `max`es) and a sort chip that cycles Recently
    played (the default, `last_seen` then newest), Most fame, Most stats maxed, Class, Newest. The
    New character / Buy a slot card stays last; "N of M" or "No characters match" beside the search
    while narrowed. Each card has an "N/8" pill after the class's name, gold at 8/8 (none from an
    older server). The filter and order last the session.
  - **Mouse buttons 4 and 5 bind as keys** (`options.rs` `MOUSE_KEYS`, `mouse_key`; `main.rs`
    `App::key_input`, the old `KeyboardInput` arm moved into it unchanged): the side buttons are the
    codes `BrowserBack` and `BrowserForward` (what the systems already make of them), listed in
    `KEYS` so they save, labelled "Mouse 4" and "Mouse 5", and fed through the same path as a key
    (windows, chat, the game's binds, held binds). A keyboard's own Back and Forward keys do the
    same.
  - **Chat background** (`Settings::chat_alpha`, `chatBackground=`, `Slider::ChatAlpha`;
    `hud::draw_chat`): 0-100% of the chat box's usual darkness (0.32, 0.55 while typing or scrolled).
  - **Trades close on a world change** (`Game::reconnect`): the server already ends a trade when a
    player leaves a world (`World.RemoveFromWorld`), but its `TradeDone` went out while the client
    was switching connections, so two players taking the same portal kept a dead trade window.
    The client now drops the trade on every Reconnect.
  - **Oryx 3, 4 and 5 shrug off crowd control** (`Entity.cs` `EndgameBosses`,
    `EndgameBossImmunities`): Oryx the Mad God 3, Oryx the Mad God 4 and Oryx the Ascended God get
    permanent StunImmune, ParalyzedImmune, PetrifiedImmune, StasisImmune, DazedImmune and
    SlowedImmune at creation (in code, as Oryx 4's XML is generated). Curse and Armor Broken
    still apply. None of their behaviours put those conditions on themselves.
  - **No teleporting past the Oryx gates** (2026-11-06; `Player.CanAbilityMoveTo`,
    `World.WalkReachable`): a Teleport ability (the Rogue's Planewalker cloaks, the Trickster's
    prisms) went straight over O3's `O3 Wall Gate` and O5's `O5 Holy Gate`, which are
    `OccupySquare` objects players walk round, so it reached their `PlayerWithinTransition` and woke
    them before the court or the trees were dead, or got into a fight whose gates had shut. In an
    Oryx chain stage (`OryxChain.IsStage`), a Teleport or a Samurai dash is now refused (before
    the mana is spent) unless the target square can be walked to from the player's: a flood fill
    over the map, side to side, through squares with walkable ground and no FullOccupy,
    OccupySquare or EnemyOccupySquare object. Admins and worlds of stacked floors are left
    alone; elsewhere a teleport still crosses walls. Checked on the maps (O3 and O5: the boss
    unreachable from the spawn with the gates on, reachable with them off; Oryx 4 unaffected).
    World server only.
  - **Plane walks wait until you've been seen** (2026-11-19; `Player.UseItem.cs` `PlaneWalks`,
    `Player.Effects.cs`, the client's `game.rs` `use_ability`): an ability that both teleports and
    makes you invisible (the Cloak of the Planewalker, the Prism of the Bloody Surprise; not an
    Empowered boss's item with a `RelicPower`, so the Elder Cloak of the Planar Rift is kept as it
    was) is refused until you have been visible for 0.5 s (the server allows 0.4 s, for the trip). The Planewalker's 1.5 s cooldown under 5.5 s of invisibility let a Rogue
    stay invisible for good. Their tooltips carry the rule as an `EffectInfo` line. Since 2.6.3 their
    `<Cooldown>` is the invisibility plus that half second (Planewalker 6 s, Prism 3.5 s), so the
    tooltip and the client's cooldown bar show the real wait.
  - **Imprint borders** (`hud::draw_imprint_marks`, now taking the slot's rectangle,
    `imprint_border`; `theme::split_ring`, `part_of`): the gold-edged squares became a rounded
    ring round the slot, gold, then a band of each imprint's colour, gold between them: 1 all
    round, 2 left and right, 3 the top's halves and the bottom, 4 the quarters (Offensive top left,
    Defensive top right, Misc bottom left, Apotheosis bottom right). The ring's inner edge shares
    the outer one's corner centres, so it follows the slot's rounding. Every caller (HUD, trade,
    player cards, the character list, the Divine Workbench) passes the slot. The inventory's number
    moved inside it.
  - **Imprint prices** (`forge/imprints.rs` `draw_price`): the number in gold and the icon of the
    colour's first shard, centred under the button inside the row (the "1 shard" text under it
    spilled below short rows); alone in the button's place with nothing picked.
  - **Enthroned Boots** (`ForgeRecipes.Ascended`, now with a shard count and `AnyTier`;
    `build_ascended_items.STATS`; `wiki_data.forge_recipes`, `wiki_gear`, `build_wiki`
    `gen_forge_ascended`; `Tests/ForgeRecipeTests.cs`): +50 Speed (was the Ring of Absolute
    Speed's 18), forged from any tradeable ring but an Ascended one, and two Ascended Accessory
    Shards, 1,000 fame. Boots already made have the new speed.
  - **No pet weakens** : Weak on an enemy cuts its shots' damage (`Shoot.cs`), too strong on a pet.
    Gone from the Kythal the Necromancer's big skull, Kythal the Skull's, the Nightmare's fire
    bolts, the Abyssal Krakenling's nova (now damage only) and the Kitsune Spirit's boomerang. The
    Nightmare (a Large pet) has `PetOwnerEffect(Armored, 2000, 5000)`, as Gebb's and Limon's
    cadence.
  - **XP ducks drop potions** (`BehaviorDb.Nexus.cs`): `NG XP Duck` has a behaviour now, an empty
    state with Health Potion and Magic Potion at 25% each (soulbound bags for whoever shot it).
  - **No Daily Quest Portal in the vault** (`tools/build_vault.py`, `Vault Garden.jm` rebuilt: only
    that tile changed).
  - The Priest's tomes item of the request was already done (Meapy's "Tomes buff the players
    around the priest", below).
  - **Looked into, not found:** buildings in the Nexus and the vault sometimes drawn "flattened"
    (a reported screenshot: a house's whole 128 by 128 model texture as one flat block about
    640 pixels wide). Ruled out: missing models (all load at startup, a failure stops it), type
    clashes with model objects, items or shop stock with large textures, map-set merchandise
    types, atlas eviction (there is none) and page batching. Not reproduced yet.

- **Tomes buff the players around the priest** (2026-11-05; `Player.UseItem.cs`
  `TomeShareRange`, `ShareTomeCondition`, `ShareTomeStatBoost`; `tools/wiki_gear.py`): a tome's
  (slot type 4) `ConditionEffectSelf` and `StatBoostSelf` reached only the user, so the other
  players got the heal and the Healing aura but not the Armored, Speedy, Invisible or stat boosts.
  Used as the ability, a tome now also gives each of them to the players within its widest
  HealNova, ConditionEffectAura, ClearConditionEffectAura or RemoveNegativeConditions range (with
  the wisdom bonus where that activate has it), for the same time, with assist credit
  (`BuffedBy`). Drawbacks stay on the user: a condition in `NegativeEffs` (the Tome of Forbidden
  Knowledge's Curse) and a negative stat boost (2PriestST1's -5 Defense). The caster's own effect
  is unchanged; item procs (`OnOtherActivate`) are not shared. The wiki says "to you and allies
  within N tiles" on those effects, and so does the Rust client's tooltip (`hud.rs`
  `tome_share_range`, a Range row on those Effect and Boost sections; a negative stat boost now
  reads "-5", not "+-5"). The world server and the client ship apart: an older client just shows
  no range.
  - **Swift** (2026-11-09; `ConditionEffectIndex.Swift` = 61, `Player.UseItem.cs`
    `SelfCondition`): a tome's `ConditionEffectSelf` Speedy gives Swift instead, to the Priest and
    the players it reaches, for the same time: half Speedy's speed boost (move speed x1.175 where
    Speedy is x1.35 in `StatsManager.MoveSpeed` and the client's `movement.rs`; x1.2 where Speedy
    is x1.4 in `StatsManager.GetSpeed`, the speed check; x1.25 where Speedy is x1.5 in
    `Entity.GetSpeedMultiplier`). Speedy wins when both are on. The item data still says Speedy
    (so the Benediction imprint still never gives Speedy with a speed tome); the client's tooltip
    (`hud.rs`) and the wiki (`tools/wiki_gear.py`) show Swift with a line saying what it is. The
    client draws Swift with Speedy's icon (`condition.rs`, which also gained Mana Deplete, 60,
    without an icon). An older client doesn't know Swift and walks at normal speed under it.

- **Enthroned gear, imprints and the item pass of 5 November** (2026-11-05; ships with a client
  release, message 110 grew and stat 149 is new):
  - **Imprints** (`Shared/resources/Imprints.cs`, its copy `client-rs/crates/data/src/imprint.rs`,
    `ImprintHandlers.cs`, `Player.Imprints.cs`, `BoostStatManager.ApplyImprintScaling`,
    `Player.Death.TryResurrect`, `Player.UseItem.Activate`; the Enchanter's window
    `client-rs/app/src/forge/imprints.rs`): anyone imprints (the admin rank check is gone). Each
    imprint has a cost in Ascended shards (`Imprint.Cost`: 1 Offensive and Defensive, 3 Misc, 5
    Apotheosis, 20 Guardian Angel), paid from the forge storage first and then inventory shards,
    kinds mixed (`FindShards`). A fourth slot, **Apotheosis** (`ImprintKind.Apotheosis`, the
    item data's `Imprints` now four long, the client's `imprint::Set = [u32; 4]`): of Might on
    weapons (+10% of the gear's and boosts' Attack and Dexterity), of Ward on armour (Defense and
    Vitality), of Balance on rings (+10% of a picked stat's additions, -20% of all of two other
    picked stats); Balance stores its picks above the id byte (`Imprint.WithChoice`/`Choice`), sent
    as three optional bytes after `IMPRINT`'s (an older server reads only the slot and imprint).
    Apotheosis imprints go on inventory gear only: the vault's `ImprintVault`/`VaultContents` items
    carry three imprint bytes, unchanged. New ring imprints: Ascendant Might and Ward (+50% of the
    ring's own Att/Spd/Dex, Def/Vit/Wis), Wellspring (300 MP below 15%, every 180 s), Unbound Will
    (a 20% chance an ability costs no MP), Benediction (Healing, Speedy, Berserk, Armored or
    Damaging for 4 s on each ability use, never one the ability gives), Guardian Angel (clears the
    ring's other imprints and takes no more; the ring's own stats become +20 HP and +1 to the rest;
    a death sends the player to the Nexus and the ring is lost). Vigor and Bulwark no longer fit
    rings (`NotSlots`). Blood Pact (id 2) is gone, so an item carrying it carries nothing there.
    Changed: Close Quarters +10% / -25% range, Vigor +25 HP, Bulwark +5 Def, Wounds 6,000, Wisp
    Caller 2% and 8 s back, Gathered Shot 95% rate, Battle Mage range 5 with bolts at 60% and +20
    Def, Spearform 70% damage, Sunder range 4 and 110% rate. The window lost its Coming soon tab;
    each row shows its price, and Balance its three picks (a click on one moves it to the next
    stat). Shots an imprint changes (Gathered, Spearform) are drawn as the Sigil
    (`Projectile.look`), as the Battle Mage Bolt Shot now is (`CustomObjects.xml`, both copies).
  - **Enthroned gear** (`tools/build_ascended_items.py`, both `CustomItems.xml`, `ForgeRecipes.cs`):
    every Enthroned weapon flies the same two Oryx 5 shots, the gold Enthroned Radiance (the
    weapon's own projectile) and the violet Enthroned Rift (the same plus `MultiHit` and
    `ArmorPiercing`), 16×16 on `AscendedItems16x16.png` (`SHOT_OBJECTS`, 0x5870-0x5872; the old
    per-weapon shots at 0x5866-0x586f are gone), with a third, the Enthroned Sigil, for the imprints.
    Since 2.4.10 the weapons (all but the Fists), their first-volley shots (`OWN_SHOTS`,
    0x5873-0x5877 and 0x5879-0x587a, 8×8, in place of the Radiance), and the Hide,
    Plate, Robe and Boots are the owner's art on `EnthronedItems8x8.png` (`enthronedItems8x8`,
    7 cells a row). Since 2.7.8 each of those weapons has its own Rift too (`OWN_RIFTS`,
    0x5866-0x586c, the sheet's third row); the violet one is the Fists' only.
    Each keeps its source's flags (a katana's pierce, dual blades' armour piercing). The Enthroned
    Spear is the Enthroned Staff (same type 0x5857), forged from a T15 staff and a weapon shard;
    the Ring of Grace from both Ascended gems and three accessory shards (`AscendedFrom` now takes
    a list), with 200 HP/MP and +10 to the rest (`STATS`). Every Ascended item has
    `<FameBonus>10</FameBonus>`. The forge no longer makes the Enthroned Helm (a to-do) or the
    Ring of Wrath. `tools/wiki_data.py` and `build_wiki.py` read the new shapes.
  - **Shots point where they fly** (`client-rs/crates/world/src/combat.rs` `Projectile::heading_at`,
    `view.rs`): a shot with `Wavy`, `Parametric`, `Boomerang` or an `Amplitude` is drawn along its
    path's direction, not the one it was fired in.
  - **Per-shot projectiles in a volley** (`Item.VolleyProjectiles`, `Player.NoteWeaponShot`/
    `ShotProjectile`, the client's `do_shoot_with`): `<VolleyProjectiles>0,0,1</VolleyProjectiles>`
    gives each shot of a volley its projectile by its place. The Elysian Staff (both
    `DoomedRealms.xml`) fires its two weaving bolts and a straight Elysian Ray
    (`CustomProj.xml` 0x5878, `tools/draw_oryx_uts.py`, whose Celestial Bolt cell is 9 now), rate
    0.5075 (was 0.35), all `ArmorPiercing`. Other players see each shot as the first projectile
    (AllyShoot names none).
  - **Stats in colour** (`StatDataType.StatTones` 149, `Player.StatTones`/`UpdateStatTones`; the
    client's `hud::stat_tone`): two bits a stat, 0 below the class maximum, 1 at it, 2 past it, 3
    at the Infernal potions' end (`OvercapPotions` of them), sent to everyone; the HUD shows the
    last in deep red (0xA8121C, darker than the HP bar) and the player card a row of the six
    stats in their tones. Infernal potions were already refused below the maximum.
  - **Balance**: bows and daggers do 10% more (item XML, both copies; both `DoomedRealms.xml` by
    hand), not the admin items or the generated Ascended block (rebuilt from the T15s); the Reforged
    Doom Bow 400-500 (was 320-475). Halos have `<Cooldown>4</Cooldown>` (both `DoomedRealms.xml` and
    `CustomItems.xml`), which the server holds them to too (`Player.UseItem`, halos only). Oryx 5
    silences everyone within 30 tiles through his Last Judgement (`ConditionAura`). The Potion of
    Max Level (`LevelTwenty`) went to `AEChangeObject`, which did nothing: `AELevelTwenty` levels
    the character to 20 through `CheckLevelUp`, with each level's stat gains.
- **Crosshair styles and your own** (2026-11-05; the Rust client's `crosshair.rs`, `options.rs`
  `Tab::Crosshair`). Options has a Crosshair tab: nine styles (`crosshairStyle`), eight colours
  (`crosshairColour`, an index into `crosshair::COLOURS`), a size from 50% to 200%
  (`crosshairSize`) and the player's own on a 15×15 grid (`crosshairCustom`: four hex digits a
  row saying which squares are filled, then a hex digit for each filled square's colour, an index
  into `crosshair::PALETTE`), painted in the colour picked under the grid by clicking or
  dragging. Copy code and Paste code share it as `Look::code`: `DD`,
  the style and colour digits, the size in percent as two hex digits, then the drawing for the
  player's own (`DD0064` is the default); the browser's paste comes through `take_pasted`, which
  Options takes while it's open. Linux and macOS desktops have no clipboard in the client yet, so
  there the code is only shown. Every style is worked out pixel by pixel round the mouse
  and drawn as runs along each row, edged in black. Client only; older clients keep the new lines
  in the settings file as they were. The client's `--options <tab>` opens Options at a tab, for
  screenshots.

- **Pings** (2026-11-05; `PING_MARK` 134 / `PING_SHOW` 135, `Player.Pings.cs`, `PingMarkHandler`,
  `PingShow`; the Rust client's `pings.rs`, `options.rs` `PingsFrom`; the sounds from
  `tools/make_ping_sounds.py`, `resources/web/sfx/ping*.mp3`). The middle mouse button pings: a click
  pings what's under the mouse (an enemy Danger, a loot bag Loot, a portal or the minimap Go here,
  yourself Help, else Look here at the ground), held it opens a wheel of the five. A ping on an
  object follows it. The server checks the kind, the map's bounds and the limits (4 in 5 s, 250 ms
  apart: `TakePing`) and sends `PING_SHOW` to everyone in the world who said they can show pings
  (`PING_MARK` 255, once a world) and is in the sender's party or guild, or within 20 tiles
  (`PingNear`) of the sender or the ping, leaving out those ignoring the sender (a hidden staff
  member's pings go to their party only), with who the sender is to them (0 nearby, 1 guild, 2
  party, 3 themselves). It answers `PING_MARK` 255 with a `PING_SHOW` 255, and the client only
  pings once that came, so it never sends a server without pings unknown messages (32 of those
  disconnect). Options, Visuals has "Others' pings" (Everyone, Party and guild, Nobody; `pingsFrom`)
  and Sound "Ping sounds" (`pingSounds`). The bot's `--ping <kinds>` pings and logs pings; the
  client's `--mouse-script` takes `middle`, `mdown` and `mup`. Client and servers ship together; an
  older client gets no pings, an older server ignores the client's hello (one unknown message per
  world).

- **The Collection, the pet pen, the Nexus's places, mystery keys and floor fixes** (2026-11-05;
  messages 136-141, after the pings' 134-135, so client and servers ship together; an older client never asks for any of
  them).
  - The Collection (`Player.Collection.cs`, `CollectionHandler.cs`, the Rust client's
    `collection.rs`): `tools/build_collection.py` writes `resources/data/collection.json` from the
    wiki's data (every obtainable piece of gear, and each dungeon's untiered gear; run it after
    adding gear, drops or dungeons, `--check` to see it's current). The account's pieces are
    `account.<id>` `collection` (ushort array), seeded once from its characters, vault and gift
    chest, then added to as items enter a character's slots (`Inventory.InventoryChanged`). The
    stand, `The Collection`, is placed by `VaultWorld.PlaceCollection`. The Crucible is a place of
    its own since 2026-12-26: its champions come from `CrucibleRules.Floors`, as no map has them
    (`CrucibleTests.TheCollectionHasEveryWhiteBag` fails until the script is rerun).
  - The pet pen (`tools/build_nexus_islands.py` `PEN`, `lay_pen`; `PetPen.cs`; `Player.PetPen.cs`,
    `PetPenActHandler.cs`, the client's `petpen.rs`; a raised pet is drawn as big as the size
    it's raised to (`Player.PetDrawScale`) and its stone's tooltip shows the raised size, damage
    and healing (`hud::item_tooltip_raised`); the Pen Keeper's sprite in
    `tools/draw_quest_npcs.py`): a raise is `char` `petUpgrade`, and a generator's
    `ItemData.PetUpgrade` once given back (the client names the stone with its size,
    `hud::raised_pet_size`); `Pet.DamageScale` and `Pet.Heal` apply it in `PetShoot`, `PetStrike`,
    `PetNova` and `PetHeal`. The shards he keeps are the account's `penShards`; a Shard of the Mad
    God is `<InvUse/>`, and using one gives the stack to him (`UseItem`, `GiveShards`).
  - The Nexus's places (`NexusPlaces.cs`, `NexusPlacesHandler.cs`, the client's
    `events::draw_nexus_places`): entities and the map's static objects of the classes it lists,
    on every floor, each with an object to draw (`Icons` for the invisible markers), places within
    3 tiles sharing a mark.
  - Mystery Keys and Pet Stones (`Player.MysteryBoxes.cs` `MysteryKeys`, `MysteryPetSizes`; the wiki
    reads the keys' lists, `wiki_data.mystery_keys`). `/give` finds items by loose names.
  - Floors: teleports land on the target's floor (`TeleportPosition`'s `z`, the height sent again,
    the client's `await_height`); what a player spawns is put on their floor; pets and followers
    join their owner's floor (`PetFollow`, `AllyFollow`).
  - Walls and gates: `Wmap.ClearObject` brings the ground back (the loader's 0xFD under connected
    walls, or a neighbour's where the map has none) for every way a wall goes (`Enemy.Death`,
    `StaticObject.CheckHP`, `OpenGate`, which never told the clients before, `RemoveObject*`).
  - Oryx 5: `ByPlayers` (the Host by party size), `LavaRing` restores the floor on leaving its
    state and never paints in an Arena world, `SiegeTurn`.
  - Smaller ones: the Nexus's paths' `Speed` 1.5 (`nexus_garden/grounds.py` `PATH_SPEED`), the
    client's sinking floor (`SINK_FLOOR_SPEED`), Realm 2's arrivals always on the shore, the
    Blademaster's jackets without `<Cooldown>`, the Vile Spirit's
    ships (`AllyCircle`, ObjectToss `amount`), the Crystal Sentry's and Bottled Lightning's
    behaviours, and the Warcaller's clovers.

- **Pets in four sizes, all dropping, 18 new** (2026-11-04; `MerchantLists.InitDyes`,
  `DoomedEconomyData.cs`; the monsters' loot in `BehaviorDb.*.cs`, `DoomedExtraLoot.Pet`,
  `BehaviorDb.Realm2.cs` `R2Mob` / `R2Quest`'s `extra`; the wiki's `pet_generators`, `PET_LOOT`; the
  Rust client's `hud.rs` and `lang/*.json`). Sizes are Tiny, Small, Medium and Large (`SIZE_DPS` 50,
  125, 250 and 500 a second; healing 15, 20, 30 and 45), each about twice the one below; `PET_DPS`
  raises the Tomb's three to 600 and Thessal, Horrific Creation, Pancookie and Dinosaur's Thessal to
  550, and the realm events' pets, 400 before, are plain Large. Nothing went down: the old Small
  became Tiny (the plain critters, the only ones sold: `SOLD_SIZE`, the Bazaar's `petSize ==
  "Tiny"`, `/shop pets` without the rest, by hand as the economy port would write it) or Small (the
  rarer and odd critters). Every pet drops: the critters from the realm's and dungeons' monsters
  they're like, by name, so in a white bag of the player's own. In dungeons 0.3-1% (regular
  monsters) or 2-3% (bosses); in the realm half that, 0.15-0.5% and 0.5-2.5% (the lands' files,
  Shore to Mountain, and Realm2, the realm events' and heroes' files, CubeGod, SkullShrine, Sphinx,
  Pentaract, LotLL, Hermit, RockDragon, GhostShip, Crystal and Cyclops, the Birdman Chief's Eagle,
  back to Doomed Realms' 1%), as every pet the realm drops was halved once the critters went in; the
  five on Doomed monsters (Herding Sheep, Mega Sheep, Evil Chicken, Turkey God, Birdman Chief) in
  `DoomedExtraLoot` (`Pet`, `Plus`), which the wiki reads (`PET_LOOT`); the godland gods' Medium
  pets stay at 0.5%. Since 2.4.3 (2026-11-07) every pet in the lands' files (Shore to Mountain, the
  Beer God aside) and Realm2's drops at a quarter of that: the critters 0.0375-0.125%, the gods' and
  quest monsters' 0.125%. Since 2.4.6 every pet anywhere drops at half the chance written for it
  (`Loot.PetDropRate`, 0.5, in `Loot.Handle`; the arenas' `ArenaPools.PetRate` halves it again
  there; the wiki applies it). `NEW_PETS` are betterSkillys' own (types 0x6c00 on, two each, in list
  order: only add to its end), written into both copies of Permapets between markers and given a
  follow in `BehaviorDb.DoomedPets.cs` by `write_new_pets`, each drawn as a monster (its texture and
  animation copied) with a kit of that monster's projectiles, and dropped by it (2-3% for a dungeon
  boss's, 0.5-1% in the realm). A kit's even volley wider than `HIT_CONE` either side of the aim is
  pulled in to it (`shot`): those pairs flew past a single enemy, which the tooltip's numbers called
  0 (Black Cat measured 48 a second with two 100-damage shots); they're now scaled like the rest.
  `GENERATOR_NAMES` names the generators that shared one. The Rust client translates the four sizes
  in the tooltip. The wiki's Pets page is a section of its own (no `parent`), leaves out the pets
  nothing gives (test pets, the snowballs, Dinosaur's Thessal), shows the Bazaar and `/shop pets` as
  one line, and no longer lists the pet yard (its code is gone: `pet_yard`, `yard_pets`, the `.pet`
  cards). Ships with a client release (the new pets' objects are in the client's Permapets and the
  sizes' words in the client).

- **The Rust client in 18 languages** (11 since 2026-11-04, six more on 2026-12-27, Thai on 2026-12-28; `client-rs/app/src/i18n.rs`,
  `client-rs/app/lang/<code>.json`, Options' Language tab; client-rs/AGENTS.md, "Languages"):
  English is written in the code, German, Spanish, French, Italian, Dutch, Polish, Brazilian
  Portuguese, Russian, Turkish, Ukrainian, Japanese, Korean, Simplified and Traditional Chinese,
  Vietnamese, Indonesian and Thai are tables from each English line to the language's own, built into
  the client. The last seven use Noto Sans where Myriad Pro lacks their characters (SIL Open Font
  License, about 6 MB with the client; a browser loads only the ones it needs). The spam filter
  compares letters of every script (`Player.Chat.cs`, `ForComparing`); before, lines in Cyrillic
  or Korean all looked alike to it and quick ones were dropped. Text the client shows goes through `tr`, `tf!` (named `{values}`,
  so a language can reorder them) and `tn!` (CLDR plural forms: three for Russian, Ukrainian and
  Polish); numbers and countdowns follow the language too. The choice is kept in the settings
  (`language=<code>`), else the system's (Windows' display language, `LANG`, the browser's) is
  used; `--lang <code>` overrides it for one run. The client's tests fail while a table lacks a
  line, keeps one no longer used, has different `{names}` or the wrong number of forms, or uses a
  character the font lacks. The servers and the game's data stay English; the client puts names,
  descriptions, quests, speech and server messages into its language as they arrive
  (`content.rs`, tables in `client/src/lang/`, kept up with `tools/lang_content.py`), or keeps
  names in English if the player says so (`englishNames`).

- **/summon for everyone, with a Yes/No** (2026-11-02; `SummonCommand` in
  `DoomedRealmsCommands.cs`, `Player.Visits.cs`, `VisitBook.Request.Summon`,
  `VisitRules.Refusal(..., summon)`; `Tests/VisitTests.cs`): `/summon <name>` goes through the
  same book, box and `/yes`/`/no` as `/visit` (below), the other way round: the summoner's world
  must pass the same rules, and the player summoned must never have been in it. The two share the
  limits (one request waiting per asker and per player asked, except that a help call can ask
  several players). `VISIT_REQUEST` gets a last byte,
  1 for a summon, for clients that send `VISIT_ANSWER 254` (Rust client 2.3.8); 2.3.7 clients,
  which would show it as a visit, get summons as a chat line instead. Admins still summon anyone
  at once, anywhere.

- **Pets: single use, drops and attacks** (2026-11-04; `logic/behaviors/doomed/PetNova.cs`;
  `Player.UseItem.cs` `AEPermaPet` / `PetGenerator` / `GivePetGeneratorBack`, `/removepet`;
  `ActivateEffect.PetSize`, `MerchantLists.InitDyes`; the bosses' loot in `BehaviorDb.*.cs`;
  `wiki_data` `bazaar_pets` and `ITEM_LOOT_ELDER`; the Rust client's `particles.rs`). Every sized
  pet's generator is `<Consumable/>` (used up), `<BagType>6</BagType>` and `<Soulbound/>` (a private
  white bag), in `DoomedRealms.xml` and Permapets (both copies). Using a generator while a pet is out
  gives back the old pet's generator (`Player.PetGenerator`: the item with a PermaPet for it, a "...
  Generator" first; `GiveItem`, so the Gift Chest when the inventory is full), as does `/removepet`;
  using the generator of the pet you have is still refused without spending it. Only Small pets'
  generators are sold: the Bazaar's pet stalls (an `InvUse` "Generator" with a PermaPet whose
  `petSize` is Small) and `/shop pets`; `donorpets` keeps only the White Bag. Every other pet drops
  from where it belongs, in its boss's (or event's) Threshold: a dungeon boss's Large pet 2% (4% in
  its Elder version, `elder ? 0.04 : 0.02`), its Medium pets 3% (6%), realm events' Large pets 1.5%
  and their Medium ones 2-3%, the godland gods' 0.5%; Phoenix Reborn and the Red Demon 2% (were 1%).
  Unobtainable on purpose: Dinosaur's Thessal (a donation reward) and the unsized test pets
  (Snowman, Minotaur, Knight of the Lost Lands, Test Auraa, the snowballs). Every pet that had the
  plain strike every critter and monster shared (50-70 every 3 s) or no attack has a kit
  (`PET_KITS`): `shot`s written as its own projectiles 0, 1... (a sprite, count, spread, speed,
  life, and flags: multihit, armor piercing, wavy, boomerang, amplitude, conditions, bleed),
  `strike`s and the new `nova`s (`PetNova`: a hit on the nearest enemy and every enemy within its
  radius, with an optional condition; a line and an AreaBlast, which the client's "Hidden" pets
  option hides as it hides a strike's burst). Kythal the Skull, Shroom and Cerberus Skull, which
  shared Kythal the Necromancer's pattern, have kits too. Each sized pet's damage (`behaviour_dps`:
  shots on target, strikes, novas, bleeds) is then scaled to its size's, `SIZE_DPS` (Small 50,
  Medium 200, Large 450) or its `PET_DPS` (the Tomb's three 550; Thessal, Horrific Creation,
  Pancookie and Dinosaur's Thessal 500; the realm events' Cube, Skull Shrine, Sphinx and Grand Coil
  Snake 400; the Lil' Oryxes as before) (Pancookie was 2,165, the Cube 800, the Grand Coil Snake 50 and Nut
  173). New abilities: the Companion Priest heals over time (2 s every 8) and the Support Bot makes
  its owner armored (2 s every 10). Ships with a client release (the pets' new projectiles are in
  the client's XML); an older client draws none of the new shots.

- **/visit for everyone, with a Yes/No** (2026-11-02; `Command.Visit` (moved to `player/`),
  `Player.Visits.cs`, `Shared/VisitBook.cs` and `VisitRules.cs`, `VisitAnswerHandler`, `/yes` and `/no` (`Command.VisitAnswer.cs`), messages
  126 `VISIT_ANSWER` and 127 `VISIT_REQUEST`, the Rust client's `hud::draw_visit`;
  `Tests/VisitTests.cs`): any player can `/visit <name>` to ask to join them. Allowed: instances
  of type Dungeon that don't persist (dungeons, Oryx's chain, the Arena, Doomed Realms minigames; an Arena game
  that has started is let in through `World.Invite`, as `/summon` does). Refused: the Nexus, realms
  and Realm 2, vaults, guild halls, test worlds, persistent worlds (the Daily Quest Room), full worlds and single-player ones (`MaxPlayers` 1). Each world
  remembers every account that has had a character in it (`World.HasBeenIn`, set in `AddToWorld`
  and on a Yes), so a visit works once per instance and never back into one the account has been
  in; it lives as long as the world. The player asked gets `VISIT_REQUEST` (id, name, world, 30 s)
  and a box at the top right of the world view, under the gold and fame (its frame counts as the
  HUD's, so clicks on it never shoot; no keys); `/yes` and `/no` answer
  the request waiting (`VisitBook.WaitingFor`) and hide the box; a Yes re-checks the rules where they are now and
  sends the visitor there. Limits (`VisitBook`): one request waiting per visitor (except a help
  call) and per player asked, 10 s between a visitor's calls, a minute after a No or a timeout
  before asking that player again; timeouts (30 s) are found from the players' ticks and told to
  both sides. Clients
  say they can show requests with `VISIT_ANSWER 255` in each world; a target whose client never
  said so (the AIR client, Rust clients before 2.3.7) gets the request as a chat line, to answer
  with `/yes` or `/no`. Admins still go
  straight there, anywhere. The bot answers requests with `--visit-answer yes|no|wait`.

- **Help calls** (`/help`, `/phelp`, `/ghelp`; `Command.Help.cs`, `Player.Visits.cs`,
  `Shared/VisitBook.cs`, the Rust client's clickable chat): from a dungeon or instance, `/help`
  asks online players currently in the Nexus or a realm to join; `/phelp` and `/ghelp` limit the
  call to online party or guild members in those worlds. `/help` is announced to everyone online
  across world servers and has a one-minute cooldown; summon requests still go only to players on
  the same world-server process and use the usual summon rules and 30 s Yes/No prompt. Each
  recipient gets a chat line naming the dungeon, with a clickable link that sends `/visit <name>`;
  that still asks permission to enter. `/summon cancel` takes back all outstanding help requests.
  The cooldown uses a temporary Redis key, and the existing chat packet works with older clients,
  while the clickable link needs the Rust client.

- **The Stair Tower, a prototype of real height** (2026-10-31; world `testadmin1` in `Dungeons.xml`, no portal, so admins open it with `/dungeon testadmin1`; `tools/build_stair_tower.py` for its maps; server `StairTowerWorld`, `World.Levels`, `Entity.Z`, `HeightHandler`, `LayersMessage`; client `World.levels` in `bsk-world`, `view::floors`): three floors stacked over the same ground, three tiles apart, each hanging over the north end of the one below, with a boss each (Dreadstump, Stheno, Arachna) and stairs between them; height only works in this world. *Maps:* `Dungeons/Stair Tower.jm` is the lowest floor, `Stair Tower 1.jm` and `2.jm` the ones above (`World.AddLevel`, the same size); a floor's door (`Tower Door` tiles, walls) opens when the monster on its `Tower Boss` tile is gone. The steps are grounds with a `<Lift>` (`ST Step 1` to `5`, half a tile each, `CustomGrounds.xml`, 0x9C00 up; the server's `TileDesc` reads `Lift` now), and the tower's floors (`ST Floor`, `ST Floor Edge`) name a `<Face>` texture, Blue Wall's stone, drawn where a floor's edge drops. East of floor 1 a spiral staircase (`SPIRAL` in the script) climbs two turns round an open well, a quarter of a tile a sector, twelve sectors a turn (`ST Spiral 1` to `11`, 0x9C07 up), from floor 1 to a bridge across to floor 3: the second turn runs over the first on the same squares a floor up, which only stacked floors allow; its door opens with floor 1's boss. *Server:* every entity has a height (`Entity.Z`, sent as stat 148 `Height` in thousandths of a tile, only in such a world): the square it stands on is the floor whose ground is nearest its height within `World.Step` (0.75; `World.TileFor`, `LevelAt`), so stairs climb and an edge is a drop; monsters take their floor from what spawned them (`SummonedBy`), loot from the monster (`Loots`), `/spawn` from the admin (or JSON `"z"`); and `DistTo`/`SqDistTo` between entities more than `LevelReach` (1.5) apart in height are 1e6, so the nearest-entity searches, area attacks and every behaviour measuring a distance to an entity pass over other floors. Players say their height before each Move (`HEIGHT`, 133, only after `LAYERS`), and the Move is checked against the floor at that height (`World.IsPassableAt`). Entering, a player gets the floors above the map (`LAYERS`, 132: their height and every square's ground); their walls come as static objects with a height. *Client:* walks, shoots and is hit on the floor at its height (`World::square_at`, `level_at`; projectiles keep their shooter's floor, `Projectile.floor`); draws each floor from the lowest at its height with the faces where ground drops sorted in with what stands at their foot, others' heights eased over the steps (`view::height_of`), the camera at our height (`Camera::at_height`); a floor drawn over any of us goes see-through but for grounds with `<StaySolid/>` (the stairs' steps, the bridge), and what a floor above is drawn over is out of sight with its bars and names (`covered_by`: a floor `h` up is drawn `h` tiles further down the screen). Each floor hangs over the one below no deeper than it is high, so all under it shows past its edge: where an edge hangs over lower ground or nothing it is a slab (`SLAB`, not a wall to the ground), with pillars under it (`ST Pillar`, `ST Tall Pillar` under the bridge: walls with a `<WallHeight>`, 0x9C40 up, `CustomObjects.xml`), and grounds with a `<Rail>` colour get a railing where they drop (the upper floors' edges, the spiral, the bridge, `ST Bridge`). `/floors` (the client's own, in such a world) turns every floor above the lowest see-through or back, to see what is under them. A Goto puts us on the ground where it lands (`World::climb`), so a move the server puts back can't leave our height behind. The tower has no line of sight (`VisibilityType` 0): the lowest floor's walls would hide the floors above. Flat maps go the old way untouched. Old clients ignore `LAYERS` and an old server never gets `HEIGHT`. Tested on an isolated stack: climbed floor 1 to 3 by both flights after each boss died; monsters spawned on floor 1 below floor 2's edge neither followed nor shot at the player above them, while one on floor 2 followed; the Nexus draws as before. Known limits: particles are drawn at our own floor's height. Since 2026-11-03 floors are a world setting (`<Levels height="3"/>`, which `testadmin1` now has; see the Nexus islands below) and the minimap shows our own floor.

- **The Nexus as floating islands** (2026-11-03; the Nexus itself since 2026-11-04, the world `Nexus` in `Worlds.xml`, until then the admins' `testnexus`; plan in `..Context-Txts/3d-work/nexus.txt`; `oldnexus` in `Dungeons.xml` is the garden it replaced, a second Nexus admins open with `/dungeon oldnexus`; `tools/build_nexus_islands.py` for its maps and art, `tools/nexus_garden/islands.py`): the garden's theme rebuilt as four islands in a sunset sky at two heights, joined by bridges: the spawn in its koi-pond ring (three little bridges over it, a lobe of the pond with lily pads and frogs, and on a deck in its corner the storehouse and the four shared vault chests; floor 2), the market (the square, the shop street, the guild's teahouse, the quest house, and the forge court: the Divine Forge, Amatsumara, the Enchanter) west across a wooden bridge that dips and rises, the portals island (the shrine of the realm portals, the Arena's pit, and the forest round it with the elder cherry's dry garden and the memorial and the twins) a floor down a stone bridge on arches, and the Arena island east across a bridge that dips and rises: the court with the Herald and the Arena Leaderboard, and a round stone tower (after a wizard's tower) whose spiral stair inside climbs two floors from its door to its top: a cap room on the core, an oak balcony on brackets round it with the Hall of Champions' plinths and a telescope, and on an overhang to the east the bar. Changed on 2026-11-04 (`..Context-Txts/3d-work/nexus-updates-p1.txt`): the north island went (its forge to the market, its elder cherry to the forest), the tower became the round one, the bridges five wide on the spawn's middle row or column. It replaced the garden as the Nexus on 2026-11-04 (in one release with the client that knows all this, rather than the plan's two). *Server:* floors are a world setting (`WorldResource.LevelHeight`; `World.LoadMapFromData` stacks `"<map> 1.jm"`... and sends `LAYERS` to whoever joins; `StairTowerWorld` keeps only its doors and bosses); regions are read on every floor (`World.RegionTiles`, `Marker`; spawn points from the floor that has them), and anything placed without a height lands on the ground there (`World.PlaceZ`: the floor within reach, else the lowest one that can be walked on; `AddToWorld`, `CreateNewEntity(..., z)`, `IsPassable` on the lowest floor there). The Nexus's people and things come from the map's markers (new regions `Nexus Bot`, `Nexus Dungeon`, `Nexus Tinkerer`, `Nexus Chronicler`, `Nexus Herald`, `Nexus Broker`, `Nexus Name Changer`, `Nexus Character Changer`, `Nexus Twins`, `Arena Portal`, `Nexus Barman`, `Nexus Bar`), falling back to where the garden had them; shops, market stalls and realm portals sit on their regions on any floor; villagers find paths across floors, over the bridges (`NexusVillagers.FindPath`) and take the ground's height as they walk; the Support Bot's ducks swim on the spawn's floor; the fountains heal on their floor only; the texts naming places follow the map (the Support Bot, the villagers, `/champions`, `/market`, `/forge`); `/forge` finds the forge on any floor; a teleport puts the player on the ground there and keeps that height until the client's Move arrives (`Player.TeleportHeight`). A second `NexusWorld` (`IsMain` false: `testnexus`, `oldnexus`, any `/dungeon` of a nexus world) runs on its own thread, opens no realms but shows the real Nexus's (`RealmPortalMonitor` mirrors them, open and shut as theirs), sells from its own copy of the shops' stock (`MerchantLists.Stock`), keeps its vault chests apart (`DbNexusChest` with the world's name before the tile), and its Arena portal leads to the real Nexus's Arena (`DoomedWorlds.JoinArena`). The bar (`NexusBar`): Barman Kenji greets whoever comes near and, every 20 s while anyone stands in his bar (`Nexus Bar` tiles, his floor), throws a sake bottle at the middle of them; when it lands, everyone within 2.6 tiles gets the same drink, one picked a throw (Speedy, Hallucinating or Stasis for 15 s), and "PARTY!" over their heads; an empty bar gets no throws. `<Background>` is read now (it was always 0: the XML reader has no bytes). *Client:* each floor's ground is blended and flows as the map's does (`Ground::layers_on`, a cache per floor); floors' tops, faces and railings are worked out a 16-square chunk at a time and kept (`view::FloorCache`); railings have a top and a middle rail, sloping with a rising deck, a post at each corner once (`<RailDrop>` the drop that rails a ground, 0.1 over a pond; `<Parapet/>` a low stone wall instead); a ground with `<Slope/>` (bridge decks) slopes from square to square, its corners the mean of its neighbours' heights, with no step between; an edge with nothing beside it is a slab, never a wall to the ground; grounds with `<FaceDown/>` have walls down to the ground under them, and `<Column/>` (a tower's top) has walls down from under the balcony beside it, both drawn a floor at a time so what stands in front stays in front, with a band at each floor (`<Eave>` its colour), timber brackets under a balcony and a dark doorway at the foot of `<Doorway/>`; flat objects (the sunk portals), shadows under models, sinking in water, the Arena boards, the champions' plinths and falling petals go by their floor; the minimap shows our floor and the other floors' islands faded. A world with `<Background>7</Background>` (`sunset::SKY_SUNSET`) has the sunset sky behind everything (bands of blue into pink and peach, two layers of clouds drifting a pixel at a time, fixed as the camera moves and climbs, a shooting star every 20 s or so) and, under every island, its rocky underside: a cone of rock round its outline, soil then rock, hazier the deeper it goes; under bridges (`<Piers/>` grounds) piers fading into the haze, with cross beams under wood and arches under stone (`<Piers>stone</Piers>`) (`islands.rs`, worked out from the floors' squares, as an object would only come near the player). A `ShowEffect` 16 naming an object shows that object's picture arcing over (the barman's bottle). After a Goto to squares not yet sent, our height comes from the server's. *Art:* the rims (mossy rock, or dressed stone where paved: granite railings; soil over rock strata where they drop), the bridges' decks and rising decks a quarter of a tile a square (wood: vermilion railings, a dark beam; stone, with parapets), the pond's arched decks, the round tower (rough granite with arched windows, a pale cornice), its balcony's oak, its cap room (a model: eight timbered walls with lit windows, a teal cone, a gilded spire) and spiral steps, the bar (a model, open to the sky: shelves of bottles, counter, a beam with the SKY BAR sign and lanterns), its stools, the barman, the bottle, the telescope and the frogs: grounds 0x9D00 up, objects 0x9D80 up (`tools/nexus_garden/islands_types.json`). *Tests:* scripted runs (`--shot`, `--hold`, `--mouse-script`) open their window on the display Visual Studio Code is on (`--display-of <title>` for another window's). Tested on an isolated stack: entered `testnexus`, walked up the climbing bridge to the north island and round the spiral to the tower's top, teleported to every island (floors 1 to 4), the barman's drink caught the player in his bar (server log), the quest givers greeted, the realm portals and Realm 2's vortex showed in the shrine, at the camera's north-up and 45 degree angles; client and server tests pass. Changed again on 2026-11-04 (`..Context-Txts/3d-work/nexus-updates-p2.txt`): the pond's little bridges have the pond under them (`<Under>`: water, not sky) and a thin deck (`<Slab>`), railed only along their sides (a railing where the drop is at least `RAIL_DROP`, or over water); a band of sand between the pond's shallows and the grass, and no lanterns at its lobe; the forge turned to face the market's middle (`NI Smithy N`, the garden's model a half turn, `smithy_north`); the wooden bridges dip in a U (`dip`: easing down over `DIP_EASE` squares to a level middle `DIP` lower, their decks an eighth of a tile apart, `NI Wood Ramp 1` to `23`); the frogs 16 pixels, a red tongue in their animation; the bar has posts at its counter's ends with a lantern each and its sign on the counter; the tower's cap a two-tier pagoda; its top open over the stair's last three sectors (`STAIRWELL`), so the stair goes down as well as up; the stone bridge stands on its arches alone and the islands' undersides are columns of rock square by square (deeper further in, a spur now and then, each a shade apart; nothing for the sky to show through). *Client:* inside a tower (a `<Column/>` ground over us, or beside us under its stairwell) its walls and the floors above go see-through; what stands on a see-through floor fades with it, the floors above the first fainter still (`roof_alpha`), worked out once a frame (`Scene.roof`), and we're drawn faintly over them when they cover us (`GHOST_ALPHA`); `<StaySolid/>` ground stays solid only within `NEAR_SOLID` (1.5) of our height, so a stair's turn over our head fades; we interact with, and see the signs of, only what is on our floor (`World::on_my_floor`: the Arena boards and champions' plinths no longer show from the tower's foot); and a square with no floor at our height but one above or below it (a tower's core, a drop) blocks the way but no longer catches us at its corners (`is_full_occupy`), so walking up a stair beside its core doesn't snag. Tested on an isolated stack: up and down the spiral by its middle and by its inner and outer lanes, into the bar (the barman's drink landed), along both edges of the stone bridge, at both camera angles; client tests pass. A third pass the same day (`..Context-Txts/3d-work/nexus-updates-p3.txt`): a railing stops us (`World::railed`, shared with the view, and `movement`'s `railing_between`: the stairwell's edge at the tower's top drops less than a step but is railed); the tower's face is flat at its door (nothing of it west of the door's column); the floors' raised tops (a bridge's arch, a stair's steps) are drawn after their floor's own ground, lowest first, so the pond under a little bridge never shows over its deck; a sloped deck's corners come from the four squares round them alone (the bank's height where it lands, water left out), so it has no cracks and lands flush; the pond bridges' path is laid before their decks, so none is cut short; the rock under the islands is culled a face at a time and its soil band never cut to a sliver (a sliver read as facing away and dropped the rest of the face: the sky showed through under the rims); LAYERS carries the map's own squares too (level 0, as they were then), so the lowest floor's rock is worked out from all of it, not only what has come near us (both sides); the portals island is centred on the stone bridge (the vortex, torii, path and pagoda on column 112); the realms' caverns north of the vortex are turned round (`NI Realm Cavern`, the garden's with a `<Rotation>` of 180, which flat objects now honour; the world's `<RealmPortalNorth>`, RealmPortalMonitor), so each faces away from the shrine's middle; the chest deck's edge by the land is ragged and the grass blends over it (`NI Store Deck`, BlendPriority -2); the Support Bot stands in the spawn's middle; the barman speaks in the chat too, as Barman Kenji, with a few more lines of his own. Tested on an isolated stack: the stairwell's railing held, up and down the spiral, the rock under the portals island's rims whole, the pond bridges at 0, 57 and 126 degrees, a turned cavern, the barman in the chat; client tests pass (a new one for railings). Rebased onto `release/2.3.8` on 2026-11-04: `LAYERS` and `HEIGHT` moved to 132 and 133 (2.3.8 gave 126 and 127 to `/visit`); the Warcaller stands on the map's `Nexus Warcaller` tile where it has one (`community.Warcaller`; the islands' Arena court, on the sand by the Arena Leaderboard and the Herald), else where the garden has him; the Hall of Champions' monument and the telescope moved to the west of the tower's top, clear of the stairwell. A `ShowEffect` 16 naming an object draws that object arcing over for everyone, so the poison, the trap and other tossed items (`Player.UseItem`, which always named the item) now show the item itself, as the AIR client's ThrowProjectileEffect did. Outside worlds of stacked floors nothing else changes: every height is 0 (a player is made afresh in each world), so `DistTo` and the client's floor checks are as before; World's new lookups fall back to `Map` when `Levels` is null; the garden's map has none of the new markers, so its people stand where they did; the main Nexus's vault chests keep their Redis fields. Checked on an isolated stack in the garden Nexus, a realm and Oryx's Castle. The same day the islands became the Nexus: `Worlds.xml`'s `Nexus` loads `Exalt/Nexus Islands.jm` with `<Background>7</Background>`, `<VisibilityType>0</VisibilityType>`, `<Levels height="3"/>` and `<RealmPortalNorth>`, and `testnexus` is gone (Dev Test.bat's option 5 now opens `oldnexus`); the pond's little bridges are flat, a quarter of a tile over the water (`POND_DECK_LIFT`). The main Nexus opens the realms' portals itself on the islands' `Realm Portals` tiles and keeps the shared vault chests' Redis fields (the islands' chests carry the garden's castle tiles as their names), so what's in them stays. A 2.3.7 client ignores `LAYERS`, so until it updates (desktop clients look every five minutes and switch at the next portal; the browser client on its next load) it sees only the portals' floor of the Nexus; the AIR client can't show the islands at all. Checked on an isolated stack: arriving at the spawn, the realm portals, Realm 2's vortex and the Arena's pit opened by the Nexus itself, `/forge`, `/market`, `/champions` and `/goals`. Fixed on 2026-11-05, after #45 was reverted: the Divine Forge and the Enchanter said to stand by them when used (`DoomedEconomy.NearObject` looked only at the lowest floor's squares; now every floor's, the object's within `Entity.LevelReach` of our height); the market island's shop street was empty (`NexusMerchant.ExportStats` never calls the base, so no `Height` went out and the client put every stall on the lowest floor, out of sight; it sends its height now); the Hall of Champions' statues show from any floor (the court, the bridges, the stair), not only the tower's top; the spawn heals whoever stands on its squares or a step beside them, on its floor (`NexusWorld.OnSpawn`, `TileRegion.Spawn`: an invisible fountain, as the basins at the deck's corners are out of reach of its middle; the Support Bot says so); and the wooden bridges east and west arch as the garden's over its pond instead of dipping in a U (`arch` in `build_nexus_islands.py`: half a sine up `ARCH_RISE`, a tile, over the 13 squares; `NI Arch Deck EW 0`-`8`, the garden bridge's dark planks across the way, vermilion lacquered sides, no piers, `<NoUnderside/>`), with the garden bridge's taller railings and brass-capped posts: grounds may give `<RailHeight>` (else 0.4) and `<RailCap>` (a colour), which the client's railings honour. Checked on an isolated stack: selling at the forge on the market island, the shop street's stalls filled, across both arches, the champions' plaques from the court, the Healing effect on arriving at the spawn and none on the court; client and server tests pass. Changed again the same night, as the owner asked: the pond's little bridges are gone and the pond is wider (`POND_SCALE` 1.75 by 1.62), waded (it's shallow: speed 0.7) to the paths west, east and south; the storehouse, its deck and the four shared vault chests are gone (`NI Store Deck` and the `NI Pond Deck`s with them), the spawn island's south-east quarter now the south-west's mirrored after planting (`mirror_spawn`: ground, trees, flowers, lily pads and koi, never the deck, paths, lanterns, rims or markers); the main Nexus has no shared chests now, so what was in them stays in Redis under their castle tiles (`DbNexusChest`), reachable from nowhere until a map has chests named for those tiles again; the Champions Monument stands east of the cap room, north of the stairwell (179, 71); and the stone bridge has walls as the garden's stone bridges do: the client draws `<Parapet/>` as a wall `PARAPET_THICK` thick standing in from the drop, its faces lit and culled as walls, its ends closed where the next square along has none, a coping on top, in the side stone made paler (`PARAPET_PALE`), `<RailHeight>` high (0.6 on the stone bridge), and a lit stone lantern stands on the bridge head at each end of each wall (`bridge_lanterns`). Checked on an isolated stack: wading the pond south and walking the walled stone bridge at two camera angles, the south-east corner, and up the spiral to the monument. The shared vault chests came back on 2026-11-06, as the owner asked, in a vault yard on the spawn island's north shore, across the pond from the deck (`VAULT_YARD`, `VAULT_CHESTS` in `build_nexus_islands.py`): the garden's storehouse (`NG Storehouse`) with the four chests in a row before it on a paved yard, bamboo fences at its sides and two stone lanterns, open to the pond, which is waded to it as to the other shores. The chests carry the castle tiles as their names again (`build_nexus.CHESTS`), so `NexusWorld.LinkVaultChests` links them to the Redis fields they had and what was in them is back; `check` makes sure all four are there with those names. The north shore is off the mirrored south-east quarter, so the island stays symmetric. Map only (`Nexus Islands 1.jm`): the world server picks it up on its next deploy; no client change. Checked on an isolated stack: the server log found 4 vault chests, and a `--walk-to` across the pond showed the yard.

- **Idlers in the Nexus go back to the character screen** (2026-10-31; `Shared/NexusAfk.cs`, `Player.NexusAfk.cs`, `MoveHandler`; `Tests/NexusAfkTests.cs`): a player who stands still in the Nexus for `serverSettings.nexusAfkMinutes` (`wServer.json`, 20; 0 turns it off) gets a Failure (`MessageWithDisconnect`, "You were away for 20 minutes and have been returned to the character screen.") and is disconnected a second later, which saves the character and releases the account lock as any leaving does. Only a position change the client sends (`MoveHandler`, after `player.Move`) resets it; chat, trades, the Marketplace and other windows don't, nor does bumping into a wall. Only time in the `NexusWorld` counts (each world is a new `Player`, so leaving the Nexus starts afresh; the vault, a branch of the Nexus, is a world of its own and doesn't count). Admins (`account.admin`) are never sent away. The Rust client already took a Failure as final (no reconnecting to the Nexus, `game.refused`) and went back to the character list, but the socket's closing then replaced the server's words with "Disconnected: the server closed the connection"; `game.rs` now keeps the Failure's text, for every Failure. Older clients are sent away just the same, with the generic line. Tested on an isolated stack at 0.5 minutes: a still bot in the Nexus was sent away at 30 s and its character was alive and loadable straight after; a `--wander` bot in the Nexus and a still bot in a realm stayed connected for 75 s; the Rust client showed the message and asked for the character list.

- **The Nexus garden** (2026-10-30; `tools/build_nexus.py` for the map, `tools/build_nexus_garden.py`
  and `tools/nexus_garden/` for the art, `NexusVillagers`, `RealmPortalMonitor`, the Rust client's
  `petals.rs` and `GroundSize`): the castle Nexus is replaced by a Japanese garden village on an
  island (`Exalt/Nexus Garden.jm`, 136 by 108 tiles; it had a Halloween copy until 2026-10-31), laid out from the
  owner's sketch: a hexagon of land in a deep sea nobody can walk on, the spawn on a hexagonal
  island of deck in a wadeable koi pond with four railed bridges (wooden west and east, cobbled
  from its upper sides), the shrine of the realm portals north-west, the village north-east and
  east (shops as stall rows along a street in front of 3D houses, the forge court, the quest
  house, the guild's house, the market square, a storehouse yard with the shared vault chests),
  the Hall of Champions and the Arena court west, and a forest with a memorial south. *Art:*
  19 grounds (`NexusGardenGrounds.xml`), and 50 objects (`NexusGardenObjects.xml`, types 0x9A00 and
  0x9B00 up, kept in `tools/nexus_garden/types.json`): billboard trees and garden pieces, 3D OBJ
  models with a 64 by 64 texture each (houses, a storehouse, a pagoda, torii, railings and fences,
  `RS_ONLY_MODELS`; `nexus_garden/render.py` copies the client's model drawing for previews), the
  floor portals, seven villagers and a bee. A model's footprint is filled with invisible
  `NG Blocker`s. *Realm portals* sink into the floor: `NG Realm Cavern` for each realm on the
  shrine's four `Realm Portals` tiles, `NG Realm2 Vortex` on its `Realm2 Portal` tile (new
  `TileRegion`s `Realm2_Portal` and `Nexus_Waypoint`); both are `DrawOnGround` with
  `<GroundSize>` 4 and 6, which the Rust client draws that many tiles across, labels under them
  and enters from anywhere on them. Older clients don't know the new objects, so they see neither
  the portals nor the scenery until they update (`/realm` still works). *Villagers* (12) walk
  between the waypoints by a breadth-first path over walkable, dry tiles, wait, and talk to each
  other in balloons only (`*Bubble*`, which the Rust client now draws plain for non-enemies); *bees*
  (14) hover over the flower beds. Both are characters without `<Enemy/>` and `<Invincible/>`, so
  pets (`PetShoot` skips the invincible) and shots leave them be. *Petals:* grounds marked
  `<Petals/>` (the forest floor) let blossom fall in the Rust client, more the more of that ground
  is near. The healing fountains are stone basins (`NG Garden Basin`, also in NexusWorld's list).
  The shared vault chests carry their castle tiles as their names (`61_70`), which
  `NexusWorld.LinkVaultChests` uses as their Redis keys, so their items stay. Moved with the map:
  the Arena portal (30.5, 47.5; `DoomedWorlds.NexusPortals`), the Tinkerer and the Chronicler
  (`QuestGivers`), the Support Bot, its gifts' centre and its dungeon portal (`NexusGuide`), and
  the texts that give directions. `build_castle_maps.py` builds only the vault now; the
  `Nexus Castle` maps are gone. World server and client (the client for the new art, portals and
  petals).
  *Second pass, after the owner's reference images* (`..Context-Txts/30102026`): the buildings
  follow them: rose timber, shoji lit from within (OBJ faces in a `Glow` material, drawn
  unshaded), dark teal roofs whose eaves sweep up at the corners (`Mesh.roof`), verandas,
  railings, steps and hanging lanterns, on 128 by 128 textures (`NexusGardenModels128x128.png`).
  The client lights the garden's models harder (`<ModelContrast>`) and casts their shadows on the
  ground (`<ModelShadow>`, view.rs `draw_model_shadow`). New: a two-storey teahouse (the quest
  house), an open smithy round the Divine Forge (a furnace glowing under its chimney's smoke, the
  rafters bare over the forge; `SMITHY`), Amatsumara the smith god at his anvil (`NG Smith God`,
  his hammer swinging by the client's own `Animation` period, his grunts and lines from
  `NexusVillagers`), the elder cherry (64 pixels) in the dry garden north of the spawn, a tansu
  for the Armoire (`NG Armoire`, a `ReskinVendor`). The Name Changer and the Character Changer
  walk (`NG Name Changer` and `NG Character Changer`, their own sprites in walking frames, still
  their classes), each about its corner of the island; the twins Hana and Sora about the forest,
  Sora on Hana's trail. The XP gifts are XP ducks (`NG XP Duck`, the XP Gift's numbers) on the
  pond's tiles (`NexusGuide`, any tile whose ground sinks), and the Support Bot stands at size 90
  (Doomed Realms' pet is 40). The Arena's portal is a sand pit in the shrine's floor west of the
  vortex (`NG Arena Portal`, `DoomedWorlds.ArenaPortal` and `NexusPortals` at 34.5, 31.5; the old
  `Battle Arena Portal` is unused). Houses south of the street are turned to face it (` N`
  variants, `Rotation` 180).
  *Third pass:* the Divine Forge and the Enchanter are the smithy model's furnace and crystal
  altar, their objects invisible (`NG Divine Forge`, `NG Enchanter`, of the classes the client
  and DoomedEconomy/ImprintHandlers look for), so they turn with the camera; Amatsumara stands
  before the smithy. The teahouse is the Guild Hall (GUILD HALL painted on it; `NG Guild
  Register`, a notice board at its west side that shows its name, and `NG Guild Hall Door`,
  invisible, on its steps; a door must not be `Static`, or the map never makes it an entity and
  using it does nothing. The Halloween copy of the garden is gone, and the market's stalls take
  turns: roofed stalls, carts and tea benches under parasols). The market is a courtyard between
  two rows of stalls (`NG Yatai`, the `Market Stall` tiles in front); the Market Broker (`NG
  Market Broker`, made by MarketBroker at its start, found by /market where it is now), the
  Tinkerer and the Chronicler (`NG Tinkerer`, `NG Chronicler`, QuestGivers) walk about it, their
  sprites in walking frames (`NexusGardenChars16x16`); a static object that walks sets
  `Entity.Walks` so its moves keep its place in the collision map. The bridges are arched
  (`NG Arch Bridge`, `NG Stone Arch`, drawn under what's on them with the client's new
  `<DrawUnder>` for models); their deck tiles are `<Lift>` grounds (`NG Arch Deck 1-5`), which
  the Rust client raises whatever stands on them by (eased between tiles, view.rs `Scene::lift`),
  so players climb the arch. The west's leaderboard court is a dojo yard (a samurai statue,
  nobori, racks, straw dummies, a taiko, the dojo). The elder cherry is 192 pixels, its foot on
  petal-strewn gravel (`NG Petal Gravel`, `Petals`). The forest's gravestones are gone; the
  changers' walking frames move only their feet.
  *Fourth pass* (2026-10-31): the elder cherry has its own painter (`extras.elder_sakura`: a
  gnarled trunk on spreading roots, five limbs forking four times, clouds of blossom at their ends
  lit as one crown with a shaded layer behind, the branches showing between, 160 petals under it),
  and a ground's `<Petals>` can carry a strength (`petals.rs`: its text, 1 when empty, up to 3;
  thicker ground lets petals start higher): `NG Petal Gravel` under the elder is `3`. The weeping
  cherry is redrawn (`sprites.weeping_sakura`: a dome over a curtain of blossom, a shaded backing
  under lit tresses, open round the trunk; it read as a broken comb of lines). The paper lantern
  has a left-hanging twin (`NG Paper Lantern L`) for the right-hand end of each pair. The arched
  bridges are cut into 8 segments (was 18), the stone one's parapet one wall sloping with the
  deck rather than a stepped box per segment (136 faces, was 294; the wooden one 396, was 686).
  The house that stood on the forge court's path is gone (the other two north of the street move
  a tile east), and the market courtyard's sapling with it, out of the walkers' way. The Nexus
  Portal that dungeons leave (0x0712) shows the HUD's Nexus icon (`uiIcons16x16` cell 1). The
  forge's and the Enchanter's interact line is just "The Divine Workbench", and an Infernal
  recipe's potion-storage line no longer runs into the buttons (`forge.rs`: the sockets move up
  when there is one). The guild halls are gardens now too (see "Guilds", *Halls*). So is the
  vault (`tools/build_vault.py`, `Exalt/Vault Garden.jm` in Worlds.xml): an island in the shape
  of the old cellar, the 60 `Vault` tiles on stone pads in a raked-gravel garden beyond a torii
  with storehouses at its head, the `Gifting Chest` tiles in two bamboo-fenced tatami yards (26; 42 from 2026-11-22),
  the Potion Storage, the Armoire (`NG Armoire`), the Guild Chronicle and the Guild Hall Portal
  in a stone court, the spawn on a deck with the Glowing Portal of Cowardice, the Daily Quest
  Portal and the Training Dummy (5 east of the spawn, as before). The castle vault and its
  Halloween copy are gone, and with them `build_castle_maps.py`: what the builders share (ids,
  checks, `.jm` writing) is `tools/jm_maps.py`. In the Rust client blossom falls all over the
  vault and the guild halls whatever the ground (`petals::map_strength`, by map name). The Name
  Changer's button is just its price ("50,000 fame") beside the key, and the Quests button's and
  the inventory tabs' hover a one-line hint ("Quest log [J]", `hud::draw_key_hint`).

- **Assist credit: loot for healing and buffing** (2026-10-30; `Shared/resources/AssistCredit.cs` for the numbers, `logic/AssistCover.cs`, `Player.Assist.cs`, `DamageCounter.HitBy`/`GetLootCredit`/`DebuffedBy`, `Loots.Handle`, the hooks in `Player.UseItem.cs`, `Player.UseItem.Doomed.cs` and `Halo.cs`; `Tests/AssistCreditTests.cs`): loot went only to damage, so a healer who never shot got nothing. Now a player's ability heal of another player (HealNova, Vampire Blast, Magic Nova for MP, the Doomed halos; only what it actually restores, so a heal at full health covers nothing, and the window is `HealWindowMs` 5 s times the heal over a tenth of their max, at most 1) or buff on another (ConditionEffectAura, StatBoostAura, GenericActivate on players, Disco Lights; for the effect's duration, at most `MaxEffectWindowMs` 10 s; the Healing effect only on a player who isn't at full health) covers that player: each hit they land on an enemy meanwhile gives the helper `HelpRate` 0.5 of it as assist credit on that enemy. A debuff on an enemy (GenericActivate on enemies, Lightning's and poison grenades' condEffects) gives the debuffer `DebuffRate` 0.25 of the hits others land on it while it lasts. Healing or buffing yourself never counts. In `Loots.Handle` each player counts for `AssistCredit.Credit`: damage + assist credit capped at `MaxShare` 20% of `TotalDamage`, never above the top damage dealer's damage (unless they are that dealer); `TotalDamage` stays damage only, so damage dealers' shares, thresholds, chances and bags are as before, and helpers who never hit are now in the loot list. XP, fame, boss credit and quest kills already went to everyone near the kill. The quest damage list, `/dps`, MVP announcements and `DamageTakenTransition` still read damage only; a white bag's announcement says "damage and assists" when assist credit counted. Not counted: weapons' on-hit conditions, item procs, imprints and pets. **The quest damage list shows it** (`Player.SendQuestDamage`, `DamageCounter.GetAssistData`): `QuestDamageFull` (92) ends with everyone's counted assist credit (their loot credit less their damage, as `DamageHit`s: name, class, assist; most first) and ours, after what older clients read (the Rust client's decoder ignores bytes left over, and `Option` fields read them only when present, so an older client or server works with the other); the hitters list stays damage only. The Rust client (`game.rs`, `hud.rs` `hitter_row`) puts the assist on a player's row, or a row of its own for a helper who never hit, sorts by damage + assist, shows it as a green "+1,850" beside the damage (alone for a helper with no damage) with the share of the boss's health counting both, and keeps a boss in the history when we only helped. Client and server ship together for it (an older server just shows no assists). Tested on an isolated stack with `bsk-bot --fight` bots in a vault (a maxed Warrior with starter gear, a Priest and a Paladin with their weapons taken out of Redis) on spawned Stheno the Snake Queens: the Priest healing a Warrior who was taking damage got 1.7% to 20% (the cap) and its own soulbound bags, the Paladin's seal 20% on each kill; with the Warrior in god mode (never hurt) the Priest, healing only itself, got nothing on three kills; the Warrior's credit equalled its damage every time. The panel was checked in the Rust client (as the Warrior, `/smite`-ing a Stheno while the bots helped): the Paladin showed as "2. Sealone +944 5%".

- **Realms survive restarts and deploys** (2026-10-30; `RealmSnapshots.cs`, `RealmManager.Snapshot.cs`):
  see "Realm state across restarts". **`/uptime`** shows the game's uptime rather than the current
  world server's (`GameUptime.cs`; see "How often it rolls, and what "uptime" means").
- **The Marketplace** (2026-10-29; `Shared/database/market/MarketStore.cs`, `WorldServer/core/market/`,
  `MarketStall.cs`, `MarketHandlers.cs`, `MarketListings.cs`, `/sell`, `/market`; the Rust client's
  `market.rs`): players list items from their inventory or vault for fame at the Market Broker
  (`MarketNPC`, the old invisible "Market Object" 0x4970) in the Nexus's market square, and the
  square's stalls (the `Market Stall` region, `MarketStalls`) show the listings (the Broker, a static map object, greets players who come near: `MarketBroker`), newest first, in
  turns of 30 s. Every change is one Lua script in Redis (`MarketStore`): a listing takes the item
  from the character (only while the account's lock token is the caller's) or from a vault chest
  (only if the chest is as the server read it); a purchase checks the listing, its item type and
  price and the buyer's fame, removes the listing, moves the fame (the seller is credited 95% even
  offline, on `fame` and `totalFame`) and delivers the item to the buyer's character or, when it's
  full or the character isn't the one locked, to their Marketplace box (`market.box.<acc>`, with
  imprints). So exactly one of buy, take back and expiry wins, and nothing is copied or lost if a
  server dies between steps. Fame read from Redis is cached without being marked dirty
  (`RedisObject.SetStored`, `DbAccount.StoredFame`), so a save can't write stale fame over a sale.
  The listings are cached by the world server and read again only when `market.version` moves (at
  most once a second); actions and views are rate limited per player. 10 listings per player, 5%
  tax, 1 to 7 days (3 by default), 1 to 10,000,000 fame; expired listings go to the seller's box,
  with news on their next visit to the Nexus (`Channel.Market` tells a seller online at once).
  Messages 121-125 (`MarketBrowse`, `MarketListings`, `MarketSell`, `MarketAct`, `MarketResult`) are
  the new window's; the old market messages (76-85) still work for older clients, on the same
  service. Tests: `source/Tests/MarketStoreTests.cs` (each starts a Redis of its own; CI installs
  `redis-server`). World server and client.
- **More Marketplace listing slots for fame** (2026-11-04; `Marketplace.BuySlot`, `MarketStore.BuySlot`,
  `DbAccount.MarketSlots`; the Rust client's `market.rs`): on top of `Marketplace.MaxListings`
  (10) an account can buy up to `MaxExtraSlots` (10) more, the first for `SlotPriceStep` (500)
  fame and each after it 500 more than the last (5,000 for the tenth, 27,500 in all). The count is
  the `marketSlots` field of `account.<id>`, written only by one Lua script that checks the slots
  the price was set for and the fame, takes the fame and raises the count together; the server keeps
  both with `SetStored`, so a save can't write them back stale. The listing scripts get the
  account's own limit (`Marketplace.Limit`). `MarketListings` sends that limit and, last, the next
  slot's price (an int, 0 when there are none left; older clients stop reading before it), and
  `MarketAct` action 4 buys one at the price the window showed (an older server answers "Unknown
  action."). The Sell tab shows the price beside "listings in use" (two clicks, as Buy), and My
  listings pages when the listings don't fit. Tested on an isolated stack: a purchase took 500
  fame and raised the limit to 11 with the next at 1,000; too little fame was refused with the
  price; at 20 the button is gone. World server and client.
- **The Nexus reworked around the market** (2026-10-29; `tools/build_castle_maps.py`,
  `MerchantLists.cs`, `NexusWorld`, `NexusMerchant`, `DoomedWorlds.NexusPortals`, `/forge`,
  `/market`, `NexusGuide`): the south yard and the forge hall are gone. The forge court (Divine Forge
  and Enchanter) and the Arena court (portal, now at 54.5, 28.5, and leaderboard) stand either side
  of the road between the spawn and the keep, the market square (Broker and two pavilions of 8
  stalls) fills the courtyard south of the spawn, the castle lost its south-west corner and south
  yard (97 by 88 tiles, was 92 high), and a crystal court (amethysts on plinths either side of a cross of lanes, `CRYSTAL_COURTS`) fills the east ward's north side. Every shop has
  fewer stalls than items now and rotates through them (`MerchantData.Rotates`: 3-6 minutes an
  item, as the pet generators did), so the wards are half the size. `/forge` and `/market` put you
  in front of the forge and the Broker.
- **Deploys from GitHub, and Docker** (2026-10-29; `.github/workflows/`, `deploy/deploy.py`,
  `deploy/ci_setup.py`, `deploy/remote/install-client.sh`, `docker/`, `docker-compose.yml`): merges
  to `main` deploy by themselves once `DEPLOY_ENABLED` is on, and pull requests get CI (see
  "Deploying from GitHub"); the stack runs in containers for testing (see "Docker"). `deploy.py`
  gained `--fetch-from-server`, `--publish-only`, `--client-only` and `--dry-run`, and holds a lock
  on the VPS while it installs. `install.sh` keeps the Discord bot's settings when a deploy brings
  none. The account server takes `BSK_LAN_ADDRESS`. `client/src/.../miniDungeonHub.xml` is now
  `MiniDungeonHub.xml`, as the client's manifest names it (a web build on Linux couldn't find it).
  Turned on with 2.3.2, which it deployed; since then client releases move only as what's new
  (`bsk-publish --known`, `deploy/remote/add-releases.sh`), and a PC deploy fetches the release
  files GitHub published before it uploads.
- **The Hall of Champions** (2026-10-29; `Shared/champions/`, `App/ChampionsService.cs`,
  `App/Controllers/ChampionsController.cs`, `WorldServer/core/champions/ChampionCache.cs`,
  `Player.Champions.cs`, `Command.Champions.cs`, the client's `champions.rs`, `source/Tests/ChampionsTests.cs`):
  the living's leaderboard, beside the Legends. Nine boards (`ChampionBoards.All`, in `ChampionTab`'s
  order, which Redis keeps): Fame (each account's best living character's fame), Stars (class stars from
  `classStats.<id>`, tiebreak the classes' best fame together), Achievements (`QuestBook.Points` from
  the account's `progress`), Arena Solo (each account's best run alone in `doomed.arenaLeaderboard`, by the
  players' names through `names`; tiebreak the quicker run), Arena Group (a place per group, the
  same players in any order at their best run, `ChampionRanked.Members`; a run with a player who
  isn't ranked doesn't count; every member holds the place, the best one when in several; the
  XML's `<Entry>` then has a `<Member>` per player, the statue and podium show them all), Weekly Fame and Weekly Dungeons
  (`champions:week:<QuestPeriods.WeekKey>:<board>` sorted sets, added to by the world servers from the
  quest events `fame` and `dungeon`, kept per player and written every 5 s (a dungeon at once) and on
  leaving, where `Client.Save` waits until Redis has them, so a restart or a deploy's hand-over keeps
  every count and a crash loses a few seconds at most; counts go to the week they were earned in;
  kept three weeks), Guild Living and Guild Dead (see Guilds below). Guests, banned, hidden and admin accounts (`rank` 6 or the `admin` flag) aren't ranked; ties go to the tiebreak, then the
  lower account id. *Ranking:* the account server (one instance) ranks every 5 minutes on a timer,
  in pipelined batches of 200 accounts, re-reading only accounts whose `lastSeen` moved (and all of
  them hourly or when asked); about 45 ms for the test data. It keeps the result in memory for
  `POST /champions/board` (`name` for the viewer's own places; XML: each board's description,
  rewards and top 10 with their best living character) and writes `champions:rewards` (account id ->
  `board:place,...`, replaced with a RENAME) and `champions:board` (the top 10s as JSON) for the
  world servers. *Rewards* (#1 / #2-3 / #4-10): Fame +3/2/1% loot; Stars a gold/silver/bronze
  glow (under a `/glow` chosen, over the Legends' red); Achievements a gold/silver/bronze chat name
  colour (over the rank colour, never written to the account); the player can pick either source
  instead in the Rust client's Customize window (`Shared/champions/LookChoice.cs`, see "Customize"); each Arena board +15/10/5% of each Arena wave's
  fame pot (the two add up, to +30%); Weekly Fame +10/6/3% experience (`DamageCounter`, so fame at 20); Weekly Dungeons
  +3/2/1% loot anywhere but a `RealmWorld`. Board loot is capped at +4% together
  (`ChampionBoards.LootCap`, `LootBoosts.Total`'s new `champion` share), the Legends' 1% on top.
  `ChampionCache` reads both keys once a minute on a pool thread; players look at it every 5 s and
  get their glow, colour and a chat line when a place changes, so losing one ends its reward within
  about a minute. `/boosts` lists them; `/champions` (anyone) shows each top three and your places;
  `/championsadmin refresh | reload | week <hours> | add <fame|dungeons> <n>` (admins) ranks at once,
  re-reads, moves the weekly boards' clock for every server (`champions:clockHours`) or counts on
  you (through the same counter as real fame and dungeons). *The Nexus:* `Champions Monument` (0x4989, class `ChampionsBoard`) and `Champion Statue`
  (0x498a, class `ChampionStatue`, its board in the map's `name:<board id>`), art from
  `tools/draw_champions.py` (`Champions32x32.png`, a Rust-only sheet in `gen_rs_manifest.py`),
  placed by `tools/build_castle_maps.py` (`CHAMPIONS`, `CHAMPION_STATUES`) in the east ward's south
  half. The client draws each board's #1 on their plinth with a plaque, fetching the board on entering
  the Nexus and every minute there (so the champions stand on their plinths before one is in sight); the monument (and a statue, at its board) opens the
  window; `--champions <board>` opens it in tests. No game message changed: an old client sees the
  monument and statues as plain objects and gets every reward (only the window and statues need the
  new client). Tested: `dotnet test source/Tests`, `cargo test`; on an isolated stack with seeded
  accounts, every board ranked, the window and statues drawn, rewards in `/boosts`, a place gained
  while online (notice and glow within about 30 s) and the weekly reset ending a reward. Both
  servers and the client need redeploying.
- **Guilds** (2026-10-29; `Shared/database/guild/GuildHalls.cs` (the rules), `DbGuildVault.cs`,
  `WorldServer/core/worlds/impl/GuildHallWorld.cs`, `GuildMerchant.cs`, `Command.Guild.cs`,
  `tools/build_guild_halls.py`, `source/Tests/GuildHallsTests.cs`): *Buffs:* every member gets the
  guild hall's buffs wherever they are (`GuildHalls.BuffsOf`, a `HallBuffs`): loot +1/1.5/2/3%
  (`LootBoosts.Total`'s `guild`), experience +0/5/10/15% (`DamageCounter`, after the champions'),
  health and mana +0/20/40/60 and vitality and wisdom +0/0/2/4 (`BoostStatManager`, beside the
  imprints). `Player.GuildHall` is read with the guild on entering a world and set by
  `Player.SetGuildHall` (which recalculates the stats) on making, joining, leaving or being removed
  from a guild and, for the guild's online members on this world server, when it buys a hall
  (`GuildHallWorld.Announce`'s `hall`). `/boosts`, `/ginfo`, the upgrade's line and the guild window
  (`<Buffs>`, `<NextBuffs>`) show them. *Halls:* the four `Guild Hall 1-4`
  maps are drawn by `build_guild_halls.py`, since 2026-10-31 as gardens from the Nexus garden's
  parts (until then in the castle look), each its own shape (an octagon, a cross, a
  hexagon, a long hall with a round head), with 2/4/6/8 Vault Chests in a bamboo-fenced yard, the
  board (`NG Guild Board`, class GuildBoard) and chronicle on a dais before the teahouse, the portals
  by the spawn, a training yard from 2 (Training Dummies; `DisableShooting` is off in the halls so
  they can be shot), the Armoire (`NG Armoire`) and Potion Storage from 3 with a koi pond, and from
  4 the Nexus's smithy (`build_nexus.smithy`) with the Divine Forge and Enchanter (they work by
  standing near them, as in the Nexus). Guild halls are `GuildHallWorld`s, opened under the Nexus on its thread
  (`GuildHallWorld.Open`, from the Guild Hall Portal and `/ghall`, which did nothing before) by
  `WorldManager.CreateGuildHall`; closing an old hall no longer unmaps the guild's newer one.
  *Upgrades:* the Guild Hall Upgrade (0x0736-0x0738) is `<Static/>`, so the map held it as a tile
  object nobody could buy from; the hall now swaps it for a `GuildMerchant` entity. A Leader or the
  Founder buys it for guild fame (10,000 / 30,000 / 75,000, `GuildHalls.UpgradePrice`; was 10k / 100k /
  250k, and the XML's price and description changed in both copies); everyone in the hall moves into
  the new one at once (`GuildHallWorld.MoveTo`) and the guild's online members get a line. The old
  +5% `guildLootBoost` per upgrade was never read and is no longer added. *Vault:* the hall's chests
  are linked (`Container.LinkToDb(wait: true)`) to the hash `guildVault.<guildId>`, fields
  `items.<n>`/`datas.<n>`, n counted top to bottom then left to right, so an upgrade keeps every item
  in the same chest. Initiates (`GuildRank` 0) can put in, Members (10) and up take out
  (`InvSwapHandler`; `MessageHandlers.CanTakeFrom` for drops and the rest); only the guild's own
  members may use it. Every move goes on `guildVault.<guildId>.log` (`time|name|+ or -|item`, last
  100, `/gvault`). During a rolling deploy two world servers may each run the guild's hall, so a
  chest is checked against Redis before each move (a changed chest takes Redis's items and refuses
  the move once) and every 2 s while anyone is in, and each change is saved before it's confirmed.
  *Boards:* Guild Living and Guild Dead in the Hall of Champions (`ChampionTab` 7 and 8, +2/1/0.5% loot
  for every member, in the loot cap). Living sums the living characters' fame of the guild's ranked
  members (by the account's `guildId`) whose `lastSeen` is within 14 days (`ChampionRanked.Away` for
  the rest); Dead is `champions:guildDead:<year>` (guild id -> fame), added to by `Database.Death`
  beside the guild's `totalFame`, so it starts afresh on 1 January (the champions clock's year); the
  first ranking seeds the current year with each guild's `totalFame` (`champions:guildDead:seeded`).
  Each guild place has its members in `ChampionRanked.Roster` (they all hold it; the XML `<Entry>`
  gets `guild="<members>"`, and `<Champions yearReset>` / `<Board yearly="1">`). *Guild window:*
  `/guild/listMembers` adds `Level`, `VaultSlots`, `VaultUsed`, `NextPrice`, `LootBoost`,
  `LivingBoard`/`DeadBoard` (rank, fame) and each member's `Alive` or `Away`; the Rust client shows
  them above the member list, an older client ignores them. `/ginfo` shows it all in the chat. The
  Nexus's Hall of Champions has nine plinths. The test bot gained `--vault` (put, take, upgrade, goto,
  wait). Tested: `dotnet test source/Tests`, `cargo test`; on an isolated stack with bots: the hall
  opens, a Founder puts in, an Initiate is refused taking but can put in, a chest changed in Redis
  behind the server's back is taken from as Redis has it, the upgrade moves both players into Hall 2
  with the vault, a member's death adds to this year's Guild Dead, a member last seen 30 days ago is
  away and left out of Guild Living, and the window, tabs and halls drawn in the client. The buffs:
  `/boosts` lists Hall 2's, buying Hall 3 gives a member in the Nexus its buffs at once, and `/stats`
  shows +40 health and mana and +2 vitality and wisdom at Hall 3 against Hall 1.
- **Arena Leaderboard: solo and group runs apart** (2026-10-29; `DbArenaRuns`, `ArenaController`,
  `/leaderboard`, the client's `npc.rs`): a run with one player is solo (`DbArenaRun.Solo`).
  `POST /arena/leaderboard` takes `players=solo|group` (older clients send neither and get every run,
  as before); the Nexus trophy's window has Solo and Group tabs, and `/leaderboard` lists both. The
  trophy's sign still shows the best run of all. Account server, world server and client.
- **The Nexus market wards, compacted** (2026-10-29; `tools/build_castle_maps.py`, `MerchantLists.cs`):
  the Enchanted Keys pavilion (`Store_4`, empty since its keys were removed) is gone; Large and Small
  Cloths (`Store_6`, `Store_7`) are folded into Clothing Dyes and Accessory Dyes (`Store_8`
  "Clothing", `Store_9` "Accessories"), whose stalls rotate through both; the pet generators moved
  into the west ward and the consumables north of the street, leaving the east ward's south half to
  the Hall of Champions.

- **Static objects tick once a tick** (2026-10-28; `World.UpdateLogic`): a `StaticObject` (a `GameObject` with a behaviour: dungeon controllers, activators, spawners, ability effects such as `Battalion Banner Effect` or `Wisp of Life`) is in `StaticObjects` and, for collision, in `EnemiesCollision`, and was ticked from both, so its timers, cooldowns, `Decay` and movement ran at double speed while a player was near (once with none). The enemy-chunk loop now skips anything that isn't an `Enemy`; static objects tick only in their own loop, at the speed written. What changes (about 45 behaviours, none found tuned around the bug except the `LH Vial Effect` comment): ability effects last their written time (Battalion Banner 4 s, the wisps 5 s as their effects already did, Elysian Halo 5 s at a volley a second, Dark Enchantment Orb 4 s, Eye of Marble 4.5 s: the same hits over twice the time); `md1 Lava Makers` lava stays 5 s (twice the lava in Shaitan's fight); `Pillar of Heaven` fires every 1.6 s (was 0.8 s); `LH Vial Effect` closes after 5 minutes; dungeon controllers' 1-3 s watch timers, the Shatters' blobomb makers and bridge pieces, the Lost Halls' pillar summoner and rift spawner and the `Parrot Cage` all run at their written pace. Tested: `dotnet test source/Tests`; on an isolated stack a spawned `LH Vial Effect`'s two taunts came 240 s apart. World server only.
- **The Lost Halls** (2026-10-28; `tools/build_lost_halls.py`, `BehaviorDb.LostHallsRooms.cs`, `BehaviorDb.LostHalls.cs`, `source/Tests/LostHallsTests.cs`): the dungeon had the 2017 original's assets and the Marble Colossus's fight, on a fixed grid of empty rooms. The script builds `Lost Halls.jm` from rooms of the original's kinds on a grid of 7-wide halls, and `Dungeons.xml` gives the world a `<RandomLayout passage="7" corridor="5">` with `LH Monster Spawner` as the goal, so each run joins a share of them (half, three quarters or all 15) in a new tree, the Colossus room at the end of a branch: the Crusade (`LH Commander of the Crusade` and his soldiers, shipwrights and explorers), Oryx's army (`LH Champion of Oryx`, swordsmen, armorbearers that guard him, admirals), the Grotto (pools, bats and rats that leave their still teeth, slimes, the `LH Grotto Blob` that calls slimes), the Golems (Anger, Fear and Sorrow; the `LH Tormented Golem` can't be hurt while one of them stands), the Ghost Bridges (a 9-wide cross over a pit, two pairs of invincible `LH Spectral Sentry S`/`E` pacing over it), the `LH Agonized Titan`, the trap halls (`LH Grenade Trap`s that burst 1.5 s after a player steps by, `LH Wall Trap N`/`S`/`E`/`W` arrow slits firing across while a player is within 9) and the pot room (`LH Pot 1`-`7`, stat potion drops, a third turning into an `LH Evil Spirit 1`). The Colossus room's controller (`LH Monster Spawner`, invisible) orders its four `LH Marble Defender Activator`s to raise their `LH Marble Defender`s when a player comes within 10 tiles; when they have fallen it spawns the Marble Colossus at once (so `World.BossDied` sees a boss and opens no Realm Portal), or one time in four announces and places `LH Cult Portal` instead (the Cultist Hideout, `BehaviorDb.Cult.cs`). When the Colossus is gone it places `LH Vial Effect` (the Void's mark, which the Vial of Pure Darkness turns into the Void's portal), with a broadcast, for 5 minutes. Colossus fixes: `ScaleHP2(20)`, base health 150,000 (was 250,000), its heal at 10% restores 50,000 instead of all of it (`Timed` runs its children at once, so the heal came straight away), and `PR-21-B` leaves on a timer as its sibling phases do (it waited to stand still at its spawn, which it could fail to reach, invulnerable until then). Entering `P-D` (its death) it clears its rocks, pillars and their summoners, marble cores and lasers within 40 tiles (`RemoveEntity` by name; Rock 11 and the cores had nothing ending them, so they kept circling the anchor and firing spirals after it was gone); `LostHallsTests.ColossusClearsItsMinionsAsItDies` checks that everything it spawns is covered. Its loot is laid out as Oryx 3's: sure Life, Mana, Attack and Defense at 1% of the damage; the other stat potions, Ring of Decades 2%, Magical Lodestone 1.5% and Sword of the Colossus, Breastplate of New Life and Marble Seal 0.4% each (were 0.125%) at 3%; T13-14 weapons, T13-15 armour and T6-7 abilities and rings at 5%. The rooms' leaders roll `HallsLeader` (T12-14, T5-6, stat potions) and their monsters `HallsMinion`; the Tormented Golem adds the Lost Golem set (`TricksterST0`-`3`, 1% each, the pots 0.3%). Both copies of the objects XML: Marble Defender 72,500 to 20,000, Agonized Titan 72,500 to 25,000, Tormented Golem's defence 1,000 to 35. `/tq <object id>` (admins) teleports to the nearest object of that id, and the random layout's log line says where its goals landed, for finding the Colossus room on a test stack. Tested: `LostHallsTests` builds 40 layouts (all succeed, 6-9 kinds of room, the Colossus room reachable from the spawn) and checks every monster the map places has a behaviour; on an isolated stack with `bsk-bot`, `/god`, `/tq` and `/smite`, runs through the defenders into both branches: the Colossus fought through every phase to its death, leaving the Void's mark and one Realm Portal, and the Cultist Hideout's portal with the dungeon counted cleared; the pots broke into loot and Evil Spirits. World server only.
- **The Cultist Hideout and the Void** (2026-10-28; `BehaviorDb.Cult.cs`, `BehaviorDb.Void.cs`, `tools/build_cult.py`): both came with the Lost Halls assets (the 2017 originals' maps, monsters, projectiles and items) but nothing behaved, and the Void had no world.
  - *Maps* (`tools/build_cult.py`, from `tools/cult/*.base.jm`, the original layouts): 18 packs of followers (`LH Red`/`Blue`/`Yellow`/`White`/`Purple`/`Black`/`Green Cultist`, "Follower of" Malus, Basaran, Gaius, Dirge, Argus, Valus, Phaedra) and demons (`LH Fire`/`Ice`/`Lightning Demon`) down the hideout's halls, two in its dead ends; in the ritual hall the 7 x 7 pentagram (`LH Pent 1`-`49`), candles, props and `LH Cult Controller` below it. The Void gets a Spawn region on the platform's south edge and `LH Void Controller` at its centre; `The Void` is a new world in `Dungeons.xml`.
  - *The cult*: the controller greets players within 13 tiles and tosses Malus (`LH Malus`, invulnerable throughout) to the pentagram's centre; he tosses Argus, Gaius, Basaran and Dirge onto its points, dark shapes (alt texture 1, invulnerable, an odd shot) until he wakes each in turn (`OrderOnce`, the next when one is gone). Each fights with its own bolt (unstable, paralysing, slowing, silencing), calls followers of its colour and calls for help below 30%. Then Molek (charges, leaves `LH Molek Flame`s that burn for 6 s), then Balaam (three bolts; `TossOnDeath` his heads `LH Balaam 1`-`3`, one bolt each), then Malus becomes `LH Malus 2` (130,000 health, `ScaleHP2(20)` like every boss here): 8 s each of his fire and each cultist's power (alt textures 2-5 are Malus with Argus', Basaran's, Gaius' and Dirge's), all at once below 20%. A tossed monster lands 1.5 s after the throw, so Malus waits 2.5 s, and for Balaam's heads to appear, before looking for them gone.
  - *The Void Entity* (400,000 health): rises (alt textures 18-29), four phases of its own projectiles; at 75% and 50% `ReturnToSpawn` and throws `LH Void Entity N`/`E`/`S`/`W` (invincible, `Decay(25000)`) onto the landmarks 18.5 tiles out, which fire lasers, shots and vortices inwards; Void Fragments, Shades and a Greater Void Shade come and go. The controller `Spawn`s it with `spawnedByBehav: false`: a behaviour's spawn drops no loot (`Loots.Handle`).
  - *Loot* (at or below Oryx 3-5's): Malus 2: potions (Life 1, Mana 0.5, Attack and Defense 1), T12-14 gear, the Vial of Pure Darkness (`OnePlayerLoot` 50% for one player, 3% for each other) and the four cult items at 0.3% each (Staff of Unholy Sacrifice, Skull of Corrupted Souls, Ritual Robe, Bloodshed Ring). The Void Entity: potions (Life, Mana, Attack, Defense 1; Vitality, Wisdom 0.5), T13-14 gear, Bow of the Void, Quiver of the Shadows, Armor of Nil and Sourcestone at 0.4% each. Followers and demons: small potion and tier chances. Item pass (both copies of the equipment XML): Quiver of the Shadows 5 arrows of 400-500 armour-piercing to 3 (1.7 times the T8 quiver, now about 1.1 with the piercing); Staff of Unholy Sacrifice 130-155 to 100-120 (1.6 times the T14 staff, now 1.27; it shoots backwards). The Void Blade (Toxic Sewers) isn't the Void's.
  - *From the Lost Halls*: the Lost Halls' own work places `LH Cult Portal` and, where the Marble Colossus falls, `LH Vial Effect` (invisible). The vial's `ChangeObject` (only in the Lost Halls, within 25 tiles) turns it into `LH Void Portal`, announced as "The Void has been opened by ..." (`customString`); its description says where to use it. In `BehaviorDb.LostHalls.cs`, the Colossus's `PR-D` (below 5%) went back to `C-4`, never to its death state `P-D`, with a permanent Invulnerable: it now goes to `P-D`. **Still broken, from before:** after its heal (`P-18`) the Colossus takes no damage at all in `P-19` (a `/smite` reports 0, so Invincible, Paused or Stasis, not Invulnerable), so it can't be killed yet; the Cult Key (Bazaar) still opens the hideout.
  - The wiki's dungeons list takes Malus 2 and the Void Entity as the bosses (`BOSS_OVERRIDE`) and says how a world opened by an item's `ChangeObject` on a mark (not a locked portal) opens.
  - Tested on an isolated stack with `bsk-bot` and `/smite`: the whole hideout fight in order, one Realm Portal and Malus' loot bag; the Void's four phases and projections, loot bags and one Realm Portal; both portals entered by the bot; in the Rust client, the vial refused in the Nexus (and kept) and, beside an `LH Vial Effect` in the Lost Halls, spent and turned into the Void's portal. World server and the client's equipment XML (tooltips) ship together.
- **One Realm 2 at a time, its portal gone when it closes; chat size; waystone arrivals** (2026-10-28):
  - *The Nexus's Realm 2 stays up* (`RealmWorld.HasNexusPortal`, `World.Persist`): the `Realm 2`
    world doesn't persist (key-opened ones go once empty), so the Nexus's own was removed a minute
    after its last player left (`World.IsPastLifetime`), without `CloseRealm`: its portal stayed in
    the Nexus leading to a world that was gone, and `CreateRealm2IfNone` never built another. Setting
    `HasNexusPortal` now makes the world persist, as the realms' resource does, until it closes
    (`FlagForClose` comes before `Persist`). `WorldManager.RemoveWorld` also removes a realm's Nexus
    portal, whatever removed it, so a portal never outlives its world.
  - */realm2* (`Command.Realm2`, `RealmPortalMonitor.Realm2`): outside a Realm 2 it takes you into the
    Nexus's (the one its portal leads to, not closed), or says it's still being built; it no longer
    builds a Realm 2 of its own, so there's only ever the one behind the Nexus portal (a Realm 2 Key,
    which nothing drops, still opens its own).
  - *Waystone arrivals* (`RealmManager.LayoutWelcome`): a player entering a Realm 2 beside a
    waystone (`ArrivalPoint`, within `BeaconRadius`) is `Invulnerable` for 3 s; teleporting to one
    already gave 2.5 s (`Player.Teleport`, as for any teleport).
  - *Chat size* (`Settings::chat_size`, `chatSize` in the settings, `CHAT_MIN` 0.5 to `CHAT_MAX` 1.5;
    `hud::draw_chat`): a slider on Options, Visuals scaling the chat's text, its widest (620 px) and
    its height (0.4 of the window, at most 0.6), so its rows stay as many. Client only.
  - Tested on an isolated stack with `bsk-bot`: `/realm2` from the Nexus went into the Nexus's Realm
    2 (game 2) twice, more than a minute apart with it empty, and no other Realm 2 was built;
    `/closerealm` there removed its portal, the Nexus built the next at once, and `/realm2` then went
    into that one (game 3). The waystone arrival was built and read through, not tried in game (it
    needs two events defeated).

- **Shatters bridge obelisks stuck invulnerable** (2026-10-28; `BehaviorDb.Shatters.cs`, `Tests/BehaviorStatesTests.cs`): the four Titanums (`shtrs Bridge Obelisk A`, `B`, `D`, `E`) are only hurt when the invisible `shtrs obelisk controller` orders them out of `Shoot`, every 17 s on the `shtrs obelisk timer`. The controller's root state holds Invincible, but its `leavemychecksalone` state set Invincible again, and `ConditionEffectBehavior.OnStateExit` takes an effect off when its state is left, the root's with it: after one cycle the controller was a 10,000-health enemy in the middle of the bridge, shots and abilities killed it, and the Titanums still alive stayed in `Shoot`, invulnerable, so the Bridge Sentinel never woke. `leavemychecksalone` no longer sets it; the `shtrs blobomb maker` and `shtrs Lava Souls maker` lost their (permanent) Invincible the same way from their `Idle` states and are fixed too. `BehaviorStatesTests.NoStateSetsAnEffectItsParentHolds` fails on any state that sets an effect a parent state holds, apart from 26 monsters that already did (`Known`): some rely on it (the Hive's Queen Bee is only hurt because its root's Invulnerable goes when `idle` is left), so `ConditionEffectBehavior` is unchanged. Both BehaviorDb tests run in one xunit collection, as `BehaviorDb.Initialize` refuses two at once. Tested on an isolated stack with an admin bot and `/smite`: before, the controller died in its first vulnerable stretch; after, it survives and the bridge, the Twilight Archmage and the Forgotten King's fights end. World server only.
- **/forge goes to the forge** (2026-10-28; `ForgeCommand` in `DoomedEconomyCommands.cs`, `LoadHandler`): in the Nexus it teleports the player (no cooldown, as `/nexus` has none) two tiles in front of the Divine Forge (south of its tile, a random one of the three free tiles there; else the nearest free tile within its reach); from anywhere else it reconnects them to the Nexus and `LoadHandler` places them there (`ForgeCommand.ArrivalSpot`, a pending trip good for a minute, as `/godlands` does). Refused nowhere, like `/nexus`. Tested on an isolated stack with `bsk-bot` from the Nexus, a realm, a dungeon (Pirate Cave), the Arena and the vault. Server only.
- **Vault window** (2026-10-28; `VaultContentsHandler.cs`, `client-rs/app/src/vault.rs`,
  `InvSwapHandler.OwnVaultSwap`): in their own vault, players see every vault chest in one window,
  opened by the HUD's chest button (beside Quests, shown only in a vault) or K (`vaultView` in
  Options, only in a vault), and move items without walking to the chests: drags between chests
  and to and from the HUD's inventory (whose slots the window takes while open), and a click sends
  an item across. It asks with `VAULT_CONTENTS_REQUEST` (114) on opening and after each move; the
  server answers `VAULT_CONTENTS` (115): each chest's object id and position (-1 unless the player
  is in their own vault) and each item's chest, slot, type and imprints, read from the live chests
  (`VaultWorld.VaultChests`, by chest number) in the vault and from Redis (`ForgeVault.Peek`)
  elsewhere. Moves are ordinary `InvSwap`s with all their checks; `OwnVaultSwap` lifts only the
  1-tile distance check, and only when both sides are the player or a chest their own vault made for
  them, in that vault. A client whose server doesn't answer within 5 s stops asking for that
  connection, so an older server never counts it as packet spam. A right-click marks a chest in
  the world. Gift chests come after the vault chests (`VaultWorld.GiftChests`, the ones still
  holding something; elsewhere the account's `gifts` eight to a chest), flagged in each chest's
  entry, and in the vault the gifts no gift chest holds after them (`VaultWorld.WaitingGifts`,
  eight to a chest with no object id; since 2026-11-22, when an emptied gift chest started
  refilling with them, `VaultWorld.Refill`, and the vault got 42 gift chests); items only come out of them (`ValidateEntities`), and the client only drops them into an
  empty inventory slot. **Sort by** lays the items out chest by chest or as one grid by type, tier
  (`forge::order`) or name, each marked with its chest's number.
- **One portal per boss** (2026-10-28; `source/Tests/PortalSourcesTests.cs`): three bosses placed the same portal twice. The Ghost Ship's death set piece (`Setpieces/Ghost Ship/Death.jm`, on its spawn point) holds the Davy Jones' Locker portal, and a `DropPortalOnDeath` of the same portal (2026-10-11) put a second where it died: the drop is gone, so the one portal stays on the island, open until the realm closes, as upstream. The Royal Cnidarian had `RealmPortalDrop` and a `DropPortalOnDeath("Realm Portal")` (2026-10-12), two Realm Portals on one spot: its `RealmPortalDrop` is gone (the behaviour is now unused). The Puppet Master's `YepDead` state (he runs out of time and leaves by `Suicide`) had its own `TransformOnDeath("Puppet Loot Chest")` beside the root one, so a timed-out fight left two chests and two Encore portals: the state's is gone. `PortalSourcesTests` loads the real game data and `BehaviorDb` (a `GameServer` with only `Resources`, so `source/Tests` now references `WorldServer`) and walks every monster's behaviours by reflection, the Doomed Realms ones too: `DropPortalOnDeath`, `RealmPortalDrop`, `DeathPortal`, the portals in a `PlaceMapAtDeath` set piece, `TransformOnDeath` into a portal, portals spawned or tossed during the fight, and what a monster turns into or throws out on death (followed down to its own portals). It fails when one portal has two sources that both fire (both on death in states the monster is in together, or either during the fight); 0% drops (the Elder Tomb's shared builder) don't count. Different portals from one boss are left alone: Oryx 2's Realm, Sanctuary and 10% Lost Halls portals, Oryx 3 and 4's locked portal and Realm Portal, the gods with an Elder dungeon and a Realm Portal (Davy Jones, Dreadstump, Septavius, Thessal, Malphas, the Masked Party God, Mixcoatl with Secluded Thicket too), Lord Ruthven's Realm Portal and his Coffin's Elder Manor portal, and the realm events with two dungeons (Dragon Head, Grand Sphinx, Hermit, Lord of the Lost Lands, Encounter Altar). World code was checked too: `World.BossDied` adds a Realm Portal only when none is there, and the only map holding a portal its boss also drops is Oryx's Elysium, whose Nexus Portal on the Landing is where players arrive, not where Oryx 5 dies. The wiki reads `PlaceMapAtDeath` set pieces' portals (`wiki_data.map_portals`), so the Ghost Ship stays the Davy Jones' Locker portal's source. Tested on an isolated stack with `bsk-bot` (a real Realm 2 Wreck Coast event, the Cnidarian Reef and the Puppet Master's time-out: two of the portal before, one after; and Oryx 1 into the Wine Cellar and Oryx 2): Oryx 1 leaves one open Wine Cellar portal, Oryx 2 one Realm, one open Sanctuary and the 10% Lost Halls portal.
- **A loot boost for legends** (2026-10-28; `Shared/resources/LootBoosts.cs`, `Loots.Handle`, `Player.IsLegend`, `/boosts`): an account with a character on a Legends board (top 20 by fame of the week, the month or all time, the same Redis `legend` hash that gives the red glow, rebuilt by the account server every minute) gets `LootBoosts.Legend` = 0.01 added to its loot boosts, alongside the Loot Drop Potion's, the weekend's and the loot event's (so a drop's chance is times 1 + share + boosts + 0.01, not doubled). It's read when the player enters a world, as the glow is, so it comes and goes with the board at the next world change, and costs nothing per kill. `/boosts` lists it; the wiki's Loot Simulation reads it from `LootBoosts.cs` and has an "In the Legends" box.
- **Realm 2 in the Nexus, its art redrawn, the Dragon's Roost** (2026-10-28):
  - *The Nexus's Realm 2* (`RealmPortalMonitor.CreateRealm2IfNone`, `WorldManager.CreateNewRealm2Async`):
    one public Realm 2 always open (85 players), named from its own list (`Realm2Names`: Zenith,
    Eclipse...), its `Realm2` portal ("Realm 2: Zenith (n/85)", Size 100) on the free realm portal
    spot nearest a realm's portal (`NextToRealms`); a new one when it closes; it stays out of
    `GetRealms` (no Realm Portals or `/realm` to it). `RealmWorld.HasNexusPortal` (set by
    `AddPortal`) now decides the portal's opening, closing and removal instead of `ListedInNexus`.
    Three failed builds stop it trying until a restart.
  - *Pacing* (`RealmManager.cs`, `RealmManager.Realm2.cs`): in a Realm 2 a 6 s gap between events
    (`Realm2GapMs`, the realm's 15 s), one more running at once (and one more alive at most), a
    drought after 12 s (was 30) and a stale event after 90 s (was 3 minutes).
  - *Client* (`events.rs`): the Realm Events list shows only the waystone nearest the event the
    quest arrow follows (or us); the minimap draws waystones as diamonds, names the one under the
    mouse and teleports on a click (`minimap_click`, ahead of the HUD's other clicks). The Imprints
    tab (`forge/imprints.rs`): the colour tabs 94 units under its header (clear of the Enchanter's
    picture), the list centred between them and the price when it all fits; `hud::draw_imprint_marks`
    draws each mark as its colour filling a gold frame on whole pixels.
  - *Art* (replaced 2026-12-24 by `tools/realm2/drawn/`, above): 42 monsters redrawn 16 by 16,
    most adapted from the game's own art (a base monster's seven frames recoloured into the land's
    palette by brightness, rule by rule: `adapted.ADAPTED` names each base), seven drawn new in
    `art.py` where a recolour stayed too close to its original: the Shard Walker and Hypercube Warden
    as cube-men, the Sentry Captain, Forgotten Warlord, Phantom Quartermaster, Abyssal Kraken (with colours of its
    own: a `QUESTS16` entry may carry a fourth item, extra palette letters) and Marrow Fiend; the
    old 8x8 mobs among them shown at Size 55-85 so they
    stand about as tall as before. The Sand Scourge is left as it was, at the owner's wish. New
    display names: Sun Idol, Tomb Pharaoh, Blossom Wisp, Kobold Hoarder, Ember Wyvern, Hoard Mimic.
  - *The Dragon's Roost* (was the Ashen Caldera; same ids): a crag palette, `R2 Hoard Floor` (new) for
    its arena, `R2 Dragon Egg`, `R2 Dragon Nest` and `R2 Gold Hoard` scenery, the Rock Dragon's
    set piece remapped (`Realm2/Setpieces/Rock Dragon.jm`: its moss to scorched earth, its tiles to
    the hoard floor); the Magma Salamander is a kobold and the Obsidian Golem a mimic that waits as a
    chest until someone is within 4 tiles.
  - *Wreck Coast*: `R2 Phantom Sloop` (2,600 health), four kept on the land's `R2 Fog Shallows`
    (`Realm2Theme.Afloat`, `KeepAfloat`). *Skull Shrine*: 16 flaming skulls placed round it when it
    rises in a Realm 2 (its `Reproduce` only works with nobody near).
  - *Drops* (`BehaviorDb.Realm2.cs`): each land's two quests open an easier dungeon of its kind at 30%
    (Mad Lab, Cursed Library, Haunted Cemetery, Beachzone, Pirate Cave, Ancient Ruins, Undead Lair,
    Magic Woods, Cave of a Thousand Treasures, Manor of the Immortals, Forest Maze) instead of the
    land's event's harder one. Needs both sides redeployed: the world server and a client release
    (the sheets, XML and the client changes).

- **Realm events, Realm 2 lands, Oryx incantations, O5 and the Divine Workbench** (2026-10-28):
  - *Realm events* (`RealmManager.cs`, `RealmManager.Events.cs`, messages 116-118): every event boss's
    kill counts (`CountingEvents(name, at)`), whichever the quest arrow follows; `RealmBroadcast`
    sends a realm's news to its own players only (it used `ChatManager.Realm`, every realm's), with
    how many are left. `REALM_EVENTS_SUBSCRIBE` (116, the Rust client in each world) gets
    `REALM_EVENTS` (117: defeated, needed, the player's pick, and each running event's counted part,
    side quest and waystone: kind, id, type, name, x, y) whenever the list changes (checked every
    2 s); `QUEST_PICK` (118) sets `Player.PickedQuestId`, which `FindQuest` returns while it lives (0:
    the nearest, as before). The client's top left (`events.rs`, `hud::draw_quest`,
    `draw_history_and_keys`): the quest's health; within `QUEST_NEAR` (100 tiles) who hit it; the
    Realm Events list (five rows, nearest first, the wheel scrolls), folded to its count near the
    quest (a click on its header shows it anyway); then the boss
    history's button, always (`HudState::history_y`); the minimap marks the entries. The bee nest:
    the third guardian bee's death removes the hive's corpse and places The Hive Portal
    (`OpenHive`; the corpse no longer drops it). The Ghost Ship's behaviour no longer drops a
    second Davy Jones portal (its death map places one).
  - *Realm 2* (`RealmManager.Realm2.cs`, `Realm2EventPainter`, `Realm2Canvas`, `tools/build_realm2.py`,
    `tools/realm2/art16.py`, `tools/realm2/setpieces.py`): waystones (`TryBeacon`: after every two
    events, at the cleared land's heart if it's 110 tiles from the shore and every other; a
    `R2 Waystone Floor` disc and rune ring, the `R2 Waystone Beacon`; `Realm2World.GetPlayerSpawnPosition`
    puts arrivals beside the newest; `Player.Teleport` accepts a waystone; no land monsters spawn
    within 13 tiles); `SweepAbyss` removes monsters (not event parts or quests) standing on
    `R2 Abyss` every 2 s; the Lost Sentry (`LH Lost Sentry`, 45,000 health before scaling, now with
    loot and the Lost Halls portal) at a flagstone shrine the Lost Lands' painter places
    (`Shrine`), a side quest (`_sideQuests`); ten extra Pentaract Eyes; the mysterious voice and
    Oryx's answer one event short of the end; sinking sand in the Sunken Tombs, paths and ruins
    (`R2 Mossy Pillar`, `R2 Toppled Lantern`) in the Jade Garden, the kingdom's grounds the Avatar
    map's (`HN FG O dk`, `HN Rkpt`, `O3 Dark Tile`, `Crystal Lava`, `Magic Blue Flame`), fences
    (`R2 Bridge Fence`) on the bridges' rails. Bosses' own maps (`PlaceMap`, `PlaceMapAtDeath`) use
    `Realm2/<path>` in a Realm 2 when it exists (`SetPieces.MapFor`): the Hermit God's and the Skull
    Shrine's recoloured, the Grand Sphinx's a new 33-tile court. New grounds `R2 Seagrass`,
    `R2 Deep Tide`, `R2 Sinking Sand`; `R2 Tide Pool` bluer. A new portal sprite and the Pentaract
    Tower's (written into the Encounters XML by the script, Realm 1's too). The small monsters
    quip in speech bubbles only (`Taunt.Chat = false`, sent to `*Bubble*`, which the Rust client
    keeps out of chat). The realm's set pieces stay out, but their dungeons don't: a Mysterious
    Crystal (Deadwater Docks) placed when Realm 2 opens, within 60% of a kept stretch's radius
    (`PlaceCrystal`); out of sight, without their set pieces, a Kage Kami (Manor of the Immortals)
    and a Red Demon on the Godlands, a Phoenix Lord on mid or high sand, each a 25% chance each
    minute while fewer than two stand (`Rares`, `MaybeRares`: picked from a list of each one's
    tiles, made once, as the midlands' sand is too scarce to find by chance; a warning in the log
    when none fits); and the
    Jade Garden's `R2 Oni Warlord` drops the Forbidden Jungle (25%) beside its Magic Woods (no
    Great Coil Snakes without the jungle temples). `/realmstatus` lists them under `rare:`.
  - *Oryx* (`OnePlayerLoot` in `MobDrops.cs`, `Loots.Handle`): one roll per kill, and the item to a
    random player past the threshold; Oryx 3 the Inferno Incantation (50%, 1% for each other
    player), Oryx 4 the Elysium one the same; Oryx 2's 4% Inferno Incantation is gone. Oryx 5
    (`BehaviorDb.Elysium.cs`, `tools/build_elysium.py`): the Halo Orbs come at 40% (`Ascension`,
    then the Transcendent patterns as `Ascendant`); the Pillars of Heaven are invisible turrets on
    the temple floor before 24 `O5 Wall Eye` walls (the arch with a golden eye), dormant until his
    Last Judgement orders them `Live`; the Gate Watcher counts the Trees of Doom aloud
    (`AnnounceRemaining`).
  - *Client*: the Divine Workbench (`forge.rs`: the forge and the Enchanter open one window with
    all four tabs; the Imprints tab lists only what fits the picked gear, everything with none,
    and scrolls); imprint marks in the trade window, player cards and the character list
    (`<ItemDatas>`); damage that ignored defense (`DamageMessage.Pierce`, now set for `noDef`) in
    purple, and Wounds' count no longer shown; any click closes the chat box
    (since 2.7.10 keeping the unsent line for the next Enter: `ChatHistory`), 500 lines kept across
    characters, wheel scrolling and a scroll bar; the fame bar full with no goal. Ships with a
    client release; an older client ignores message 117 and keeps working.

- **Proxy and ping under load** (2026-10-28; 50 `bsk-bot --fight` players on the live server while
  it was empty, run from this PC over the internet so the whole network path counts: 60% over
  wss through Caddy and the gateway, 40% on TCP 2051; in the realm's beach and godlands, the Arena
  and the Nexus; read-only sampling on the VPS). The live VPS at 1, 10, 25 and 50 players:

  | Players | Ping avg / p90 / max (ms) | Proxy | World server | Caddy | Gateway | Whole VPS |
  |---|---|---|---|---|---|---|
  | 1 | 48-53 | 2% | 4% | 2% | 1.5% | 2.5% of 4 cores |
  | 10 | 69 / 91 / 194 | 14% | 26% | 12% | 6% | 12% |
  | 25 | 73 / 109 / 325 | 24% | 41% | 17% | 10% | 20% |
  | 50 (beach, Arena) | 92 / 133 / 441 | 29% | 54% | 21% | 13% | 27% |
  | 50 (with godlands, 121 deaths) | 131 / 186 / 717 | 35% | 85% | 27% | 15% | 36% |

  CPU is % of one core; no steal time reported at any point.
  - **The proxy's CPU** is one read and one write per game message (about 17 a second each way per
    player), most of it in the kernel (system time above user time). A relay with asyncio
    protocols instead of streams cut it by only 10% on a benchmark (6.3% to 5.7% of a core for
    50 connections), so that isn't worth it, and neither is a rewrite in another language: the
    system calls stay. The fix is to leave the proxy out: the gateway now connects browser and
    https players straight to the world server (`--world-state`, above). On a test stack with
    14 players through the gateway: proxy 2.5% to 0.1% of a core, ping 3.2 to 2.6 ms, the
    gateway's own CPU the same, and a rolling deploy in the middle kicked nobody (new connections
    went to the new slot, the old server's realm stayed on the old one).
  - **What players feel** is the world server, not the proxy: with ~29 players in the realm its
    tick took 15-21 ms of work on average and 160-580 ms at worst (handling the incoming messages
    6-12 ms, building updates 6-8 ms), and garbage collection stopped it for 400-625 ms in every
    30 s (21-24 gen 0 collections, 50-250 ms each). The same realm with 14 bots on this PC: 1.1 ms
    a tick, 2-3 collections per 30 s of 4-5 ms each. The world server is near one core (85%)
    while the VPS as a whole is a third busy, and the shared vCPU stretches every tick and pause.
  - **Oryx fights** (two groups of 8 bots in god mode, in Oryx's Sanctuary and the Wine Cellar,
    beside 34 others in the realm, the godlands and the Arena): their own ticks are cheap (Sanctuary
    1-4 ms on average, Wine Cellar with up to 190 monsters awake 2.4-4.5 ms), yet both had gaps of
    200-550 ms between ticks 3-11 times in every 30 s. The worst gap of each 30 s is the same in every
    world at once (388-390 ms in the Nexus, the Arena and the Sanctuary): whole-process stalls, from
    garbage collection and the shared vCPU, felt most in a boss fight.
  - **Sign-ins froze for about 4 minutes** when ~30 bots signed in again at once: the account server
    took requests in bursts (18, 25, 47, 47 per 10 s) with 20-40 s gaps where it did nothing, and
    its inter-server heartbeats lapsed ("re-joined the network"); https sign-ins timed out meanwhile.
    Redis wasn't blocked (slowest commands 10-32 ms) and a password check takes ~60 ms there.
    Everyone signing in again after a `bsk-world` restart could set it off. **Fixed** (found on a
    test stack held to 4 CPUs, `DOTNET_PROCESSOR_COUNT=4` and an affinity mask, with
    `tools/testclient/signin_burst.py`): the account server's thread pool starved. Every request
    waits for Redis synchronously on a pool thread, and Redis's replies (the socket's completions)
    are queued on that same pool, behind the new requests; the pool starts with one thread per CPU
    and grows by about one a second, so a burst took every thread and nothing moved (CPU near 0%,
    16 threads in `CharController.List` waiting on Redis, 30-60 items queued). A Redis
    `SocketManager` of its own didn't cure it, since the socket completions still need a pool
    thread. Now the account server runs at most 16 requests at once (the rest wait without holding
    a thread, and are dropped if the client gives up) and starts the pool with 64 threads
    (`Program.cs`). 50 sign-ins at once: a fresh server 17.8 s to 2.1 s for all of them, a warm one
    9-11 s to 0.15 s (median), and 150 at once 0.30 s (median), 0.50 s at worst.
  - **Not tried on the VPS yet:** a fixed gen 0 budget (`DOTNET_GCgen0size=1000000`, 16 MB, this
    PC's default; the VPS's 8 MB L3 gives a 4 MB minimum). It works (a test program made 30, 122
    and 11 collections per 400 MB at the default, 4 MB and 64 MB), but the collector raises the
    budget above that minimum by itself, so whether it helps there needs a run on the VPS.
- **Server-side checks on items and the market** (2026-10-26; `MessageHandlers.cs` `CanTakeFrom`, `BreakDownItemHandler.cs`, `InvDropHandler.cs`, the market handlers, `Database.ClaimMarketEntry`): breaking down and dropping items take only from the player's own inventory or a bag within a tile that is theirs or everyone's (as swapping already did); a breakdown empties the slot before the fame is paid; a market listing takes each slot once; and an offer is taken off the market by exactly one of buying, taking it back and expiry, on any world server, before its item goes anywhere (since 2026-10-29 the Marketplace's Lua scripts do this, see "The Marketplace"). The account server allows 5 registrations an hour from one address (100 in all), as it did for guests. `System.Drawing.Common`, which a package pulls in, is pinned to 8.0.10 (5.0.0 has an advisory).
- **Realm 2** (2026-10-25; `tools/build_realm2.py` and `tools/realm2/art.py`, `core/worlds/realm2/` (`Realm2Canvas`, `Realm2Generator`, `Realm2EventPainter`, `Realm2Themes`), `impl/Realm2World.cs`, `RealmManager.Realm2.cs`, `BehaviorDb.Realm2.cs`, `Command.Realm2.cs`, the `Realm 2` world in `Worlds.xml`; `Wmap.ProjectOntoWorld`'s `keepUnset`): a second realm, made afresh each time one opens, not listed in the Nexus (`RealmWorld.ListedInNexus`: no Nexus portal, no Realm Portals or `/realm` to it), opened by the `Realm2` portal (`/spawn realm2`) or the `Realm 2 Key` (soulbound, which nothing drops yet). It runs on a thread of its own, as realms do (`CreateNewWorldAsync` attaches a `RealmWorld` as a root). For staff, `/realm2` takes you into the Nexus's (2026-10-28; it used to open a new one); in a Realm 2 it lists its lands, `/realm2 next` brings its next event now and `/realm2 <land>` (`starter`, `midlands`, `godlands`, a theme's key such as `cube` or `penta`, or `last`) takes you there. The map (`Realm2Generator`, about 0.15 s; 1024 by 768): a void (`R2 Abyss`, no walking) with the starter lands at one end of a random way out (across or corner to corner): shore round the edge, low sand, plains and forest, the sea beyond the beach, players arriving on the far side; the midlands (mid round high lands, clearings for the two Lucky gods) joined by land; then the Godlands, a chain of overlapping blobs 64-86 tiles across winding out from the midlands with two or three branches, chasms of void away from its spine, and three or four islands off its edge joined by a bridge (5 wide, with rails) or a pool (`R2 Pool Water`, walkable, slow); `Rock` and `Snowy Rock` with the realm's Godlands scenery. All three carry the realm's terrain types, so `RealmManager`'s region monsters (the gods in the Godlands) and quests live there as in the realm (the realm's set pieces are left out). Events come as the realm's do (`EnsureQuest`: the realm's pacing, gap and stale rules): first the Lucky gods in their clearings, then the eleven themed events (`Realm2Themes.Events`) in a random order, each drawing its land when it comes (`Realm2EventPainter` paints a canvas round the site, its untouched tiles left `Empty`, projected with `keepUnset` so the world keeps them; the monsters standing there are removed; `Layout.AreaOf` takes the land's tiles). Lands are about 50 tiles in radius, spread evenly along the Godlands (the nth aims at n/11 of the way, never more than 15 tiles nearer the shore than the last, any way across), best on its edge so they stick out into the void and its middle stays free; a quarter of them out in the void beside it with a bridge or a pool; never on anyone (no player within the land's radius) and, when they can, within 150 tiles of someone; lands may overlap older ones, but each land's heart is at least 90 tiles from every other's (75, then 60, when nowhere fits). The Godlands a land covers lose their gods: they're removed, the tiles stop being Godlands terrain, and the realm's god count (`EnemyMaxCounts` for `Mountains`) drops by one for every 125 tiles covered, so the rest doesn't fill up with the displaced gods. Three stretches of the Godlands (`Layout.Untouched`, the trunk's blobs nearest 30%, 60% and 90% along it, 40 tiles in radius) are never drawn over: no land's heart within its radius plus 1.25 of the land's. Against a drought: with no event running for 30 s (`Realm2DroughtMs`, after the usual 15 s gap), the next comes with the rules loosened (players need only be 20 tiles off its heart and needn't be near; failing that, the way out is dropped and lands need only be 60 apart), and an event nobody has touched lets the next come after 3 minutes (`Realm2StaleMs`) rather than the realm's 10. Realm 2 closes as a realm does (`CountingEvents` → `CloseRealm`): Oryx's lines, then everyone to Oryx's Castle. Each has its own three grounds (pools of lava, honey or tide water in some), four scenery objects, a wall in ruined runs, and an arena 14 tiles across at its heart dressed for its boss (the Pentaract's pentagram with its towers on the points, the Statues' garden with the altar between them, the Caldera's lava moat with four causeways, the Avatar's own map, and so on); bosses that bring their own map (Hermit God, Ghost Ship, Grand Sphinx, Skull Shrine, Eye of the Dragon, Killer Bee Nest) place it over the arena as in the realm. Realm 2 needs all thirteen events to close (`EventsNeeded`: the larger of 13 and the realm's players + 5); after the eleven, a crowd's extra events bring new lands. Each land keeps a monster per 125 tiles (the realm's Godlands density), spawned in groups of two to four, and one of each of its two quests, in its middle ring on roughly opposite sides, never within 22 tiles of each other (topped up every minute, out of sight of players; `/realmstatus` lists where they stand); realm messages stay inside Realm 2. The 66 monsters (44 regular, `<God/>`, 1,500-3,000 health, the small ones only spawned by the bigger, as their tables leave them out; 22 quests, `<Quest/>` level 18-19, 12,000-15,000 health) and their art, 8x8 and 16x16 pixel maps drawn by the script, are new (`realm2Env8x8`, `realm2Env16x16`, `realm2Chars8x8`, `realm2Chars16x16`, registered for the Rust client in `gen_rs_manifest.py`; types 0x7800-0x7AFF kept in `tools/realm2/types.json`); their shots are the game's own projectiles. Monsters drop as gods (`MountainDrop` and a potion of their land), quests T10-T12 gear, T4-T5 abilities and rings, two potions and sometimes a themed dungeon portal. Ships with a client release (the sheets and XML); an older client doesn't draw Realm 2's grounds or monsters.
- **Discord bot** (2026-10-26; `tools/discord/`, `deploy/systemd/bsk-discord.service`, the Discord part of `deploy/remote/install.sh`): it runs on the VPS and posts each release to the Discord server's #updates once it's live, keeps a server-status message there, and answers `/status`, `/online`, `/wiki`, `/play` and `/updates`. `setup_server.py` laid out the server's channels and messages. See "Discord" above.
- **Quests, daily login rewards and achievements** (`Shared/quests/`, `resources/data/quests.json`, `WorldServer/core/quests/`, `client-rs/app/src/quests.rs`): all tuned in `quests.json` (its `_about` says how). Each account draws 3 daily, 3 weekly and 3 monthly quests from the pool (resets at UTC midnight, Monday, the 1st; one swap a period; a bonus for claiming a period's all), has a 28-day login reward track that moves on only when claimed, and 22 achievements in 4 tiers with points, ranks (Wanderer to Mythic) and chat name colours (`DbAccount.ColorNameChat`). The state is one JSON field, `progress`, on `account.<id>`, saved on every claim (before paying), every 30 s while it changes and on leaving; achievements start from the account's characters' old kills, god and Oryx kills, fame and levels (`QuestTracker.Seed`, once). Hooks: kills near you (`DamageCounter.Death`; not in the Nexus, vaults, minigames including the Arena, nor `Spawned` or XP-less monsters), dungeon clears (`World.BossDied`, once per instance, for players in it near a boss when it died; difficulty from the strongest boss's `MaxHP`, as the wiki rates it), realm closes (`RealmManager.CountingEvents`), Arena waves, stat potions that raise a stat (stored ones don't, as storage gives them back), base fame, levels, forging, white bags and trades that move an item. Rewards: fame to the account, items to the inventory or the vault's gift chest. Messages 103-108 (`QUESTS_REQUEST` ... `QUEST_PROGRESS`) are sent only to a client that asked, so the AIR client and older Rust clients are unaffected (they get chat lines for completions instead). The Tinkerer and the Chronicler (`QuestGivers.cs`, sprites by `tools/draw_quest_npcs.py` in `QuestNpcs16x16.png`, objects 0x497b and 0x497c in both `CustomObjects.xml`) stand either side of the spawn and greet players with what waits. `/quests` lists it all in chat; `/questadmin` (admins, test servers) moves the quests' clock, counts events, finishes quests or starts afresh. Unit tests: `dotnet test source\Tests` (outside the solution). The wiki's Quests page comes from the data (`tools/wiki_quests.py`).
- **The Lantern Company** (2026-12-21; `core/adventurers/`, `RealmManager.Company.cs`,
  `tools/draw_company.py`): eight NPC adventurers. Up to three stroll the Nexus (`NexusCompany`) and
  leave by the realm's portal; five are in Realm 2, four from 5 players on, three from 10, none from
  20 (`CompanyRules.InRealm`). There they are one party (`RealmCompany`): they hunt the Godlands, near a
  player hunting there; teleport to a player who comes within 45 tiles of an event (every 20 s at
  most) and fight it with them; and, with nobody hunting, go to one by themselves now and then,
  leaving it at half its health. In dungeons (`Band`, `World.Band`; `Band.Goes` says which) and on Oryx's
  chain they follow a player: those by a player who took a portal come after them, five to a closing
  realm's castle, and `/help` calls who is free; numbers in `CompanyRules.InDungeon` and `ForHelp`. They
  go on with players from a place that's done, and home 20 s after it empties. They shoot what a player
  has hit, or its kind, never a sleeping boss. `/help` in Realm 2 brings the party for 150 s, once a
  minute; `/dismiss` ends it. By a player, Oda heals 5% every 4 s, Dorrin gives Berserk and Bram Armored
  for 4 s every 18 s; Hard Mode characters get none of it. Their damage is on nobody's damage counter:
  `Enemy.Wear` for a monster no player hit in the realm (gone, nothing dropped), else `Enemy.Strike`,
  which lets it die properly and pays the players who hit it (no experience if none did). An event or
  boss with players there never goes below a quarter by it. They're on everyone's minimap wherever they
  are (`World.Adventurers`), a teal dot that opens a menu to teleport to them; `/tp <name>` does too. In a realm empty for 10 minutes they
  beat an event every 12 (`RealmManager.TakeEvent`: its monsters are removed, nothing drops); of one
  players helped with three at most, never its close. The server setting `adventurers` turns them
  off; `/company` (admins) switches them, says where they are, brings the party to you or plays an
  empty realm. The client's Options hide them (`npcAdventurers`).
- **First Steps** (2026-12-21; `quests.json` `newcomer`, `QuestBook`, `QuestTracker.TickNewcomer`,
  `core/adventurers/Guides*.cs`, `GuideRules.cs`, `client-rs/app/src/newcomer.rs`): a new account's
  ten steps, from gear to an Empowered Elder Limon, each with a guide of the Company that only that
  player sees, paid as they're done; a Company Lantern (pet) for the last. They start for an account
  none of whose characters ever reached level 20, and are over for any other. A step counts one of
  the quests' events, or looks at how things stand every second (`here`, `geared`, `charLevel`).
  Experience is doubled until level 20. The Sprite World and Elder Sprite World are the player's own
  (`World.OwnedBy`): `/visit`, `/summon`, the help calls, `/pinviteworld` and the Scrying Glass say so
  when asked (`VisitRules.Place.Private`), and only admins get in;
  Elder Limon's remains wait there, and Morrow gives another relic if the first was wasted. Nobody
  but a Hard Mode character dies in that Elder Sprite World (`GuideRules.Undying`, `Player.Death`: full
  health and 3 s untouchable, every time). As the relic raises him all eight come, even with the guide
  sent off (`Guides.Raising`): five go for him and three (`Guards`) for the souls and sprites by the
  player first, they can finish him themselves (`Enemy.Strike`), and Armored, Berserk and Oda's heals keep up. State is
  `new` in the account's `progress` JSON: the steps done by id, those owed (a guest's, paid as they
  next come in once registered), the current one's progress, the guide sent off, rescues had.
  `/guide talk | go | off | on` is what the client's buttons send. Messages 187 and 188 carry the
  guides' lines by id, which the client words itself, naming the player's own Nexus key.
- **Turned away from a world** (`World.CanEnter`, `WhyNoEntry`): a world that won't have a player (a new
  player's own dungeon, a realm closing, an Arena game under way) turns them away in `Client.Reconnect`:
  they stay where they are and are told why. If it closed to them on the way there, or they came from
  another world server, `ConnectionManager.HandleConnect` puts them in the Nexus with the same words. It
  used to disconnect them with "Invalid Access Permissions".
- **Gifts in the quest log** (2026-10-27; `quests.json` `gifts`, `QuestBook.ClaimGift`, `QuestTracker.CLAIM_GIFT` = 6, `client-rs/app/src/quests.rs`): a gift is a reward every account can claim once between two UTC days (`from`, `until`, both included), kept by id in the quest state's `gifts` list. The Rust client shows each open gift as a banner on the Daily Rewards tab, counts it in the tab's badge and pops up once a session while one waits. Gifts go at the end of `QUESTS_DATA`, which older clients stop reading before, so they keep working (they only see a higher waiting count from the NPCs). So far: a Lil' Oryx Generator until 2026-11-27, a Char Slot Unlocker and a Vault Chest Unlocker until 2026-12-27, a Bes Generator until 2027-01-25. A new one is a line in `gifts` with a new id, a test in `QuestBookTests` and its title and text in `client/src/lang/*.json`.
- **Customize** (2026-11-05; `Shared/champions/LookChoice.cs`, `QuestTracker.ChooseColor` / `ChooseGlow` and `GLOW` = 7, `DbAccount.NameFrom` / `GlowFrom`, `Player.UpdateGlow` / `UpdateNameColor`, `client-rs/app/src/quests.rs` `draw_customize`): the Escape menu's Customize window picks where the chat name colour and the glow come from, and the quest log's Achievements tab no longer has the name colours. The name: `nameFrom` 0 (the default) is the Achievements board's colour while the place is held, else the rank colour chosen (`ColorNameChat`); 1 always the chosen one. `COLOR` takes `champion` as well as a rank (a rank sets 1). The glow: `glowFrom` 0 automatic (own `/glow`, Stars board, Legends' red, as before), 1 Stars board, 2 Legends, 3 own, 4 none; a source the player no longer has falls back to automatic. `QuestsData` ends with the choices (`QuestLooks`: champion colour and glow, legend, own glow, the two sources), after the gifts, so older clients stop before them; an older client still sends `COLOR <rank>`, which picks the rank colour over a champion's. Client and world server ship together. `--quests customize` opens the window in tests.
- **Every ended Arena season's glow** (2026-12; `ArenaFirsts.Ended`, `Glow`, `Held`;
  `LookChoice.GlowArenaOf`, `ArenaSeasonOf`; `QuestsData.ArenaGlows`; Rust client `ArenaGlowInfo`,
  `quests.rs` `arena_glows`): the hot pink below became one colour a season. Every season but the
  current one has #1s who may glow in its colour (Season 1 hot pink, 2 ghostly cyan 0x40F0FF, 3
  twilight violet 0x9D6BFF once it ends; a test makes each ended season have one of its own):
  glow source 4 + season, claim `arena` (Season 1) or `arena<n>`. Automatic takes the newest held.
  `QuestsData` appends a byte count and per ended season its number, colour and whether it's held.
  A new season: add its colour to `ArenaFirsts.Glow` and `GlowName` before the season after it ships.
- **The Arena's hot pink glow** (2026-11-20; `Shared/database/leaderboard/ArenaFirsts.cs`, `LookChoice.GlowArena` = 5 / `ArenaGlow` = 0xFF69B4, `Player.IsArenaFirst`, `QuestsData.ArenaFirst`, `client-rs/app/src/quests.rs` `ARENA_PINK`): everyone in the #1 solo run and the #1 group run of Arena Season 1 (`ArenaFirsts.Seasons`; the best of each in `doomed.arenaLeaderboard`) may glow hot pink for good. A run keeps player names, so each world server resolves them to accounts (`names` hash) the first time a player enters and keeps the set; an account renamed since keeps it only if its old name maps to it. `glowFrom` 5 is the Arena; Automatic puts it after the Stars board's glow and before the Legends' red. `QuestsData` ends with an `ArenaFirst` byte after the looks (older clients stop before it; the Rust client reads `arena_first: Option<bool>` and shows the Arena card only when it's sent). Client and world server ship together.
- **Lil' Oryxes** (2026-10-27; the five Oryxes' loot in `BehaviorDb.Oryx.cs`, `OryxSanctuary.cs`, `OryxDoomed.cs` and `Elysium.cs`, `Player.UseItem.cs`): the Lil' Oryx Generator was an admin item (`<Admin/>`, untradeable) in the donor shop (20 gold), its pet healing 200 HP and MP every 0.8 s and shooting Oryx 2's shots (2,800 a second). Now each Oryx has a Lil' Oryx: Doomed Realms' (`Lil' Oryx (Doomed)`, already drawn like Oryx 1) is Oryx 1's, and copies of it and its generator are `Lil' Wine Cellar Oryx`, `Lil' Celestial Oryx`, `Lil' Infernal Oryx` and `Lil' Ascended Oryx` (new types), each drawn as its Oryx, its generator his Lil' Oryx head in that Oryx's colours (`tools/draw_oryx_uts.py` `LIL_ORYX_HEADS`, cells 6-10 of `oryxUts8x8`) (Oryx 2's sprite isn't animated, so the override can change the texture's kind). Each shoots its Oryx's projectiles (without their condition effects) in four of his volleys, aimed (seven for Oryx 2's, as before), with the damage scaled (`scale_damage`) so the pet does `PET_DPS` on one enemy: 1,000, 1,500, 2,000, 2,500, 3,000 along the chain. All heal their owner only, 60 HP and MP every 1.5 s (size Oryx). Each Oryx drops his own generator at 1% in his 3% damage `Threshold` with his other rare drops (so the Arena's halved chances apply to Oryx 2-5); they're white-bag, soulbound loot (a private bag), tradeable, and not sold. The generators were already `<Consumable/>` (used up on use, a permanent pet in `PetId`); using one whose pet is already yours is now refused without spending it, as is a generator whose pet doesn't exist. Using another Lil' Oryx replaces the pet, as any generator does.
- **Lair of Draconis** (`BehaviorDb.Draconis.cs`, `Dungeons.xml`, `worlds/Dungeons/Lair of Draconis.jm`, both copies of `LairOfDraconis.xml`; `BehaviorDb.RockDragon.cs`): the dungeon is open. Its map (Gummy's, 119 by 119) was in upstream until 2025 and taken out unused: it was saved little-endian, which the loader can't read, and placed objects nothing defines ("NM ... Opener"). It is back, read correctly and written big-endian, with each corridor's opener swapped for its `NM <colour> Open Wall`, the souls moved to the altar room's four doorways, and the stray Lava Trigger and Ivory Opener taken out. The behaviours are rewritten round the map. The altar greets you; each dragon's soul (Nikao blue, Pyyr red, Limoz green, Feargus black) sends whoever steps on it (within 1 tile) into its dragon's room. The dragon wakes when you come near and fights in its old phases, with these fixes: orbits round spawners the map doesn't place became wandering; Pyyr's lava bombs leave a lava pool for 6 s where they land, instead of ordering a trigger in the map's corner; Pyyr's and Limoz's waits for their hatchlings and shields time out, so a missing one can't leave them invulnerable; Limoz calls 3 hatchlings every 6 s (was 5, refilled at once, endlessly). At 5% it turns into its loot balloon (10,000 health, 10 defense; was 45,000 and 35), and popping that leaves the dead dragon and clears its corridor of rubble (`RemoveTileObject` by name: Ice Cave Wall, Iron Brick, Jungle Temple Walls, Blue Wall). When all four are dead the altar tosses the Ivory Wyvern Portal and, in the regular lair, drops the Elder lair's portal half the time. Before, the altar opened the Ivory Wyvern at once, because the dragon spawners it waited for weren't on the map. The Rock Dragon drops the lair's portal (and the Lair of Shaitan's half the time; Shaitan's Key still opens Shaitan), and the Draconis Key opens it (the Nexus Bazaar's key stalls, `MerchantLists.DungeonKeyPrices`, 300 fame like Shaitan's Key; `/shop keys` still sells it for 50); before, the key made a portal to a world that didn't exist. Monster changes: the minions' health (Nikao's shards 3,000, Pyyr's hatchlings 2,500, Limoz's 3,000, Feargus's shards 4,000; were 5,000 or 7,000), Feargus's two 200-damage shots 150 and Pyyr's 150 one 120, and Nikao gives experience (975, as Pyyr and Limoz). Each balloon drops its stat potions (Nikao Wisdom, Pyyr Vitality and Attack, Limoz Speed and Defense, Feargus Dexterity), the StrongerDrop tiers, its dye cloths, a Draconis Key (1%) and its relic (1%: the Doomed Realms forge materials `<colour> Dragon Gods Helm` or `Black Dragon Gods Blade`, whose recipe makes the Elder Draconis Key). The set pieces stay out.
- **Lair of Draconis** (`BehaviorDb.Draconis.cs`, `Dungeons.xml`, `worlds/Dungeons/Lair of Draconis.jm`, both copies of `LairOfDraconis.xml`; `BehaviorDb.RockDragon.cs`): the dungeon is open. Its map (Gummy's, 119 by 119) was in upstream until 2025 and taken out unused: it was saved little-endian, which the loader can't read, and placed objects nothing defines ("NM ... Opener"). It is back, read correctly and written big-endian, with each corridor's opener swapped for its `NM <colour> Open Wall`, the souls moved to the altar room's four doorways, and the stray Lava Trigger and Ivory Opener taken out. The behaviours are rewritten round the map. The altar greets you; each dragon's soul (Nikao blue, Pyyr red, Limoz green, Feargus black) sends whoever steps on it (within 1 tile) into its dragon's room. The dragon wakes when you come near and fights in its old phases, with these fixes: orbits round spawners the map doesn't place became wandering; Pyyr's lava bombs leave a lava pool for 6 s where they land, instead of ordering a trigger in the map's corner; Pyyr's and Limoz's waits for their hatchlings and shields time out, so a missing one can't leave them invulnerable; Limoz calls 3 hatchlings every 6 s (was 5, refilled at once, endlessly). At 5% it turns into its loot balloon (10,000 health, 10 defense; was 45,000 and 35), and popping that leaves the dead dragon and clears its corridor of rubble (`RemoveTileObject` by name: Ice Cave Wall, Iron Brick, Jungle Temple Walls, Blue Wall). When all four are dead the altar tosses the Ivory Wyvern Portal and, in the regular lair, drops the Elder lair's portal half the time. Before, the altar opened the Ivory Wyvern at once, because the dragon spawners it waited for weren't on the map. The Rock Dragon drops the lair's portal (and the Lair of Shaitan's half the time; Shaitan's Key still opens Shaitan), and the Draconis Key (`/shop keys`) opens it; before, the key made a portal to a world that didn't exist. Monster changes: the minions' health (Nikao's shards 3,000, Pyyr's hatchlings 2,500, Limoz's 3,000, Feargus's shards 4,000; were 5,000 or 7,000), Feargus's two 200-damage shots 150 and Pyyr's 150 one 120, and Nikao gives experience (975, as Pyyr and Limoz). Each balloon drops its stat potions (Nikao Wisdom, Pyyr Vitality and Attack, Limoz Speed and Defense, Feargus Dexterity), the StrongerDrop tiers, its dye cloths, a Draconis Key (1%) and its relic (1%: the Doomed Realms forge materials `<colour> Dragon Gods Helm` or `Black Dragon Gods Blade`, whose recipe makes the Elder Draconis Key). The set pieces stay out.
- **Elder Lair of Draconis** (`tools/make_elder.py` `DUNGEONS`; `BehaviorDb.Draconis.cs` builds both): built from the regular map like the other Elder dungeons (darker tiles and walls, braziers, Elder copies of every monster with twice the health, defense + 10, 1.3 times the damage, attacking a quarter more often), instead of Doomed Realms' unfinished map (sprites and palm trees round a beach, where its own Elder dragons and a regular Black Dragon God stood). Doomed Realms' Elder Blue, Black and Red Dragon Gods are no longer ported (nothing places them). Each Elder balloon adds T12-T13 weapons, T13-T14 armour, T6 abilities and rings, an Elder Draconis Key (1%), the potion that maxes its dragon's stat (6%, as Doomed Realms had it) and its Elder item (2%: Robe of Silk Water, Momento of the Fire Dragon, Armor of the Leaf, Lightning Bow). Feargus's also drops what Doomed Realms' Black Dragon God did in the old map (Celestial Blade 1%, Ray Katana, Doku No Ken and Midnight Star 4%). Since 2026-10-31 the Divine Forge no longer makes the Elder Draconis Key from the four relics (the Bazaar sells the key for 400 fame and the regular lair's altar opens the Elder lair half the time), so the relics are keepsakes with no use, and their descriptions no longer mention the recipe. Tested on the isolated stack with the bot (both lairs from the altar to the Ivory Wyvern portal; it fought each dragon for a few seconds, then `/killall` sped it up, and it popped the balloons itself) and the Rust client (screenshots of the altar room and of a cleared corridor). Not yet played through by a group without admin help.
- **Item pass, 2.1.2** (both copies of the equipment XML and `CustomItems.xml`): every item that drops (from a monster, a shop or the forge) was compared with the best tiered item of its kind by the wiki's measures (damage a second at 75 Attack and Dexterity against 50 defense, every shot hitting; armour and rings by their stats). Those well above it were brought to a little over it, keeping their own mix of stats. Items players hold change too (in this PC's 2026-10-16 data: an Angel's Hope and a Scaled Robe on the owner's account, a Scaled Robe on account 4, Wings of Natural Bloodlust on the test account).

  | Item | Where from | Before | After | Why |
  |---|---|---|---|---|
  | Raw Hope | Elder Tomb Attacker 1% | Def 175, Spd 20, Dex 25, Wis 15, Vit 10 | Def 25, Spd 6, Dex 9, Wis 4, Vit 4 | 6.4 times the T16 leather armour |
  | Angel's Hope | Elder Tomb Defender 1% | Def 200, HP 250, Att 25, Vit 30 | Def 32, HP 90, Att 4, Vit 10 | 6 times the T16 heavy armour |
  | Wings of Natural Bloodlust | Elder Tomb Support 1% | Def 155, Att 20, Wis 30, MP 200 | Def 20, Att 8, Wis 10, MP 110 | 4.7 times the T16 robe |
  | Armor of the Leaf | Elder Limoz 2% | Def 122, Dex 22, Att 20 | Def 24, Dex 9, Att 5 | 4.6 times the T16 leather armour |
  | Robe of Silk Water | Elder Nikao 2% | Def 116, Att 20, Wis 22, MP 180 | Def 19, Att 7, Wis 10, MP 100 | 3.7 times the T16 robe |
  | Momento of the Fire Dragon | Elder Pyyr 2% | Def 128, Vit 14, HP 160 | Def 31, Vit 10, HP 90 | 3.4 times the T16 heavy armour |
  | Scaled Robe | Elder Thessal, Elder Coral Gift 1% | Def 100, Vit 20, Wis 15, MP 150, HP 100 | Def 19, Vit 5, Wis 8, MP 100, HP 60 | 3.2 times the T16 robe |
  | America Armor | Turkey God 5%, America shop | Def 37, Vit 20, Wis 20, HP 100, MP 100 | Def 30, Vit 10, Wis 8, HP 80, MP 60 | 1.7 times the T16 heavy armour |
  | Reforged Forgotten Crown | forge | HP 200, Att 12, Dex 12 | HP 150, Att 8, Dex 8 | 2.4 times a T8 ring |
  | Coral Medallion | Elder Thessal 1% | Dex 15, Vit 13, Spd 7, Wis 20 | Dex 10, Vit 8, Spd 6, Wis 10 | 2.1 times a T8 ring |
  | Ring of the Abyss | Elder Malphas 1% | HP 120, Att 14, Def 10 | HP 100, Att 10, Def 6 | 2 times a T8 ring |
  | Oceans Gift | Elder Thessal, Elder Coral Gift 1% | Def 29, Dex 2 | Def 18, Dex 4 | a T8 Defense ring and a half |
  | Lightning Bow | Elder Feargus 2% | 2 arrows of 100-955, rate 1.5 | 60-190 | 5.8 times the T15 bow; now 1.14 |
  | Sword of the Abyss | Elder Malphas 0.4% | 2 shots of 350-500 | 200-265 | 2.3 times the T15 sword; now 1.19 |
  | Sword of the Colossus | Lost Halls Marble Colossus 0.125% | 2 shots of 280-325 | 210-255 | 1.6 times the T15 sword; now 1.19 |
  | Robobow | Battle for the Nexus 2% | 2 arrows of 295-310, rate 1.5 | 110-140 | 3.2 times the T15 bow; now 1.14 |
  | KoalaPOW | Battle for the Nexus 2% | 6 shots of 195-215, rate 0.4 | 100-125 | 2.3 times the T15 staff; now 1.15 |
  | Doctor Swordsworth | Battle for the Nexus 2% | 3 shots of 200-385, rate 0.85 | 150-210 | 2 times the T15 sword; now 1.13 |
  | Scepter of Zeus | Elder Lord Ruthven 1% | 4,000 damage to 20 targets | 650 to 6 | the T8 scepter does 460 to 5 |
  | pD Scepter | Parasite Chambers 0.5% | 1,020 damage, HP 85, Vit 25 | 650, HP 60, Vit 10 | over twice the T8 scepter on one target |
  | Seal of the Fallen Angel | Elder Septavius 0.1% | healing and damaging auras 15 s | 6 s | the T8 seal's last 4.5 s, at the same mana |
  | Helm of the Pumpkin | donor shop | Def 40, Spd 10, Dex 10 | Def 14, Spd 6, Dex 6 | the T8 helm gives Def 14 |
  | EH Red Quiver | red Guardian Bee 0.3% | Att 15, Dex 15 | Att 9, Dex 9 | an ability's stats over a T8 ring's |
  | EH Blue Quiver | blue Guardian Bee 0.3% | Att 10, Dex 10 | Att 7, Dex 7 | below the red one, over the yellow (5, 5) |

  Left as they are: the Staff of Tainted Light (20 shotgun shots, tuned in an earlier pass as a better Staff of Extreme Prejudice; most miss at range), the Staff of Extreme Prejudice and Staff of Iceblast (RotMG's own shotguns), Doom Poison (2,000 damage, but 250 mana), the Christmas Oryx's seasonal items, and the high chances on a few weak Elder drops (Elder Arachna's Log Slog and Sword Shield 50%, Elder Mixcoatl's Robe of the Tlatoani 50%).
- **OrderOnDeath** (`logic/behaviors/OrderOnDeath.cs`): it waited for the `State.Death` event, which nothing raises, so its order never went out. It now acts in `OnDeath`, which `Enemy.Death` calls. This also makes the Hermit God's tentacle spawners and drop marker switch to "Die" when it dies, as written.
- **Walls removed by a behaviour** (`RemoveTileObject`, `WmapTile.RestoreGround`): the map loader puts the Composite ground (0xFD) under connected walls, as RotMG does; removing one now puts back the map's own ground (the floor showed black), and tells the players in the world to send their tiles again, as set pieces do (otherwise they only do so on stepping onto another tile). `RemoveTileObject` also takes an object id.
- **Oryx 2 and Oryx 3 always open** (2026-10-26): Oryx 1 and the Giant Oryx Chicken drop the open `Wine Cellar Portal`, and Oryx 2 the open `Oryx's Sanctuary Portal` (`DropPortalOnDeath`, 10 minutes), so the chain from a realm's close needs no incantation until Oryx 3's Inferno portal. The Christmas Oryx's Wine Cellar portal is open too . The Wine Cellar Incantation and the Oryx's Sanctuary Incantation (`Oryx Sanctuary Key`) are gone from the Bazaar (`MerchantLists.DungeonKeyPrices`) and the Doomed shop , and from every loot table (the hand-written ones; including its `IncLoot`, now removed). Players keep the ones they have: they still trade, the Wine Cellar Incantation still sells at the forge, and using one does nothing and isn't spent; their descriptions (and the old Wine Cellar Key's) say so. The Nexus's locked Wine Cellar portal, a decoration in the south yard, is gone (`build_castle_maps.py`). The wiki only lists incantations whose locked portal still drops (`wiki_data.incantations(dropped=)`).
- **Chicken Chamber and Christmas Oryx for special events only** (2026-10-26): both are in `SealedDungeons` (admins still get in; remove the entry to open one for an event). A sealed dungeon's key is now refused before it's spent (`Player.UseItem`, `SealedDungeons.WhyItem`; only incantations were before), isn't sold (`MerchantLists.DungeonKeys` filters too, not only the Doomed keys) and doesn't drop (`ItemLoot` leaves it out, so Janus's Oryx Chicken Chamber Key comes back with the seal's removal). The wiki reads the list (`wiki_data.sealed_dungeons`): the dungeons say "special events only", and their bosses' portals and keys aren't listed as sources.
- **Oryx 3 to 5 and Janus tuning** (2026-10-25): Oryx 3's Sanctum pillars are turrets below 80% (`ShootFromPillars` on an invisible, nameless, unhittable `O3 Pillar Turret` (0x571b, `CustomEntities.xml`, both copies: a GameObject with copies of his projectiles) beside each `O3 Wall Column 1`, placed by `tools/build_oryx_sanctuary.py`, so the shots aren't his and his sprite doesn't turn to each volley; a client without the object sees no pillar shots and takes none; a shot leaves a tile out from its pillar. Middle (18/54, armour-piercing pairs every 2 s) and aimed Spears (16/46, every 3.6 s), at 0.6 damage; the Sanctum's `O3 Wall Gate`s shut at `Awaken 1` (`PlaceObject`, `clear`) and open on his death (`RemoveObjectOnDeath`). Oryx 4's Infernal Elements shoot 20 armour-piercing (`build_hash_cellar.py` `BURNT_SHOTS`). Oryx 5's Holy Gates shut at `Awaken 1` and open on his death (`RemoveObjectOnDeath`); `PlaceObject` now moves players out of its rectangle toward the spawn point (`clear`), fills a tile a player stood on once they leave, and can empty its tiles on exit (`removeOnExit`), which the Last Judgement uses to fill the corridor pocket below the arena until the Concession; `ShootFromSpots` sweeps the corridor's mouth then. Janus's wall (`md dwGenerator`) also waits for a quarter of the castle's `Oryx Suit of Armor`s (`ShareKilledTransition`, counted from the world's start: the generator is a static object, which always ticks). The Enthroned Robe is forged from the Robe of Absolution (slot 14), not any T16 armour.
- **The Arena under a real fight** (2026-10-25, a test copy on the VPS: 9 bots of different classes there with `bsk-bot --fight`, shooting, using abilities and taking hits, and one from Ireland; 6 minutes, 10 players and 10-60 monsters): what each player sees took most of the Arena's tick. The Arena blocks sight, so every step onto another tile traced lines over the whole view into hash sets through a callback, rebuilt the set of tiles in sight and looked each tile up in a dictionary. Now:
  - The tiles in sight and the line-of-sight tiles are stamps in a reused array round the player (`Player.SightSet`), the lines are traced inline, and maps up to 1024 x 1024 keep what each player has of each tile in a byte array instead of the dictionary (realms keep it: 4 MB a player there).
  - `Player.CanBeSeenBy`, asked for every pair of players every tick, answers at once for a player who isn't hidden: it read the looker's `admin` and `rank` from the account each time, which parses them from Redis values.
  - The Arena's tick on the VPS, averaged over the fight: 12.5 ms to 7.5 ms (the sight part 8.9 to 3.8 ms); ping from Ireland 112 ms on average and 321 at most, to 96 and 212. On this PC: 1.1-1.3 ms to 0.43-0.48 ms, the sight part 0.84-1.06 to 0.21-0.25 ms, with the same things seen and no errors.
- **Ping under load on the VPS** (2026-10-24/25): a test copy on the VPS (other ports, its own Redis, 9 bots there and one from Ireland through ssh) showed the shared vCPUs doing the same work 7-15 times slower than this PC, with stalls the guest doesn't report as steal. Against 2.0.2 the release now gives, there: ping from Ireland 140-400 ms to 77 ms on average, worst tick gap 1.4 s to 0.54 s, world server CPU 46 s to 26 s per 90 s (with the tile arrays alone: 46 s). What did it:
  - **Realms wake fewer monsters** (`World.SightCentres`): the chunks round each player's chunk that cover its sight from anywhere in it, 1 for the default 15 tiles (16 to 31 tiles awake), 2 up to 32, 3 beyond. Before, 2 or 3: about three times as many awake (450 against 140 in the test). Monsters further off wait until someone comes closer.
  - **The workstation garbage collector** again (it had been lost in a rebase). It is only safe with the map tiles as arrays: before them, one full collection on the VPS took 2.76 s; after, 20-50 ms. The server collector's gen 0 and 1 pauses summed to 0.8 s per 30 s there; 16 MB or 64 MB gen 0 budgets (`DOTNET_GCgen0size`) gave fewer but longer pauses and were worse.
  - **No boxing in `StatTypeValue.SetValue`**: `_value.Equals(value)` on an unconstrained `T` is `object.Equals`, which boxed every int and float set, half of everything the server allocated; it uses `EqualityComparer<T>.Default`. `ConditionEffectManager.Update` skips the effects an entity hasn't got (it removed all ~60 every tick for any entity with one). `GetNearestEntity` walks the map's struct `HitTest` itself (its iterator was a fifth of the allocations), the active-chunk and line-of-sight sets are reused, and `State`'s lists are `List<T>`, whose foreach doesn't allocate. Gen 0 collections on a local test: 14-18 to 3-4 per 30 s.
  - **Messages are written without garbage** (`OutgoingMessage.Write`, `NetworkWriter`): one stream and writer per thread, reused, instead of a new pair for each message to each player, and floats written big-endian from the stack (`BinaryPrimitives`) instead of a reversed new array each. The bytes are the same.
  - A last run on the VPS with players on (2026-10-25, the final build): ping from Ireland 67 ms on average, 146 at most; worst tick gap 476 ms; garbage collection 51-87 ms per 30 s; 5 slow ticks in 4 minutes. Runs there vary by a third from one to the next with the host's load: a full collection still took 185 ms in one.
  - On this PC, the same 9-bot scenario as the entry below: CPU 9.0% to 4.6% of a core, memory 1,003 to 316 MB. The bots got about 11% fewer monster shots, from the monsters further off that now stay put.
- **World server CPU and memory** (2026-10-24; a test stack with 9 bots, 6 in the realm, against the same scenario before: CPU 9.0% to 6.5% of a core, memory 1,003 to 763 MB, the realm's tick at ~1,300 monsters awake 6.05 to 4.04 ms, the shots and updates the bots got within 2%):
  - A moving entity's X and Y (StatDataType.None) no longer box their values and raise an event per watching player with a new `StatChangedEventArgs`: nobody watching means no event at all (`StatTypeValue`), and a move is one shared value-less event (`Entity.InvokeMoved`). Each player's per-entity stat dictionaries come back to a pool after the tick is sent (`Player.HandleStatChanges`, `HandleNewTick`, no LINQ there).
  - `CollisionMap.HitTest` returns a struct (`Area`) that a foreach walks without allocating, and `GetNearestEntity` finds the nearest in one pass (it built an array and ran `Aggregate`, measuring each distance twice); the player searches check `IPlayer` in the loop instead of a `Where`. Monsters' AI cost per awake monster fell about 25%.
  - Players work out the tiles and the map's objects in sight only when they step onto another tile (`UpdateTilesIfMoved`, `GetNewStaticObjects`), not every tick they move; a setpiece rendered at run time refreshes everyone's (`SetPieces.RenderFromData`).
  - The account lock is renewed every second without waiting for Redis on the world thread (`Database.RenewLockAsync`).
  - `Shoot` keeps its cooldown in one object per monster and `Prioritize` its index in cached boxes, instead of a new boxed int every tick.
  - The garbage collector: see "Running on a VPS" (workstation, background full collections).
  - Map tiles live in one array of 24-byte structs per map (`Wmap.TileData`, `WmapTileData`) instead of an object each: the 2048x2048 realm made 4.2 million of the world server's 5.2 million objects, all walked by every full collection. `WmapTile` is now a struct that views one entry (the map and an index), so `map[x, y]` code is unchanged; a tile outside the map is `default` (`Exists` false) where it was `null`. Descriptions and configs are stored as indexes into each map's `WmapPalette`s, static objects' cached definitions are in `Wmap.ObjectDefs` by tile index, and `Restore()` replaces `Clone()` for setpieces that reset a tile to the map file (`GarnetJade`). On the same test stack and scenario: 5.2 to 1.0 million heap objects, process memory 851 to 354 MB, CPU 6.2% to 5.8% of a core, no "GC pause" (the old code had a 257 ms gen 1 pause as the realm filled), bots' shots, updates and ticks within 2%.
- **A world server crash when connections drop together** (`ConnectionListener.Disconnect`): a disconnected client went straight back into the pool, so a new connection could get it while its old socket's last receive was still completing; that closed the new connection, and logging the `ObjectDisposedException` there threw a NullReferenceException on a socket thread, which ends the process (seen on a test stack when 10 connections were cut at once). Clients now go back to the pool 2 s later, and the log line takes any exception.
- **A world server crash on a disconnect, and staying down after it** (2026-11-18, Europe 2 down from 23:58 to 00:02): `Client.Reset`, on the socket thread, cleared the player's set of objects in sight (`CleanupPlayerUpdate`) while the world thread was still ticking that player and adding to it; "Collection was modified" escaped the socket callback and ended the process, unsaved. The cleanup now runs on the world's thread (`World.Post`), both socket callbacks (`NetworkHandler.cs`) log and disconnect the one client on any exception, and `ConnectionListener.Disconnect` still returns the client to the pool if its reset fails. The world proxy only ever replaced a world server for deploys and scheduled restarts, so nobody could play until it was restarted by hand; it now starts a new one (`rolling_restart.py up --no-build`) when the active one's process has been gone for 5 s, at most once per 5 minutes.
- **Allies' Suicide** (`logic/behaviors/Suicide.cs`): an ally's effect that is a GameObject (the Ghostly Prism's bomb, the Chaotic Scripture's beam and the others in `BehaviorDb.Allies.cs`) threw "Use Decay instead" every tick and stayed in the world until it closed (11,357 logged with their stack traces on the VPS on 2026-10-24). It now leaves the world, as `Decay` does; enemies still die.
- **Browser keys and clipboard** (client-rs `web.rs`, `textedit.rs` `clipboard`): winit cancels every key press on the canvas, which kept the page's paste, copy and cut events from ever firing, so Ctrl+V did nothing in the browser. A capture-phase keydown listener on the window now hands a few keys back to the browser (it replaces that event's `preventDefault` before winit's canvas listener calls it): Ctrl or Cmd with C, X, V, Insert, R, T, N, W, L, Tab, Page Up/Down and the zoom keys, Ctrl+Shift+I/J, Shift+Insert and Shift+Delete, and F5 and F12 unless a control is bound to them (`Settings::note_keys`). The game still gets them all. Copy and cut fill the page's copy or cut event (the sign-in screens copy at the key, as they take keys a frame later: `Front::copyable`), with `navigator.clipboard.writeText` when none comes (Safari); paste takes the paste event, with `readText` when none comes. Cmd counts as Ctrl for text editing in the browser and on macOS. Ships with a client release.
- **Phone fixes** (client-rs `web.rs`, `App::fit_renderer`, `hud::Layout::card_over`, `touch::Ctx::card`): `navigator.vibrate`, missing on iPhones and iPads, is looked up before it's called, since the exception ended the frame it was thrown in and the browser never asked for another: every round button buzzes, so the ability froze the game. The renderer's size and the fingers' scale are only set together; loading used to set the size alone, so presses landed beside the buttons until the phone was turned. The phone's keyboard taking the focus no longer drops the finger that opened it. An open character card moves the round buttons beside it and hides the minimap's marks and the gold and fame under it. In the vault during a Realm Pass season the Quests and Realm Pass buttons share their space evenly (the Quests button was 12 of the bar's 200 units wide). Ships with a client release.
- **Browser downloads** (2026-11-08; `tools/build_client_rs.py --web`, `client-rs/web/index.html`, `bsk-assets` `source.rs`, the gateway, `bsk-publish brotli`): every `?v=` was the version and commit, so each release made every browser download the whole game again (about 7.8 MB). Each file is now asked for by a hash of its contents: the module's, the wasm's and the manifest's are written into the page, each asset's into the built manifest's `versions`, so an update downloads the wasm and what changed. The build writes brotli copies (`.br`, level 11) beside the gzip ones, which the gateway prefers (the wasm 2.67 MB to 1.86 MB; a first visit 7.8 MB to 6.2 MB), and compresses the 3D models (`.obj`) too. The page preloads the module and the wasm together, and hands the browser's own response to the game (the loading bar counts a copy), so the browser keeps the compiled module between visits. Sounds and music, which the gateway passes on from the account server and which had no caching at all, are kept a day and then revalidated (ETag/Last-Modified and the browser's `If-None-Match`/`If-Modified-Since` are passed through, a 304 when unchanged). Old pages work with a new gateway and the other way round.
- **Oryx's Elysium's teasers** (`tools/build_elysium.py`, `BehaviorDb.Elysium.cs`): the guardians are gone. West, the Oasis's islet holds the `Ascended Totem` (a static object painted by the script on `Elysium32x32.png`: Oryx's staff on a plinth, for the Ascended items). East, the Pyramid's square is gone: its land is round and uneven (`void_edge`, a few slow waves round a circle) and all `LH Void Platform` floor (the Lost Halls' walkable void; `VOID`), seeping `VOID_LEAK` tiles out over the roads round it (thinning by a hash); its obelisks stand round it and two Host posts moved in, with the `Elysian Void Entity` on it: the Lost Halls Void Entity's XML under its own id (`VOID_ENTITY`; quest and boss flags stripped, 50,000 health), `Guardian()` (no attacks, its three Trees of Doom on death) and no loot table, so it drops nothing (seasonal boss drops only come with a loot table). `ElysiumGatekeepers` is the Trees of Doom and the Void Entity: nine trees now.
- **Oryx 5 weapons pass**: the Sword of Dark Enchantment shoots `Dark Enchantment Slash` and the Elysian Staff `Elysian Bolt` (`CustomProj.xml`; sprites by `tools/draw_oryx_uts.py`, the bolt on `OryxUts16x16.png`, `oryxUts16x16`). Each has an `<OnPlayerShootActivate ...>Pet</OnPlayerShootActivate>` (which adds XML before the BagType; the generated XML patched to match) summoning a helper (`CustomObjects.xml`, `BehaviorDb.Allies.cs`): the sword's `Dark Enchantment Orb` (proc 0.15, cooldown 2 s; `AllyFollow`, `AllyZap` 220-280 every 0.5 s within 5, 4 s: about +20% on a Warrior at 75 Attack and 50 Dexterity, who does about 3,570 a second against 50 defense) and the staff's `Elysian Halo` (Oryx 5's Halo Orb sprite; proc 0.1, cooldown 6 s; the new `AllyOrbit` 2 tiles at 120 degrees a second, `AllyShoot` two Holy Orbs 8 degrees apart every second for 120-150, 5 s). The Enthroned Staff is the Enthroned Spear, forged from the Elysian Staff (`ForgeRecipes.AscendedFrom`, read by `wiki_data.forge_recipes`), and every Enthroned item is copied without its numbers (`build_ascended_items.VALUELESS`: damage 0-0, no stats, ability effects or costs). The Rust client's window and taskbar icons are the website's favicon (`tools/draw_client_icon.py` writes `client-rs/app/icons/icon-32.png` and `icon-256.png`; `main.rs` `window_icon`, the taskbar one with `with_taskbar_icon` on Windows).
- **Oryx UT pass** (their outputs patched line by line; the Oryx behaviours; both copies of the equipment XML and `CustomItems.xml`): the Doom Poison is the Infernal Brimstone Poison (PoisonGrenade 2,000, `condEffect` Curse in place of Dazed, a `ConditionEffectSelf` Silenced 2 s, no donor shop, dropped by Oryx 4 alone). `AEPoisonGrenade` now applies an Activate's `condEffect` for `condDuration` to each enemy it hits (it never did: four other poisons' Sick, Dazed, Curse and Armor Broken now take hold too). Silenced refuses the ability on the server (`UseItem`) and the Rust client doesn't send it. The Cloak of Bloody Surprises is the Infernal Cloak of Bloodshed (DisplayId; +8 Defense, +10 Vitality; `ConditionEffectSelf` Bleeding 1 s). The Doom Dirk and Flying Doom Daggers are drawn with red between white and black, and Oryx 5's Ascended Gems of Adoration and Tenderness (0x5860, 0x5861; Oryx 4's gems' numbers, drops at 0.012 as Oryx 4's) in his colours, by `tools/draw_oryx_uts.py` (`OryxUts8x8.png`, `oryxUts8x8`). The gems' effects are new item tags: `<LowHealthBoost stat amount duration below/>` (a boost when health first drops below that share, again once it has been back above) and `<AbilityBoost stat amount duration chance/>` (a chance with each use of the ability), `Item.cs` and `Player.ItemProcs.cs`; their boosts don't stack (`ActivateBoost`'s `noStack`). `Enemy.Bleed` shows the Bleeding condition while a weapon's or pet's bleed runs (its icon), and `Enemy.Tick` doesn't drain health for the condition meanwhile. Gone: the Shattered Rune of Oryx, Broken Oryx Armor and Purified Doom Saliva (out of Oryx 3, 4 and 5's loot, the forge's recipes (the Potion of Maxy's and Tome of Poison's) and its prices), the Forge Amulet (out of Oryx 5's loot, and out of the forge: `DoomedEconomy.Forge` no longer halves the price for it, the advanced recipes (there were none) are left out, and the Rust client's window no longer mentions it) and the Burning Amulet (out of Oryx 4's and the Elder Tomb Support's loot); all five `<Unobtainable/>`. The Amulet of Dispersion (Amulet of Resurrection) has no `<Resurrects/>`: it never saved anyone from death.
- **Armours made plain untiered** (both copies of the equipment XML): Coral Silk Armor, Leaf Dragon Hide Armor, Esben's Shaman Attire, Fungal Breastplate, Resurrected Warrior's Armor, Breastplate of New Life and Candy-Coated Armor lose their `<Legendary/>`, `<Ascended/>` or `<Ethereal/>` (the Ascended tag is for Oryx 5's forged gear now); the Judge's Robe, which nothing drops, has `<Unobtainable/>` in place of `<Legendary/>`. Esben's Shaman Attire drops from the Ice Cave's loot balloon at 0.4%, as Esben's other untiered items (`BehaviorDb.IceCave.cs`).
- **Forge shards and the Ascended items** (`tools/build_ascended_items.py` writes their sprites, `AscendedItems8x8.png` (`ascendedItems8x8`, Rust client only), and their XML into both copies of `CustomItems.xml` between its marks; type codes 0x5840-0x585e): eight forge shards (Infernal and Ascended, a Weapon, Ability, Armor and Accessory Shard each), consumables with no Activate effect that go into the account's forge storage when used (`ForgeStorage.cs`, `DbAccount.ForgeShards`, field `forgeShards`, refused when full at 9,999). Oryx 4 drops the Infernal ones and Oryx 5 the Ascended ones in the 1% threshold, each at half that boss's Potion of Oryx chance (0.07 and 0.125), in place of the Shattered Rune of Oryx, Broken Oryx Armor, Large and Small Oryx Cloth and (Oryx 5) Purified Doom Saliva. Fifteen Ascended placeholders nothing drops, copied from the item named in the script (numbers; the weapons and leather and heavy armours their sprite too, with purple sparkles added by the script), all named Enthroned, marked `<Ascended/>`: the client's red slot edge (`tier_edge`), the "UT · Ascended" tooltip tag and the wiki's "Untiered (UT): Ascended" group. `ForgeRecipes.Ascended` makes each from a top-tier item (its slot's, or with slot 0 any of the kind: Oryx 5's own Enthroned Staff (gold with a crystal head, after the staff his sprite holds; it and the two rings are drawn by the script at 16 by 16 on `AscendedItems16x16.png`, `ascendedItems16x16`) from any T15 weapon, Enthroned Robe from any T16 armour, Enthroned Helm from any T8 ability, Enthroned Boots and Rings of Wrath and Grace from any T8 ring) and an Ascended shard, 2,000 fame. `DoomedEconomy.Forge` takes the ingredients its slots leave out from the forge storage when they're shards (`FindRecipe`), and no longer needs two slots (the one-item looks swaps were refused). Messages `FORGE_SHARDS` (100, the storage after `FORGE_DATA_REQUEST` and on every change; older clients keep it as unknown) and `FORGE_WITHDRAW` (101, one shard back into the inventory, by the forge). The Rust client's forge window: the Shards tab, a locked Enchant tab second, shard sockets filled from storage (slot 255 on the client side only), one entry per result (`filter`), the UT and Highest tier filters (`Rarity`), the Ascended items first in the list (`order`), and `--type` into its search. The wiki reads `ForgeRecipes.Ascended` (`wiki_data.forge_recipes`, `gen_forge_ascended`).
- **Untiered abilities** (item XML, both copies; which takes `activates` (an Activate's attributes changed, or it removed) now; `ForgeRecipes.ForgeOnly`; `DoomedExtraLoot`; the behaviours named), as the other kinds were, with the abilities' unfinished mechanics:
  - Helpers that did nothing (no behaviour) now have one (`BehaviorDb.Allies.cs`): the Genesis Spell's portals (`AllyZap`: the nearest enemy within 6 for 250 every 0.8 s, 4 s; placed by the new ObjectToss `offsetX`/`offsetY`, 2.5 tiles each way; the tooltip said 250 every 0.4 s in radius 6, about 10,000 on one target), Oryx's Escutcheon's beams (`AllyAOE` with `beam`: a `Lightning` effect falling from 6 tiles above, 850-950 within 2.25, Stunned 1.4 s; the second and third come by the new ObjectToss `delay` instead of a throw; `<Cooldown>` 2 as its tooltip says), the Chaotic Scripture's Chaos Beam (1800-2200 within 2.5), the Battalion Banner's banner (400-600 a second within 6, Damaging within 3, 4 s), the Hivemaster Helm's bees (`AllyFollow` and `AllyZap`: 120 every 0.6 s within 4, the first one's 50% Curse, 6 s), the Eye of Marble (`ConditionAura` Armored, Damaging and Healing 2 s within 4, 4.5 s), the Spirit Prism Bomb (500 within 6 after 2.4 s; it fired shots) and the Fake White Bag (`Decay` 40 s). `AllyAOE` takes a condition (with a chance) and `beam`. GameObject helpers end with `Decay`: `Suicide` throws for them. Other items whose helpers have no behaviour (the Oryxmas Ornaments' trees, Soul's Guidance, Lightning in a Bottle and more) are left for later.
  - The Rust client's item tooltip shows `ExtraTooltipData` (`EffectInfo` name: description), and leaves out its "Throws a …"/"Summons the pet …" lines when an item has it.
  - Fixes: a held ability (MultiPhase with an effect, the Crystal Shield) loses its condition when the mana runs out (`Player._heldAbilityEffect`, `Player.Effects`); it lasted until the key was let go. `/give` falls back to the item id when the display name is another object's (Prismimic, an event chest's).
  - `TierLoot.ExtraPoolItems`: untiered items in a tier pool at a weight (`Loots.Pick`; `wiki_data` `extra_items`, `pool_tier`): the Penetrating Blast Spell (`ST Spell`, T6 damage 80-165, MultiHit) in the T6 abilities at 0.25; the other one (0x9ce) is `<Admin/>`. The forge makes it from two Elemental Detonation Spells (1,000).
  - The Thousand Suns Spell shoots the new `Thousand Suns Wave` (0x582b, `CustomProj.xml`), the Idol Wave in yellow (`tools/draw_ability_fx.py`, `AbilityFx8x8.png`, `abilityFx8x8`).
  - Numbers and drops are in the changelog. Every ability loses `<Legendary/>`, `<Ascended/>` and `<Ethereal/>`; Cloak of the Mad God, Shield of Flowing Clarity and Seal of Divine Focus aren't admin items any more (no source), the Juggernaut's Chaos, Jade and Midas copies are. The ability pages keep empty special headings (`ALWAYS_SHOWN["abilities"]`). Ships with a client release (the tooltip, the items' data and the new sheet).
- **Untiered katanas and swords** (item XML, both copies; `ForgeRecipes`: `UntieredCap`, `ForgeOnly`; the behaviours named), as the other kinds were. Doku No Ken 165-215 (the T13 Sadamune's; was 120-150) with `<Bleed duration="3">360</Bleed>`; Ray Katana 175-175 (111) with `<ArmorPiercing/>`; Belladonna drops Arbiter's Wrath (1%), Oryx 3 Divinity (0.4%). The Platinum Sword is reworked as Rimebrand (see "The Platinum Sword reworked as Rimebrand" above). The T20 Oryx Tooth Sword and T22 Sword of the Angelic Soul are untiered (no tier reaches them; listed with the future additions) and the Oryx Tooth Sword's drops are gone (Oryx 3, 4, 5, the Christmas Oryx); Sword of Ghostly Power no longer drops (Elder Septavius). The America Sword is a `<Reward/>` (out of the `america` shop and the Turkey God's loot); the Turkey Leg of Doom is out of the donor shop. Forge: Demon Blade and Sword of Illumination swap (100); every untiered result costs at most `UntieredCap` 3,000 fame (`wiki_data` `FORGE_UNTIERED_CAP`; the Doomed Realms list reached 10,000), and the `ForgeOnly` reforges are 3,000 (were 6,000). The katanas and swords lose `<Legendary/>`, `<Ascended/>` and `<Ethereal/>`. Ships with a client release.
- **T15 weapons and untiered wands** (`CustomItems.xml` and item XML, both copies; `tools/draw_t15_weapons.py`, `gen_rs_manifest.RS_ONLY_SETS`; `TierLoot.DoomedPoolItems`; `ForgeRecipes`; which takes `pierce` now; the behaviours named). New T15 weapons, 0x5824-0x582a, each its kind's T14 copied a step up, the staff's step (T14 75-115 to T15 100-135: min ×100/75, max ×135/115) with +2 to each stat bonus: Sword of Ascension 333-358, Dagger of Divine Wrath 167-241, Bow of the Firmament 93-100 ×3, Wand of Absolution 213-265, Ame-no-Habakiri 243-271, Seraphic Blades 205-259, Fists of the Ascended 221-279. Their sprites are the T14s' recoloured in Oryx the Ascended God's own colours, his armour's blue-silver for blades and bodies, his shield's purple for grips and gems and his trim's orange-gold for guards and fittings (`T15Weapons8x8.png`, `t15Weapons8x8`; each `draw_t15_weapons.SOURCES` entry maps its T14's colours; they were white and gold before 2026-10-23). The Staff of Endless Energy's own sprite is recoloured the same way, as the sheet's eighth cell . The Staff of Endless Energy (Doomed Realms) is the staves' T15: 100-135 (was 120-180), +10 Def, and joins the tier pools by name (`TierLoot.DoomedPoolItems`, `wiki_data.tier_loot_types` `doomed_items`); its own 0.1% drop is gone. Oryx the Ascended God rolls `TierLoot(15, Weapon, 0.005)`. The forge makes each T15 from two T14s; the price scale of the weapon slots still ends at T14 (`scaleTop`), so T1-T14 prices are as before and a T15 costs 2,000 (armor, which runs to T15, is unchanged). The Eternal Sword is 180-180 with `<ArmorPiercing/>` (was 380-410) and untiered (it was T15, and would have had a tier recipe). Wands: Oryx 3 Lumiaire (0.4%); the Ice Tomb Chest Eternal Snowflake, Frozen and Snowblind Wands (0.5%); Esben Winter's Breath Wand (0.5%), which takes the T13 Wand of Evocation's numbers (153-211, 200 × 400, +9 Att, +7 Dex); Belladonna Wand of Budding Romance (1%); Ghost of Skuld Soul's Guidance (0.2%); Conducting Wand (Dr Terrible) and St. Abraham's Wand (Coffin, Lord Ruthven) 5%. Reforged Crystal Wand is shown as the Prismatic Crystal Wand, 153-211 (was 105-175, armor piercing as before, rate 1.65 kept), forged from two Crystal Wands (6,000). Look swaps (100): Wand of the Bulwark and Eternal Snowflake Wand, Wand of Evocation and Winter's Breath Wand. The wands lose `<Legendary/>`, `<Ascended/>` and `<Ethereal/>`. The Gear statistics page notes its measured runs used T14 weapons. Ships with a client release (the T15s and their sheet are in the client's data).
- **T16 armours; the Oryx set's ring and armours unobtainable** (both `DoomedRealms.xml` copies, `DoomedMonsters.cs` and `DoomedEconomyData.cs`; `TierLoot.DoomedPoolItems`; `ForgeRecipes.NeverForged`; `tools/draw_t15_weapons.py` `ARMORS`, `T16Armors8x8.png`, `gen_rs_manifest.RS_ONLY_SETS` `t16Armors8x8`; the Oryx 3, 4 and 5 behaviours; client-rs `hud.rs` tooltip; `wiki_data`/`wiki_gear` `unobtainable` group). The Doomed Realms T16s, which nothing dropped, are Oryx 5's own: their ids stay (`Sphinx Leather Armor`, `Armor of the Pyramid`, `Robe of the Nile`, so ones players hold keep working), shown as Hide of the Firmament, Armor of Ascension and Robe of Absolution, each its kind's T15 (Leviathan, Annihilation, Robe of the Ancient Intellect) recoloured in Oryx 5's colours and a tenth better, rounded up (health and mana to the next 5): +24 Def +8 Dex +5 Spd; +31 Def +85 HP +9 Vit; +105 MP +55 HP +19 Def +9 Wis +7 Att. White bag, `<Soulbound/>`, in the tier pools by name, and only Oryx the Ascended God rolls them (`TierLoot(16, Armor, 0.02)`). The forge doesn't make them: their Doomed Realms recipes are gone and `NeverForged` refuses them as results; they still count for the armour slots' price scale, as before, so no price changes. The Ring of Oryx, Oryx Hide Armor, Oryx Hide Robe, Oryx Scale Armor and Soul Spawned Armor (all T20) drop from nothing any more (Oryx 3, 4 and 5, Christmas Oryx, the unused generated Oryx 4 and 5, Elder Septavius) and carry `<Unobtainable/>`: the Rust client's tooltip says "Unobtainable: nothing drops it any more" and the wiki lists them in an Unobtainable group. Ships with a client release (the sheets, the XML and the tooltip line); the server's part (drops, forge) works with older clients, which show the old names and sprites until they update.
- **Hand-drawn dual blades, T15 weapons, T16 armours and Enthroned rings** (`BladesAndT15s8x8.png`, `bladesAndT15s8x8` in `gen_rs_manifest.RS_ONLY_SETS`; `T16Armors8x8.png`; `CustomProj.xml`, `CustomItems.xml` and `DoomedRealms.xml`, both copies; `tools/draw_t15_weapons.py`). The owner's own art, 2026-11-08. The new sheet is 18 cells a row: cells 0-14 are the dual blades T0-T14 (Bronze Daggers to Eclipse Blades) and the row below (18-32) their shots; column 16 holds the T15 Sword, Dagger, Bow, Wand, Staff of Endless Energy, Ame-no-Habakiri and Seraphic Blades, a row each (16, 34, 52, 70, 88, 106, 124), with each one's shot beside it in column 17. Each of these 22 weapons shoots a projectile of its own, `<item> Shot` (0x5888-0x589d, `CustomProj.xml`), keeping the old shot's `AngleCorrection`; before, tiers shared shots (Bronze Proj, Steel Proj, Master Proj for T12-T15, Kusanagi Slash, the staff's with the Archdemon's Soulfire Staff), and Master, Sovereign and Eclipse Blades shared one icon. The T16 armours are the owner's art on `T16Armors8x8.png`, which `draw_t15_weapons.py` no longer writes; its T15 sheet is drawn as before, but only the Fists of the Ascended still show their cell (and `build_ascended_items.py` copies from it and from the T16 sheet, so rerunning that would copy the new armour art into the Enthroned pieces). The Enthroned Rings of Wrath and Grace are the owner's 8 by 8 rings on `EnthronedRings8x8.png` (`enthronedRings8x8`; Wrath 0, Grace 1), set in `CustomItems.xml` and `build_ascended_items.py` `RINGS8`; their 16 by 16 cells on `AscendedItems16x16.png` are still drawn but unused. Ships with a client release; the servers need the XML too (the new shots' types).
- **Untiered staves** (item XML, both copies; `ForgeRecipes.ForgeOnly`; the behaviours named), as the rings, daggers and bows were. Drops: Oryx 3 Superior (0.4%); Oryx the Ascended God the Staff of Heavens (shown as the Elysian Staff, its shot the Elysium's Celestial Bolt, 0.4%), Staff of Endless Energy and Eternal Sword (0.1% each; their Doomed Realms recipes are out, so the forge doesn't make them easy); Esben and the Ice Tomb Chest Frosty's Walking Stick (0.5%), the Ice Tomb Chest Staff of Iceblast (0.5%), Limon Spirit Staff (0.9%), Belladonna Staff of Adoration (1%). Rates up: Extreme Prejudice 5% (was 0.9%), Tezcacoatl's Tail 5% (0.5%), Natural Essence 5% from the Elder Tree (0.5%), Crystal Serpent 2% (0.5%), Staff of Esben 2% (0.6%) with 140-180 damage (70-90). Staff of Tainted Light 95-105 (190-210). Out: Raw Fish of Terror's drops (Elder Coral Gift, Elder Thessal), the Anatis Staff's (April Fools Chicken, Giant Oryx Chicken) and its recipe (it's a `<Reward/>`), Staff of Endless Energy from the donor shop. Staff of Someone (`Doomie Staff`) and Yolo (`Doomie Yolo`) are `<Admin/>`. Forge look swaps (100 fame): Staff of the Cosmic Whole and Frosty's Walking Stick, Staff of Extreme Prejudice and Staff of Iceblast. The T14 staves already drop from Oryx 3, 4 and 5 (and the Marble Colossus) through the tier 14 weapon pool, like every T14. The staves lose `<Legendary/>`, `<Ascended/>` and `<Ethereal/>`. Ships with a client release.
- **Untiered bows** (item XML, both copies; `ForgeRecipes.ForgeOnly`; `BehaviorDb.IceTomb.cs`, `BehaviorDb.PuppetMasterEncore.cs`), as the rings and daggers were: the Ice Tomb Chest drops Arctic Bow and Bow of Eternal Frost (0.5% each, the Freezing Quiver's rate) and Puppet Master v2 the Blazon Bow (0.3%, the Thousand Shot's). Bow of Eternal Frost: 70-70 (was 49-70), `<ArmorPiercing/>` and `<ConditionEffect duration="1">Slowed</ConditionEffect>`; Icicle Launcher: 2 shots (was 3) and the same slow. Reforged Doom Bow: `ArcGap` 0 (was 20), `Amplitude` 0.8 and `Frequency` 0.5 (was 1, with no amplitude), so the pair's opposite waves (the phase alternates with the bullet id) part to 0.8 tiles each side and meet at the end of the range. Forge-only recipes: Reforged Doom Bow from two Doom Bows (6,000 fame), and 100-fame look swaps between items with the same numbers: Doom Bow and Sun's Judgement, Doom Bow and Bow of the Morning Star, Thousand Shot and Sunny Side Bow. The bows lose `<Ascended/>` and `<Ethereal/>`; the bows page keeps the empty headings (`wiki_gear.ALWAYS_SHOWN`). Ships with a client release.
- **Untiered daggers** (item XML, both copies; `ForgeRecipes.ForgeOnly`; the behaviours named below), as the rings were ("Untiered rings" below): new drops at each boss's UT rate, Esben (`ic Loot Balloon`, 0.4%) An Icicle, Oryx 3 (0.4%) Avarice, the Crystal Prisoner (0.3%) Crystal Dagger, Oryx 4 (1.2%) the Corruption Cutter, and Bounty Hunter's Dagger at 0.1% in the minion lists of Oryx 3, 4 and 5 (`CourtLoot`, `InfernalLoot`, `ElysianLoot`); Oryx 3 loses Doom Dirk and Flying Doom Daggers. The Corruption Cutter is shown as the Infernal Bloodletter, its shot a `<Bleed duration="3">120</Bleed>` (player shots already bleed through `Enemy.Bleed`, as pets' do), told in its description (the Rust client doesn't show `ExtraTooltipData`). Soul Tipped Dirk 120-230 at rate 0.9 (was 405-1045 at 1), `Amplitude` 0.6 and `Frequency` 1 (was 0.2 and 0.2). Forge-only recipes: Reforged Dirk of Cronus from two Dirks of Cronus (6,000 fame), Dagger of the Terrible Talon from two Obsidian Daggers (200, Poison Fang's price), and Dirk of Cronus to Phantasm Dirk and back (100, one ingredient). The Dirk of Cronus leaves the consumables shop. The daggers lose `<Legendary/>`, `<Ascended/>` and `<Ethereal/>`. Frost Lich's Finger stays without a source (there's no Elder Ice Cave). Wiki: the daggers page keeps empty Legendary, Ascended and Ethereal headings too (`wiki_gear.ALWAYS_SHOWN`, now by kind), a shot's bleed shows in its numbers, and a file's own loot lists (`static MobDrops[] X() => ...`) count for the monsters that call them. Ships with a client release.
- **Untiered rings** (item XML, both copies; `DoomedExtraLoot.cs`; `ForgeRecipes.ForgeOnly`; `MerchantLists.cs`; the behaviours named below): every ring that isn't tiered got a source, a change or a place.
  - New drops, at the rate of each boss's own untiered items: Oryx 3 (0.4%, 3% of the damage) Battalion Banner, Chancellor's Cranium, Collector's Monocle, Divine Coronation and Exalted God's Horn (shown as Celestial God's Horn); Oryx 4 (1.2%) Burning Amulet and the Gems of Adoration and Tenderness (shown as Infernal Gem of …); Oryx the Ascended God (0.4%) the Forge Amulet, in place of the Crown; the Elder Tomb's three bosses (0.9%, `ElderLoot`) Jade Beetle; the Pit Viper (1%) Crystal Bone Ring; Esben (0.4%) Esben's Wedding Ring; the Royal Cnidarian (3%) Mask of Cnidaria; the Active Sarcophagus (1%, in a white bag now) Mask of Anubis; Candyland's five bosses (0.5%) Candy Ring; the Swoll Fairy (0.5%) and Beefy Fairy (1%) Fairy Ring; Ghost of Skuld (0.2%) the Amulet of Dispersion (`Amulet of Resurrection`, which never had `<Resurrects/>`); and through `DoomedExtraLoot.Extra` (which `ElderDrops` applies too) the Christmas Oryx (1% each) the three Oryxmas Ornaments, Elder Thessal (1%) Coral Medallion, Elder Limon (0.25%, halved from 0.5% in 2.6.1) Necklace of Light and Elder Archdemon Malphas (1%) Ring of the Blood Harvest. Magical Lodestone is 2% from the Marble Colossus (was 0.125%).
  - Taken out: Crusader's Lost Relic and Burning Amulet from the Elder Tomb; the Crown (an admin item) from the Christmas Oryx, Oryx 5, the donor shop and its forge recipe; Santa's Hat is 5% from the Christmas Oryx (was 30%); the America Ring from the Turkey God and its shop; God Rushing from the donor shop; the Amulet of Dispersion from the consumables shop. Every set (ST) piece's drop is gone (Ancient Ruins, Belladonna, Candyland's Paladin set, Draconis, Haunted Cemetery, Mad Lab, Tomb, Undead Lair, Ivory Wyvern), and the Nexus Bazaar no longer sells the Enchanted Keys (`Store_4`), whose Mystery ST Crate was the other way to ST gear: set pieces have no source for now.
  - Numbers: Gem of Adoration +5 Att and Dex, Gem of Tenderness Wis 10 and +10 Spd, Mask of Cnidaria 200 MP, Mask of Lightning +50 HP and +5 Dex, Ring of Decades 200 HP, Ring of the Burning Sun +8 Vit, Ring of the Abyss 120 HP and 10 Def (was 500 and 24), Gold Medal the Silver Medal's 25 Vit and Spd with 45 Dex and 50 HP.
  - Groups: the rings lose `<Legendary/>`, `<Ascended/>` and `<Ethereal/>` (they're plain untiered items, reworked later); the medals and the America Ring are `<Reward/>` ("Rewarded by DODMG", a tag only the wiki reads); Creator's Ring (`Test Ring`), Test Horn and the Doomed Realms Amulet of Someone, Badge of the Proud Hero, Fallen Crown, God Rushing and Gods Path are `<Admin/>`. Reforged Forgotten Crown is made only by the forge, from two Forgotten Crowns (6,000 fame): `ForgeRecipes.ForgeOnly` lists recipes whose results no monster drops.
  - The WIP Admin Cat's ability threw "Admin Cat", which had a behaviour (`BehaviorDb.Allies.cs`) but no object, so nothing came: it's 0x571a in `CustomEntities.xml` (both copies), with the ring's sprite and the Flying Cato as its shot.
  - Wiki (`wiki_gear.py`, `wiki_data.py`): an untiered item nothing drops, sells or forges is listed under **Future additions**, set pieces under "Set pieces (ST): future additions", rewards under **Reward items**; the rings page keeps its empty Legendary, Ascended and Ethereal headings (`ALWAYS_SHOWN`). Gear cards list a Divine Forge recipe as a source. The loot reader takes `ItemLoot(item:, probability:)`, the `DoomedExtraLoot` entries, a Chest Spawner's loot as its boss's (the Shatters) and `ElderLoot` as the Elder monster's only.
  - Ships with a client release (names, descriptions, numbers and slot colours are in the client's XML); the server side works without one.
- **Staff auto-aim** (`/autoaim`, `Command.AutoAim`; Rust client `Game::auto_aim`, `main.rs` `say_lines`): an admin-only command that toggles, per account until the world server restarts, shots aimed at the nearest enemy (the mouse when there's none). The client only turns it on when the server sends a `Text` from `*AutoAim*` with `on` (a sender name no player can have; `Player.Init` sends it again on every world joined), so a player's own client can't: `--aim auto`, which aimed at the nearest enemy for anyone with the published desktop client, now sends `/autoaim` first and aims only once the server says yes. A modified client could still aim for itself; nothing on the server detects that. Old clients show the `*AutoAim*` line in an admin's chat. Ships with a client release (the server side works without one).
- **The arenas' wave and time box** (`ArenaPools.SendWaveInfo`; `ArenaWorld`, `DoomedBattleArena`): both clients' `ArenaMenu` start the clock on state 1 and otherwise set the time, but `ArenaWorld` sent its own `ArenaState` (Start is 2), so the clock never ran: it showed 00:00 until a rest set it. Both arenas now send the time with state 0 and then state 1 while a game runs, on joining, when the countdown ends and as each wave starts. The Battle Arenas (paid and free) didn't send the box at all; they do now, timed from the end of their countdown. Server only.
- **The Oryxes in the arenas** (`BehaviorDb.OryxArena.cs`, `ArenaTransition`, `BossStats(arena: true)`; `ArenaPools.OryxBosses`, `OryxWakeMs`, `StartInvulnerableMs`): Oryx 2, 3, 4 and 5 each start in a state `Where` that asks `ArenaTransition` whether the world's `IdName` contains "Arena". Outside one they go on to their usual first state (one tick later). In one they have arena health (60,000 / 75,000 / 90,000 / 110,000, a `BossStats` with `arena` set, listed before the untargeted one, which it overrides by setting `StatsTunedForWorld`), wake invulnerable and silent for `OryxWakeMs` (5 s, `ArenaWake`), then repeat only their first phase for good: Oryx 2's Attack (`Oryx2Attack`, three henchmen instead of five), Oryx 3's White attacks (`O3White`), Oryx 4's cycle without the ten invulnerable seconds of Silence (`O4Cycle`) and no Ascend or Rage, and Oryx 5's Judgement (Cross, Firmament, Hunt) without the Wardens, Host, Transcendence, Halo Orbs, Pillars or Concession. Their phases are now built by those helpers, shared with the dungeon fights, which are unchanged. The Battle Arena spawns an Oryx in its middle (16.5, 16.5; the public arena already puts bosses on its central spawn), since his patterns return to where he spawned, and a wave with an Oryx keeps everyone invulnerable for 5 s instead of 2.5. `AnnounceOnDeath` says nothing in an arena. Server only.
- **Damage events** (`WorldServer/core/DamageEvent.cs`; `serverSettings.damageEvent` and `damageEventEnemies` in `wServer.json`): the enemies named by object id deal `damageEvent` less damage (0.2: 20%). It's applied where their shots are broadcast (`World.BroadcastEnemyShootIfVisible` and `BroadcastIfVisible` for `EnemyShootMessage`, so the client and the server's hit check get the same lower number), to their `AoeMessage`s, and in `Player.Damage` (grenades and bombs). It covers their summons too: an entity brought in by a behaviour (`Spawn`, `SpawnGroup`, `SpawnRing`, `TossObject`, `TossObject2`, `TossOnDeath`, `InvisiToss`, `ThrowEveryNthEntry`, `Reproduce`, `ReproduceGroup`, `Transform`, `TransformOnDeath`, `DoomedRuntime.Spawn`) calls `Entity.SummonedBy(host)`, which sets `DamageEventSummon` when the host is named or is itself such a summon, so Oryx 5's stars, Halo Orbs, Pillars of Heaven and Ichor Sprites (through the Divine Ichor's `Transform`) and the court he tosses in are softened, while the same court monsters placed by the map in the rooms before are not. A new spawn site should call `SummonedBy` before `EnterWorld`. The Nexus login message names them by display id. Live: Oryx the Mad God 4 and Oryx the Ascended God at 0.2; set `damageEvent` to 0 (and redeploy the world server) to end it. Server only.
- **Free guilds event** (`serverSettings.freeGuildsUntil` in `wServer.json`, the moment it ends in UTC, such as `"2026-12-01T00:00:00Z"`; `Shared/database/guild/GuildPrice.cs`): making a guild costs nothing until then and the normal 1,000 fame after, with no redeploy (`CreateGuildHandler` checks the date on each guild). The Guild Register (`WorldServer/core/objects/GuildRegister.cs`; static in the XML, but `Wmap` loads it as an entity, since a static object's stats are sent once) sends its price as `MerchandisePrice` (0 during the event), which the Rust client shows on its button and in the name prompt; an older client shows 1,000 and is charged nothing. The Nexus login message names the last free day while it runs. Empty: no event. Live: until 2026-12-01 00:00 UTC.
- **Timed events: Halloween Sweet Treats** (2026-10-30; `Shared/resources/ServerEvents.cs`, `serverSettings.events` in `wServer.json`, `Tests/ServerEventsTests.cs`): a list of named events, each with a `start` and `end` in UTC and its effects, running from its start until just before its end with no redeploy. The one effect so far is on stat potions (`ServerEvents.IsStatPotion`: Potion of Life, Mana, Attack, Defense, Speed, Dexterity, Vitality and Wisdom, their `(SB)` and Greater ones; not the Max potions, the Candies of Extreme or other stat consumables): `potionChance` multiplies the drop's own chance in `Loot.Handle`'s per-player roll before the boosts (so the Loot Drop Potion, the Legends, guild halls, the Hall of Champions, weekend, `lootEvent` and the damage share multiply it as any drop's, and `Loot.Chance` caps it at a sure drop before the arena's rate), and `potionAmount` puts that many of the potion in the bag. Two events at once multiply. `GameServer.EventsTick` announces to everyone online when one starts or ends (not one already on when the server starts, nor while draining); the Nexus login message and `/boosts` show the running ones. Live: Halloween Sweet Treats, 2026-10-30 00:00 to 2026-11-07 00:00 UTC (the last day 6 November), potions twice as likely and two at a time. Tested on an isolated stack with an admin `bsk-bot` spawning and `/smite`-ing MegaRototos (BasicPots) in its vault, the event's window set a few minutes ahead in the stack's `wServer.json`: before it 2.28 potions a kill (210 kills; 2.27 expected), during it 9.02 (250 kills; 9.01 expected, a 72% chance per potion with the damage share and the 25% `lootEvent`, times two), after it 2.33 (140 kills); its start and end were announced on time and it ended by itself. The Nexus line and `/boosts` checked with the live dates. World server only.
- **Timed events: Necromantic Harvest** (2026-11-13; `ServerEvent.relicChance`, `ServerEvents.RelicChance`, `BossResurrection.AddRelicDrop`/`RelicChance`, `Tests/ServerEventsTests.cs`): an event's `relicChance` multiplies the Necromantic Relic's chance from every boss that leaves remains (`relicChance` in `resurrection.json`, 5%) before the loot boosts, capped at a sure drop; the damage threshold (2%) stays. Two events at once multiply. Its line in the Nexus and `/boosts` reads "Necromantic Relics drop twice as often from the Elder bosses". The wiki's Necromantic Relic page shows a note (`{{gen:relic-event}}`, `build_wiki.py` `gen_relic_event`, from `wiki_data.server_events()`) while such an event is running or still to come when the site is built, and nothing once it's over (the note stays until the next deploy rebuilds the site). Live: Necromantic Harvest, 2026-11-13 00:00 to 2026-12-01 00:00 UTC, relics twice as often (10%). World server and website.
- **Timed events: Twin Ascent** (2026-11-22; `ServerEvent.crucibleClimbs`, `ServerEvents.CrucibleClimbs`, `CrucibleRules.DailyClimbs`/`ClimbsLeft`/`SpentHint`, `CrucibleAccess.EventTimes`, `Tests/ServerEventsTests.cs`, `Tests/CrucibleTests.cs`): an event's `crucibleClimbs` multiplies the Crucible's climbs a day (one, two with a Gilded pass), counted against the same `crucibleDay`/`crucibleClimbs` fields. An event's `crucibleWhiteChance` (`ServerEvents.CrucibleWhiteChance`, `CrucibleRules.IsWhiteBag`, each `CrucibleFloor`'s `WhiteBag`) multiplies the five champions' white bags' own chance in `Loot.Handle` before the boosts, as `potionChance` does, capped at a sure drop (not the pets). Two events at once multiply. Its line in the Nexus and `/boosts` reads "you may climb the Crucible twice as often each day, and its champions' white bags drop twice as often"; the wiki's Crucible page shows a note (`{{gen:crucible-event}}`, `build_wiki.py` `gen_crucible_event`) while one runs or is still to come. Live: Twin Ascent, 2026-11-22 00:00 to 2026-12-06 00:00 UTC, two climbs a day, four Gilded, white bags at 2%; Second Ascent, 2026-12-26 00:00 to 2027-01-10 00:00 UTC, the climbs alone. World server and website.
- **Timed events: White Winter** (2026-12-27; `ServerEvent.whiteChance`, `ServerEvents.WhiteChance`, `Loot.EventRate`, `DuatLoot.Give`, `Tests/ServerEventsTests.cs`): an event's `whiteChance` multiplies the own chance of every item that drops in a white bag (`BagType` 6, the pets too) before the loot boosts, capped at a sure drop, on top of Hard Mode's and an event's `crucibleWhiteChance`; the Duat's whites, which roll outside `Loot.Handle`, too. `Loot.EventRate` is the one place that says what events multiply for an item. Its line in the Nexus and `/boosts` reads "white bags drop 1.5 times as often"; the wiki shows a note under the loot bags (`{{gen:white-event}}`, `build_wiki.py` `gen_white_event`) and on the Crucible page while one runs or is still to come. Live: White Winter, 2026-12-27 00:00 to 2027-01-11 00:00 UTC, white bags and Necromantic Relics (`relicChance`) 1.5 times as often. World server and website.
- **/realm2 for everyone** (2026-10-30; `Command.Realm2`, moved to `commands/player/`): any player can use it to go into the Nexus's Realm 2 (`RealmPortalMonitor.Realm2`, the one its portal leads to, never a new one or a key-opened one), refused while it's being built or full. Inside a Realm 2 the land list, `/realm2 next` and `/realm2 <land>` stay admin-only; anyone else is told which Realm 2 they're in. The wiki lists it (`COMMAND_HELP`). World server only.
- **Arena leaderboard in the Nexus** (`Shared/database/leaderboard/DbArenaRuns.cs`, `App/Controllers/ArenaController.cs`, `ArenaWorld`, `DoomedBattleArena`; Rust client `npc.rs`; `Arena Leaderboard` 0x4975 in both `CustomObjects.xml`, its trophy at 0x60 in `CustomAssets8x8.png`, placed at (48, 68) by `tools/build_castle_maps.py`): runs are kept in the sorted set `doomed.arenaLeaderboard` as `<unix ms>|<seconds>|<arena>|<players>` with the score `wave + (1,000,000 - seconds) / 10^7`, so of two runs to the same wave the quicker ranks first; older members (`<unix ms>|<players>`, whole scores) still read, with no time. The Battle Arenas time a run from the end of their minute's countdown; the public arena (`ArenaWorld`, which didn't record runs before) from the start of the game, and adds its run in `Over` with everyone who was in it at the start or at any wave. `/leaderboard` shows the time; the account server's `POST /arena/leaderboard` (`count`, at most 50) answers `<ArenaRuns><Run wave seconds time arena><Player>…`. The trophy's class is `ArenaLeaderboard`: the Rust client's interact panel opens a window with the best run in a card and the next nine in rows, and while the player is within 11 tiles a sign floats over it with the best run (`signs.rs`, fetched with `count=1` every minute while near; the window's fetch refreshes it too). Signs are cards drawn over a world object in the world's scale, never in the chat; another object can have one by adding its contents to `Signs`. An older client doesn't know the object.
- **Nine star colours** (Rust client `stars.rs`; `Player.STAFF_STARS`): the rank star's colour is one of nine steps, one per ninth of the most stars there are (5 per class), from light blue to white; it was one of five, a step per multiple of the number of classes, so most of the range was yellow. Staff are given 1000 stars (it was 100, which real ranks now pass with 30 classes) and the client draws 1000 and up green; `/stars` takes 0 to 1000. The rank tooltip's legend lists the same nine ranges (`stars::step_start`), the last ending at the most stars; it had kept the old ranges, a step per multiple of the number of classes, so it ran past the most there are.

- **Trading everything but admin items** (`Item.Untradeable`; `Player.Trade.cs`, `ChangeTradeHandler`, `MarketAddHandler`, `/sell`, `InvSwapHandler`, `InvDropHandler`; Rust client `ObjectDesc::untradeable`): an item is untradeable when its XML has `<Admin/>` or its id is in `Item.OpItems` (Doomed Realms' Doomie gear, Nuke, God Rushing, Doomed Gods, Doomed Hero Badge, and the developers' test items such as Test Ring, Keys and the GH keys). Only those are kept out of trades and the market, drop in a bag only their owner sees, and can't go into someone else's container. `<Soulbound/>` now only decides that loot drops in a private bag. The client's list (`OP_ITEMS` in `client-rs/crates/data/src/object.rs`) must match the server's; its tooltip says "Untradeable" instead of "Soulbound", and its market list takes Soulbound items.
- **The newer classes' gear in the tier drops** (`TierLoot.DoomedClassSlots`, `Loot.Initialize`): the slot types only the newer classes use are tier loot slots now (weapons 36 and 200; abilities 37, 30, 32, 126, 128, 130, 5000, 5005), and the tiered Doomed Realms items in those slots join the random tier pools, so a `TierLoot(3, ItemType.Ability)` can give a Basic Turret, Silver Halo or Pearl of Alleviation. Before, every Doomed Realms item stayed out of the pools, and these classes' gear never dropped. Other Doomed Realms items, and untiered ones, still stay out. Their `BagType` is raised to what the betterSkillys items of the same kind and tier use, so a T12 Blade lands in a cyan bag. Breaking one down (`BreakDownItemHandler`) no longer throws on its slot type.
- **Pirate's cannons tiered** (`DoomedRealms.xml`, both copies): Doomed Realms gave the cannons (slot 5005) no `<Tier>`, so they stayed out of the tier pools and nothing dropped them. Rusty to Wave Cannon are T0-T5 with their numbers unchanged; Nature, Shade and Fragment Cannon (each a copy of Wave Cannon with +2 Vitality and Wisdom) are T6-T8, stepped up as the quivers climb: 335-395 / 380-440 / 435-470 damage, 80 / 85 / 90 MP, +6 / +7 / +8 Dexterity, +2 / +3 / +4 Vitality and Wisdom. They take the Doomed ability bags of their tier, T7 and T8 Soulbound. Doom Cannon stays untiered. `GEAR_TUNING` now adds a missing `<Tier>`, sets `mp`, and changes a stat bonus the item already has instead of adding a second one. Ships with a client release: the client's copy has the new tiers and numbers for its tooltips.
- **Forge prices for abilities** (`ForgeRecipes.Build`, mirrored in `wiki_data.Data.forge_recipes`): a two-of-the-tier-below recipe for an ability slot type (a class's second slot) costs its tier's fame on the scale (`TierFame` at `round(tier * 14 / top)`, every ability kind and the rings reaching T8: 30, 70, 90, 200, 400, 500, 1000, 2000), including the ones in the Doomed Realms list, whose own prices went up and down (T6 2000, T7 1000; shields T6 500). Weapons and armor keep the Doomed Realms prices where its list has them.
- **The Divine Forge on the wiki** (`website/wiki/forge.md` and `forge.webp`; `tools/build_wiki.py`: `gen_forge_*`; `wiki_data.Data.forge_recipes`): its own page in the sidebar (an anvil sprite in `site.js`), with a shot of the forge's window as its banner (the Rust client's `--npc Forge --mouse-script` on an isolated stack, cropped to the window), how to use it, the two-for-one tier upgrades as one table of fame by tier (a row for each set of kinds that share a price list) and the other recipes with their items' icons. `forge_recipes` rebuilds the list as `ForgeRecipes.Build` does (the Doomed Realms recipes, tiered results capped at 2000 fame, the tier chains, and only tradeable, dropped, non-seasonal results); it gives the server's 447. Commands' forging section is shorter and links to it. The wiki also follows hand-written Elder monsters' loot to their generated definitions (`ElderDrops`; `wiki_data.Data.elder_loot`), so 115 Elder monsters' drops show on the gear pages. The forge's slot filters in the Rust client (`forge.rs` `slot_name`) name the newer classes' slot types, which fell back to "Item".
- **The wiki remade for players (2026-11-25)** (`tools/build_wiki.py`, `website/wiki/*.md`, `website/wiki/wiki.js`, `website/style.css`, `website/site.js`, `website/screenshots/`): the wiki home is a big search box with searches to try, "Where do you want to start?" tiles and a picture card for every page; the sidebar's five sections (Start here, Getting stronger, Dungeons and bosses, Classes, gear and pets, Things to do) fold, the page's own open; every guide has a one-line `blurb:` under its title, an "In short" box first and, for most, an in-game screenshot beside its title (`image:`), which opens full size in the site's lightbox. The search skips filler words ("how do I get stat potions" finds stat potions) and matches plurals. Getting started puts "Your first hour" after choosing a class and splits Options by tab. The filters on long lists (pets, dungeons, gear, classes) hid nothing you could see, because the cards' `display: grid` beat `[hidden]`; `[hidden]` now always hides. The Forge page's cropped `forge.webp` is replaced by a full screenshot.
- **Tier 9 weapons and tier 10 armor** (`LootTemplates.MountainDrop`, `BehaviorDb.Highland.cs`, `BehaviorDb.ToxicSewers.cs`, `BehaviorDb.CaveTT.cs`): the realm's ladder stopped at weapon T8 and armor T9 (the godlands gods' `MountainDrop`) and the dungeons began at weapon T10 and armor T11 (`BasicDrop`), so only the Treasure Pot, the Lava Fissure set piece, the Golden Oryx Effigy and a few Doomed Elder monsters dropped weapon T9 or armor T10. `MountainDrop` now adds weapon T9 and armor T10 at 2% each (1% since 2.7.10, all of it halved); the Beer God weapon T9 and armor T9 at 4% (2% since); the Natural Slime God weapon T9 at 5% and armor T10 at 3%. The Treasure Pot's armor skipped T5; it drops T5 and T10 at 3% (both were commented out).
- **Arena waves** (Season 1, until 2026-11; replaced by Season 2's rounds, below) (`ArenaPools`): both arenas spawned from the same seven stages, by wave: Realm (1), Godlands (5), Dungeons (10), Hard dungeons (15), Elder dungeons (20), Oryx (30) and Oryx's Court (40); each wave has `ceil((wave + players) / 2)` minions and one of its stage's bosses. From the Godlands on, two of those minions (`CarriedMinions`, fewer when the count would leave none for the current stage) come from earlier stages: the stage just before, plus the Godlands in every later stage, less any already in the current stage's list. From wave 30 (`ElderBossFromWave`) an Elder dungeons boss spawns as well as the Oryx stage's boss. As a wave spawns, both arenas send everyone a chat line with its number and stage (`ArenaPools.WaveMessage`). They replace the public arena's god list with five boss levels and the Battle Arena's own lists. Monsters that stay invulnerable (Limon's elements, Arachna's webs, Oryx's Suit of Armor and the Son of Arachna until a player is close) would leave a wave that can't end, so they're left out. The Oryx stage also has four of Oryx 3's court as minions, and Oryx 2 and 3 as bosses; Oryx's Court has the rest of Oryx 3's court, Oryx 4's Infernal Court and Oryx 5's Ascended Host as minions, and Oryx 3, 4 and 5 as bosses.
- **Developing locally** (`Dev Test.bat`, README "Developing locally"): servers and client on isolated stack slot 1, or `Dev Test.bat site` to build the website and wiki and serve `build\site` on 127.0.0.1:8000 (Python's `http.server`). `iso_stack.py stop` also stops anything still running from the stack's own folder that it didn't start (a world server opened by hand from `build\iso<N>\ws`), which otherwise kept its files locked and failed the next build. Its stack runs on the main checkout's data (`iso_stack.py start --main-data`: Redis in the main checkout's `build\iso1\redis`), also from a worktree's copy of `Dev Test.bat`, so every checkout tests with the same accounts and characters; only one stack holds the slot at a time (`stop --take-over` first), and `--fresh-data` is refused with it.
- **Pet heals on the wiki** (`tools/wiki_data.py`, `wiki_gear.py`): a PermaPet's `petHp` / `petMp` are ranges ("10-60"), which the wiki read as numbers, so healing never showed; each pet card on the Pets page now has a Heals block under its damage line, with a row for HP and one for MP: the range, how often and about how much a second.
- **Arena wave starts** (`ArenaPools.WaveStartInvulnerableMs`, `ArenaWorld.Spawn`, `DoomedBattleArena.SpawnWave`): as a wave spawns, both arenas make everyone in them Invulnerable for 2.5 s.
- **Potion of Max Life** (`ActivateEffect.StoreAmount`, `Player.AEIncrementStat`; `BehaviorDb.Tomb.cs`): it still raises health by 1000, so it fills the character to its class maximum, but at the maximum it stores 30 health (6 life potions) instead of 1000 (200): an IncrementStat activate's optional `storeAmount` is what goes into potion storage when the stat is maxed (the amount when it's absent), and the Rust client's tooltip shows it. It drops in a white bag (6), and the Elder Tomb's three bosses drop it at 1% (was 10%). The Elder Tomb loot in `DoomedMonsters.cs` is unused (`BehaviorDb.Tomb.cs` replaces it).
- **Potions of Max into storage** (both copies of `DoomedRealms.xml`; `Player.AttemptToAdd`, `AEIncrementStat`): each Potion of Max (Attack, Defense, Speed, Vitality, Wisdom, Dexterity, Mana, as Life before) still fills its stat to the class maximum, but on a maxed stat it stores 6 potions' worth (`storeAmount` 6, or 30 for mana): with no `storeAmount` it stored its whole amount, 100 potions (200 mana). Whatever an IncrementStat stores now stops at the storage limit: `AttemptToAdd` checked only that the count was under it, then added everything (49/50 became 149/50). A full storage still refuses the potion and leaves it in the inventory (`PotionStorageFull`), and the message gives the number stored and says when the storage is now full. The Potion of Maxy (unobtainable) and the admin Apples and Candies of Extreme still store their whole amount, up to the limit. World server deploy only; the new descriptions and tooltips reach the Rust client with its next release.
- **Potions of Max: half the drops, 10 into storage** (2026-11-19; `DoomedRealms.xml`, the drops in `BehaviorDb.*.cs` and `DoomedMonsters.cs`, `client-rs/app/src/hud.rs`): every monster's chance at a Potion of Max (Attack, Defense, Speed, Vitality, Wisdom, Dexterity, Life, Mana) is halved, thresholds and `ElderLoot` gates unchanged (44 drops: 0.1 to 0.05, 0.06 to 0.03, 0.05 to 0.025, 0.025 to 0.0125, 0.01 to 0.005). On a maxed stat each now stores 10 potions (`storeAmount` 10, 50 for Life and Mana), up from 6. The Rust client's tooltip divides Life's and Mana's `storeAmount` by 5 as the server does (it showed +30 for 6 potions). Loot boxes, the death spin and the Marketplace's tables (`community.json`, `Player.DeathSpin.cs`) are unchanged. The AIR client's copy of the XML is left as it was (deprecated).
- **Portal of Cowardice** (`UsePortalHandler`): it goes to a random realm only from a dungeon whose `ParentWorld` is a realm, else to the Nexus (it always took a random realm, the Nexus only when none was open).
- **Name changes cost fame** (`ChooseNameHandler.NAME_CHANGE_FAME`; Rust client `npc::NAME_CHANGE_PRICE`): changing a chosen name costs 50,000 fame (it was 100 gold); the first name stays free. Deploy the world server and the client together, or the old client keeps saying 100 gold.
- **Joining a started arena** (`World.Invite`, `World.CanEnter`, `Client.Reconnect`, `/summon`, `/visit`): an arena that has started (`ArenaWorld` after its countdown, a `DoomedMinigame` that isn't `Joinable`) only lets admins in, and a refused player used to be disconnected at the Hello ("Invalid Access Permissions"), which is what `/summon` did to a player it brought into a running arena, and `/arena` to anyone after the public game began. Now `Client.Reconnect` checks first for those worlds and says "That game has already started" instead, and `/summon` and `/visit` invite the account into the world for 60 s, which lets it in past `AllowedAccess` (`CanEnter`, used by the Hello as well). Someone brought in mid-game counts as taking part from the next wave, like anyone in the arena then.
- **Arena votes and chests** (2026-10-28; `DoomedBattleArena` (`Vote`, `CheckNext`, `SpawnWave(count)`, `PlaceChests`), `ArenaPools` (`NextVotesNeeded`, `CombineVotesNeeded`, `CombineDecided`, `MaxCombineAt`, `WavePot`), `ArenaVoteHandler`, `ArenaVotes`, `ArenaChest`, `InvSwapHandler`; Rust client `hud.rs` `draw_arena_votes`, `signs.rs` `arena_chest_sign`; `Arena Chest` 0x4988 in both `CustomObjects.xml`; tests in `source/Tests/ArenaVotesTests.cs`): before the first wave and between waves the players vote. Next (message 119 `ARENA_VOTE` 0, a toggle; GO in chat adds one) cuts the countdown to 3 s once at least half the players want it (`(n + 1) / 2`), once per countdown, and the timer still starts the wave if they don't; a Next that started the game also skips the first wave's own wait. Combine picks (119 with 1-5, kept from break to break) decide how many waves the next fight is: the most k that more than half the players picked at least (no pick counts as 1), at most 5 before wave 30 and from wave 28 at most 2 (`CombineBeforeWave` 30, `LateCombine` 2; since 2026-11-25, when a second Oryx comes while the first lives it spawns at `BesideMiddle`, the floor nearest 8 tiles to one side of the middle, so two Oryxes never share it). A combined fight spawns every one of its waves' minions and bosses at once, counts each wave for quests, and the break after it pays each wave's pot it covered (`_paidWave`), so the fame equals one wave at a time. Clients that send 119 with 255 (the Rust client, on its first `ImminentArenaWave` in a world) get 120 `ARENA_VOTES` whenever the votes change: open, next wave, max and decided combine, the votes needed, starting, and each player's Next and pick. The AIR client and older Rust clients never subscribe and keep GO. Two `ArenaChest`s (8 slots each, nobody's in `BagOwners`, so everyone in that Arena; `Container.KeepsWhenEmpty`, so they don't expunge) stand on the floor nearest two tiles either side of 4 south of the middle (57.5 and 59.5, 66.5). Items move only by `InvSwap` (standing on the chest, as any bag), which refuses soulbound items (`Untradeable`) and Oryx 5's own gear with a message; whatever is left is lost when the Arena closes. `bsk-bot --arena-vote "5;0"` votes at each break and logs the votes. Both sides need redeploying (world server and client).
- **The Arena's ring and gates** (`DoomedBattleArena`: `FindGates`, `SetGates`, `MoveInside`): the Arena plays on the Admin Arena's map (`Dungeons/Admin Arena.jm`, 124 by 127), not Doomed Realms' 34-tile room (`Doomed/Arena.jm`, deleted): a walled ring with lava inside its walls, four gateways (north, south, east, west), each shut by a pair of Oryx Doors, and the four spawn points outside in a dead forest. The Admin Arena itself keeps the map as it was. When the world is made, the Arena finds the doors, the gateway tiles beside and between them (along the wall, up to the next object), the middle (between the doors: 58, 62) and, by a flood fill from the middle with the gateways shut, the inside. The doors come off, so the gateways look and are open through the countdown. When it ends, the doors go back and `Iinvisible NoWalk` fills the tiles between them, as static tile objects, which both clients collide with. A placed tile object gets a new object id (`SetObject`), because players are only sent tile objects that have one. Anyone outside the inside then (outside, or in a gateway) is teleported to the nearest walkable tile inside that isn't lava, and so is anyone let in later (admins, `/summon`), at most every 2 s. Monsters spawn on floor within 18 tiles of the middle, an Oryx on the middle, and one that leaves the inside is removed, as before. The corner towers' floors, which lava cuts off, are no part of the ring's floor, and monsters keep out of them unless a player is in one (2026-12-17; `Joined`, `Nook` in `DoomedBattleArena.Lava.cs`). A game doesn't restart, so the gates don't reopen: the portal opens a new Arena. Server only.
- **Arena countdowns and GO** (`ArenaWorld`, `DoomedBattleArena`, `DoomedMinigame.CutCountdown`, `World.ChatReceived`, now virtual): the rest before wave N lasts `ArenaPools.WaveGapSeconds(N)`, 5 s plus 10 s every 10 waves, at most 20 s (it was 5 s). A player saying "GO" (any case) cuts the running countdown, before a wave or before the game, to 3 s, once per countdown.

- **Trading with the backpack** (`Player.Trade.cs`, `ChangeTradeHandler`, `AcceptTradeMessageHandler`; Rust client `hud.rs`): `TradeStart` lists 20 slots for a player with a backpack (12 without, `Player.TradeSlots`), and a trade puts what you get into your backpack too once the inventory is full. Offers from the client are cut to those slots, with equipment, empty slots and soulbound items left out (`Player.CleanTradeOffer`), in `ChangeTrade` and now `AcceptTrade` too (it took the client's offer as it came). Also fixed: `AcceptTrade` read the second offer with the first one's length, a missing trade target threw, and the partner's item data went through a transaction on the wrong inventory (the player's), so traded items' data could be lost or overwrite the player's; an item given away now takes its data with it. The Rust client shows the backpack as two more rows; older Rust clients show the first 12 and still trade. Deploy the world server and the client together.

- **Boss damage history** (`QuestDamageFullSubscribeHandler`, `QuestDamageFull`, `Player.SendQuestDamage`): a client that sends `QUEST_DAMAGE_FULL_SUBSCRIBE` (91) gets `QUEST_DAMAGE_FULL` (92) instead of `QUEST_DAMAGE`: everyone who hit its quest (name, class, damage; up to 255), the quest's maximum health, its own damage, and one more message with `Dead` set when the quest dies. The Rust client shows the top five under the boss and keeps the last 3 bosses it hit. Older clients still get `QUEST_DAMAGE` (the top three); a server without 91 ignores it.
- **The HUD's bar, and slots for a swap-out row** (`client-rs/app/src/hud.rs`; `InvSwapHandler`, `InventoryItems`, `EntityUtils.ForceUpdate`, `Player.ExportSelf`): the Rust client's HUD is one bar down the right of a full-window world (minimap, bars, character card; Nexus button, equipment, tabs and potions, inventory, interact area), with the boss and its damage at the top left. The server gets ready for a swap-out row the client will show in a later release: character slots 20-23, which were already saved with the character (28 slots) but unused, take their equipment slot's type (`Player.SlotTypes`), are sent to their owner as stats 144-147 (`SwapSlot0`-`3`), and `InvSwap` accepts them for players (other containers stay below 20). Before, slots 20-27 were tied to stats 75-82 (`HasBackpack`, `Skin`...), so changing one would have overwritten those; the free-slot searches (loot, `/gear`, crafting, `/ci`) also ran to slot 27 with a backpack and now stop at 19. Also fixed: a forced update of a backpack slot (a refused swap) sent the wrong stat (`BackPack0 + slot` instead of `+ slot - 12`). Potions come back out of their stacks: an `InvSwap` from slot 254 or 255 onto an empty inventory or backpack slot pops one.
- **Fame records in the game** (`FameStatsSubscribeHandler`, `FameStatsUpdate`, `Player.SendFameStats`): a client that sends `FAME_STATS_SUBSCRIBE` (93) gets `FAME_STATS` (94), the character's `FameStats` as id and count pairs, every 25 ticks while they change. The Rust client shows them in the character card's Records tab.
- **Realms for small groups** (`RealmManager`, `RealmWorld`, `World`, `CollisionMap`): a realm used to close after 25 event kills, one event at a time, each anywhere in the realm at full XML health (plus the `ScaleHP2` 20 to 35% per extra player, uncapped), so a few players couldn't close one. Now it scales with the most players the realm had at once in the last 5 minutes (`RecentPlayers`): events to close `clamp(players + 5, 8, 25)`, events at once 1, 2 from 6 players, 3 from 12. Event bosses (`ScaledEventMonsters`) get their health from the realm instead of `ScaleHP2` (`Enemy.RealmScaled`): 60% of it for 1 or 2 players seen within 30 tiles (each account once), 20% more per extra one, at most 300%; it only goes up, and a boss below its XML health gives that share of the experience (`Enemy.XpScale`). Loot is unchanged per kill. Table: 1 player 8 events, 1 at once, 60%; 3: 8, 1, 80%; 5: 10, 1, 120%; 10: 15, 2, 220%; 20+: 25, 3, 300% (before: 25 events, 1 at once, and 100%, 140%, 180%, 280%, 480%). The next event comes 15 s after one is spawned or defeated (`EventGapMs`), 25 to 80 tiles from a random player in the godlands-to-midlands band. An event is running while one of its parts lives (`EventParts`), so a boss that leaves no longer stalls the realm, and one nobody has hit for 10 minutes lets another come (at most 4 alive). The Killer Bee Nest counts once, when its third guardian bee dies (its bees used to count three times, through `ProcEvent`). The Shatters' Defense System event needs 5 recent players; the one every realm has as a set piece doesn't hold up events. The Castle is built on a pool thread (`CreateNewWorldAsync`). Admins: `/realmstatus`. Tested on an isolated stack with admin bots and `/killall`: 1 and 3 players closed a realm at 8 events and were all sent to Oryx's Castle.
- **Realm monsters wake by sight** (`World.WakesBySight`, `CollisionMap.GetChunksAround`): realms tick monsters within 2 chunks (32 to 47 tiles) of each player, or 3 for a sight radius over 20, instead of 3 chunks round every player, pet and decoy. With bots walking the godlands: 5 players before, 693 to 1,236 monsters awake, 1.5 to 2.6 ms per tick on monsters, 2.3 to 3.3 ms of work; 6 players after, 406 to 626 awake, 0.85 to 1.2 ms, 1.7 to 2.1 ms (about 2.3 times less per player). Tick stats show "enemies awake", and a player tick over 200 ms is logged as "Slow player tick". Other worlds keep the old rule. One 11 s "Slow tick" in the players phase was seen once before the change and not again; the new log names the player if it comes back.
- **Puppet Master's Theatre chest** (`EmbeddedData_PuppetMasterCXML.xml` and the client's `PuppetMaster.xml`): the Puppet Loot Chest (and the unused Puppet Treasure Chest) went from 30,000 HP and 35 defense to 15,000 and 15. It had RotMG's own chest values, but this server's Puppet Master has 30,000 HP (RotMG's had 70,000 to 150,000), so the chest was as tough as the boss and better armoured. Defense 35 also took 60% off each hit of the level-20 weapons the dungeon is meant for (a T10 staff at 55 attack: 56 to 21). Timed on a test stack with a level 20 Wizard, Staff of Astral Knowledge, 55 attack and dexterity, alone: 23.8 s of fire before, 9.3 s after, near the Manor of the Immortals' Coffin (RotMG's own 20,000 HP and 25 defense, about 16 s). Its `ScaleHP2(20)` still adds 20% per extra player, and its loot is unchanged. The other dungeon chests were left alone: the end-game balloons and chests (Lair of Draconis, Ivory Wyvern, Shatters, Ice Cave, Ice Tomb, Parasite Chambers) take a maxed T12 character about 18 to 26 s alone and Shaitan's about 35 s, all RotMG's values. The server decides the damage, so a world server deploy is enough; the client's copy only makes its own damage numbers match.
- **Recent Deaths** (account server, world server, Rust client): `Database.Death` pushes each death onto the Redis list `deaths:recent` (JSON: account and character ids, account name, class, skin, dyes, level, fame, killer, Unix time, world name), trimmed to the last 30 (`DbRecentDeaths`). `/fame/recent` (form field `count`, default 20) lists them newest first, with `Ago` in seconds so clients need no clock. The Legends screen's fourth tab shows them; a row opens that death's `/char/fame` summary. Admins' deaths are listed too (they're left out of the legends). `/fame/list` is unchanged.
- **Every class open from the start:** `Database.CreateCharacter` no longer checks the classes' `<UnlockLevel>` (a level in another class), and `/char/list` reports every class `unrestricted`; admin-only classes stay admin-only. The Rust client doesn't lock classes on its new-character screen any more. Skins still need their class level.

- **Castle nexus and vault** (`tools/build_castle_maps.py`): the nexus (`Exalt/Nexus Castle.jm`, 97 by 92 tiles, was `Nexus New Auru.jm`, 377 by 392) is a castle courtyard in the client's and website's look: curtain walls and towers with lit windows and a dark moat, the keep's great hall with the 21 realm portal tiles, the spawn with the healing fountains, two market wards with every shop's old stall count, and a south yard with the arena portals (`DoomedWorlds.NexusPortals` moved with them), the Wine Cellar and the memorial. The four shared nexus chests stay on their old tiles, which are their Redis keys (`DbNexusChest`). The vault (`Exalt/Vault Castle.jm`, was `Vault New Auru.jm`) is a cellar of Oryx's Sanctuary high walls with the same 60 vault chest and 26 gift chest tiles. Both are generated: change the script and rerun it. The old maps are still in the repository. The nexus was reworked on 2026-10-29 (see "The Nexus reworked around the market"): no south yard any more.
  - **Event maps:** the script also writes a decorated copy of each map per event in its `EVENTS` (now `Halloween`: jack-o'-lanterns, green candles, fallen leaves, dead and autumn trees, a cauldron), in decoration slots the layouts mark, so nothing players use moves. `serverSettings.mapEvent` in `wServer.json` (empty by default) picks them: a world whose map is `<map>.jm` loads `<map> <mapEvent>.jm` where one exists (`World.LoadMapFromData`). A world server reads it when it starts, so a rolling deploy switches it without kicking anyone. Since 2026-12-06, with it empty the month picks (`MapEvents.Seasons`, the Christmas Nexus above), and `none` turns event maps off.
- **Assassin poison** (world server): `PoisonEnemy` in `Player.UseItem.cs` ignores defense (it took defense off the total), spreads `TotalDamage` over `DurationMS` from the elapsed tick time with one hit a second (it hit every 1.2 s for a per-second amount, so it ran 20% long), and stops when the enemy dies or leaves the world (a dead enemy's timer used to fire every tick forever). `Enemy.Damage` kills at 0 health: it caps damage at the enemy's health, so the old `Health < 0` check let poison and other ability damage leave monsters alive on 0.
- **Nexus vault chests keep their items:** the shared Vault Chests the nexus map places (four of them) were plain containers, emptied by every world server restart. `NexusWorld.LinkVaultChests` links each to a Redis record (`DbNexusChest`) when the nexus starts: the hash `nexusChests`, fields `items.<x>_<y>` and `datas.<x>_<y>` for the chest's tile. Every change to a chest is saved at once, as vault chests are. Moving a chest in the map starts it empty (its old items stay under the old tile's fields). Since 2026-11-26 only registered accounts take items out (`NexusWorld.MayTakeFromVault`: swaps, drops, break-downs and using an item from the chest); guests can still put items in.
- **Training Dummy in the vault:** a `Training Dummy` (`custom/CustomObjects.xml`, type 0x4976, for the server and the client) stands 5 tiles east of the vault's spawn (`tools/build_castle_maps.py`), in reach of every weapon. It's an enemy with 1,000,000 HP that every hit heals back to full, so it never dies, and gives no experience. A player's first hit starts 5 seconds; then `DpsMeter` (`Enemy.DpsMeter`, fed by `DamageCounter.HitBy`, which every shot and ability hit goes through) tells that player alone, in chat, the damage they did and the damage a second: "Training Dummy: 1,234 damage in 5 seconds, 246 DPS." The next hit starts another 5 seconds.
- **Servers screen (Rust client 1.1.3)**: the character list has a Servers button again (the "Server:" pill under the characters opens it too). It lists the world servers from `/char/list` with Normal/Crowded/Full and the player count, as the AIR client's `ServersScreen` does; a click picks the server and returns to the characters, and the choice is kept (`preferredServer`). The AIR client's screen (title screen, Servers) is unchanged. Client only.
- `client/src/WebMain.as`: on a first run the map scale setting (`mscale`) is undefined until the player enters the game. The first window resize divided by it and asked for a 0-pixel-wide Stage3D back buffer (Error #3780); it now defaults to 1.
- **Server status history** (`source/App/StatusHistory.cs`): the account server samples the world servers every minute into Redis: `status:players` (a sorted set of `<minute>:<players>`, the last 24 hours), `status:up` (a hash of UTC day to the minutes a public world server was listed, 30 days kept) and `status:since` (the first minute sampled; unsampled minutes after it, such as the account server being down, count as down). `status:minute:<minute>` (5-minute TTL) makes sure only one account server counts a minute. `GET`/`POST app/status` gives `{ online, players, peak24h, days: [{ date, up }] }`, the last 7 UTC days oldest first with `up` the fraction of the day (null before the first sample); the website shows it under the download buttons (green from 99%, amber, red at 0, grey for no data). Deploy the account server and the site together; the old site keeps working with the new server and the new site with the old one.
- **RealmDex stats** (`source/App/Controllers/RealmdexController.cs`): `GET`/`POST realmdex/stats` gives the players online as plain text (the same count as `app/status`), for RealmDex's server list. Caddy rewrites `https://<site>/realmdex/stats` to `/api/realmdex/stats` (`deploy/deploy.py`), so it's `https://dodmg.com/realmdex/stats`.
- `source/App`: `char/list` and `app/serverList` send 127.0.0.1 as the world server address to clients on this PC, and this PC's LAN address to clients on the local network or reaching us through our own public IP.
- **Network performance** (world server):
  - Each world thread queues the messages it sends during one pass of its loop and sends them together at the end (`NetworkSendHandler.BeginBatch`/`FlushBatch`). A tick's messages leave in a few TCP segments per player instead of one segment per message.
  - World threads sleep until a player's message arrives or the next tick is due, instead of polling and keeping a CPU core busy for every world with players in it. `Program.cs` asks Windows for 1 ms timer precision so ticks stay 100 ms apart.
  - Fixed byte counting when a send needs more than two chunks, which could drop data and corrupt the stream. A message that doesn't fit in the send buffer now goes first in the next send, so messages stay in order.
  - Quick Edit is turned off in the World Server console window. Clicking in it no longer pauses the server.
  - Per-hit debug prints are gone from the console.
  - Ticks slower than 200 ms are logged as "Slow tick" in `logs/wServer`, slow passes over players' messages as "Slow messages", and every 30 s each world with players logs "Tick stats" (work, gaps between ticks, time per part, garbage collections); dungeons and vaults (branch worlds) log their own (`World.ReportBranchTick`), and their time also counts in the root's "world" part.
  - New dungeons, vaults and `/dungeon` worlds are built on a pool thread (`WorldManager.CreateNewWorldAsync`). Built inline, a dungeon froze the realm it was opened from, and every dungeon of that realm, for up to a second (measured: a 1070 ms gap with four players while one opened six dungeons; afterwards no slow passes). Players who use a portal while its dungeon is being built go in with the first.
  - Players in a dungeon or vault (a branch world, run on its realm's or the Nexus's thread) now wake that thread when they send something; their moves and shots used to wait for the next tick, up to 100 ms. That held only while someone stood in the root world itself: a root with nobody in it slept a flat 100 ms (`RootWorldThread`), so with everyone in dungeons opened from the Nexus every message waited for the next tick and the ping read about 100 ms high (bot on a test stack: 100 ms in Oryx's Inferno, 1-2 ms after). It now always sleeps until a message or the next tick.
  - The world server uses the workstation garbage collector, with full collections in the background (`WorldServer.csproj`). The server collector (chosen once because the default one stopped every world for up to 1.8 s on a full collection) stopped them for 50-420 ms at its gen 0 and gen 1 collections, several times a minute, under load on a test stack (9 bots, 2026-10-24, with and without DATAS); the workstation one had none over 50 ms in a 10-minute soak, with 400 MB less memory and less CPU. Every pause over 50 ms is logged as "GC pause" with its generation, kind and reason (`core/GcPauseLog.cs`): watch for long full collections there.
  - **Long pauses as a full collection starts** (looked into 2026-12-29, cause not found yet): on Europe 2 the first pause of a background gen 2 collection took 290-1556 ms ten times from 18 to 29 December, and 53-194 ms most other times; its last pause never reached 50 ms. The same pause is under 1 ms on a test stack on the PC and in a test program under WSL. Not the cause, from the live logs and `sar`:
    - memory handed back to Linux: the process kept its size across several of them (+5 MB at 867 ms, -10 MB at 572 ms). It does cost a little, about 20 ms per 250 MB under WSL, and `DOTNET_GCRetainVM=1` doesn't stop it;
    - disk reads (almost no major faults) and swap (none);
    - the heap's size, the players on, or how long the server had been up;
    - the VPS image's own `/etc/cron.hourly/free` (`drop_caches` at 17 minutes past each hour): most came long after it.
    A test program on that VPS beside the live server (55 s, 2026-12-29: 900,000 linked objects, 540 MB, 30 ticking threads, structures coming and going, seven forced full collections) didn't bring it about: those pauses were 0.3 to 0.9 ms at the start and 0.3 to 0.5 ms at the end. So the VPS and .NET alone don't cause it every time; what's left is something in the real server's own state, collections it starts itself after hours without one, or a rare stall of the host (one of about 40 ms on four of the six CPUs at once in that minute).
    Since 2.7.10 the line also says where the time went ("stopping, preparing, collecting, restarting") and the processor time used since the last pause. Little processor time across a long pause points at the VPS's host; much of it at the collector ("own") or Linux ("system").
  - The WorldServer and Shared projects are compiled with optimisation, in the Debug build that `Run Server.bat` uses too.
- `wServer.json`: port 2051 instead of 2050, and the public address.
- **Client rendering**, ported from the Doomed Realms client's optimisations and adapted to the GPU (Stage3D) renderer. In the nexus this took the test client from 110 to 191 fps.
  - **Ground chunks** (`Map`, `Square`): static ground tiles are copied into one 128x128 image per 16x16 tiles, and each visible chunk is one textured quad (one GPU draw call) instead of up to 256 tiles. Animated tiles and blended edges are still drawn on their own, on top; their plain texture also goes into the chunk so coasts have no dark seam. A chunk is rebuilt (as a new image, since the GPU caches textures by image) when a tile in it or next to it changes, at most 2 builds per frame, and freed after 10 s unseen (`TextureFactory.disposeTexture`). Clicks and aiming find the tile by inverting the ground transform, and objects drawn flat on the ground get their tile's corners from it.
  - **Tile culling** (`Map.draw`): of the 15-tile circle around the player, only tiles whose centre is on screen (with 2 tiles of margin, 4 below for tall sprites) are drawn.
  - **Batching** (`Renderer`): every plain quad of a frame goes into one vertex buffer, uploaded once, and each run of quads with the same image (or the same atlas page) is one draw call; GPU state that is already bound isn't set again. Shadows are one draw call. This is the GPU counterpart of Doomed Realms' particle batching.
  - **Texture atlas** (`TextureAtlas`): images up to 128 px that stay in use (sprites, wall faces, tile edges) are packed into up to six 1024x1024 textures, so runs of different sprites share a draw call. Tiles drawn on their own draw all base faces first and then all edge overlays, to keep the same images together.
  - **Fullscreen** fills the whole screen: the client works out how far its view reaches and asks the server for that sight radius (`VIEW_RADIUS` message, 15 to 40 tiles; `Player.SightRadius`). Players with a normal window keep 15 and its cost. At 4K the whole view draws at about 78 fps (with ~340 draw calls instead of ~1060).
  - **Projection cache** (`Camera`, `Face3D`): while the camera only moves (no rotation or zoom), wall and tile faces reuse their projected shape and texture matrix, shifted by the camera translation. Tiles also no longer rebuild their texture matrix every frame when their offset hasn't changed (`SquareFace`).
  - **Projectiles** check the distance to each target before anything else.
  - **Flashing objects:** the renderer's atlas check only peeks at an image's one-frame tint (`GraphicsFillExtra.peekColorTransform`); it used to use it up, so objects stopped flashing.
  - **Errors:** `GameSprite` keeps its frame time up to date even when a frame throws, so the player can't run away at the speed of the time since the error.
  - **No garbage per frame:** the game used to create about 4,000 objects every frame at 4K, now about 40. `TextureRedrawer` finds cached images without building string keys, the boss damage text is only set when it changes (it was set and measured once per object in the world, every frame), and `GraphicsFillExtra` no longer makes a new ColorTransform per lookup. A normal-sized window went from 139 to 201 fps.
  - **Performance Stats** (Options) also shows the map draw time per frame (and how much of it is the GPU), the time in tiles, objects and the HUD, the draw calls by kind, and `frame = game + flash`: the game's own time per frame against the AIR runtime's. The runtime needs about 4 ms per frame at 4K to composite the screen, whatever the game does, so about 240 fps is the ceiling there.
  - Not ported, because betterSkillys already has them or they only mattered in Ruffle/Flash: the frame-rate option and render-quality toggle (both exist), projectile hit lists (exist), the fullscreen zoom (betterSkillys has map scale), and the Ruffle fixes (outline glow, chat text, 32-bit float drift).
- **Build warnings** (all projects build with none):
  - `Enemy.OnDeath` was never raised, so `OnParentDeathTransition` (used by Lost Halls monsters) never fired. It is raised on death now, and the transition keeps its flag per monster instead of on the shared behaviour definition.
  - BouncyCastle 1.8.9 (known vulnerabilities) is replaced by BouncyCastle.Cryptography 2.4.0; login password decryption (`RSA.Decrypt`) was checked against .NET's own RSA.
  - Obsolete crypto calls in `Shared/Utils.cs` use their replacements, an unused `APIItem` class with a placeholder secret in `MarketBuyHandler` is gone, and the rest were unused code, duplicate usings and Json.NET-filled fields.
  - `/sell` had a dead check (`item.Tier == null`, but untiered items have tier -1); it was removed and the behaviour is unchanged: untiered weapons, armour, rings and abilities still can't be sold.
- **Server name** (`WorldServer/wServer.json`): "Europe" in the server list, was "Localhost".
- **Spawn tiles in setpieces** (`Wmap.ProjectOntoWorld`): a setpiece's Spawn-region tiles were added to the world's spawn points, and the realm's `Shtrs Defense System.jm` (the Avatar's arena) has four, so some players entered the realm in it. Setpieces no longer add spawn points (and a repeated region tile no longer throws).
- **Boss health** (`ScaleHP2`): its default `scaleStart` was 0, so even a lone player added its percentage (15-40%) to every boss using it; scaling now starts with the second player. Dr Terrible 55,000/25 def to 25,000/20, Horrific Creation 60,000/30 to 35,000/25 (Mad Lab), Ghost of Skuld 130,000 to 50,000 (Haunted Cemetery). The other bosses were checked against their dungeon's tier and left as they are.
- **Pet owner stat** (`Pet.ExportStats`, `StatDataType.PetOwner` = 143): a pet sends its owner's object id, so the Rust client can fade or hide other players' pets and their effects. It is an int stat, so older clients read and ignore it.
- **Blobombs** (`BehaviorDb.Avatar.cs`): the Avatar of the Forgotten King's "Blobs, attack!" phase only taunted; it now orders the 8 `shtrs blobomb maker` objects around its arena to spawn Blobombs, as the Shatters' first boss does.
- **Buying a character slot** (`App/Controllers/AccountController.cs`): the handler awaited a command queued on a Redis transaction before running the transaction, so it hung forever holding the account lock. Being `async void`, it had already answered with an empty success, so the client showed the slot while the server never added it, and logging in failed with "Account in use" until the 45 s lock expired. It now runs the transaction, releases the lock and answers with the real result (success, insufficient funds or account in use).
- **Moves onto no-walk squares** (`MoveHandler.cs`, `Player.RejectMove`): the client only stops a player entering a no-walk square, so it can end up standing on one (it happened on a Sprite World "Space" square). The server disconnected for "NoClipping"; with that disconnect commented out it still dropped the move without counting its tick, so the next move disconnected with "TickIds don't match". It now keeps the server position, counts the move, and sends the player back with a Goto, at most once a second.
- **Taunts from game objects:** `Taunt` assumed its host was an enemy and threw for game objects (spawners, controllers), so their lines were never said. It now works for any host.
- **Beer God:** the realm event in the high forest had object data but no behaviour, so it stood still. It now wanders until a player comes near, then follows and throws beer barrels (Drunk) and punches, with a ring of shockwaves every few seconds, and at 30% health "Last call" does all three faster. It drops tiered loot, the Mighty Stein and the Mini Beer God pet stone (`BehaviorDb.Highland.cs`).
- **Monsters without HP:** objects with no `MaxHitPoints` (anchors, spawners, traps, controllers) started at 0 HP and `Enemy.Tick` killed them on their first tick, before their behaviour ran. 139 behaviours were affected, among them the Tomb's boss anchor (which dropped the exit portal at once), the Pentaract, turrets and most dungeon controllers. Only enemies with HP now die at 0 HP; the others end through their behaviour.
- **Missing projectiles:** 358 `Shoot` behaviours named a projectile index that their monster's XML doesn't define, so `Shoot` logged "Doesnt have projectile" and the attack never fired. Each now uses the projectile it most plausibly meant: the Forgotten King's tentacle spirals 4 → 0 (White Bullet, otherwise only in its death burst), the rage rings of Oryx 2 and Oryx Deux 7/8 → 13/14 (the Quiet and Weak spinners), Cyclops God's blade attack 4 → 10 (Blade), the NM Blue Dragon God 4 → 6 (the Red Spinning Fireball it never used), Stheno's spiral 2 → 1 (the blinding bullet), the Red Guardian Bee 4 → 3 (its Ball; the other guardian bees' 4 is a second Ball), Archdemon Malphas and Malphas Deux in their small phase 1 → 0 (fast small bullet), the Royal Cnidarian's rings 0 → 2 (Bubble Wave), F.E.R.A.L.'s spray 0 → 2 (Psychic Attack), and the Wishing Troll, Epic Larva and small Cnidarians to the only projectile each has. `python tools/check_shoot_projectiles.py` lists any such call; it attributes each `Shoot` to the `.Init` it is in, or to every `.Init` that calls its helper method.
- **Nexus Bazaar** (`Exalt/Nexus New Auru.jm`, built by `tools/build_nexus_bazaar.py`): the big sand island south of the town, with the class memorial, couldn't be reached, because the town's dock ended at Dark Water Flowing. A bridge now continues the dock to the island, a road with lanterns leads to the memorial plaza, and nine market pavilions stand around it, with palm trees and beach umbrellas on the open sand. Only stores 5 and 6 (pet generators, large cloths) had stalls on this map, and the other shop lists were empty. Every bazaar shop sells for fame (players have no way to earn gold); prices match the Doomed Realms `/shop` where both sell an item (`MerchantLists.cs`):
  - Dungeon Keys (Store 11): the regular key of each of the 43 dungeons that has a world, 30 to 1500 fame (three times the old prices), and the Doomed keys too, with the Hash and Doomed Cellar incantations kept at 500 and 1000 fame (`DoomedKeyPrices`). Elder Keys (Store 12): every Elder dungeon's key, for gold only (`ElderKeyPrices`, "Elder keys for gold" in Changes from upstream); before, Store 12 sold the Elder and Doomed keys for fame. The Christmas Key isn't sold anywhere since 2026-10-24. Keys players hold still open Christmas Oryx's Chamber; nothing drops it. Enchanted Keys (Store 4): 18 keys that also turn into a Mystery ST Crate, at twice the key plus 250. Guild, test and reusable keys aren't sold.
  - Stat Potions (Store 1): the eight stat potions, 150 fame (Life and Mana 300). Consumables (Store 2): health and magic potions, tinctures, effusions and drake eggs. Specials (Store 3): XP Boosters, the Loot Drop Potion, Backpack (1,000 fame since 2026-12-09; 500 before) and mystery dyes; the Backpack always has the first of its three stalls (`ShopItem.Pinned`, `NexusWorld.Init`: a pinned item keeps a stall that never times out, sells out or is discounted, and leaves the other stalls' rotation) since 2026-12-11; Vault Chest and Char Slot Unlockers aren't sold in the Nexus Bazaar. More vault chests cost 500 fame in the vault; character slots cost 1,000 fame on the character screen. Small cloths, clothing dyes and accessory dyes (Stores 7 to 9) rotate through their stalls as the town's large cloths do.
  - Merchant fixes: a stall whose shop had every item out on other stalls was dropped for good (`NexusWorld.SendOutMerchant`); it now waits and tries again. A shop item missing from the game data is removed at start-up instead of becoming a merchant with an invalid item.
- **Nexus fountains:** the four fountains in the nexus's water basins were the frozen winter kind, which give off nothing. They are now the White Fountain, with its spray, and standing within 3.5 tiles of one gives the Healing condition (`NexusWorld.HealByFountains`, renewed every half second). The map change and the healing take effect when the world server restarts.
- **Client updates** (account server): `/client/` serves the published Rust client (`serverSettings.clientFolder` in `server.json`, else the nearest `dist/client` above the server) for players' clients to update from. The release lists are never cached; the files, named by their content's hash, are cached for good. It's there once the account server restarts with this, and `dist/client` exists when it starts (`Run Server.bat` publishes before starting the servers).
- **Quest damage dealers** (`QUEST_DAMAGE_SUBSCRIBE` 89, `QUEST_DAMAGE` 90): a client that asks gets its quest's top three damage dealers and its own damage, as the server counts them (`DamageCounter`), whenever they change (`Player.SendQuestDamage`, checked twice a second). The Rust client shows them under the boss bar. The AIR client never asks, so nothing changes for it; a server without this ignores the request.
- **Boosters:** the XP Boosters and the Loot Drop Potion mark their effect with `<XpBoost/>` or `<LDBoosted/>` and a `<Timer>`, which nothing read, so using one did nothing. `Player.Activate` now starts the boost from them (`<Timer>-1</Timer>`: until level 20). Using an XP Booster while one runs gives it back instead of eating it, and starting one says so. `/boosts` lists an active XP Booster (it only counted ones with a positive time, so one lasting until level 20 never showed) and the time left. Loot tier boosts (`<LTBoosted/>`, the Loot Tier Potion and half of the Lucky Clover) still aren't implemented, so the Loot Tier Potion isn't sold.
- **Dungeons** (world server):
  - Map files are looked up without regard to case (`XmlData.WorldDataCache`). Cave of a Thousand Treasures and the Avatar, Skull Shrine and Grand Sphinx setpieces didn't load before.
  - At start-up the server logs worlds whose map is missing and portal destinations with no world (`XmlData.ValidateWorlds`).
  - New world entry for Wine Cellar (map and Oryx 2 already existed). The Ivory Wyvern world is now `The Ivory Wyvern`, the name its portal uses.
  - Maps that placed the nonexistent "Portal to Nexus" (Ocean Trench, Oryx's Chamber, guild halls) use "Nexus Portal", which `UsePortalHandler` treats as an exit. A portal without a destination shows an error instead of throwing.
  - Loot entries that named missing items were fixed (display names replaced by ids, such as `PriestST1` for Book of Geb) or removed (items not in these XMLs).
  - **Endgame:** when a realm closes, its players are sent to a new Oryx's Castle (`RealmManager.SendPlayersToCastle`) instead of being teleported inside the realm. In the castle, killing both Stone Guardians opens the wall to Janus the Doorwarden (`md dwGenerator`); Janus (new fight) drops the Oryx's Chamber portal, Oryx 1 the Wine Cellar portal.
  - **The Oryx chain** runs from a realm's close to the end of Doomed Realms' content. Janus drops the open Chamber portal; each Oryx after that drops a locked portal to the next stage, which takes an incantation to open (below), and a Realm Portal: Oryx's Castle (Stone Guardians, then Janus) → Oryx's Chamber (Oryx 1) → Wine Cellar (Oryx 2) → Oryx's Sanctuary (Oryx 3, new) → Oryx's Inferno (Oryx 4; Doomed Realms' Hash Cellar) → Oryx's Elysium (Oryx 5; Doomed Realms' Doomed Cellar). Each Oryx's death is announced server-wide.
    - **Difficulty curve:** `BossStats` (`logic/behaviors/BossStats.cs`) sets each boss's health, defense and shot damage from its behaviour, so the stages sit on one curve without changing the client's XML. Shot damage is the XML damage times a scale (`Enemy.DamageScale`, applied in `Shoot`). Health rises by a share of the base for each player after the first. It also clears the random rare/epic/legendary roll quest monsters get (up to triple health), which would break the curve.

      | Stage | Boss | Health (solo) | +per extra player | Defense | Typical shot |
      |---|---|---|---|---|---|
      | 1 | Stone Guardians (each) | 35,000 | 25% | 30 | 85-110 |
      | 2 | Janus the Doorwarden | 70,000 | 25% | 25 | 120 |
      | 3 | Oryx 1 | 100,000 | 30% | 35 | 90-210 |
      | 4 | Oryx 2 | 130,000 | 30% | 40 | 135-240 |
      | 5 | Oryx 3 | 180,000 | 30% | 45 | 170-245, Exalted 195-350 |
      | 6 | Oryx 4 | 240,000 | 30% | 50 | 140-280, rare 410-500 |
      | 7 | Oryx 5 | 320,000 | 35% | 55 | 270-350 |

      **Loot** rises the same way. `python tools/oryx_loot_report.py` works out what one player can expect per kill from the tables, as `Loot.Handle` rolls them: each entry is rolled at its chance times 1 + the player's share of the damage + the loot boosts, so a solo player rolls at about double the listed chance and each of three equal players at about 1.6 times (with the 25% server-wide event). `--ref <commit>` reads older tables, `--compare` adds other late dungeons' bosses for scale and `--items` the chance of each white- and special-bag item. Every player who did enough damage rolls the whole table for their own soulbound bag: 1% of the damage for the sure drops, 3% for the further stat potions and the rare items, 5% for the gear (it was 5% and 10%, which left a weaker player in a group of five without gear or the Oryx set). For a player in a group of three:

      | Stage | Stat potions | Life / Mana | Potion of Oryx | Gear (tier) | Oryx set | White bag |
      |---|---|---|---|---|---|---|
      | 1 Stone Guardians (both) | 2.6 | - | - | 0.8 (T10-12) | - | 1.3% (Ancient Stone Sword) |
      | 2 Janus | 3.1 | - | - | 0.5 (T10-12) | - | - |
      | 3 Oryx 1 / Giant Oryx Chicken | 4.2 (2 sure) | 0.2 / - | - | 0.9 (T11-13) | - | the Chicken's own items 17% |
      | 4 Oryx 2 | 5.0 (2 sure) | 1 / 0.95 | - | 1.0 (T12-13) | - | 2.8% (Seal of Blasphemous Prayer, Doom Bow) |
      | 5 Sanctuary court (12 monsters) | 3.1 | 0.2 / - | - | 2.2 (T5-13) | - | - |
      | 5 Oryx 3 | 5.5 (2 sure) | 1.6 / 1 | 11% | 1.0 (T13-15, T6-7) | 5% | 9% (Oryx's Escutcheon 4%, the set) |
      | 6 Oryx 4 | 6.0 (2 sure) | 1.9 / 1.1 | 22% | 1.2 (T13-15, T6-7) | 15% | 15% |
      | 7 Oryx 5 | 7.9 (4 sure) | 2.3 / 2.1 | 40% | 1.7 (T14-15, T6-8) | 25% | 25% (the set, Doom Poison, Sword of Dark Enchantment, Crown) |
      | Lost Halls' Marble Colossus, for scale | - | 1 / 1.4 | - | 2.1 (1.4 of it T13+, T6) | - | 0.8% |

      Before the 2026-10-19 rebalance the same player got 1.4, 1.9, 2.2, 2.4, 2.6, 2.9 and 3.8 stat potions down the chain, about 0.6 pieces of gear a kill at every stage (Oryx 5's top gear was below the Marble Colossus's), Potion of Oryx 6%, 13% and 24% from Oryx 3 to 5, and an Oryx set piece 7.6% (Oryx 4) and 17% (Oryx 5) of the time. Now each Oryx gives sure Attack and Defense (Oryx 5 Speed and Dexterity too), Life from Oryx 2 on and Mana from Oryx 3 on, and each stage's gear is a tier up: T7 abilities and rings from Oryx 3 (0.8%), Oryx 4 (3%) and Oryx 5 (5%), and T8 ones only from Oryx 5 (0.6%), the only places they drop. Oryx 3 now has the Oryx set at 0.4% a piece and Oryx's Escutcheon at 2.5%; each piece is 1.2% from Oryx 4 and 2% from Oryx 5 before the multiplier. Oryx 2 adds Doom Bow (0.8%), as in the original game's Wine Cellar. A solo player rolls at 2.25 times: Oryx 5 then gives a Potion of Oryx about half the time and a given Oryx set piece 4.5% of the time, so the set still takes many full runs. A Potion of Oryx counts as all eight potions (`/forge` makes one from them). Oryx 4 and 5 also drop the Oryx forge materials. The first tables were far richer: with the weekday boost bug below, Oryx 5 gave each of three players a Potion of Oryx every kill and an Oryx set piece or other special item about half the time.
    - **White bags for the Oryx set:** Doomed Realms numbered its loot bags differently, so the Oryx set dropped in brown and blue bags without an announcement. `DoomedRealms.xml` now gives the set, Doom Poison and Sword of Dark Enchantment the white bag (6) and Potion of Oryx and Potion of Power the special-consumable bag (7).
    - **Weekend loot boost:** `Loot.Handle` added `wkndBoost` (+30%) to every roll every day, while `/boosts` and the login message only claim it on weekends. It now applies only when `World.isWeekend`. This lowers drop rates everywhere on weekdays, back to what players are told.
    - **Castle:** the Stone Guardians' ring attacks never fired: `RingAttack` only shoots when its radius is 0, and theirs was 20. They now use `Shoot` rings. (Other monsters' `RingAttack`s with a radius are left as they are.)
    - **Oryx 1** cycles minions, an invulnerable dance with ring elements and a spiral, his artifacts, his gaze and a second dance; his second dance used to loop forever with him invulnerable three quarters of the time. Below 20% he grows and chases.
    - **Oryx 2** gains a call for guards at 55% (henchmen and vintners under silencing and weakening spinners) and a faster second phase.
    - **Names and taunts:** Oryx 3 is shown as Oryx the Celestial Mad God (its `DisplayId`, both copies of the sanctuary objects XML) and Oryx 4 as Oryx the Infernal Mad God (and both `DoomedRealms.xml` copies); the wiki names an Oryx by number only while his name is plain "Oryx the Mad God" (`build_wiki.who`). Their taunts are chat only: `Taunt { Bubble = false }` sends the line with a `BubbleTime` of 0, which clients show in chat without a speech bubble.
    - **Oryx's Sanctuary** (`tools/build_oryx_sanctuary.py`, `BehaviorDb.OryxSanctuary.cs`): a new map in the Exalt sanctuary art both clients already have: a vestibule, a gallery of nobles, the Court (three officers and three clergy; the Deacon heals the Cleric and Cardinal) and a gate that opens when the court is dead (`O3 Gate Deleter 1`), then the round Sanctum. Oryx 3 cycles missiles, a charge that leaves his wheels behind, a telegraphed stunning ring ("KNEEL!"; stand more than eight tiles away), bombs that burst into spikes and spinners. At half health his three Protectors must die before he can be hurt again; after that he uses the stronger Exalted attacks, and below 20% he hunts players down. His Patricians and Oryx Portals aren't used: their shots put players in stasis, and a player in stasis still takes full damage here.
    - **Chicken Chamber** (`tools/build_chicken_chamber.py`, `BehaviorDb.ChickenChamber.cs`): RotMG's April Fools Oryx's Chamber, whose objects (Giant Oryx Chicken, Oryx Chicken Minion, Egg; still the test ids `TestChicken 2`, `TestChicken Small`, `Test Egg` in `OryxChickenChamber.xml`), portal and key were in the prod XML with no world or behaviours. It's a side door beside Oryx 1: a vestibule, a coop and a henhouse of chickens and eggs (an egg cracks once a player is near and hatches a chicken after 7.5 s unless it's broken), then a round chamber in Oryx's blue tiles where the Giant Oryx Chicken roosts. It wakes and grows when a player comes within 11 tiles; pecks with pink spreads, confusing star rings and tossed eggs; at 66% molts (invulnerable feathers, blasters and a clutch of four eggs); then spins rainbow spirals; at 33% grows again and chases players with its chicks. It drops the locked Wine Cellar portal (the Wine Cellar Incantation's `onlyInArea` already named the Chicken Chamber) and a Realm Portal, potions and T10-12 gear like Oryx 1, and the Chicken Leg of Doom (5%), Anatis Staff (5%), Apocalypse Feather (1%) and Oryx's Sanctuary Incantation (4%). The Oryx Chicken Chamber Key comes from Janus (3%) and the Nexus Bazaar (400 fame); its description no longer says it's a test item (prod XML, server and client copies). Tested on the isolated stack with the Rust client: the portal, the coop, every phase (pushed through with `/smite`), the death announcement, both portals and the loot bags.
    - **Oryx's Inferno**, Doomed Realms' Hash Cellar renamed (the world's id; the incantation keeps its item id `Hash Cellar Incantation` so ones players hold still work; the script, sheets and XML files keep the old name), entered by `Oryx's Inferno Portal` (drawn by `tools/draw_oryx_gates.py`: a horned maw of charred rock round a vortex of fire, four frames) that the incantation turns the locked portal into (both `DoomedRealms.xml` copies by hand; `Hash Cellar Portal` is left unused). The locked portals Oryx 2 and Oryx 3 drop are their own too, `Locked Oryx's Sanctuary Portal` (`LOCKED_PORTALS` in the script: the Sanctuary gateway's first frame in grey, with `<LockedPortal/>`) and `Locked Oryx's Inferno Portal` (the Inferno's maw, still and dark, from `tools/draw_oryx_gates.py`), and their incantations look for them (`targetId`: the Sanctuary incantation in both sanctuary objects XML copies); the other stages keep the shared Locked Wine Cellar Portal. One already dropped when this deploys can't be opened by the new incantations; it times out in 10 minutes (`tools/build_hash_cellar.py`, `BehaviorDb.HashCellar.cs`): a new map in place of the Doomed Realms one , built like the Sanctuary from burnt copies of its pieces: every O3 tile, wall, banner and torch it uses gets an "O4" copy recoloured from soot through crimson to flame (`HashCellarGrounds.xml`, `HashCellarObjects.xml` and the `HashCellar*.png` sheets, registered for the Rust client only by `RS_ONLY_SETS`, `RS_ONLY_CHARS` and `RS_ONLY_*_XML` in `tools/gen_rs_manifest.py`; types 0x5900-0x5AFF, kept in `tools/hash_cellar/types.json`). A vestibule, then the Burning Path, a 7-wide corridor winding through four chambers, then the Pyre, a round arena 35 tiles across (the old room was about 30) with Oryx 4 at its centre and two lava pools (two more in the chambers). The path is held by the Infernal Court, ten monsters of four kinds, each an O3 court monster's XML and burnt sprite with an O2 minion's projectiles from id 10 and every shot a sixth stronger: Infernal Officer (Officer + Henchman's confusing shuriken and bolts), Brimstone Major (Major + the Abomination's fire cone up close), Cinder Cleric (Cleric, heals the court as the Deacon does, tosses Aberrant Blasters) and Doom Cardinal (Cardinal + the Henchman's shuriken, keeps a Vintner of Oryx). 14,000-15,000 health and slightly better drops than the Sanctuary's court. Outside the walls the map is `O4 Molten Abyss`, the lava's flowing tile burnt dark, no damage and no walking, so the dark beyond the walls glows instead of being black. Oryx 4 summons the court (Infernal Officers and Brimstone Majors, which drop nothing when summoned) in place of Minions of Oryx and Knights of Doom. In his Artifacts phase he tosses red `Infernal Element`s (4 at 2.5 tiles) and `Infernal Outer Element`s (4 at 9.5), burnt copies of the Guardian Elements with their own behaviours: one orbit speed with no variance, so they stay evenly spaced (the Guardian Elements he used came with random orbit speeds, and Guardian Element 2 flew out to 9 tiles from the inner ring). His first phase's White Bolts and Green Stars are burnt `Hellfire Bolt`s and `Hellfire Star`s (and both `DoomedRealms.xml` copies). The script burns any square sheet the client registers (it reads `client-rs/assets/manifest.json`). Oryx 4's sprite is redrawn by the script (`HashCellarOryx16x16.png`: his Doomed Realms strip with glowing horns, embers in his armour and hotter fire; and both `DoomedRealms.xml` copies by hand). The AIR client doesn't load any of it.
    - **Oryx's Elysium**, Doomed Realms' Doomed Cellar renamed and rebuilt for Oryx 5 (`tools/build_elysium.py`, `BehaviorDb.Elysium.cs`), as Oryx's Inferno was: the world's id; the incantation keeps its item id `Doomed Cellar Incantation`, shown as Oryx's Elysium Incantation, and turns `Locked Oryx's Elysium Portal` (which Oryx 4 now drops) into `Oryx's Elysium Portal`: a marble temple door, gold pediment and columns, round a swirl of light, four frames, and still and dark when locked (`tools/draw_oryx_gates.py`) (both `DoomedRealms.xml` copies by hand; `Doomed Cellar Portal` is left unused, pointing at the renamed world). Oryx 5 is Oryx the Ascended God, redrawn by the script (`ElysiumOryx16x16.png`: his Doomed Realms strip in white and silver plate with gold horns and trim, light blue eyes, a purple shield and a gold spear for his sword, and in row 1 his gold Apotheosis; he is the script's own object, `Oryx the Ascended God`). The map, 96x136: a holy island in the open sea. Its water and sand are painted by the script (`ISLAND_GROUNDS`: 8x8 tileable cells in a few variants, close tones and sparse highlights, in place of the game's old flat tiles): `Elysian Ocean` and two tiles of `Elysian Reef` (no walking, rippling), one of `Elysian Shallows` (walkable, slow; also the Oasis pool), `Elysian Wet Sand` where they lap the beach, `Elysian Sand` and `Elysian Gilded Sand` (the roads' paving). Their blend priorities rise 1 to 6 from the open sea to the paving, so the client softens each edge. Scenery: 14 clouds (`Elysian Cloud` and the smaller `Elysian Cloudlet`, painted by the script, `CLOUD_SPOTS`) drift round the Landing and over the sea (`Drift`, a new behaviour: slow random drifting within a few tiles of where they were placed, through any tile); they aren't enemies, so shots pass through them. The Landing (spawn, a marble dock), the Crossroads, then two sand roads paved in gold: west to the Oasis (palms on grass round a shallow pool, the Oasis Seraph on its islet), east to the Pyramid (stepped sandstone with gold edges, the Gilded Sphinx on top), both on to the Courtyard, the Holy Gates (two rows of `O5 Holy Gate`, gold copies of the O3 Wall Gate) and the walled Temple, a round arena 33 tiles across with no columns to block the fight, Oryx 5 at its centre and his three Ascended Wardens. Its pieces are "O5" copies of the O3 sanctuary's, recoloured by brightness: marble floors, gilded patterned floors, purple rugs with gold edges, white and light blue walls, light blue torches and violet flames (`ElysiumGrounds.xml`, `ElysiumObjects.xml`, the `Elysium*.png` sheets, registered for the Rust client only in `tools/gen_rs_manifest.py`; types 0x5300-0x54FF in `tools/elysium/types.json`); the grass, pyramid tiles, palms and pillars are the game's own. Each copied object is recoloured over its own brightness range, so dark art (the gates) doesn't come out black. The roads are held by the **Ascended Host**, 19 monsters of eight kinds: each an O3 court monster's XML and recoloured sprite with shots of its own (recoloured O3 projectiles: `Sunfire Missile`, `Azure Lance`, `Halo Wheel`, `Gilded Stake`, `Divine Spear` and so on), 15,000-18,000 health and drops a little better than the Inferno's: Noble, Aristocrat, Sergeant, Officer, Major, Deacon (heals the others), Cleric and Cardinal. The **guardians** (Gilded Sphinx, Oasis Seraph; 50,000 health, not scaled by players) and the **Ascended Wardens** (25,000) are placeholders for now: borrowed, recoloured sprites with no attacks. Each guardian throws three Trees of Doom round it when it dies (`TossOnDeath`, a new behaviour: they land at once, so nothing sees a gap); with three on each road that's twelve. `O5 Gate Watcher` (a copy of the O3 Gate Deleter) removes the gates once no tree and no guardian is left within 150 tiles, and orders Oryx 5 awake.
    - **Oryx 4** (Oryx's Inferno) and **Oryx 5** (Oryx's Elysium) are hand-written (`BehaviorDb.OryxDoomed.cs`) and replace the generated Doomed Realms versions; that Oryx 4 stayed in its first ring phase for good. Oryx 4 is Oryx 1's moveset made harder, with his Infernal Court summoned to his side, six orbiting White Moons and a telegraphed weakening ring. Oryx 5 is now `Oryx the Ascended God` (`BehaviorDb.Elysium.cs`; Doomed Realms' `Oryx the Mad God 5` is left unused, with an empty behaviour so its generated loot doesn't show on the wiki): see the next entry. The castle's Stone Guardians no longer stand beside him, and their stronger Doomed Cellar stats are gone.
    - **Oryx the Ascended God**, Oryx 5's fight (`BehaviorDb.Elysium.cs`; his XML, shots and sprites from `tools/build_elysium.py`, `ORYX_SHOTS` and `FIGHT`): his Doomed Realms object copied under a new id, so his eight shots, his Apotheosis sprite (`AltTexture` 1, row 1 of `ElysiumOryx16x16.png`) and his helpers are the script's, not hand-edits of `DoomedRealms.xml`. 320,000 health (35% more per extra player), defense 55. Asleep behind the Holy Gates, invulnerable while his Wardens live (as before). **Judgement** (100-60%): the Radiant Cross (`ShootFormation`: twin parallel lances along four lines and five-shot arrowheads along the diagonals, then turned 45 degrees, while `StayBack`/`Follow` keep him about six tiles off; 8 s), the Firmament (back to the middle; `SpawnRing` raises 12 invulnerable stars on the diagonals at 3.5, 6 and 8.5 tiles, which `Revolve` turns at 25 degrees a second as one, slow on touch (`ConditionAura`) and shoot two motes each way: Stilling (slow), Wounding (bleed), Swift (fast); 12 s) and the Divine Hunt (chases the nearest player 10 s with a three-speed spike shotgun in front, a 9-shot slowing fan behind and `Grenade` bleeding bombs scattered round the arena; then 1.5 s invulnerable while `HuntRandomPlayer` names a random player in chat and hunts them 10 s). In turn until 80%: the Call of the Host (tosses an Officer, Cleric, Aristocrat and Sergeant), then a pattern at random each time. **Transcendence** (60%): `HealPlayer` to full, then the patterns Transcendent: the Cross every 1.6 s, Blighting (sick) stars outermost, and a slower Hunt that slows the whole arena, bleeds behind him and `Spawn`s a Noble and a Cardinal under him. **Apotheosis** (20%): `SetAltTexture(1)`, eight Halo Orbs round the edge of the arena (`SpawnRing` 14 tiles round his spawn, `Revolve` at 20 degrees a second round the same point, firing two orbs in at the middle with `ShootFromCenter`, both with `aroundSpawn`); **Wrath**: the Cross aimed at the player (one cast) and the Hunt in turn, always chasing. **Last Judgement** (10%): invulnerable in the middle; the Holy Gates put back (`PlaceObject`, rows 20-21 below his spawn), 24 Pillars of Heaven round the rim firing bleeding, blighting and armour-breaking rays along the nearest axis (`ShootFromCenter` with `snapToAxis`), the Spear of Heaven (slow, large, armour-breaking) every 2.8 s, and the Radiant Cross as in Judgement but slowed right down (shots 8 and 9, speed 30 and 26, so they fill the arena), every 2.6 s, every second volley turned 22.5 degrees so its lines fall between the last ones'; after 30 s, the **Concession**: the pillars go, the gates open and he fights no more, but stays invulnerable while he falls back through every Oryx he was (AltTextures 2 to 5, the sprites of Oryx 4, 3, 2 and 1 copied from their XML by the script, each at that Oryx's own size, `ChangeSize`), about 7 s, ending as a small Oryx 1 who can then be killed. He drops a Nexus Portal, not a Realm Portal: the chain ends here. Below 90%, every second pattern change (`ThrowEveryNthEntry`, a new behaviour, in each pattern: it counts the entries per host) he throws two splats of `Divine Ichor` 4-10 tiles away (painted by the script; not an enemy), each turning after 1.5 s into an `Ichor Sprite` (2,500 health, follows you with a 2-shot of slowing motes for 15 damage). Each of the Host starts in an Arrival state (invulnerable, no attacks, 2 s), so the ones he summons don't land on a player shooting; the Firmament's stars are removed when it ends, by a pattern or a health threshold (`RemoveEntitiesOnExit`). New behaviours: `ShootFormation` (each shot from its own start point, so formations keep their shape), `Revolve`, `ConditionAura`, `HuntRandomPlayer`, `SpawnRing`, `ShootFromCenter`, `PlaceObject`, `RemoveEntitiesOnExit`; `Grenade` gained `scatter` (random spots round the spawn point). Damage numbers are first guesses, to be tuned.
    - Also given behaviours: Guardian Elements 3 and 4, Outer Guardian Elements, White Moons, Knights and Trees of Doom, Jungle Fires (a mild fireball at anyone standing right beside one; they lined the old Oryx 4 map's path) and the Oryx Guardian Swords (of the old Doomed Cellar map).
    - **Portals:** each Oryx drops the locked portal (10 minutes) two tiles to one side and a Realm Portal (2 minutes instead of the default 30 seconds) two tiles to the other, so neither hides under the loot bags.
    - **Incantations:** the locked portal is the `Locked Wine Cellar Portal` object, named by the server for where it leads ("Locked: Oryx's Sanctuary"; `DropPortalOnDeath` `name`, which the Rust client shows). Entering it says which incantation it needs (`Portal.LockedHint`, `UsePortalHandler`). Using that incantation within 25 tiles of it, in that Oryx's dungeon, turns it into the open portal for 5 minutes and tells the dungeon who opened it. This is the XML `ChangeObject` activate effect (`targetId`, `newId`, `onlyInArea`, `customString`), which was never implemented before (`Player.AEChangeObject`); an incantation used in the wrong place, or with no locked portal near, says why and isn't spent. Refused item uses (that, too little mana, a consumable while trading) re-send the slot (`ForceUpdate`), because the client empties it as it asks, and put a popped health or magic potion back on its stack.

      | Oryx | Locked portal to | Incantation | Where to get it |
      |---|---|---|---|
      | 1 | Wine Cellar | Wine Cellar Incantation | Janus (4%), the Nexus Bazaar (125 fame), and as before the Tomb, Ocean Trench, Snake Pit, Candyland and Ivory Wyvern bosses |
      | 2 | Oryx's Sanctuary | Oryx's Sanctuary Incantation (`Oryx Sanctuary Key`) | Oryx 1 (4%), the Nexus Bazaar (300 fame) |
      | 3 | Oryx's Inferno | Oryx's Inferno Incantation (`Hash Cellar Incantation`) | Oryx 2 (4%), the Nexus Bazaar (500 fame) |
      | 4 | Oryx's Elysium | Oryx's Elysium Incantation (`Doomed Cellar Incantation`) | Oryx 3 (4%), the Nexus Bazaar (1000 fame) |

      Since 2026-10-26 Oryx 1 and 2 drop open portals instead and the first two incantations are no longer sold or dropped ("Oryx 2 and Oryx 3 always open", above).
      The Oryx Sanctuary Key (a test item that opened the Sanctuary anywhere) became the Sanctuary's incantation in the prod XML (server and client copies). The Hash and Doomed Cellar Incantations opened their dungeon anywhere, like keys; they now unlock the locked portal instead. The Wine Cellar Key no longer opens the Wine Cellar from anywhere: it works like a Wine Cellar Incantation (prod XML, server and client copies), and the Bazaar sells the incantation in its place. The Bazaar's Oryx Chamber Key still opens the Chamber directly. The Sanctuary, Inferno and Elysium incantations show seals drawn by `tools/draw_oryx_gates.py` (`OryxIncantations16x16.png`: 16x16 for the detail, which the client draws at the size of 8x8 items): the Sanctuary's set in both prod XML copies, the others in both `DoomedRealms.xml` copies.
    - **Quest arrow:** monsters with `<Oryx/>` now always win the quest choice (`Player.FindQuest`): the Doomed Cellar's Skull Shrine, an Encounter, outscored Oryx 5, and Oryx 3's XML level is 1.
    - Oryx 3's Protectors spawn on him and fly out to their orbits; tossed ones could fail to land (a toss needs a free target square) and leave the phase empty.
    - **Tested** on the isolated stack with the Rust client: realm close to the Castle, every stage's fight and phases (pushed through with `/smite`), each death's announcement and portals, and walking through Oryx 2's portal into the Sanctuary. Not yet played through by a group without admin help, so the numbers above are a first pass.
  - **Portal sources:** Ghost Ship drops Davy Jones' Locker, the Killer Bee Nest The Hive, Oryx 2 Lost Halls (10%), Lord of the Lost Lands Ice Tomb (25%), Hermit God Cnidarian Reef (25%), the Statues altar Magic Woods (25%). Rock Dragon drops Lair of Draconis (and Lair of Shaitan half the time; see "Lair of Draconis").
  - **New boss fights** for bosses that stood still: Mixcoatl and its Boss Totems (Forbidden Jungle), Belladonna, the Masked Party God (Beachzone, no attacks then; a full fight since 2026-12-18), the Abyss Idols, and Horrific Creation in Mad Lab, whose room opens when Dr Terrible dies (`Mad Lab Open Wall` removes the Blue Torch Walls). Horrific Creation drops the Horrific Sorcerer set (`SorcererST0`-`3`).
  - **Ancient Ruins** (`BehaviorDb.AncientRuins.cs`): every monster now has a behaviour. Cacti are ringed by invisible Cactus Burst traps, Monoliths summon Terracotta Paladins and Knights, and the Sandstone Titan (`Ruins Boss Golem`) fights in three phases: invulnerable while its three Ancient Spirits live, and it wakes the Sand Bombs in its chamber. It drops the golem Trickster set (`TricksterST0`-`3`), Sandstone Seal and the exit portal; the Realm Portal that the map placed beside it was removed. The Grand Sphinx has a 25% chance to drop the Ancient Ruins portal.
  - **Cursed Library** (`BehaviorDb.CursedLibrary.cs`): behaviours for every placed monster; the Eyes of the Edified heal the monsters around them. Avalon the Archivist fights in three phases, wakes the Book Bombs around her desk and tosses candles that spin slowing cyclones. She drops Mark of the Archivist, Scholar's Seal and the exit portal. The Skull Shrine has a 25% chance to drop the Cursed Library portal. Optional event: walking up to one of the four Corruption Triggers summons the Corruption Phantom when none is loose (each trigger fires once); it calls its four wisps at half health and drops Skull of Corrupted Souls.
  - **Fungal Cavern** (`BehaviorDb.FungalCavern.cs`): behaviours for every placed monster; the Mushroom Alchemists heal nearby mushrooms and the loose Red Worm segments act as turrets. The map has no Crystal Worm Mother (she belongs to the Crystal Cavern, which has no map here), so the Mushroom Berserker is the final fight: it drops the Mushroom Tribes set (Tome, Sporous Spray Spell, Fungal Breastplate, Cave Dweller Trap) and the exit portal. The Pentaract has a 25% chance to drop the Fungal Cavern portal.
  - **Parasite Chambers** (`BehaviorDb.ParasiteChambers.cs`): behaviours for every placed monster and hazard (Pulsating Obstacles, Pterasite nests); the rooms are walled off by destructible pD Blockades. The colonies and the boss have defense in the thousands, so they apply ArmorBroken to themselves when they're meant to take damage: Swarm Colonies always, the Nightmare Colony (`pD Boss`) in 8-second exposed windows between 12-second shielded ones, and for good below 30% HP. Its support under the wall fires while it fights. The Infested Chest in the treasure room can be broken once its Blood Slurps are dead. The boss drops the parasite set (`pD Tome`, `pD Scepter`, `pD Spell`, `pD Armor`) and the exit portal. The Cube God has a 25% chance to drop the Parasite Chambers portal.
  - **Secluded Thicket** (`BehaviorDb.SecludedThicket.cs`; replaced 2026-12-12, above): the map had no spawn point and no boss, so it now has a Spawn region at the south end and Tezcacoatl the Great Basilisk in the lightning arena to the north. The two Adult Basilisks guard the south clearing; once they die, the braziers open the El Dorado temple's brick doorways (paths through the forest also lead around it). Tezcacoatl fights in three phases, summons basilisks, and drops Tezcacoatl's Tail, Mask of Lightning, Lightning in a Bottle, Staff of the Crystal Serpent, Cracked Crystal Skull and the exit portal. Mixcoatl (Forbidden Jungle) now drops an exit portal and has a 50% chance to drop the Secluded Thicket portal.
  - **Idle monsters given behaviours:** Oryx's Castle's Pets of Oryx (chase and bite) and Living Floors (silence and weaken players who stand near), Wine Cellar's Purple Goo puddles, the second Wizard Puppet in the Puppet Master's Theatre, the Shatters' "S" Glassier Archmages (same as the regular ones) and the Deadwater Docks Macaw.
  - **Tomb of the Ancients** (`BehaviorDb.Tomb.cs`): players start beside the dormant Bes, Nut and Geb statues; five sarcophagi around the tomb are guarded by Beam Priests and Priestesses. Each sarcophagus opens once its own guards (within 15 tiles) are dead, and the statues wake once all five are destroyed. Before, a sarcophagus waited for every priest in the map, the statues woke as soon as the sarcophagi opened (without destroying them), the priests had nothing to orbit, the boss anchor died at once (dropping the exit portal at the start), and the artifacts orbited the wrong bosses. Each boss now summons its own three artifacts (Bes the Pyramid, Nut the Sphinx, Geb the Nile ones), which die with it. The boss fights themselves are the existing port.
  - **Ice Cave / Inner Sanctum** (`BehaviorDb.IceCave.cs`): the Inner Sanctum portal never appeared, because the Ice Cave's `ic boss spawner live` is a game object and can't die (its `Suicide` threw and `TransformOnDeath` never ran); it now spawns the portal itself once every Big Yeti and Snow Bat Mama is dead, then removes itself. Big Yetis throw their boulders (they only followed before). Esben checked for his crosses and shielded kings in the same tick he ordered them, before they existed, so he skipped those phases; he now waits 2 s for them.
  - **Exit portals:** these final bosses had no way back except the nexus and now drop a Realm Portal: Thessal (Ocean Trench), Daichi (Mountain Temple), Belladonna, the Masked Party God, Ghost of Skuld (Haunted Cemetery's last stage), the Ice Tomb chest, the Royal Cnidarian, Gulpord (Toxic Sewers), the Head of Shaitan and Oryx 2 (Wine Cellar).
  - **Daichi the Fallen** (Mountain Temple) stayed invincible forever below 40% HP: his "elements" and "increaseSize" states had no way out. He now grows, puts the Powers to sleep and fights again.
  - Ice Tomb's chest spawner runs on the map's Ice Tomb Boss Anchor. The Magic Woods fountain gate waits for the Fountain Spirit (it waited for a nonexistent "Grim Reaper" and opened at once).
- **Admins handle items like everyone else:** admins can trade with players, drop items into public loot bags, and move items into and out of bags they don't own. Before, trades between an admin and a non-admin were refused or cancelled, everything an admin dropped went into a private soulbound bag, and admins couldn't touch other bags. Soulbound items still follow the usual rules.
- **Skin selection showed every skin twice:** the client parses the class list twice at start-up (the regular classes, then the newer ones), and the skin parser, hooked to the same signal, added the whole skin list each time. A class's skin list now ignores a skin it already has (`CharacterSkins.addSkin`). Client only.
- **Admin-only classes:** a class with `<AdminOnly/>` in its XML is only for admin accounts. For everyone else the account server lists it as unavailable, so the class screen hides it, and the world server refuses to create or load a character of that class ("Class locked"). The Vaelith was the one such class ("For Realm Creators", able to hold any item in any slot) until 2026-12-02, when she became a class for everyone (above); none is admin-only now.
- **Potion storage:** it can be upgraded from its window: each upgrade costs 1000 fame (500 before 2.7.10; `DbAccount.PotionStorageUpgradeCost`, and the client's `STORAGE_UPGRADE_PRICE` must agree) and holds 50 more of every potion (account field `potionStorageLevel`, 50 + 50 per level; `UseStorageHandler` action 4). `/account/grabPotions` sends the capacity after the eight counts, which older clients ignore. Its window opens only once at a time (the button or interact key closes it again), its X has a solid click area, and it closes cleanly; before, every press opened another window on top, so the X seemed not to close it. Potions stored above the limit (an account can hold more than it, from before the limit applied) show as a red "+N" beside the full bar instead of being hidden; they can still be used or withdrawn, but no more of that potion can be deposited until it is back under the limit.
- **Tomb quests:** the closed sarcophagi are quests now, so the quest arrow leads to the nearest one; before, it had nothing to point at until a sarcophagus opened.
- **Shadows on the GPU renderer:** every shadow was drawn as a hard-edged black oval with an uneven alpha (0.01 to 0.3 across its corners), ignoring its colour and gradient. They are now drawn like the software renderer draws them: the shadow's colour, half opaque in the middle and fading evenly to nothing at the edge (`Renderer.as`, `Graphic3D.as`). Coloured shadows, such as candle and brazier glows, now show their colour. Client only.
- **Tomb Defender loot:** a misplaced bracket put its whole loot table (Potions of Life, Tomb key, Ring of the Pyramid, Tome of Holy Protection) inside its winter-only drop, so outside winter it dropped nothing.
- **Random dungeon layouts** (`Shared/terrain/DungeonGenerator.cs`): a world with `<RandomLayout>` in `Dungeons.xml` gets a new layout for every instance, built from the rooms of its own map. The map is cut into rooms (wide areas, with their monsters, objects and walls) and corridors (passages up to `passage` tiles wide); the rooms are joined again in a random tree with straight corridors `corridor` tiles wide. The spawn room is the root and each room holding a `<Goal>` object ends a branch, about 60% of the other rooms lie on the way to the goals and the rest become side rooms. Each instance picks a size: small 30% of the time (40% of the other rooms, a random pick), medium 60% (65%) and large 10% (all of them, the old size); the `small`, `medium` and `large` attributes change those shares, and small and medium layouts keep the corridor gaps to 6 tiles at most. The spawn and goal rooms are always used, and the world server logs the size it picked ("Random layout for ..."). Each room is used at most once; monsters standing in the old corridors move into a room next to them, while corridor decoration is left out. If no layout fits in 40 tries, or anything fails, the fixed map is used. Background walled in on every side (the hollow middle of a block of wall) is filled with wall, so it doesn't show as a black hole.
- **Boss portals in dungeons** (`World.BossDied`, `DropPortalOnDeath`, `DoomedRuntime.DeathPortal`): portals a monster drops in a dungeon (the Realm Portal, Elder dungeon portals) no longer close; only those dropped in a realm keep their timeout, so realms don't fill up with portals. And every dungeon has a way back: when a quest monster dies in a dungeon (not arenas or Zombies), two seconds later, if no quest monster is left and no Realm Portal is open, one opens where it died (logged as "... left no realm portal"). This covers bosses with no realm portal of their own (Septavius, Stheno, Dreadstump, Thessal and others) and bosses spawned by a controller, which `DropPortalOnDeath` skips.
  - Enabled for the Tomb of the Ancients (the boss room is the hub and each of the five sarcophagus rooms ends a branch), Pirate Cave, Spider Den, Snake Pit, Undead Lair, Abyss of Demons, Toxic Sewers, Woodland Labyrinth, Ocean Trench, Ancient Ruins and the Sprite World (and the Elder Sprite World). The Sprite World's islands over Space split into rooms like any walled map (`passage` and `corridor` 2, Limon's island the goal), and its corridors are laid in its most common corridor floor, the still White Alpha Square. Limon flies, so he could die over Space or on the conveyors (Push grounds) with his loot and portals out of reach: he now leaves a 7x7 platform of (Elder) White Alpha Square where he dies (`ChangeGroundOnDeath`, which now skips squares off the map and sets each tile's description as well as its id), wide enough for the Elder portal 3 tiles to his right. `source/Tests/SpriteWorldTests.cs` checks 40 layouts of each.
  - Left fixed: Mountain Temple (Daichi moves to fixed map positions), Parasite Chambers (its blockades seal the rooms from the corridors), Cave of a Thousand Treasures (the boulder corridor would be lost), and the Mad Lab, Crawling Depths and Davy Jones' Locker (their bosses sit behind doors and walls their scripts open). Open maps (the Hive, the Ice Cave) don't split into rooms, and the multi-stage dungeons (Oryx's Castle, Lost Halls, the Shatters and so on) depend on their layouts.
- **Rolling world server updates:** the world proxy (`tools/world_proxy.py`) owns port 2051 and forwards each connection by the game id in its Hello: world ids from 1000000 belong to world server slot a, from 2000000 to slot b (`serverSettings.worldIdBase`), anything else goes to the active one. `tools/rolling_restart.py deploy` starts a new world server beside the old one, which then hands its players over at their next Nexus or realm trip (`GameServer.DrainTick`; `Client.Reconnect` sends them to the Nexus with no key, so the proxy picks the new server); see "Updating the world server without kicking anyone" above. The proxy passes on each player's address (message 250, `PROXY_INFO`), and a world server behind it listens on 127.0.0.1 only (`serverInfo.listenPort`). A login whose account another world server still holds asks it to sign the account out (Redis channel `Kick`) and waits up to 5 seconds before "Account in Use". The account server lists world servers that share an address and port as one. A new world server is in `state.json` (`starting`) before the tool waits for it, and is stopped again if it doesn't come up, so a failed start never leaves an untracked server on a slot; scheduled restart requests are retried (the server asks every 30 minutes) and logged rather than dropped silently. The tool watches a world server it has just started through its own process handle (`Popen.poll`): on Linux, `/proc/<pid>/cmdline` can read empty while the new process is still turning into dotnet, and on 2026-10-18 that made a deploy give up on a server that was starting fine and leave it running outside the state.
- **Encrypted connections** (Rust desktop client, gateway, world proxy, world server): an account address ending in `/api` makes the desktop client sign in over https and play over wss through the site's Caddy and gateway, as the browser client does (see "Encrypted connections" under "Running on a VPS"). `BSK_CA=<pem>` adds a test CA. The gateway's `--forward-address` sends the player's address as a PROXY_INFO before the game bytes; `world_proxy.py` takes one from this machine in place of its own and drops one from anyone else, and the world server takes a PROXY_INFO only as a connection's first message, so a player can't choose the address IP bans see. The gateway also no longer passes on an `X-Forwarded-For` a player sent it directly.
- **Deploys that kick nobody** (gateway, deploy, Rust client, bot): the gateway runs in three systemd slots behind Caddy's health checks and hands over on SIGUSR1 (`/healthz` turns 503, it keeps its open bridges and exits when they've closed, 3 hours at most); it also holds account requests for up to 20 s while the account server restarts. `install.sh` starts a new gateway slot instead of restarting the gateway, restarts the account server only for its own changes, replaces Ubuntu's Caddy 2.6.2 (which closes every WebSocket on a reload) with Caddy's own 2.7+ package and sets `stream_close_delay`, and keeps needrestart off the game's services (see "Deploys that kick nobody" under "Running on a VPS"). The Rust client goes back to the Nexus by itself when its connection drops in the game without the server refusing it (a Failure), retrying "Account in Use" for about two minutes; `bsk-bot` follows Reconnects instead of exiting.
- **Sign-in checks** (account server): `/char/list` no longer makes a throwaway guest list (account 0) for an email it doesn't know; it answers "No account uses that email", and a wrong password "Wrong password". Registering and changing a password need at least 6 characters.
- **Guest accounts** (account server, Rust client): `/account/guest` makes a real account with a made-up login (`guest-<32 hex>` and a random password, `guest` flag set) and a unique name ("Guest" and four random letters, so the world server lets it in and finds it by name). At most 10 an hour per address and 300 an hour in all; behind the gateway or Caddy the address comes from `X-Forwarded-For`, which only a request from this machine may set. The client keeps the login on the device (`guest.txt` in `betterSkillys-rs`, or local storage), apart from "Remember me", and Play on the main menu uses it. Guests play like anyone else, except that Nexus merchants don't sell to them (an upstream rule). `/account/register` with the guest's `guid` and `password` turns the guest's account into a normal one (`RenameUUID`, `RenameIGN`), keeping its characters, vault and fame. A guest whose device forgets the login loses that account; unused guest accounts stay in Redis.
- **Password storage and guessing limit** (`Shared/database/Database.cs`): passwords are stored as salted PBKDF2-SHA256, `pbkdf2$<iterations>$<salt>$<hash>` in the `logins` hash (100,000 iterations, about 15 ms a check; the servers check the password on every request). Upstream stored an unsalted MD5 of the password and of its first half, which a leaked `logins` hash gives away at once. Old hashes still work, and an account's hash is rewritten in the new form the first time it signs in. After 10 wrong passwords for one account within 15 minutes (counted in Redis key `loginFails.<EMAIL>`, by the account and world servers together), sign-in is refused for the rest of the 15 minutes, "Too many wrong passwords"; a right password clears the count. Delete the key to unblock an account early.
- **Enchanted Keys, mystery boxes and items that don't work yet** (`Player.MysteryBoxes.cs`): the `Exchange` effect now gives its item (an Enchanted Key's Mystery ST Crate, the Tinkerer's token stacks' rewards) into the first free inventory slot, or the gift chest when the inventory is full. Before, it only said "Exchange is not yet implemented", so an Enchanted Key opened its dungeon but never gave the crate it was priced for. `MysteryDyes` gives one item from a pool: the Mystery ST Crate by weight out of 1000 (each of the 12 ST pieces it lists 15, Char Slot and Vault Chest Unlockers 30, Ambrosia 20, ST Shards x5/x3/x2/x1 50/80/110/140, Superburger 60, Golden Lucky Clover 40, Lucky Clover 100, Loot Drop and Loot Tier Potions 80; its "Golden Clover" is the Golden Lucky Clover), the Mystery ST Chest any ST set piece (an id ending in `ST<digit>`), and the two shop Mystery Dyes any clothing or accessory dye. An item with an effect the server can't carry out (`UnlockPetSkin`, `CreatePet`, `TeleportToObject`, `MysteryPortal`, `KillRealmHeroes`, an `Exchange` to an unknown item, or `MysteryDyes` on any other box, such as the Mystery ST Skin or the goodie bags; the Valentine's Mystery Item gives a piece of its set since 2.7.8, `MysterySets`) is refused before it's spent, "This item doesn't work yet."; before, it disappeared for nothing. The Rust client's tooltip names the item an `Exchange` gives. Counted tokens (`Shared/resources/TokenStacks.cs`: an id ending `x<n>` with `<Quantity>` n and no `<SuccessorId>`, such as Mystery ST Shard x1 to x15) join when one is dropped onto another of its kind (`InvSwapHandler.JoinTokens`), up to the kind's biggest, the rest staying in the dropped one's slot; not in gift chests, special chests or the guild vault. That is how shards reach x15, whose `Exchange` gives the Mystery ST Chest.
- **Monsters left alive that shots couldn't hit** (Rust client, world server): the client decides what its shots hit, and when it reckons a shot kills a monster it marks it dead until the server removes it: its shots pass through and its own shots are dropped (`GameObject.dead_`, as in the AIR client). When the server didn't kill it, it stayed that way for good: alive, unhittable by shots and silent, until an ability the server resolves (a Necromancer skull, poison) finished it. The client now takes a kill the server hasn't confirmed back after 1 s (`UNCONFIRMED_KILL_MS` in `client-rs/crates/world/src/combat.rs`). The server's `Player.EnemyHit` also kills at 0 health, as `Enemy.Damage` does; it killed only below 0, while the client counts 0 as a kill, so a shot leaving a monster on exactly 0 always caused it. Other ways the two disagree remain and now only cost a second: the monster turning invulnerable or healing before the shot arrives, and damage rolls that drift apart once the server refuses one shot (rate of fire, shot count or bullet id in `PlayerShootHandler`) the client already rolled for. Measured on a test stack: 3 of 8 Pirates left on 0 health before, none after; with drifted rolls, 2 of 8 mispredicted kills were shot again and killed a second later.
- **Damage rolls kept in step** (world server, Rust client): the client and the world server roll each shot's and each ground hit's damage from one shared random sequence (`Random` in `client-rs/crates/world/src/random.rs`, `ClientRandom` as `Client.Random` on the server, seeded on MapInfo), and the client rolls before the server decides. `PlayerShootHandler` returned before `PlayerShoot` rolled when it refused a shot (rate of fire, shot count, bullet-id desync for non-admins), so after one refusal every later damage number and kill prediction was off for the rest of the connection. A refused shot now uses up its roll (`Player.SkipShotRoll`), and so does a refused ground hit (`ForceGroundHit` rolls before its Paused/Invincible check); the server's own ground-damage timer (`GroundEffect`, before the client's first GroundDamage) no longer draws from the shared sequence. The commonest refusal came from abilities: ability shots shared the weapon's rate-of-fire clock and per-time shot count, so using one while firing refused the ability's shot or the weapon's next volley. The ability slot now has its own clock, checked against the item's `Cooldown` as the client waits it out, and its own count (`Player.Shoot.cs`). The Rust client also applies the attack multiplier to ability shots, as `PlayerShoot` does (the AIR client leaves it out), so their numbers match. Measured on a test stack (Archer, Double Bow and Magic Quiver, firing with Space every 2 s, non-admin): before, 1 ability shot refused for count and 18 weapon shots for rate, and 416 of 433 accepted shots then rolled differently on the two sides; after, nothing refused and 452 of 452 matched, and with every 10th shot refused on purpose 407 of 407 still matched. Each side helps alone: an old client keeps working with the new server, only its ability numbers stay low.
- **Nexus Support Bot** (`worlds/impl/NexusGuide.cs`): a Support Bot (Doomed Realms' pet sprite, its pet behaviour cleared, invincible) stands beside the spawn at (46.5, 46.5), left of the Armoire. It greets each player who comes within 5 tiles (/gear, /realm and /godlands; again after 5 minutes) and says the next of ten new-player tips every 45 s to players within 15 tiles. Every 10 minutes, if every gift of the last wave is dead, it puts out 100 XP Gifts (0x0940, what an admin's `/spawn 100 xp gift` makes: 600 HP, no attacks, the usual kill experience), one to a tile on the open plaza tiles 3.5 to 10 tiles from the spawn's middle. Between tips (every other line) it says how many gifts are left and when the next check is (`GiftNews`). Every 10 minutes too, 5 minutes after the gift checks, it opens a portal to a random dungeon at (48.5, 49.5), replacing the last one, and closes it once its dungeon is cleared: a quest monster died there (`World.QuestKills`, counted in `BossDied`) and none has been left for 15 s, or the dungeon closed with none left (`CheckCleared`; it logs "Nexus: opened a ... portal" and "... was cleared; its portal closed"). Players inside stay either way: a dungeon lives while it has players, whatever happens to its portal (`DungeonPortals`: the regular dungeons realm monsters drop and a few like them, Pirate Cave to Mountain Temple; a portal whose dungeon has no world is skipped). One tip gives the GitHub link (github.com/Meapy/Do-Damage). The first wave comes when the Nexus opens. World server only: both objects are in the client's XML already.
- **/godlands from anywhere:** outside a realm it sends the player to the Nexus's Realm 2 (until 2.7.7 the busiest ordinary realm) and, once they're in, to a random free Godlands tile (`GodlandsCommand.PendingArrivals`, checked in `RealmWorld.UpdateLogic`, good for a minute). Before, it only worked inside a realm.
- **Arena defeats** (`Player.Death`, `World.DefeatToNexus`): in a world with `<DefeatToNexus/>` in its XML (or `DefeatToNexus = true` in its class), a lethal hit (shot, contact, ground, `/kill`) sends the player to the Nexus at full HP and MP with a chat line ("You were defeated in the arena..."), the way the test world and resurrecting items do: the character, its gear and fame stay, and there's no grave, death record, Legends or Recent Deaths entry, fame bonus or announcement. It comes before a Resurrect item, which isn't used up. On for the betterSkillys arena (`/arena`, `Worlds.xml`), the Admin Arena (`Dungeons.xml`, an empty room for admin-run fights) and Doomed Realms' Battle Arena and Free Battle Arena (`DoomedBattleArena`, whose world XML is generated). Leaving this way is the same as leaving the arena any other way: the waves go on for the others, the wave reached still goes on `/leaderboard` once everyone has left, and the arena resets when it empties. The flag belongs to the world, so a portal opened inside an arena leads to an ordinary world. Not on for Battle for the Nexus (a boss dungeon with loot) or the Zombies minigames.
- **Tiered weapon rebalance** (item XML, both copies): "post tier N" below means the tiers above N. The top weapon tiers give stats, +2 a tier from T11 (T14: +8) and +2 a tier from T12 (T14: +6): Swords Def and Att, Daggers Dex and Att, Bows Dex and Att, Wands Att and Dex, Katanas Def and Att, Staves Def only, Dual Blades Def and Spd, the Monk's fists Att and Spd. Ranges (speed × `LifetimeMS` ÷ 10000, exact): Swords 4 from T13 (100 × 400), Daggers 6 (150 × 400), Bows 7.2 (160 × 450), Katanas 5.25 (150 × 350); every Wand 8 (200 × 400, was 180 × 500 = 9), every Dual Blades 5 (200 × 250) and the fists 5 (125 × 400). Speeds went up where the old one couldn't give the range in whole milliseconds (7.99, 6.01 and the like). Wands and Katanas do 10% more damage on every tier (rounded to whole numbers). Multi-shot bows' `ArcGap` is 10% narrower (8 to 7.2; the Double Bow, which used the default 11.25, gets 10.125). Rage Claw Blades (T9) fire at the normal rate (was 1.5x) for 105-168 damage (was 115-170), between T8 and T10. New in `CustomItems.xml` (both copies), 0x5800-0x5810: T13 Sovereign Blades and T14 Eclipse Blades (+5% damage a tier over Master Blades, Soulbound like the other T13/T14s), and the Monk's fists T0-T14 (Cloth Hand Wraps to Fists of the Eternal Master), whose damage follows the staves' curve from T12 = 140-200 (the T12 Dual Blades), range 5, with the Fists of Broken Bones sprite. The tier drops pick them up by slot and tier (`TierLoot`). Fists of Broken Bones, a boss drop that sat at T1 (so T1 tier drops could give a T14-strength weapon), is untiered. The items in the base weapon slots (Oryx Tooth Sword and the like) are unchanged.
- **Tiered abilities** (`DoomedRealms.xml` and `CustomItems.xml`, both copies): every class's ability has one item at each tier from T0 to T8, all in the tier drops. The Doomed Realms copies in the betterSkillys classes' ability slots (a second T7 and T8 of every ability, a second T6 Quiver, the Samurai's slashes beside the Wakizashis at T0-T6, Sword Shield at T10, Skull of the Twizted at T9, the test item Class Test at "T53") never dropped, since the tier drops leave Doomed Realms items out of those slots, and are now untiered, as are Oceanic Curse (T9, no source) and Oceanic Nova (T10, still dropped by Oryx the Christmas God). The items stay in the data, as someone may hold one. Power of the Fountains, the Monk's only ability, moves from T1 to T7 (its 350 heal is a T7's). New in `CustomItems.xml`, 0x5811-0x5823: Halo of the Seraphim (T7) and Halo of the Archangel (T8) for the Ascendant, Scroll of the Mad God (T8, Oryx for 120 s) for the Summoner, the Monk's fountains T0-T6 and T8 (heal and range scaled from Power of the Fountains by the Tome's curve, teleport 10-21 tiles, the Tome's MP) and the Sharklord's oceanic spells T0-T6 and T8 (Ripple to Tsunami, damage scaled from Tidal Wave by the Spell's curve). The newer classes' tiered abilities use the betterSkillys abilities' bags by tier (brown T0-T2, pink T3-T4, purple T5-T6, Soulbound T7-T8), in the XML as well as at runtime (`Loots.Initialize`). A new Sharklord starts with the Ripple (T0, the Reef Tooth), as the other classes start with their first tier; it started with Tidal Wave (T7) before.
- **Tiered ability balance** (prod item XML, both copies; `ActivateEffect.NoStack`, `Player.AEStatBoostAura`): damage changes are rounded to the nearest 5. Quivers do 10% more, and T5-T8 shoot 3 arrows 7.2° apart (the tiered bows' arc). Tomes T5-T8 also give the caster +2 Att and +2 Dex for 4 s. Helms lose their `<Cooldown>` (it was the buff's duration plus 1 s), so a helm can be used again at once and refreshes Berserk and Speedy (`AddCondition` sets the duration). Shields do 10% less. Seals T7 and T8 also give the caster +2 and +4 Spd for 4.5 s. Poisons do 15% more (impact and poison). Skulls do 15% more and give +2/+4/+6/+8 Att at T5-T8. Mantlecrusher Trap (T8) gives +7 Att (was 5, below T7's 6). Prisms T7 and T8 make the caster Damaging and Armored for 4 and 6 s. Scepters do 20% more at T0-T5 and 35% more at T6-T8 (`decrDamage` scaled too, though `AELightning` doesn't use it). Shurikens shoot their star (`Shoot`) for 40-150 MP (+10 a tier, +20 from T6), with the same damage and sprites: they used `ShurikenAbility`'s hold-and-release (`MultiPhase`, `MpEndCost`), which the Rust client doesn't send, so a tap only left the Ninja Speedy for good and threw nothing. Lutes T7 and T8 also gave the caster +5 and +10 Dex while their Def boost lasted (gone since the Bard's Ballad, 2026-12-03). The new self boosts are `noStack`, so using the item again refreshes them. `noStack` was read as a child element, never as the attribute the XML has, so it was always off: a seal used again while its HP boost lasted added half of it again on top (`ActivateBoost`'s stack); now it refreshes the boost, and `AEStatBoostAura` honours `noStack` as `AEStatBoostSelf` already did. Only seals (and BardST1) set it.
- **Gear statistics on the wiki** (`website/wiki/gear-statistics.md`, `tools/wiki_balance.py`): every tiered item by kind with the change from the tier below, each class's damage a second with each weapon tier and the same tier of its armor (its highest Att and Dex plus the weapon's and the armor's bonuses, against 50 defense, every shot hitting, from `StatsManager`'s formulas: rolls are `MinDamage` to `MaxDamage - 1`), and each class's effective health with each armor tier, T1-T15 (highest HP and Def plus the armor's, against hits of 100 and 200: health × hit ÷ max(15% of the hit, hit - Def)), and a class totals table at the top tier (T14 weapon, T15 armor: DPS, EHP against 100, each divided by the weapon's range, and each as a percentage below the best class). The wiki's sidebar groups pages (`group:` and `parent:` in a page's front matter, `build_wiki.py`): Getting started has Commands, Getting stronger and The Oryx chain under it; Characters opens on Classes, with Items, Gear, Gear statistics and Pets under it. Sub-pages show while one of their group is showing.
- **Oryx's Elysium open** (2026-10-24): its entry in `SealedDungeons` is gone, so the incantation works, the Bazaar sells it and Oryx 4's hint and announcement name it again. The last placeholders got their fights (`tools/build_elysium.py` `VOID_ENTITY` and `GUARDIANS` now carry shots; `BehaviorDb.Elysium.cs`): the `Elysian Void Entity` (60,000 health, 25% more per extra player) shoots the Lost Halls' void sprites, aimed darkening bullets and a wavering ring, then a spinning ring of unstable wheels, then aimed silencing shuriken and a slow ring of shockwaves, all three at once below 50%, and drops potions, T14/T15 gear, T6 abilities and rings and the Ascended shards (3%) for everyone who did 3% of its damage; the `Ascended Warden`s (25% more health per extra player) fire two gold missiles at the nearest player and a turning cross of slowing halos once one is within 14 tiles, and drop `ElysianLoot`. Oryx 5 still leaves a Nexus Portal, not a Realm Portal: the chain ends there. Needs a client release (the two objects' projectiles are in `ElysiumObjects.xml`) as well as a world server deploy.
- **Oryx's Elysium sealed** (until 2026-10-24; `core/worlds/SealedDungeons.cs`, now empty): a dungeon listed there is closed to everyone but admins: entering it through any portal is refused (`UsePortalHandler`), the item that opens its portal is refused before it's spent (`Player.ChangeObjectTarget`) and isn't sold (the Nexus Bazaar's `DoomedKeys`, `/shop keys`), and Oryx 4's locked portal hint and death announcement say so (`BehaviorDb.OryxDoomed`). Oryx's Elysium (Oryx the Mad God 5, the Doomed Cellar before its rebuild) is listed while he is reworked (his dungeon and fight are rebuilt; his guardians and drops are next); remove its entry to open it again. Oryx's Sanctuary still drops the incantation (5%).
- **Monk starting gear and fist sprites** (both `DoomedRealms.xml` copies; `CustomAssets8x8.png` tiles 0x70-0x7E; both `CustomItems.xml` copies): the Monk starts with the lowest tier of its weapon and ability (Cloth Hand Wraps and Fountain Droplet), as `fix_class_references` already did for classes whose starting items were missing. It started with Fists of Broken Bones, which `/gear` never replaces (it keeps untiered items), and Power of the Fountains (now T7), so `/gear` gave it no weapon or ability; it now gives the T7 fists and T4 fountain, as for any class (`GearCommand.StarterItem`). The fifteen tiered fists have their own 8x8 sprites, a clenched fist coloured after each name (cloth, leather, studs, iron, steel, tiger stripes, crane, serpent, mantis, dragon scale, storm, mountain, heavens, void, eternal master), instead of sharing Fists of Broken Bones' sprite. Since 2.4.10 the sixteen fists, T0 to T15 (Fists of the Ascended), are the owner's art instead, a cell each on `FistsItems8x8.png` (`fistsItems8x8`, registered in `tools/gen_rs_manifest.py`); the old tiles 0x70-0x7E and the T15 cell of `T15Weapons8x8.png` are unused, and the Enthroned Fists' sparkled sprite is now copied from the new T15 cell (`build_ascended_items.py`). Existing Monks keep what they have.
- **Armor rebalance** (`EmbeddedData_EquipCXML.xml` and the client's `Equip.xml`; base tiered armor T1-T15, the T16s are Doomed Realms items that don't drop yet): leather armor gains Speed at half its Dex, rounded half up (T4-T7 +1, T8-T12 +2, T13-T14 +3, T15 +4; T1-T3 have no Dex). Robes gain 20 MP on top of what they gave (T1 and T2, which gave none, give 20) and HP at half the new MP, rounded half up. Heavy armor gains +15 HP a tier from T11 (T15 +75) and +2 Vit a tier from T12 (T15 +8).
- **Wands and the Knight** (item and class XML, both copies; `core/BaseStatManager.cs`): every wand does 1.32 times its damage (rounded) and gives +3 Att and +3 Dex on top of its other bonuses, so a Priest with the T14 wand and T15 robe does about 2,000 DPS against 50 defense (Gear statistics, class totals). The Knight's highest Defense is 35 (was 40) and highest HP 750 (was 770), taking its top-tier EHP against hits of 100 from 3,520 to 2,844. A character's stored stats above its class's highest are brought down to it when it loads (levelling up already did this), so maxed Knights lose the difference. The class totals table also has a score per tile: the geometric mean of DPS and EHP per tile, each as a share of the best class's, × 100.
- **Blademaster** (`DoomedRealms.xml` and `CustomItems.xml`, both copies): every Dual Blades projectile has `<ArmorPiercing/>` (the server's `DamageWithDefense` and the client's `damage_with_defense` already honour it; the Rust client shows such hits' damage in purple, `view::PIERCED_COLOR` through `Hit::Enemy`/`Hit::Player` `pierced`, and "Ignores defense" in the tooltip; checked on a test stack: Eclipse Blades did 122-151 to a defense-40 Oryx Guardian Sword, above the 123 defense would allow), and the T3-T8 jackets add `<Activate stat="20" amount=".." duration="..">StatBoostSelf</Activate>`: +3 Att for 3 s at T3, +5/4 s, +7/5 s, +10/6 s, +12/7 s, +15/8 s at T8.
- **Timed stat boosts show their status** (`BoostStatManager.BoostConditions`): while a `StatBoostSelf` or `StatBoostAura` boost lasts, the player has that stat's Boost condition (Att Boost and so on: its icon and name over the character). The conditions were picked by stat index, but `StatsManager` orders the stats HP, MP, Att, Def, Spd, Dex, Vit, Wis and the conditions ... Spd, Vit, Wis, Dex, so a Dex boost showed Vit Boost, Vit Wis Boost and Wis Dex Boost. This is the status for items that boost a stat when used (future UTs: one `StatBoostSelf` line). The wiki's class totals score is now √(DPS × EHP × range) as a share of the best class's: of the powers of range tried, the square root leaves the weapon kinds' averages the most even (about 1.2 times between the highest and lowest; dividing by range left 3 times), so the outliers are classes rather than weapon kinds.
- **Sharklord Attack** (both `DoomedRealms.xml` copies): highest Attack 70 (was 80), starting Attack 13 (was 15), still +1-2 a level, so a level 20 Sharklord (about 41) is as far towards its highest as before and needs about 28 Attack potions to max (was 36). Stored Attack above 70 comes down on load (`BaseStatManager`). It was the top class in the wiki's class totals.
- **Class balance** (both `DoomedRealms.xml` copies): the newer classes' highest stats, judged by the wiki's class totals score (Gear statistics). Before, the standard classes scored 66-90 (Rogue lowest, Wizard highest) while Adept (63), Blademaster (65), Snowman (69), Mechanic and Ascendant (70) sat at or under the lowest and Sharklord (100) and King (98) over the highest. Now: Blademaster Attack 45 (was 35) and Defense 25 (was 15); Adept Attack 60 (was 50) and Defense 25 (was 20); Snowman Defense 25 (was 20) and Dexterity 70 (was 65); Mechanic health 700 (was 650); Ascendant Attack 70 (was 60); King Attack 75 and Dexterity 70 (were 85 and 85); Sharklord Defense 25 (was 30) and health 750 (was 800). On the new scale (best 100) the standard classes score 72-98 and the newer classes 77-100 (Adept 77, Mechanic 79, Snowman 80, Ascendant 82, Blademaster 84, King 92, Sharklord 100 beside the Wizard's 98). Starting stats and level-up gains are unchanged; stored stats above the new highest come down on load (`BaseStatManager`). Every class's ability has a handler (`Player.UseItem.Doomed.cs`) and its items T0-T8 in the tier drops; checked on an isolated stack with a bot of each changed class (`/max` gives the new highest stats; shooting, hits and abilities work). World server deploy for the stats; the Rust client shows the new highest stats with its next release.
- **Ability and weapon balance** (both `DoomedRealms.xml` copies; both `CustomItems.xml` copies): the newer classes' items tier by tier against the betterSkillys kinds. Each betterSkillys ability gives +20/+40/+60 health and mana at T6/T7/T8 besides its stat; the newer classes' tiered abilities gave Vitality and Wisdom only, so they now also give at least that health and mana (the pearls' own health stays where it's more: T6 30, T7 40; T8 50 becomes 60). Druid pearls cost 50-95 MP by tier, as tomes do (were 40-160: the T8 Pearl of Total Chaos cost 160 for three 200-240 shots and a 250 heal). The Pirate's cannons fire one ball where a quiver fires three arrows from T5, so the T5-T8 cannons do about two arrows' damage (Wave 580-700, Nature 670-790, Shade 760-880, Fragment 870-940; were 290-350 up to 435-470). The Dragon Scroll (T6), Oryx Scroll (T7) and Tidal Wave (T7) give +2/+3 Vitality and Wisdom like their kinds' other tiers; the Fountain Torrent (T6) heals 335 (was 320, the T5's). The Obsidian Blades (T6) fire at rate 1.3 (was 2: 1,475 damage a second at 50/50 stats against 50 defense, over the T7's 1,000 and the T8's 1,087; now 959). Checked and left: the other weapon kinds rise steadily by tier; the Dual Blades ignore defense, so their low tiers outdamage other weapons against armoured monsters; turrets (up to 180 every half second for 30 s, 160 MP), halos (up to 80 every 2 s for 24 s), jackets, fountains and the oceanic spells are in line with the betterSkillys abilities of their tier. World server deploy; the Rust client shows the new tooltips with its next release.
- **Ascendant forcefields** (2026-11-16; `WorldServer/core/objects/Forcefield.cs`,
  `Player.Forcefield.cs`, `Player.UseItem.Doomed.cs` `AEForcefield`;; the T7 and T8 halos in both
  `CustomItems.xml` copies): the halos no longer heal. Each raises a forcefield where it was cast
  (`<Activate range amount duration>Forcefield</Activate>`, `amount` the percent): every player in
  it takes that much less from each hit (shots, ground, `Damage`), after defense, the part taken off
  rounded to the nearest point (`ShieldedDamage`; the Rust client's `combat::shielded` takes the
  same off the numbers it shows). 2% at T0 rising 1% a tier to 10% at T8; the radius is 1.5 tiles
  less than the healing circle's (4.5 at T0-T1 up to 6.5 from T4), so `rework_buff_auras.py` no
  longer floors the halos. Overlapping fields stack (since 2.6.1): the strongest counts in full and
  each other at half the one before, rounded down, at most 90% (`Player.StackedShield`, the client's
  `combat::stacked_shield`). The caster gets
  assist credit for each player in it, a second at a time. Its look is the Rust client's
  (`particles/relic.rs`, `ShowEffect` 41 looks 30 to 32: the halo falling, a column of light,
  shockwaves, then a hex-lattice dome with turning rune rings, a wall of light off its rim, a flare
  round each player it shields from a hit, and a shatter as it fades), with the percent in
  `ObjectType`; players who come into view later get look 32. Older clients see a ring at its
  edge every 1.5 s, which the new client leaves out. The Ascendant's class description now speaks of
  the forcefields. Each tier's field is its halo's colour (`Forcefield.COLORS`, by the item's
  `Tier`, sent in the effect's `Color`; 2026-11-18): Worn iron, Rusty, Bronze, Silver, Golden,
  Eternal Peace's jade, God's Blessing's radiance, the Seraphim's flame, the Archangel's violet.
  The client knows each by that colour (`relic.rs`, `field_style`): an accent colour, its glints'
  colour, how unsteady it is (Worn, Rusty and Bronze stutter and their lattices have holes) and
  what drifts in it (dust, rust flakes, verdigris, petals; God's Blessing's turning shafts of
  light, the Seraphim's rim of flame and embers, the Archangel's third rune ring and wheeling
  stars). `--effect 140` to `148` shows tier 0 to 8 on yourself. The nine halos' sprites are
  drawn by `tools/draw_halos.py` (`AscendantHalos16x16.png`, `ascendantHalos16x16`, a cell a
  tier; the T6 to T8 halos shared one sprite before). The dome's heart is a ring of six hex cells
  turning (2026-11-18).
- **The Father's ward** (2026-11-18; `WorldServer/core/objects/player/Player.Ward.cs`, the nine
  censers in both `CustomItems.xml` copies, the Father in both `DoomedRealms.xml` copies): the
  Father's ability slot is a new slot type, 132 (Censer), in place of the Priest's tomes: the Tin,
  Iron, Pewter, Silver and Cathedral Censers, the Censer of the Bulwark, of the Unbroken Vigil, of
  the Iron Choir and of the Last Rite, T0 to T8 (0x58A0-0x58A8; sprites by
  `tools/draw_censers.py`, `FatherCensers16x16.png`, `fatherCensers16x16`). It's in
  `TierLoot`'s ability slots, so they drop with the T0-T8 abilities, `/gear` gives one, and the
  forge chains them as any tiered line (the T5 doesn't forge from two T4s, as for every slot,
  since the T4 is `/gear`'s). A censer (`<Activate range amount duration useWisMod>Ward</Activate>`,
  a 4 s cooldown the server holds as for the halos) gives the Father and every player within range
  a ward of `amount` points (Wisdom adds to it as to a tome's heal: 50 to 170, about 270 at T8 with
  maxed Wisdom) for `duration` (4 to 8 s): stats 80 `Ward` and 81 `WardMax`, sent to everyone.
  Every hit after defense and any forcefield takes from it before health (`WardAbsorb` in
  `PlayerHit`, `Player.Damage` and both ground paths); damage over time goes through it. A new
  ward over one still up stacks on it (since 2.6.1): of the wards raised while it has been up and
  not yet out of time, the strongest counts in full and each other at half the one before
  (`Player.Stacked`); the new one adds what it raises that total by, never leaving less than it
  would alone, and the ward lasts to the last of their times. The Censer of the Last
  Rite's ward (`radius`, `totalDamage`) bursts when broken, for 400 to every enemy within 3 tiles,
  in the next tick. The caster gets assist credit for each player warded. Looks: `ShowEffect` 41
  looks 33 to 38 (cast, a player warded, a blow taken at most every 200 ms with the percent left in
  `ObjectType`, broken, faded, the Last Rite's burst), in each censer's colour (`WARD_ACCENTS`);
  older clients see a tome's plain blast. The Rust client (`ward.rs`) draws the ward as a grey
  layer over the top of the HP bars and a shell of twelve steel plates round the player, one
  falling away for each twelfth spent, and shows a hit the ward took whole as a grey number.
  `--effect 133` to `138` shows the looks. A character whose equipment slot holds an item its
  class doesn't take any more (a Father's tome) has it moved to the first empty inventory or
  backpack slot when it enters a world (`Player.MoveMisfits`).
- **Summoner summons** (`Player.UseItem.Doomed.cs` `AESummon`; `logic/behaviors/new/allies/AllyShoot.cs`;; matching `tune_gear`): a Summoner keeps up to 6 summons (`MaxSummons`); a seventh sends the oldest away. `AllyShoot` gave every shot of a volley the same bullet id, from the ally's own counter (starting at 1, so it clashed with the owner's weapon shots too), and the server took one hit per id: the Dragon and Oryx summons' 5-shot volleys did a fifth of their damage (75 and 95 a second on the Training Dummy instead of 375 and 475), the Drake's a third. Its shots now take ids from the owner's ability range, one each, as `PetShoot`'s do; this also counts every shot of the Elysian Staff halo's two orbs and the Pirate Ally's and Admin Cat's volleys. The T0-T5 summons' shots do 70, 100, 140, 180, 100 and 100 (Bunny to Wisp; were 20, 30, 45, 60, 50 and 65), and every summon fires at its Doomed Realms rate (from 2026-11-05; they fired 3 times slower before, `SUMMON_FIRE_SLOWDOWN`, which is gone), so one summon does 70-300 a second up to the Dragon's 375 and the Oryx's 475, and six (easily kept up: mana comes back at 1 + 0.24 x Wisdom a second, about 20 for a maxed Summoner) add more than a staff of the matching tier (six Oryxes about 2,850 a second against no defense; the T14 staff does about 2,500 at maxed stats). Measured at the slower rate, on an isolated stack on the vault's Training Dummy (no defense): one Bunny 28, one Oryx 158-190, seven Oryx casts levelling off at 950; not measured since. World server deploy.
  - **Size** (both `DoomedRealms.xml` copies): a sprite is drawn 5 x Size / 100 screen pixels per sprite pixel, so Doomed Realms' Dragon, Oryx and Dragonholder (16x16 at 150) were 120 pixels wide, three players, and six of them hid the boss. Now Bunny, Snake and Wasp 60 (24 pixels, were 40, 32, 32), Wolf, Wisp and Sheep 80 (32, were 40), Drake 60 (48x24, was 80x40), Dragon, Oryx and Dragonholder 60 (48, a little over a player); their shots are at most 80 (the Dragon's and Oryxes' waves were 150). The server sends the size (`Size` stat) and the client draws its own copy's shots, so this is a world server deploy plus a client release.
- **Tooltips: who can use an item, and summon and turret damage** (Rust client `hud.rs` `item_tooltip`, `ally_shot_rows`, `MAX_SUMMONS`; `bsk-data` `GameData.classes`; `tools/wiki_gear.py`): every equipment item's tooltip lists the classes that have its slot type among their four equipment slots (`GameData.classes`: the `<Player/>` objects that aren't `<AdminOnly/>`, by type), "Usable by every class" when all do, and still "Not usable by <your class>" in orange, now for the Doomed Realms slot types too (it covered slot types 1-24 only). Each summon's and turret's shots are on the Summon and BuildTower activates of the items that make it, as pets' are (`allyDamage` a shot, "min-max" if it varies; `allyShots` a volley; `allyMs` between volleys), from the generated behaviours and the helper's projectile; both `DoomedRealms.xml` copies have what it writes (from the current `BehaviorDb.DoomedAllies.cs`) and both `CustomItems.xml` copies the same by hand for the Scroll of the Mad God. The tooltip shows a Summon's "Summons", "Damage" (95 x5 every 1 sec), "Per second" (on one enemy, before defense) and "Up to 6 out at once" (`MAX_SUMMONS`, the server's `Player.MaxSummons`), and a turret's damage every 0.5 secs and a second instead of its `totalDamage`; the wiki's gear pages add the same to the item's line. Client only, but older clients ignore the new attributes.
- **One Arena** (`DoomedWorlds`: `ArenaName`, `ArenaPortal`, `JoinArena`, `DoomedBattleArena`; `/arena`, `/openarena`; `tools/build_castle_maps.py`: `ARENA_PORTALS`; `DbArenaRuns.Parse`): Doomed Realms' Battle Arena is the Arena, the only one. Its world is `Arena` (its map is now the Admin Arena's, see "The Arena's ring and gates") and its portal, still `Battle Arena Portal` (0xD2B7) inside, shows as "Arena Portal" and stands west of the south yard's road with the leaderboard's trophy across it. The Free Battle Arena (its world, map and portal 0xD2BA) and betterSkillys' public arena (`ArenaWorld`, world id -3, `Arena.jm`, the `arena` world instance type) are gone; the entries above that name `ArenaWorld` describe it as it was. `/arena` joins the game the Nexus portal leads to, or opens one for the portal; `/openarena` (admins) no longer takes `free`. The leaderboard reads every older run's arena as "Arena". `WaveGapSeconds` moved to `ArenaPools`. The server alone needs redeploying: older clients get the new portal name from the server's XML only after a client release, and show "Battle Arena Portal" until then.
- **Half loot in the arenas** (`World.LootRate`, `<LootRate>` in the world XML, default 1; `Loot.Handle`): the Arena (`DoomedBattleArena` sets `ArenaPools.LootRate`, 0.5, as its XML is generated) and the Admin Arena (`<LootRate>0.5</LootRate>`, Dungeons.xml), where defeats send players to the Nexus, give half the loot. A boss (`ArenaPools.LootHalvesItems`: any wave boss in `ArenaPools.Stages`, the Oryxes, or anything with `<HealthBarBoss/>`) rolls its drops at their usual chances, then each player's bag and the public bag keep that share of the items, rounded up and picked at random (`Loot.KeepShare`), so whoever would get loot still does. Any other monster rolls each drop, public and soulbound, at `min(1, chance x boosts) x rate` (`Loot.Chance`), so a sure drop is a 50% chance and the weekend, Loot Drop Potion, event, damage and rare-monster boosts still multiply as elsewhere. Oryx 3, 4 and 5 (`ArenaPools.HalfChanceBosses`, `BossChanceRate`) get both: each drop at the rate, then that share of what dropped, about a quarter of the items (Oryx 3: 3.0 vs 11.1 items a kill, Admin Arena vs Pirate Cave, 240 kills). Wave fame, experience and the leaderboard are unchanged. Measured on an isolated stack (one player, the same boosts): Medusa 0.96 vs 1.93 items a kill (Admin Arena vs Pirate Cave, 2,200 kills) and 0.98 vs 2.04 (600); Stheno 2.43 vs 4.47 items a kill, loot on every kill in both (800). Before this, only Oryx 3, 4 and 5 in the Arena were halved, by chance. Pets (an item with a `PermaPet` activate, its generator) drop at `ArenaPools.PetRate` (0.5) of that chance again (`Loot.PetRate`, on the soulbound and `OnePlayer` rolls; 2026-11-05). Wave fame and kill experience were cut later (next line).
- **Less fame in the arenas** (`Shared.resources.FameRates`): two rates in the world XML, default 1, both set for the Arena (`ArenaPools`, in code) and the Admin Arena (Dungeons.xml): `<FameRate>` 0.5 for fame paid out (`World.FameRate`) and `<KillFameRate>` 0.75 for kill experience at level 20 (`World.KillFameRate`). The fame after each Arena wave (`DoomedBattleArena`, ten times the wave, halved in a group) is that share, rounded half up (`FameRates.Fame`): wave 1 pays 5 alone, 3 in a group. A kill's experience at level 20 (`DamageCounter`, `FameRates.Experience`), where it only makes base fame (experience / 1000, `Player.CalculateFame`), is the KillFameRate share, so base fame and the death bonuses, all shares of it (`FameStats`), are cut with it; below 20 it's unchanged, so levelling isn't slowed (at most the 18 fame of levels 1-20 comes at the full rate). The death bonuses' conditions (god kill share, Oryx Slayer, quests completed) still count Arena kills: they're thresholds, not amounts. Quest and achievement rewards for Arena waves (quests.json) are unchanged. Measured on an isolated stack, level 20, same event boost: Lizard God 112 XP a kill in the Vault, 84 in the Admin Arena, its Night Elves 35/37/30/27/22 vs 26/28/22/20/16; Arena waves 1-3 alone pay 30 fame (60 before).
- **The forge takes from the vault** (`core/commands/doomed/ForgeVault.cs`; `DoomedEconomy.FindRecipe` and `Forge`; message `FORGE_VAULT`, 102, `ForgeVaultItems`): what a recipe needs beyond the slots sent comes from the forge storage (shards) and then from the account's own vault chests (`vault.<accountId>`, fields `vault.<i>`/`vaultData.<i>`; the Nexus's shared `nexusChests` never), read straight from Redis and written in one transaction conditioned on every chest it changes being as read (`HashEqual`/`HashNotExists`), before the inventory, shards or fame move: a change in between refuses the forging with nothing used. A vault whose owner is in it (a `VaultWorld` for the account with a player in it, which saves its chests whole on any change) isn't touched. Stacked items (`ItemData.Stack` > 1) aren't taken; items with no data go first. `FORGE` may now send no slots; the forged item takes the first slot sent, else the first free inventory slot (4-11, or 19 with a backpack), else the first empty vault slot, else it's refused. The server sends the vault's counts after `FORGE_DATA_REQUEST` and each forging that read it; the Rust client's sockets fill from it after the inventory (socket value 254, client side only, labelled "vault" with the count), and `can_make` counts it. An older client ignores the message and works as before. Ships with a client release (the world server alone works with older clients, which just don't show vault ingredients).
- **Manor of the Immortals and the Elder Manor** (`tools/build_manor.py`, `BehaviorDb.Manor.cs`, `<RandomLayout>` in Dungeons.xml): the map was Lord Ruthven's hall alone, with the spawn a few tiles from him, and his behaviour was marked unfinished. The new map keeps the hall as it was and adds, before it, the Foyer (spawn), the Gallery (Lesser Bald Vampires, Lil Feratus), the Library (Armor Guards), the Kennels (Hellhounds), the Crypt (Coffin Creatures, Nosferatu, bats), the Chapel (Nosferatu, Lesser Bald Vampires) and the Dining Hall (Hellhounds, Lil Feratus), in the gothic grounds and walls that already had Elder versions; the random layout joins 2, 4 or all 6 side rooms in a new order each visit, with the hall at the end of a branch. Lord Ruthven sleeps (invulnerable) until a player is within 8 tiles, then cycles daggers while he stalks (7 s), rings of Ruthven Shots from his spot while invulnerable (4 s) and a bat form (invisible, Invincible, 5 s) with Vampire Bats orbiting him and Vampire Bat Swarmer 1s chasing players (they decay after 15 s); at 60% and 25% he throws more daggers, fires the rings more often and lets out two Lil Feratus. He drops the Realm Portal and turns into his Coffin (`TransformOnDeath`), which is invulnerable for 3 s, then lets out bats at 75% and bats and two Nosferatu at 40%, and drops the loot and the 50% Elder Manor portal. The portal had to move to Ruthven: `World.BossDied` opens a Realm Portal when the last quest monster dies without one, and the Coffin is no quest. Loot: the Coffin has the Manor's untiered items (St. Abraham's Wand, Tome of Purification and Bone Dagger 2% each, Chasuble of Holy Light and Ring of Divine Faith 0.8%; Ruthven's own table had them at 0.3% to 5%, and nothing ever made the Coffin, whose table had 1% to 8%), a Potion of Attack, half a Dexterity and Holy Water, and `BasicDrop` as the Puppet Master's chest; Ruthven keeps Dexterity, Holy Water and the Manor Key (he no longer drops a Wisdom potion or gear himself). The Elder Coffin adds a Potion of Max Attack at 1%, as the Elder Tomb's bosses drop Max Life, besides the Doomed Realms Elder drops. Other fixes: the Vampire Bat Swarmer's bite fired every tick from 10 tiles (an invisible shot at the bat; now within 1.5 tiles, every 0.5 s); the Nosferatu's six-shot cross overlapped (four at 90 degrees, close in) and it now closes in; the Rock Bomb's ring aimed at a player it might not have (fixed angles); Armor Guards stay by their spot; Coffin Creatures keep their Lil Feratus in until a player comes within 7 tiles; Ring of Paramount Defense from the Nosferatu 3% (was 9%). `Reproduce` only spawns with no player near (it refills realms), so it isn't used in fights. Tested on the isolated stack with the Rust client, both versions: the layout, every phase of the fight (pushed through with `/smite`, which showed the invulnerable stretches), the Coffin's spawns, the portal and the loot bags. World server only (maps and behaviours); the client needs nothing. Lord Ruthven's fight and the Coffin changed again on 2026-12-10 ("The Manor and Davy Jones' Locker from Exalted Sanctum").
- **Ordered phase changes run their exits** (`Entity.SwitchTo`, `Entity.TickState`): a state's exit behaviours (a `ConditionEffectBehavior` taking its effect off, `GroundTransform` putting the ground back and so on) ran only when the monster's own transition fired. When another monster switched it (`Order`, `OrderOnce`), the old state was never left, so an effect it had set stayed on for good: Shaitan's hands kept the Invincible of their waiting state and could never be hurt. The entity now remembers the state it last entered (`_enteredState`), and its next tick leaves it up to the state shared with the new one, then enters the new one, whoever made the switch. Exits run one tick later than before (100 ms), at the start of the tick that enters the new state.
- **Lair of Shaitan on Aurusenth's map** (`worlds/Dungeons/Lair of Shaitan.jm`, `BehaviorDb.Shaitan.cs`, `Dungeons.xml`, both copies of `Portals.xml`): the dungeon's map is Aurusenth's "Lair of Shaitan New Auru" (64 by 64: a rock island in lava, the head over the lava at 32.5, 33.5, the hands at 28 and 36, 32), which was in the Aurusenth merge as a test world nothing opened. The old map was an 18 by 12 room. Added to Aurusenth's map: the three `md1 Governor`s that spawn the Creepy Hands (28, 34; 32, 34; 36, 34) and the `md1 LeftHandSmash` that spawns the loot balloon (31, 36). The head's `MoveTo` points, absolute map positions, moved with it (37.5, 32.5 and 27.5, 36, were 13.5, 8.5 and 3.5, 5). The Lava Makers no longer lay Earth Light when they go (their first state's exit puts back the ground they covered). The loot balloon is spawned with `spawnedByBehav: false` (a behaviour's minions drop no loot, `Loot.Handle`, so it had dropped nothing) and drops the Realm Portal, as the Shatters' chests do; the head's, which died in the lava, is gone. The Skull of Endless Torment is a 1% roll above 1% of the damage (was certain). The "Lair of Shaitan New Auru" world is gone; its portal object (0x5709) opens the Lair of Shaitan. Tested on an isolated stack with `/smite`: both hand phases, the head's 80, 60, 40 and 20% phases, its death, the balloon's loot and the portal.
- **Avatar of the Forgotten King's arena** (`ShtrsDefenseSystem.cs`, `worlds/Setpieces/Shtrs Defense System.jm`, `RealmManager` events, `ISetPiece.RenderSetPiece`, `BehaviorDb.Avatar.cs`): the Avatar (`shtrs Defense System`) fights in Aurusenth's arena set piece (32 by 32), which every realm gets once and the realm event now places too (it was `null`, so the event Avatar came alone). The Avatar's `PlaceMap(spawn.jm)` and `PlaceMapAtDeath(death.jm)` are gone: the first laid a plain 31 by 25 floor over the arena with four more Killer Pillars beside the arena's own, and the Pillars phase waited for all eight; the second laid it again at its death. The eight blobomb makers its "Blobs, attack!" phase orders are in the arena map now, where `spawn.jm` put them. Map set pieces (this and Kage Kami) were drawn centred on the corner of the square kept for them (`Wmap.ProjectOntoWorld` centres, callers pass the corner); `ISetPiece.RenderSetPiece` now passes the square's middle. `ShtrsDefenseSystem` reads the map from `GetWorldData` like Kage Kami (it read the file itself, with a floor-only fallback, and claimed a 60-tile square). Tablet of the King's Avatar 0.5% (was 5%; the other realm event untiered items are 0.3 to 0.4%). State names with slurs in them are renamed. Tested on an isolated stack with `/setpiece` and `/smite`: every phase, the blobombs, the pillars, its loot and The Shatters portal.
- **Where players arrive** (`World.GetPlayerSpawnPosition`, used by `LoadHandler` and `CreateMessageHandler`): the centre of a random `Spawn` tile, not its corner (on a spawn tile beside a wall, as in Oryx's Chamber's alcoves, the corner left the player half inside the wall, where the client wouldn't let them walk), preferring tiles that are passable (`IsPassable(..., spawning: true)`: no trees or other `OccupySquare` objects) and then ones with nothing on them (Oryx's Chamber has Nexus Portals on spawn tiles). A map with no spawn tiles gets the open tile nearest its centre instead of (0, 0); Cnidarian Reef, which had none, has ten at the south of its arena (`worlds/Dungeons/Cnidarian Reef.jm`).
- **Imprints and the Enchanter** (`Shared/resources/Imprints.cs`, `core/net/handlers/ImprintHandlers.cs`,
  `core/objects/player/Player.Imprints.cs`; the client's copy `client-rs/crates/data/src/imprint.rs`,
  its window `client-rs/app/src/forge/imprints.rs`): every Enthroned item has an
  Offensive, a Defensive and a Misc imprint slot, kept in the item's data (`ItemData.Imprints`, so
  they travel with it through bags, the vault, trades and the market); only Enthroned gear
  (`Item.Ascended`) takes them or feels them. The Enchanter (class `Enchanter`, beside the Divine
  Forge) imprints an inventory slot, or a vault chest's slot through `ForgeVault` (while the owner
  isn't in their vault), for an Ascended shard from the forge storage or the inventory (messages
  109-113); while they're tested only rank 6 (admin)
  accounts can imprint (`ImprintHandler.MinRank`). Imprints work only on the equipped item:
  stats in `BoostStatManager`; the weapon's damage as whole-percent steps on the roll, range as a
  lifetime, piercing, the gathered bow shot and the Battle Mage bolts (an object's projectile,
  `Battle Mage Bolt`, shot beside the wand's) worked out the same on both sides (`ImprintShot`,
  `imprint::Shot`); hits, kills, wisps and Last Breath on the server. Keep the two catalogues in
  step; the wiki reads the server's.
  Wisp Caller's wisps come back 3 s after they go (`Imprint.WispCooldownMs`, was 8 s from
  2026-11-05 to 2026-11-07), so each can be up 5 s in every 8.
- **Alternating projectiles** (`<AlternateProjectiles/>`, the Enthroned weapons): a weapon's volleys
  take its projectiles in turn. Client and server each count the weapon's volleys (the server every
  PlayerShoot of slot 0 with a new time, taken or not), and both roll the picked projectile's damage.
- **Enthroned gear** (`tools/build_ascended_items.py`): no longer placeholders; each has the numbers of
  the item it's forged from, and the weapons fly Oryx 5's own shots (drawn by the script), two kinds
  taking turns. Dropped (`InvDropHandler`) they go in a soulbound bag only their owner sees, and
  they only go into loot bags of their owner's alone.
- **T16 armours in the forge:** each from its slot's T15 armour and an Ascended Armor Shard for 2,000
  fame (`ForgeRecipes.Ascended`; `NotChained` keeps two T15s from making one). The wiki no longer
  calls them Doomed Realms items (`wiki_data.OWN_IN_DOOMED`).
- **The forge hall** (`tools/build_castle_maps.py`; since 2026-10-29 the forge court north-west of the spawn, see "The Nexus reworked around the market"): the class memorial's ring of graves is gone; the
  Divine Forge (redrawn in the Enchanter's stone and dull gold, six frames, `tools/draw_forge_sprite.py`)
  and the Enchanter stand side by side in a walled hall with doors to the west, north and east. Nothing
  in it takes a decoration slot, so map events (`decorate`) leave it alone. The forge window lost
  its locked Enchant tab; the Enchanter opens the same window as "Enchanter", with its Imprints tab.
- **Infernal potions** (2026-10-30; `tools/build_infernal_potions.py`, types 0x5880-0x5887, sheet
  `infernalPotions8x8`): forged from an Infernal shard and `ForgeRecipes.InfernalPotionCost` (100) of the
  stat's potions out of the potion storage (`ForgeRecipes.InfernalPotions`; `DoomedEconomy.Forge` takes
  them, not a socket each). `ForgeData` and `ForgeShards` append the storage costs and the storage's
  counts (an older client stops reading before them). Drunk (`OvercapStat`, `Player.AEOvercapStat`),
  one takes a maxed stat its potion's amount past the class's maximum, up to `Player.OvercapPotions`
  (5) potions; `DbChar.Overcap` keeps each stat's share, and the cap (`Player.StatCap`) holds it on
  load (`BaseStatManager`), levelling up, `/max` and drinking a normal potion (which now goes to
  storage without lowering it). The client shows a stat past its maximum in orange (`hud::max_tone`).
- **Mystic orbs** (2026-10-30; `tools/rework_orbs.py`): no StasisBlast; `ArmorShred` lowers enemies'
  `Defense` stat by its amount in percent for its duration (`Enemy.ShredArmor`, so the client's
  damage numbers follow), 2%/5 s at T0 to 8%/12 s at T8, untiered orbs by their old stasis length;
  every orb's `Cooldown` at least 2 s.
- **Fame** (2026-10-30; `FameRates`): at level 20 every kill gives `KillFameBonus` (10%) more
  experience, and a `<Quest/>` monster `FameRates.Boss` (its whole experience twice, at most 50,000)
  instead of the per-kill cap. Realm 2's spawned monsters give experience (`Spawn`'s `givesNoXp`
  defaults to true).
- **Oryx chain** (2026-10-30; `core/worlds/OryxChain.cs`): no stage gets a Realm Portal (the Oryxes'
  `DropPortalOnDeath` ones are gone, and `World.BossDied` skips every stage, which had given Oryx 1 one);
  Oryx 5 drops none. The castle spawns only on its two inner lanes (the outer two Spawn regions removed
  from `Oryx's Castle.jm`); `md dwGenerator` opens Janus's door once the Stone Guardians are dead; a
  Suit of Armor's guard-and-heal comes once. Oryx 4's Infernal Officers throw projectile 12, the
  shuriken without Confused (`COURT_CALM` in `tools/build_hash_cellar.py`), within 30 tiles of him.
  Oryx 5's Last Judgement floods the temple with `Elysian Lava` (`LavaRing`, from radius 15 to 9.5 in
  six steps over 30 s; `tools/build_elysium.py` paints it).
- **Dungeon exits** (2026-10-30, Realm 2 since 2026-12-27; `UsePortalHandler.ToRealm2`): a Realm
  Portal always leads to a Realm 2: the one the dungeon was opened in (a key's too) while it's open
  and has room, else the Nexus's; to the Nexus only while that's being built or full. A Portal of
  Cowardice still goes back the way you came: to the realm the dungeon was opened in (Realm 2 if
  that has closed), else the Nexus.
- **The Herald's week** (2026-10-30; `DbWeeklyStats`, `core/WeeklyStats.cs`, `StatsController`
  `/stats/weekly`, `The Herald` 0x498b placed by `QuestGivers`, drawn by `tools/draw_quest_npcs.py`; icons
  `tools/draw_ui_icons.py`, `uiIcons16x16`): world servers count dungeons cleared, chains completed
  (Oryx 5's death) and failed (a stage someone entered removed with its boss alive), deaths, kills by
  monster type, realm events, realms closed, potions and forgings, and add them to Redis every 30 s
  (`weeklyStats:<week>` and `weeklyKills:<week>`, the week's Monday, kept 35 days).
- **Records** (2026-10-30): `FameStats` id 25 counts every dungeon cleared (`QuestTracker.DungeonCleared`
  calls `FameCounter.CompleteDungeon`; older characters start from their per-dungeon counts); quests
  are counted before the quest is let go; every potion counts, potion storage's too. Quest item rewards
  go to the gift chest (`QuestTracker.Pay`). Mid-level dungeons' white-bag drops are up to four times as
  likely (most at 2%).
- **Forge prices** (2026-10-31; `ForgeRecipes`, mirrored in `tools/wiki_data.py`): `TierFame` runs
  1 to 1,000 (60 for a T9), every two-of-the-tier-below recipe takes it (`ChainFame`, the Doomed
  Realms list's ones too), the rest cost `PriceScale` (half) of before, `TieredCap` 1,000,
  `UntieredCap` 1,500, the Ascended items 1,000. No recipe takes an item `/gear` hands out
  (`GearCommand.StarterItems`). `/gear` uses its boosters at once (`Player.StartStarterBoosts`).
- **Oryx 5's temple walls** (2026-10-31; `paint_wall` in `tools/build_elysium.py`): painted 16x16 cells
  for `O5 Wall 1`, `O5 Wall Arch 1` and `2` and `O5 Wall Eye` (the column model wraps the left half
  bottom up on its sides, the right half on top). The Radiant Cross turns `CrossTurn` (15) degrees a
  volley.
- **Graveyard** (2026-10-31): the death summary shows the character's items from `/char/fame`'s
  `Char/Equipment` and `ItemDatas`.
- **Client** (2026-10-30): `BagPreview` (Left Shift, held) shows loot bags' items over them; the
  character keeps facing its last shot while it shoots (`note_attack`, `walk`); the minimap draws the
  quest's red box and the players last (`draw_minimap_top`) and keeps the known squares of the last
  three worlds left (`Game.seen_maps`, by game id, name and size, saved when a Reconnect drops
  the world); the Quests and Nexus buttons are
  icons; the records shorten values that don't fit and show them on hover.

- **Death spin** (2026-11-04; `Player.DeathSpin.cs`, `Player.Death.cs`, `DbDeath` `spinTier` / `spinRarity` / `spinPrize` / `spinReel` / `kept`, `Database.Death`'s `fill`, `App/XmlModels.cs` `Fame`, the Rust client's `screens.rs` `draw_spin` and `bsk-net` `DeathSpin`): a real death (not the Arena, a test world or a resurrection) rolls rewards before the death is saved. Base fame (`Character.Fame`) picks a tier (`DeathSpinTiers`: Bronze 20, Silver 150, Gold 500, Platinum 1500, Diamond 4000, Mythic 10000), each with chances out of 1000 of six rarities (Common to Divine; Divine 0.2% to 4%). Each rarity's pool is weighted groups (`DeathSpinPools`: ids, gear tiers, or a filter: Divine has every `BagType` 6 gear item and every tier 15+ one), resolved from the game data at the first death (unknown ids are logged and skipped). Separately, `RollDeathKeep` gives back random carried items: a ladder of chances: the first at 25%, each further one at half the chance of the last, and each `DeathKeepTiers` step of base fame (1 to 6 from 400/800/1600/3000/6000/12000, 8 from 20000) doubles every chance, capped at sure: under 400 25% of one, 400 50% of one, 800 one sure and 50% of a second, up to 7 sure at 20000. Health and magic potions (Minor, regular, Greater: `DeathKeepExcluded`) are never picked (from 2026-11-09). Prize and items go to the Gift Chest in one `AddGifts` (item data such as imprints isn't kept). The death record keeps the result, and `/char/fame` adds `<DeathSpin tier rarity prize>` (the reel: `type:rarity` pairs, the prize marked `*`) and `<Kept>` (types). The Rust client shows a Death Spin screen before the fame summary (a 6.5 s reel, Skip/Continue, the tier's odds, what came back) and a line for each on the summary; older clients ignore both and still get the items. Legendary and Divine prizes are announced. The client's `SPIN_TIERS` copies the server's table. A scripted `--shot` run now follows a death to the death screens (it stayed on the game). World server and account server deploy; client for the screen.
- **Community goals** (2026-11-04; `Shared/community/`, `resources/data/community.json`, `WorldServer/core/community/`, `client-rs/app/src/community.rs`): goals the whole server shares, tuned in `community.json` (its `_about` says how). Each Monday (UTC, as the weekly quests) 3 goals are drawn from a pool of 15, one per group, the groups in a fixed seeded order so each comes back only after the others (`CommunityData.Draw`); the week's draw is kept in Redis (`community:week:<yyyyMMdd>`), so editing the pool only changes later weeks, and `specials` with `from`/`until` days run besides. Every player's quest event (`QuestTracker.Event`, so not guests, the Nexus, vaults, minigames or spawned monsters) is counted by `CommunityGoals.Count` from any world thread into dictionaries, and sent every 5 s: `community:<goal>@<start>` holds the total (`HINCRBY`, so both world servers of a rolling deploy add safely), `...:who` each account's share (sorted set), `...:claimed` the claims (`<account>:<tier>`, 255 the top's prize). A kill, dungeon clear, realm close or Arena wave carries one `QuestEvent.Occurrence` for everyone it counts for, so the total gets it once and each helper's share once. Tiers at 25/50/75/100% (`tierShares`, `defaultTiers` unless the goal has its own `tiers`); an account at the goal's `minimum` claims each tier reached, the top 3 the `top` prize once it ends; ended goals stay claimable a week (`claimWeeks`). Claims `SADD` before paying (`QuestTracker.PayRewards`: fame, items to the gift chest), so none is paid twice on either server. The server whose add crosses a tier announces it to its players (one line for a jump over several): a chat line from the Warcaller to all, and a `COMMUNITY_NOTICE` banner for clients that asked. Messages 128-131 (`COMMUNITY_REQUEST`, `COMMUNITY_DATA`, `COMMUNITY_CLAIM`, `COMMUNITY_NOTICE`); the Rust client asks once a world (for its "reward waiting" banner) and every 4 s while the window is open, the server answering at most once a second. The Warcaller (`Warcaller.cs`, object 0x498c in both `CustomObjects.xml`, class `CommunityGoals`, cells 8-9 of `QuestNpcs16x16.png` by `tools/draw_quest_npcs.py`) stands at the spawn island's north point (`tools/build_nexus.py` `WARCALLER`, checked passable), greets players with what waits and calls out a goal's standing every 75 s to those near. `/goals` lists them in chat, and `/warcaller` takes a player in front of him (`Warcaller.Spot`; from outside the Nexus through `LoadHandler`'s arrival spots, as `/forge` and `/market`); `/goaladmin list | add <n> [goal] | reset [goal] | scale <id> <x>` (admins, test servers) adds to a goal, starts it afresh or sets a goal's scale (the clock is `/questadmin time`'s). **Overdrive:** past 100%, a level every `bonusStep` (25%) of the goal up to `bonusTiers` (8, so 300%), each paying the goal's `bonus`; claimed as tiers 100+, 253 all of a goal's waiting levels (`CommunityData.BONUS_TIER`, `CommunityGoals.CLAIM_BONUS`). **Loot:** a reward `{"roll": n}` draws n items from the goal's own `loot` (weights, a rarity each), resolved at claim time (`CommunityData.Resolve`, `Random.Shared`); each Overdrive level multiplies an entry's weight by 1 + `rarityLift[rarity]` × level, the top's prize rolls at the highest level, and a roll of `announceFrom` (legendary) or rarer is announced to the server (notice kind 5). `Validate` warns of goals that share their tiers or their loot. **Sizing:** a run's goal is fixed at first sight (`HSETNX community:<run> goal`, the goal as written × `community:scale`[id], `CommunityData.Nice`, two significant digits); when a week's run ends, the first server to see it settles it once (`HSETNX ... settled`) and moves the scale by `NextScale`: × (total/goal ÷ `adapt.target` 1.2)^0.5, held to 0.75-1.35 a run and 0.4-4 in all. A run first seen after it ended (from before this, or a long stop) is marked `settled unseen` and never moves the scale; specials are never scaled. `COMMUNITY_DATA` carries each goal's goal as written, its Overdrive levels and its loot with each entry's chance at a tier and at the highest level (both ten-thousandths). Unit tests: `CommunityDataTests`. The wiki's Community Goals page comes from the data (`tools/wiki_community.py`), loot odds included. **Finishing early** (2026-11-04): a running week's goal at its last Overdrive level (`CommunityData.Finished`) is finished by the first server to see it (`HSETNX ... finished`), unless under `early.minHours` (6) are left: it picks a bonus goal (`CommunityData.NextGoal`: a group not in this week, and where it can, nor in last week's (as kept) or next week's (as drawn, not kept yet), seeded by the week; else none) and pushes `<slot>,<goal>,<unix start>,<heat>` onto `community:week:<yyyyMMdd>:early`. `CommunityData.Runs` chains each slot's runs from it: the finished run ends at the bonus's start, the bonus run (`CommunityRun.Bonus`, key `<goal>@<yyyyMMddHHmmss>`) runs to the weekly reset, and its goal is the goal as written × its scale × its heat. Heat (`CommunityData.Heat`): the finished run's heat × `PaceStep`, its pace over a week (total/goal ÷ weeks taken, against `adapt.target`, ^`damping`) held to 1-`early.maxStep` (3), the product at most `early.maxHeat` (8), so quick finishes in a row compound until the reset. Settling counts every run by its pace over a week (`NextScale(..., weeks, cut)`, against its goal without heat), and a run finished early (`CommunityRun.Cut`) can grow by up to `early.maxStep` rather than `adapt.maxStep`. The ended run's top claim as any ended run's; each server announces the bonus runs it sees start (notice kind 4). No message change. One server at a time starts a run's bonus goal (`community:<run>:finishing`, a minute's lock); goals finished in the same pass each get their own, the goals already in Redis's list counting as used; `Runs` keeps each goal once a week (a second start of it is left out, its slot carrying on), and a finished run still running a minute later is tried again. Two goals that finished in the same pass once got the same bonus goal in the same second, and the duplicate key stopped every refresh (2026-11-05). **Rebalanced** (2026-11-09): on the VPS every goal was reaching its last Overdrive level (3× the goal) within hours to three days, the goals as written being 10-100× under a week's play (the week of 2026-11-02: 194,670 kills, 38,691 gods, 40,860 potions, 1,236 dungeons, 427 forges, 85 realms closed, from `weeklyStats:<week>` and `weeklyKills:<week>` by object type). The goals as written now match a week (oryx 250, gods 45,000, events 4,000, realms 75, dungeons 1,200, hard 600, elder 300, monsters 200,000, bosses 6,000, cubes 5,000, fame 30,000, potions 35,000, arena 1,200, forge 350, levels 3,000), minimums raised to match, `adapt.minScale` 0.25 and `early.maxHeat` 4. `community:scale` keeps beside each scale the goal it was measured against (`<id>:base`), and `CommunityGoals.Scales` ignores a scale without a matching one, so changing a goal in `community.json` starts its scale again at 1 (the old 3-4× scales would have multiplied the new goals). Four new goals (19 in the pool): `party` (dungeons cleared in a party, in the dungeons group), `whitebags` (white bag items, group `loot`), `questers` (quests claimed, group `quests`) and `logins` (daily rewards, group `logins`); `QuestTracker.Claim` now passes quest claims and daily rewards to `CommunityGoals.Count`, since the quest book counts those itself. No trade goal: two friends could trade one item back and forth. **Six more** (2026-11-09, 25 in the pool), on events already counted, with `filter.names` (exact world `IdName`s, or potion item ids; potions drunk from storage are named `Potion of <stat>`): `raids` (Lost Halls, Shatters, Void, both Draconis and Ivory Wyvern lairs, Shaitan, Ice Tomb, Puppet Master's Encore; group `raids`), and in group `themed` `seas` (pirate caves, Davy Jones, Ocean Trench, docks, grotto, reef, beach, with their Elder versions), `undead` (Undead Lair, Manor, Haunted Cemetery, Tomb of the Ancients), `wilds` (Forest Maze to Woodland Labyrinth, 15 forest and jungle dungeons) and `strange` (Mad Lab, Cursed Library, Theatre, Candyland, Sewers, Ruins, Ice Cave, Cultist Hideout, Parasite Chambers, Crawling Depths), and `battle_pots` (Attack, Dexterity and Speed potions, in the potions group). Their sizes are estimates from the week's totals (a share of 1,236 dungeons and 40,860 potions) until `adapt` corrects them. The wiki lists each named goal's dungeons (`wiki_community.py`). **Bonus goals eased** (2026-11-13): the goals after an early finish were too hard to complete, so `early.maxStep` is 2 (was 3: a quick finish at most doubles the bonus goal and the finished goal's next run) and `early.maxHeat` 2.5 (was 4). `CommunityData.Runs` reads each stored heat at today's limits (`Recap`: each run's step from the one before held to `maxStep`, the whole to `maxHeat`), and a server that first reads a running bonus goal fixed bigger than that gives lowers its `goal` to match (`CommunityGoals.Refresh`, logged "eased from"), never raising one: so the deploy that carries a lowering eases the bonus goals already running, and settling divides by the recapped heat. **Each goal by its own history** (2026-11-20): a bonus goal came up at +233% (Many Hands, `questers`) although its last run had fallen well short, because heat carried the pace of the goal it replaced (and of the ones before it that week) into its size. Heat is gone: `CommunityRun.Heat`, `EarlyStart.Heat`, `CommunityData.Heat`, `PaceStep`, `Recap` and `early.maxHeat`. A bonus run's goal is the goal as written × its own scale, as a week's; a finished run still raises its own goal's next scale by up to `early.maxStep`. `FinishEarly` pushes `<slot>,<goal>,<unix start>` (a fourth field from before is ignored), settling uses the run's goal as it is, and `NextScale` holds the step to 1 when the total fell short of the goal, so a short run (a bonus goal) that didn't reach its goal never makes it harder by its pace over a week. A running bonus goal fixed bigger than its own scale gives is eased to it (logged "eased from ... its own size") the first time a server reads it, so the deploy eases those running.

- **Elder dungeons: teleport, Potions of Max, the audit** (2026-11-06; `DoomedRealmsWorlds.xml`; `DoomedMonsters.cs` patched to match; the Elder bosses' `ElderLoot` in `BehaviorDb.PirateCave.cs`, `SpiderDen`, `Beachzone`, `ForbiddenJungle` and `DavyJones`; `source/Tests/ElderDungeonsTests.cs`): every Elder dungeon allows teleporting (Doomed Realms' `AllowTeleport = false` made eight of them `<DisableTeleport/>`; the Elder worlds built from betterSkillys maps now always allow it). Each Elder dungeon's boss can drop a Potion of Max: Pirate Cave Attack, Spider Den Defense, Beach Zone Speed, Jungle Dexterity and Davy Jones Wisdom are new at 5%; Doomed Realms' Elder Septavius (Wisdom, 100%), Elder Stheno (Speed, 100%) and Elder Limon (Dexterity, 80%) are 5%; the others stay as they were (Elder Tomb Life 1%, Elder Manor's Coffin Attack 1%, Elder Malphas Vitality and Defense 5%, Elder Thessal and the Coral Gift Mana 10%, the Elder Draconis balloons 6%). `ElderDungeonsTests` checks each boss's potion (0.5% to 10%) and the teleport, and lists every Elder monster's loot and the Elder portals, keys and worlds for reading over; a bot visit to all 13 found each loads. Left as the regular dungeons have them: no exit portal from the Spider Den, Snake Pit and Sprite World bosses (players go home with R), and the invisible Spawner (no behaviour) on the Abyss and Snake Pit maps.
- **Teleport in every dungeon** (2026-11-26; `Dungeons.xml`, `custom/DoomedRealmsWorlds.xml`; `ElderDungeonsTests.EveryDungeonAllowsTeleport`): no `<Dungeon/>` world has `<DisableTeleport/>` any more (it was on Fungal Cavern, Crystal Cavern, Cultist Hideout, Secluded Thicket, Oryx's Castle, Lair of Draconis, the Shatters, the Nest, the Gauntlet, the Underground Mine, ????? and Zombies). Only the Nexus, the Vault, the Daily Quest Room and the admin maps `testadmin1` and `oldnexus` refuse it; the test checks every other world.
- **Drink stat potions from loot bags** (2026-11-06; the Rust client's `options.rs` `Tab::Gameplay`, `Toggle::AutoDrink`, `autoDrinkPotions` in the settings file; `main.rs` `auto_drink`): Options has a Gameplay tab with this one switch, off by default. While it's on, the client sends a `UseItem` for each plain stat potion (a `<Potion/>` whose one `Activate` is an `IncrementStat` of 1 to 10 with no `storeAmount`, so not a Potion of Max or of Oryx) in the bag the player stands on, 250 ms apart, as a double-click would; the server stores a maxed stat's. Each slot and item is asked for once per bag, so one the server refuses (full storage, a trade) isn't asked for again until the player steps onto another bag. The Options tabs go on a row of their own under the title when they don't fit beside it at 11 points (the window 40 units taller). Client only.
- **Empowered fights see through invisibility; soul shots silence** (2026-11-15; `World.EmpoweredBosses`, `BossResurrection.InEmpoweredFight` (within `FightRange`, 40 tiles, of an Empowered boss still fighting), `IPlayer.IsVisibleToEnemy(ignoreInvisible)`, `EntityUtils.GetNearestEntity`'s `ignoreInvisible`, `PlayerWithinTransition`, `NoPlayerWithinTransition`, `DoomedRuntime`'s `gate` (`IsEntityPresent`, `IsEntityNotPresent`, `EntityLesserThan`), `Empowered.Tick`; `tools/build_resurrection.py` `SOUL_QUIET`, `Tests/EmpoweredPhaseTests.cs` `EverySoulShotSilences`): in an Empowered boss's fight the Invisible effect no longer hides a player from the checks that move the fight on (players near or gone, the Empowered layer's "someone to fight", which used to skip every phase while the group was cloaked), for the boss and every monster near it, in both behaviour engines; hidden admins, paused players and the newbie period still hide. Aiming is unchanged, so the cloak still dodges aimed shots. The four soul shots (projectiles 90-93) put Quiet on for 1 s; the two `Resurrection.xml` copies were patched to what the generator writes for them, since running it rewrites much more (it has drifted from the committed files). World server and client.
- **Empowered Malus softer, Empowered bosses doable** (2026-11-13; `core/resurrection/Empowered.cs` `Tuning`, `Tunings`, `TuningFor`, `EmpoweredPhases.cs` `Arena.BlastCap`, `LastBreathRings`, `EmpoweredSignatures.cs` `RitualSoulShare`, `source/Tests/EmpoweredPhaseTests.cs`): an Empowered boss's damage multiplier and haste come from a per-boss table, the default 1.3 / 1.45 damage and 1.25 / 1.45 haste (calm / enraged); Empowered Malus (`Elder LH Malus 2`) takes 1.15 / 1.25 and 1.1 / 1.25, since his Elder fight already cycles four cultists' patterns. His Cult Sigils' marks are 0.85x and 1.25x the soul bolt (were 1.0x and 1.5x); his Blood Moon Ritual's souls have 1.2% of his health each (was 2%), with four rings of 8 bolts during the chant (was six of 10) and one ring of 20 if it holds (was two of 24). For every Empowered boss a phase blast deals at most 350 before the boss's damage scale (`Arena.BlastDamage`), so none kills a full-health 670-health player outright; Last Breath's opening rings have 6, 10 and 14 marks of radius 1.2 at 3.5, 6.5 and 9.5 tiles (were 8, 14 and 20 of 1.4: solid walls), leaving over a tile between marks; the Soul Nova holds while a phase attack plays. World server only. Since 2026-11-18 each ritual soul left standing heals him `RitualHealShare` (1%, was 2.5%): a whole ritual's 7.5% every 17 seconds outhealed a player on their own.
- **Empowered boss phases** (2026-11-12; `core/resurrection/EmpoweredPhases.cs` (`SoulPhase`, `Arena`, the shared phases), `EmpoweredSignatures.cs` (the raid bosses' own), `Empowered.cs` `Phases`, `BossResurrection.RaiseAt`/`Find`, `commands/admin/Command.Empower.cs`, `tools/build_resurrection.py` `SIGNATURE_SHOTS`, `tools/wiki_data.py` `_signature_phases`, `tools/build_wiki.py`, `source/Tests/EmpoweredPhaseTests.cs`): an Empowered boss opens phases as its health falls, each announced over it ("Phase II: Soul Harvest", a blast wave, the boss's line, an info line to the world) with a 1.2 s shield. Every Empowered boss: Soul Harvest (80%: a 1.9-tile mark under each player, 1.4x the soul bolt and Slowed, six fast bolts out of it), Soul Storm (60%, the old storm made a phase), Death Spiral (30%: counter-turning pairs of soul shards, rings of bolts) and Last Breath (10%: a 3.2 s shield, three rings of marks landing outward, three rings of soul orbs; then orbs and shards every 6.5 s). The 15 bosses of the raid-like dungeons and the Trench (the Shatters' three, the Marble Colossus, Malus 2, the Void Entity, the Tomb's three, the four Draconis dragons, the Ivory Wyvern, Thessal) have two of their own at 70% and 40% (30 in all; the comment over each in `EmpoweredSignatures.cs` is what the wiki prints). Malus' Blood Moon Ritual summons three Wailing Souls (2% of his health each) while he is shielded 6.5 s: each one left heals him 2.5%, none left breaks his armour 5 s. One phase attack plays at a time (its `Busy` in real time, then 1.2 s), the lowest-threshold ready one first; each phase's clock runs at the boss's haste. Attacks are built from the Black Between's `Strike` helpers (ground marks that fill before they land, `Strike.Land`, `FireFrom` shots from any spot), their damage the boss's soul bolt (`soulDamage`) times a factor, through the boss's `DamageScale`. New shots on every Empowered form: 92 a heavy soul orb, 93 a fast soul shard; and 100-103 the signature shots (`SIGNATURE_SHOTS`, each boss's own projectile art at a share of the soul bolt's damage). Only those projectiles were added to both `Resurrection.xml` copies (a full `build_resurrection.py` run also adds each Elder dungeon's key to the Empowered loot and changes older items' aura ranges, which is left alone). `/empower <boss> [health %]` (admin) raises a boss's Empowered form where you stand, at that share of its health. World server and client (XML) deploy together; nothing in Redis.
- **Empowered boss health, Elder group scaling and dungeon quests** (2026-11-12; `core/resurrection/Empowered.cs` `EmpoweredHealth`, `Player.Leveling.cs` `FindQuest`, `BehaviorDb.OceanTrench.cs`, `Shatters.cs`, `LostHalls.cs`, `Cult.cs`, `Void.cs`, both `lostHallsObjects.xml`, `source/Tests/EmpoweredHealthTests.cs`): an Empowered boss multiplied its whole health by 2.5 each time `ScaleHP2` added a player's share, so groups faced millions (21 million for five on the Ivory Wyvern). Its health is now the Elder boss's plus a bonus that shrinks with its size (2.5 times up to 20k, 1.5 at 200k, 1.25 at 800k, log scale between), and what the behaviour adds or removes for players stands as it is; the defense bonus is 10 times (1 - defense / 100). The Elder versions of Thessal, the Shatters' three bosses, the Marble Colossus, Malus 2, Molek, Balaam and the cultists gain 15% per extra player (`ScaleHP2(elder ? 15 : x)`, was 20 or 35), the Elder Void Entity 10%. In a dungeon a quest monster scores the full 20 for its level, as Oryx does: bosses with no `<Level>` (62, among them the Lost Halls') scored 1 for a level 20 player, less a point per 100 tiles, so the arrow lost them in big dungeons. The Cultist Hideout's `<Quest/>` is on Malus and Malus 2 instead of the invisible Cult controller (Elder copies by `make_elder.py`, the Empowered one by hand in `Resurrection.xml`), so the arrow follows him and his death clears the dungeon. The wiki reads the curve from `Empowered.cs`. World server, client (XML) and website.
- **The Elder Cemetery** (2026-11-18; the four `BehaviorDb.HauntedCemetery*.cs` as one builder each `(db, elder)`, `tools/make_elder.py` `DUNGEONS`, `SCRIPTED_DUNGEONS`, `ELDER_QUESTS`, portals and key 0x7c0b-0x7c0f in both `CustomObjects.xml`, `DoomedRealmsWorlds.xml`, `tools/build_resurrection.py`, `EmpoweredSignatures.cs`, `Player.RelicPowers.cs`, `source/Tests/ElderDungeonsTests.cs`): the Haunted Cemetery's four worlds in Elder versions (maps generated, no braziers: open air). The regular Ghost of Skuld drops `Elder Haunted Cemetery Portal` at 50%; `Elder Cemetery Key` drops from the Elder three (1%, 1%, 2%) and costs 300 in the key shop. Elder-only phases: the Bride's `Waltz`/`Dance`/`Veil` below 30%, the Caretaker's `Burial` below 40%, Skuld's `requiem`/`requiem2` in place of `deadTask` at 10% (he dies naturally in it). Necromantic (25 bosses): Halo of the Ghost Bride (`Vow`: in its field a killing hit leaves 1 health and 1.5 s Invulnerable, 45 s cooldown per player), The Gravekeeper's Censer (`GraveFlames`: three flames, one every 0.4 s at the nearest enemy within 5 tiles, 300 past defense within 1.5 tiles), Pestilence of Skuld (`Contagion`: an enemy killed by its poison spreads a half-strength cloud, three times a throw). Client looks 39-42. World server, client and website deploy together.
- **The Void finished** (2026-11-25; `core/resurrection/VoidArena.cs`, `EmpoweredGround.cs`, `logic/behaviors/TossObject.cs` `rangeFor`, `Entity.SetSpawnPoint`, `BehaviorDb.Void.cs`, `Player.RelicPowers.cs` `JudgementTick` and `VowedDamage`, both `Equip` and `lostHallsObjects` copies, `tools/make_elder.py` `ELDER_HP_FIXED`, both `Resurrection.xml`, `resurrection.json`, `collection.json`, `Dungeons.xml`, `DoomedRealmsWorlds.xml`): the Void Entity has 300,000 health (was 400,000), the Elder one 500,000 (was 800,000) with `ScaleHP2(15)` (was 10). Its items drop at 0.6% (Elder 1.2%), The Hollow Sourcestone at 1.5%, the Elder Potion of Max Life at 5%. The Omnipotence Ring (0x0251, in the data but dropped by nothing) drops at 0.3% (Elder 0.6%, Empowered 1.2%) with `RelicPower` `Omnipotence`: Judgement (every 10 s with an enemy within 8 tiles: 450 past defense on the three nearest, Damaging and Berserk 3 s on its wearer) and Undying (once every 2 minutes a killing hit leaves 1 health, Invulnerable 2 s, then a third of their health and Judgement at once; checked after the Ghost Bride's vow). Raised, the Empowered Void Entity widens the Elder Void's platform from 16 to 23.5 tiles (the sea's bands pushed out to 31.6), with a black hole, marks, bursts, streams, lightning and a shockwave over 3.3 s; its spawn point becomes the platform's middle and its projections land 25.5 tiles out there (18.5 elsewhere). Both Voids have the void sky (`Background` 8) and `MinSightRadius` 28. World server and client deploy together.
- **The Elder Lost Halls, the Elder Cultist Hideout and the Elder Void** (2026-11-12; `BehaviorDb.LostHallsRooms.cs` `LostHallsRoomsBehaviours(db, elder)`, `BehaviorDb.LostHalls.cs` `LostHallsBehaviours`, `BehaviorDb.Cult.cs` `CultBehaviours`, `BehaviorDb.Void.cs` `VoidBehaviours`, `tools/make_elder.py` `DUNGEONS` (several behaviour files as `"a+b"`) and `SCRIPTED_DUNGEONS`, both `CustomObjects.xml`, `Player.UseItem.cs` `ChangeObjectTarget`, `tools/build_resurrection.py`, `Player.RelicPowers.cs`, `source/Tests/ElderDungeonsTests.cs`): three Elder dungeons of betterSkillys' own, built as the Elder Shatters is, from the regular maps (`Elder Lost Halls`, laid out anew each visit with the regular world's `<RandomLayout>` and the Elder controller as its goal, 93 braziers on the map; `Elder Cultist Hideout`, 56; `The Elder Void`, none: it has no walls) and the regular behaviours, each file now one builder for both versions; 101 Elder objects. The way in: the regular Marble Colossus, Malus (`LH Malus 2`) and Void Entity drop `Elder Lost Halls Portal` (0x7c07) at 50%, and `Elder Lost Halls Key` (0x7c08) drops from the Elder three (1%, 1%, 2%). The ways on: the Elder controller places `Elder LH Cult Portal` (0x7c09) one run in four and leaves `Elder LH Vial Effect` where the Elder Colossus fell; an incantation used in the Elder version of one of its `onlyInArea` worlds works on the Elder versions of its target and of what it becomes where both exist, so the same Vial of Pure Darkness (which the Elder Malus drops as the regular one does) turns the mark into `Elder LH Void Portal` (0x7c0a). Elder-only phases: the Colossus's `Reckoning` in place of the step into `C-3` (below 40% of his second life; 13 s at his spawn: four arms of Colossal Wheels turning 7 degrees a shot, four of Spikes the other way, rings of Bullets); Malus' `Pentagram` after `Fire` each time round his cycle (10 `LH Molek Flame`s tossed onto the star's points at 6 and 3 tiles, two five-armed spirals, 9 s); the Void Entity's `Singularity` below 10% in `Phase 4` (its projections a third time, two counter-turning spirals, its laser, two Greater Void Shades; its last state). Elder loot (`ElderLoot`): T14 weapon, T15 armour, T7 ability and ring, a Potion of Max (Defense, Attack, Life) at 5%, each boss's own items at twice their chance, and three rings at 1% (`ELDER_UTS`, the Lost Halls' rings at 1.4 times): Lodestone of the Halls (`MarbleStance`: 1.5 s without a step and Armored until one), Ring of the Blood Pact (`BloodPact`: below half health, 15% of each hit again past defense), The Hollow Sourcestone (`Entropy`: every 5 s Armor Broken for 2 s on the nearest enemy within 6 tiles). Necromantic (25 bosses): Seal of the Risen Colossus (`MarblePillars`: four ground marks 3 tiles out, 150 within 2.5 tiles of each, each second for 5 s), Skull of the Final Ritual (`Pentagram`: five bursts of 120 within 3 tiles 300 ms apart, then 400 past defense and Curse 3 s), Bow of the Event Horizon (`Singularity`: every 10th hit, six pulses of 120 past defense within 3 tiles, slowing). Only the new objects were taken from `build_resurrection.py` again (the Elder Shatters rings' sprite cells moved to 28-30). `Order` and `OrderOnce` no longer throw for an object without a behaviour (the Colossus's anchor). World server and client deploy together.
- **The Elder Shatters** (2026-11-11; `BehaviorDb.Shatters.cs` `ShattersBehaviours(db, elder)`, `BehaviorDb.Elder.cs` `ElderGrounds`, `tools/make_elder.py` `DUNGEONS` and `SCRIPTED_DUNGEONS`, the portal 0x7c05 and key 0x7c06 in both `CustomObjects.xml`, `tools/build_resurrection.py` `BOSSES`, `LOOT_FROM`, `UTS`, `ELDER_UTS`, `Player.RelicPowers.cs`, `source/Tests/ElderDungeonsTests.cs`): an Elder dungeon of betterSkillys' own, built like the others from the regular map (`The Elder Shatters`, `worlds/Doomed/The Elder Shatters.jm`, 489 by 281, Elder tiles, 75 braziers, none in lava, over the void or on a bridge) and the regular behaviours, now one builder for both versions. The Shatters runs on hidden objects that watch each other by name (switches, gates, bridge closers, timers, chest spawners), so in a scripted dungeon `make_elder.py` gives an Elder copy to every object the behaviours define (the gates they open and the helpers they only spawn included: 76 objects), and the grounds the behaviours change (`From`/`To`: the bridges, the lava) are the Elder ones with their brazier-lit copies (`ReplaceTile` takes several grounds). Elder-only phases (`elder ? x : null`: a state's null children are skipped): the Bridge Sentinel's `Judgement` below 45% (Armored, a slowing shuriken spiral and a counter-turning pair of heavy bolts, Blobombs thrown every 4 s, alternating with its Blobomb swarms); the Twilight Archmage tosses a Fire and an Ice Portal every 20 s while casting and, after `Active7` (where the regular one stands with nothing left to do), an 8 s `Eclipse` (two counter-turning spirals, rings of Balls of Hurt, Firebombs) before going round the generators again; the Forgotten King's root transition at 10% leads to `Remembered` instead of `Death` (out of hiding, fire and ice spirals, rings of piercing bolts, up to 3 Royal Guardians, dead at 4%), one state without children because that transition keeps firing. The regular King drops the Elder Shatters Portal at 50% (on the King, so the wiki reads it). Elder loot, on the three balloons (`ElderLoot`): T13 weapon / T14 armour / T6 ability and ring, Potion of Max Defense, Mana and Life at 5%, the Shatters' rings at twice their chance, the Elder Shatters Key at 1% (2% from the King's), and three rings of their own at 1% (`ELDER_UTS`: the Shatters' rings at 1.4 times, each with a `<RelicPower>`: Bulwark, Eclipse, King's Will). Necromantic: the three bosses leave remains (22 bosses now); raised, with its chest spawner long gone, a boss drops its balloon's loot itself (`lootFrom` in `resurrection.json`, `BossResurrection.Initialize`), and the king timer and the Sentinel's start know the Empowered forms. Their items: Snare of the Bridge Sentinel (trap, Blobomb), Twilight Cataclysm (spell, Fire and Ice), Shroud of the Forgotten King (cloak, Forgotten). Only the new objects of `Resurrection.xml`, `resurrection.json` and `Resurrection8x8.png` were taken from `build_resurrection.py`: a full run also rewrites the 19 older items (their bases' projectiles and aura ranges were changed by hand since) and adds each Elder dungeon's key to its Empowered boss's second roll. The wiki's loot reader follows a shared builder's chest spawners (`wiki_data.chest_spawners`, `N("x")`). The Shatters' three bosses and the Cursed Crown are `<Quest/>` in both versions (both copies of the Shatters' XML): the arrow and the boss's health at the top lead through the dungeon, the Crown keeps a quest monster in the world between the Archmage's death and the King's arrival, `World.BossDied` opens the Realm Portal where the King falls (his balloon no longer drops one) and counts the clear, which it never did for the Shatters. World server and client (sprites, XML) deploy together.
- **The Elder Ivory Wyvern** (2026-11-06; `BehaviorDb.Wyvern.cs` `WyvernBehaviours`, `BehaviorDb.Draconis.cs`, `tools/make_elder.py` `DUNGEONS`, the portal 0x7c03 and key 0x7c04 in both `CustomObjects.xml`): an Elder dungeon of betterSkillys' own (Doomed Realms never had one), built like the other Elder dungeons from the regular map (`The Elder Ivory Wyvern`, `worlds/Doomed/The Elder Ivory Wyvern.jm`, Elder tiles and braziers) and the regular behaviours, now one builder for both versions (`E`/`N`/`Cd`/`ElderLoot`, as the Lair of Draconis). The Elder Lair of Draconis's altar tosses the Elder portal instead of the regular one, and the regular Wyvern drops it at 50% (`DropPortalOnDeath` on the boss, so the wiki reads it). The Elder Wyvern's balloon adds `ElderLoot`: T13 weapon / T14 armour / T6 ability and ring, Potion of Max Life and Mana 5% each, the four Elder dragons' armours and bow 1.5% each, Elder Ivory Wyvern and Elder Draconis Keys 2%. The Elder Ivory Wyvern Key (reusing the regular key's and portal's sprites) also drops from the Elder Lair's balloons at 1% and is in the Elder community goal's loot; it isn't sold, as the Bazaar's Elder and Doomed key pavilion has a stall for each of its 20 keys. `make_elder.py` now finds objects whatever their case, as the server does (the map's `lod Ivory Wyvern` is the XML's `LOD Ivory Wyvern`), and rebalances the copies from them; the wiki's `wiki_data.Data.name` does too, reads `TossObject(elder ? "a" : "b")`, and hides `Ivory Loot` with the other loot balloons. World server and client (sprites, XML) deploy together.

- **Boss resurrection and the Empowered bosses** (2026-11-07; `tools/build_resurrection.py`, `core/resurrection/` (`BossResurrection`, `BossRemains`, `Empowered`), `Player.RelicPowers.cs`, `BehaviorDb.Resurrection.cs`, the Rust client's `particles.rs` `Souls` and `view.rs` `<Corpse/>`): every Elder dungeon boss (19, the Tomb's three and Draconis' four included) leaves its remains for 75 s, circled by souls that call out by name whoever near holds a Necromantic Relic (Ethereal, 5% per player past 2% of the damage, raised from 3% on 2026-11-10, `Loot.ExtraLootTables`). The relic (`ActivateEffects.Resurrect`) used within 3 tiles starts a 3 s ritual and the boss rises as `Empowered <id>`: its Elder behaviour and loot (`BossResurrection.Initialize` copies the definition), run 25% faster (`Entity.BehaviourTime`, 45% enraged below 30%), 2.5 times the health (reapplied whenever its behaviour sets it), +10 defense, shots 30% harder (`Enemy.DamageScale`, now also in `DoomedRuntime.Fire`), soul novas, Wailing Souls and a soul storm on top (`Empowered.Tick`), a loot boost of +1 (`Enemy.LootBoost`) and its own loot from `resurrection.json`. Each has an untiered item built from its slot's top tier at 0.9-1.5 times its strength, with a `<RelicPower>` the server carries out (`Player.RelicPowers.cs`: weapon hits, ability use, armour when shot, the ring on its own). Generated: `Resurrection.xml` (both copies), `resources/data/resurrection.json`, `Resurrection8x8.png`/`16x16.png`, the two ritual sounds (`--sounds`, ffmpeg), type codes 0x8C00-0x8CFF in `tools/resurrection/types.json`. The wiki reads `resurrection.json` (`wiki_data.Data.resurrection`).
- **The Warcaller's loot reel** (2026-11-09; `CommunityData.Reel`, `CommunityGoals.Claim` and `Reels`, `CommunityRollInfo` at the end of `CommunityNotice`; the Rust client's `community.rs` `Reels` / `draw_reels`, `bsk-proto` `CommunityRoll`): a claim paid sends each loot roll it made (item, count, rarity) with a reel of 40 lines of the goal's loot at that roll's odds, the rarer a little more often, stopping on the prize at line 34. The client plays them in turn over the window as the death spin's reel (4.2 s for the first, 2.2 s each after when there are more than two, 1.1 s rest between), lining up what's landed below; Stop / a click / Space lands the one turning, Skip all / Escape lands them all. So the chat doesn't give the rolls away, the client holds the server's own chat lines (no stars, no recipient: "Your N rewards went…", "struck it lucky") from sending a claim until its answer, and with rolls until the last lands or the window shuts (`Game::claim_hold`, `claim_chat`, `Community::reeling`; with no answer in 5 s they go anyway); the window's foot line waits for the last roll too. The rolls trail the notice, so older clients read the notice as before and pay is unchanged: the reel only shows what the server already paid.
- **Boss resurrection and the Empowered bosses** (2026-11-07; `tools/build_resurrection.py`, `core/resurrection/` (`BossResurrection`, `BossRemains`, `Empowered`), `Player.RelicPowers.cs`, `BehaviorDb.Resurrection.cs`, the Rust client's `particles.rs` `Souls` and `view.rs` `<Corpse/>`): every Elder dungeon boss (19, the Tomb's three and Draconis' four included) leaves its remains for 75 s, circled by souls that call out by name whoever near holds a Necromantic Relic (Ethereal, 3% per player past 2% of the damage, `Loot.ExtraLootTables`). The relic (`ActivateEffects.Resurrect`) used within 3 tiles starts a 3 s ritual and the boss rises as `Empowered <id>`: its Elder behaviour and loot (`BossResurrection.Initialize` copies the definition), run 25% faster (`Entity.BehaviourTime`, 45% enraged below 30%), 2.5 times the health (reapplied whenever its behaviour sets it), +10 defense, shots 30% harder (`Enemy.DamageScale`, now also in `DoomedRuntime.Fire`), soul novas, Wailing Souls and a soul storm on top (`Empowered.Tick`), a loot boost of +1 (`Enemy.LootBoost`) and its own loot from `resurrection.json`. Each has an untiered item built from its slot's top tier at 0.9-1.5 times its strength, with a `<RelicPower>` the server carries out (`Player.RelicPowers.cs`: weapon hits, ability use, armour when shot, the ring on its own). Generated: `Resurrection.xml` (both copies), `resources/data/resurrection.json`, `Resurrection8x8.png`/`16x16.png`, the two ritual sounds (`--sounds`, ffmpeg), type codes 0x8C00-0x8CFF in `tools/resurrection/types.json`. The wiki reads `resurrection.json` (`wiki_data.Data.resurrection`).
- **The Black Between, the Mysterious One's dungeon** (2026-11-08; testing, admin only: `/dungeon The Black Between`; `tools/build_black_between.py`, `tools/black_between/` (`bosses.py`, `small.py`, `types.json`), `BehaviorDb.BlackBetween.cs`, `logic/behaviors/BlackBetween.cs`, `ShowEffect.GroundMark`, the Rust client's `particles.rs` `GroundMark` / `draw_marks` and `view.rs`): the Mysterious Voice of Realm 2 in person, three trials on a platform floating in the void, meant to be harder than Oryx 5 for players in full Enthroned gear (the owner's plan in `..Context-Txts/11082026/mystery.txt`). The script draws the art (the three bosses at 32x32: Vesper, the Dusk Star, a dark-winged sorceress; Aurel, the Dawn Blade, a winged knight whose sword flies; their father, hooded in a starfield robe with a wing of each; their forms, spectres, minions, shots, floor, walls of light and the Rift) onto five sheets, writes `BlackBetweenGrounds.xml` / `BlackBetweenObjects.xml` (server and client) and the map (48x72: the Constellation Approach, a causeway over Realm 2's own void, `R2 Abyss`, held by Starbound Sentinels; the Observatory, a platform 17 tiles in radius with a diamond and a cross inlaid where the walls will rise, the Rift on its north rim). Types 0x8D00-0x8DFF. The world is in `Dungeons.xml`; `/dungeon`'s usage lists it under "Being tested" (`DungeonCommand.Testing`). The fight: the herald (`Mysterious One Herald`, the father's look, invulnerable) walks out of the Rift when someone reaches the middle and sets the trials (taunts, as the Ghost of Skuld's entrance), then watches. The invisible `Observatory Heart` at the centre runs the arena: the bosses `Order` it into each phase and it spawns them at the centre, raises the walls (`PlaceObject`, gone with the state), turns the floor (`PaintFloor`, `LavaRing`, `ConstellationPath`) and sends the starfall (`Starfall`), so all of it is centred and undone when its state ends. Trial I, Vesper (240,000, 80 def): volleys and rings; at 75% and 50% the Fourfold Veil (14 s, then 16 s faster: she and three Veil Copies at the diamond's points, `Veil of Dusk` burning floor outside the diamond, `Veil Wall`s along the cross, starshards into the quadrants, each marked by a red circle on the floor that fills in 1.5 s, 380 damage and Quiet; the copies also fire down the walls); the Starfall Waltz (blinks, dusk mines that burst), the Gravity Well (24 `Gravity Point`s round the edge firing rings inward) and Nightfall (Darkness, Dusk Shades). An interlude of starfall while Aurel comes down. Trial II, Aurel (280,000, 100 def; AltTextures 1, the Solar Cyclone, and 2, the Gauntlet Form): crescents and sunbursts; at 70% the Solar Cyclone (`CycloneDash`: three dashes rim to rim through players, each marked in gold along its line first, a spiral of sunsparks, contact damage); the Zenith Leap (`LeapStrike`); at 40% the Sundering (the `Sword of the Dawn`, 60,000 health, planted in the middle, `Aurel's Reflection` thrown to the other half, then a `Dawnlight Wall` north and south of the sword and across the causeway's mouth; the sword's own square stays open since a wall there would stop the shots at it (in the client an object that blocks walking blocks shots too), and its light slows anyone squeezing past; a Dawn Templar from the sword into each half every 6 s; breaking the sword stuns and armour-breaks him for 5 s, else it ends after 30 s); High Noon below 15%. Vesper and Aurel move to their places before their walls rise, which would stand in their way. Trial III, the Mysterious One (480,000, 110 def, immune as Oryx 3 to 5): Twin Heritage (Vesper's kit and starshards, Aurel's kit and a `Spectral Aurel` Cyclone, in turn; Eclipse Orbs); at 70% the Platform Breaks (15 s, invulnerable: `Black Between` burning floor from the rim in to 12.5 tiles for the rest of the fight, meteors); the Eclipse (the veil's floor, dawnlight walls, starshards from four `Spectral Vesper`s); at 40% the Black Between (22 s: the whole platform burning void but for the `Constellation Path`, lit a few tiles ahead of its head and going out behind it); the children's spectres in turn; at 10% the Supernova (a 9-tile circle round him fills over 5 s, 1,600 damage). Every boss's health scales by players (`BossStats`, 0.35 a player). No loot yet (the owner's call), and no way in for players yet: no changelog line or wiki page until there is. The new `ShowEffect` 40 (`GroundMark`: centre pos1, radius pos2.x, `Duration` ms) is drawn by clients from 2.4.7 on the ground under everything, even with particles off; older clients see only the throws and blasts.
- **The Black Between, the owner's first round of changes** (2026-11-08, `..Context-Txts/11082026/mystery-updates1.txt`):
  - **Look:** the void is empty sky now (no ground at all, not `R2 Abyss`): the world's `<Background>8</Background>` makes the Rust client draw its starry void sky (new `voidsky.rs`, `SKY_VOID`: deep indigo to black, violet and gold nebulae, twinkling stars, now and then a falling one) over the whole window, past the map's edges, and hang rock under the platform's and the causeway's edges as under the Nexus islands (`islands.rs` takes a `Style`: `SUNSET` for the Nexus, `VOID` with the `BB Underside Rock` and `BB Underside Rim` grounds, never on the map, and a black haze). The rim is dressed stone with a gold band, with twelve `Dusk Pylon`s and `Dawn Pylon`s round it; the inlaid lines are gone. The Starbound Sentinels are scenery now (GameObjects drifting, as Oryx 5's clouds; their stars do no damage, nothing hits them). No Nexus Portal at the spawn: the only way out is the one the Mysterious One drops.
  - **Arena:** the causeway burns (`Black Between`, `PaintFloor` on the Heart's `Fight` state) from the first trial until the Mysterious One falls. Bosses aim at anyone on the platform (`Sight`, 36). Every boss's first survival phase silences everyone and puts pets in stasis, its last sickens them too (`Survival`: `ConditionAura`s and the new `PetAura`; `PetShoot`, `PetHeal`, `PetNova` and `PetStrike` do nothing while their pet is in stasis): Vesper's Veils, Aurel's first Cyclone and his Sword Lanes, the father's Break, Black Between and Supernova.
  - **The herald** walks back onto the Rift and stands on it once Vesper comes.
  - **Vesper:** as the Veil rises anyone outside the diamond or on its cross is moved to the middle of their quadrant (`GatherIntoQuadrants`); her copies no longer fire down the walls; her starshards' marks and blasts are violet; her aimed bolts weave (`Amplitude` 1, `Frequency` 1.5, as the Void Entity's) and her rings bow as they spread (1.2, 0.5); the Waltz throws three more dusk mines about the arena each blink.
  - **Aurel:** divine lightning all through his fight (`Starfall` with `lightning`: gold marks all over the arena and on players, a bolt from him, `ShowEffect` Lightning, as each fills); the Zenith Leap in his first phase; from 70% the Sunwheel (four spiralling arms of crescents) in turn with his kit. His 40% phase is new: the Sword Lanes (`SwordLanes`): he stands in the middle, immune and empty-handed, while his sword (`Dawn Sword`, a new 16x16 shot) flies across the arena along every second column, up and down in turn, then every second row, west and east in turn, each lane marked in gold first; then again on the other half of the lanes. The planted sword, his reflection, the Dawn Templars and the wall of dawnlight through the middle are gone. The swords are fired from the platform's edge, not beyond it: clients end a shot over a square with no ground.
  - **The Mysterious One:** his violet eye's volleys weave and its rings bow, and he throws dusk mines; his gold eye calls the lightning; in his children's turn his son's sword flies its lanes over what's left of the platform. The Black Between puts everyone on the path's start, and he fires (weaving volleys, Eclipse Orbs, lightning at the players) while they follow it. His Supernova is his rift opening round him: the ground mark's style 1 (`pos2.y`), drawn by `particles.rs` `draw_rift` (the void's black spreading out, violet and gold arms turning faster as it grows, stars caught in them, its edge in gold and violet).
- **The Black Between, the owner's second round of changes** (2026-11-08, the bottom of `mystery-updates1.txt`):
  - **Look:** the rim is flecked stone with no band (the band read as broken blocks where the round edge steps from square to square), the band under it has no gold line, the causeway is plain floor to its edges and across its mouth (the rim stood across the path there).
  - **Arena:** no walls on the cross in the Veil or the Eclipse any more (the `Veil Wall` and `Dawnlight Wall` objects stay in the XML, unused); the starshards fall anywhere in the diamond, and only those outside it are moved in as it rises. The Black Between darkens the whole platform, rim and all, even when the platform's edge hasn't burnt yet. Twice the starfall after Vesper falls.
  - **Vesper:** no Dusk Shades (removed); from her last Veil on, two rings at once for the rest of her fight, one turning clockwise and one the other way.
  - **Aurel:** twice the lightning (four marks at a time, and on players twice as often), and it paralyses for 0.6 s; his sunbursts blind for 1 s. His Solar Cyclone is two tornadoes: `Aurel's Twin Cyclone` dashes the same line turned a quarter round the centre, moved and fired by his `CycloneDash` (`twin`); every dash is now the whole chord through its target, rim to rim, centred on the Observatory Heart (`centreOn`). He flies to each dash's start rather than jumping there, and the Zenith Leap glides onto its mark over 0.2 s (`Strike.Glide`): a jump of many tiles in one tick left clients drawing him with his normal sprite during the Cyclone, or blown up after the leap.
  - **The Mysterious One:** his spectral Cyclone makes three dashes across the whole arena; he opens small rifts about the arena, two at a time, that burst as they open (a `Starfall` with the rift mark, darkening); no tornado crosses the Black Between (any spectral Cyclone still about is sent away as it starts); his Supernova waits until he's back in the middle. He doesn't die: at 5% he fades (invulnerable, two last lines, his rift opening under him, shrinking away) and only then is gone, his portal and the announcement with him.
  - **Immunities:** Vesper and Aurel are immune as the father is (and as Oryx 3 to 5): no stun, paralysis, petrification, slow, daze or stasis.
- **The Black Between, the owner's third round** (2026-11-08): no Realm Portal after Vesper or Aurel (or the Mysterious One, who leaves his own): `World.BossDied` opened one whenever the last quest monster died, and Vesper is the only one while she lives; in the Black Between only the Mysterious One's going clears the dungeon and no portal is added. The rock under the platform starts right at the ground on a flat map (`islands.rs`: the slab offset is for stacked floors, whose slab sides are drawn; without them it left a gap). The father's crumbling meteors are violet and gold in turn, each trailing the other (`Starfall` `twoTone`), not red. The Sentinels only drift (no shots).
- **The Black Between, the owner's fourth round** (2026-11-09): as Vesper gathers for her Veil (and the father for his Eclipse) everyone is moved into the diamond (`GatherIntoQuadrants`), a few seconds before the floor outside it burns. Aurel's Zenith Leap aims where its target is heading (the last tick's movement, carried on for the mark's fill), not where they stand. The Mysterious One has 420,000 health (was 480,000). His black hole is part of his attacks: every 15 s from 40% (12 s below 10%) his rift opens round him, 6.5 tiles across in 3.5 s, while he keeps shooting, and his 10% Supernova comes with his volleys, rings and starshards. His portal (still a Nexus Portal, the way out) reads "Part II: Coming Soon".
- **The Black Between: Vesper's copies** (2026-11-09): in the Veil her copies fire every 2.5 s (was 1.6 s), their bolts 35 damage but armour-piercing (was 180). Her rings' orbs darken and slow for 1.5 s (the slow as her Gravity Well's). The Rust client now draws Darkness (`view.rs`, with `death::vignette`): the world goes dark but for a little light round you, under the names and bars; before, it showed only the condition's icon.
- **The Black Between, updates 3** (2026-11-10): Aurel redrawn in his sister's manner (`bosses.py` `aurel`, `greatsword`: wings, swept golden hair, a long ivory coat flaring like her gown, a broad greatsword in his hand, swung down when he strikes; the gauntlet form empty-handed). His kit adds a weaving fan of sunsparks (projectile 6) and a bowing, armour-breaking ring of crescents (7); his leap breaks armour (was daze) and has an echo: `Aurel's Echo` (his look and name, not invulnerable) leaps onto another player, or across the arena from a player alone, while he takes the other mark, which at random (`LeapStrike` `echo`), then strikes once and is gone. When the Mysterious One fades, the Rift on the north rim becomes `Rift of the Between: Part II`, a locked portal ("Part II: Coming Soon"; entering says Part II is coming soon), in place of the Nexus Portal; players leave by the Nexus key. `ReturnToSpawn` no longer steps past the spawn point (a step longer than what was left overshot it, and a boss with a small radius shuffled there: the Mysterious One in the middle).
- **The Black Between: the way in, his loot** (2026-11-10, updates 4): when Oryx the Ascended God falls in his Elysium, half the time (a quarter until 2026-12-02; every time while an event has `"mysteriousOne": true`: `ServerEvent.mysteriousOne`, the event "The Voice in the Void" in `wServer.json`, 10 November to 1 December) the Mysterious One's Rift opens 6 tiles north of where Oryx began, 3.5 s later (`OpenTheBetween`, on Oryx in `BehaviorDb.Elysium.cs`; never in an Arena game): `Rift of the Between (Open)`, a portal into the Black Between, open until the Elysium closes, and the `Mysterious One Visitant` steps out of it onto ground he turns to the void (`Void Scar`, harmless), speaks and watches. The Mysterious One's loot: life and mana potions only, about as many as Oryx 5's potions, the eight Max potions at 2.5% each (half the Elder bosses'), and `Unstable Essence` (white bag) at 11.25%, nine tenths of an Ascended shard's chance, for the Cosmic Anvil to come. The imprints' border (the Rust client's `hud::draw_imprint_marks`): the colours at the slot's edge and a gold line inside, no outer gold (3 pixels at scale 1, was 4).
- **Corruption and the Cosmic Anvil** (2026-11-10, updates 4): when the Mysterious One fades, the `Cosmic Anvil` (class `CosmicAnvil`) stands as a map object three squares south of the middle (`PlaceOnDeath`, so `DoomedEconomy.NearObject` finds it). The Rust client opens the Divine Workbench there as the Cosmic Anvil (`forge/corrupt.rs`: its one tab, Corrupt), and `CORRUPT` (160) / `CORRUPT_RESULT` (161) (`CorruptHandler.cs`; numbered from 160, clear of Meapy's next ids) spend one `Unstable Essence` from the inventory on a piece of Enthroned gear in the inventory: each of its four values (`ItemData.Corruption`: damage, range, rate of fire, stats) moves by -3 to +2, kept between -6 and +6 (`Shared/resources/Corruption.cs`). On a weapon damage and range change by that many percent and rate of fire by twice as many (`ImprintShot.Of`, after the imprints; the client's `imprint::Shot::corrupted` matches); any worn gear's stats rise or fall by its stats value (`Player.ImprintStats`). An Enthroned Staff is reversed a tenth of the time each corruption (`ItemData.Unique` 1): its shots start at the far end of their flight and fly back to where they were fired (`combat.rs`; the server takes a shot's start as sent). Corrupted gear's edge is purple (`hud::draw_item_marks`, `CORRUPTED`), its tooltip has a Corruption section (`corruption_lines`). The window's new lines are in every language table. Not shown on the vault's or market's lists, whose messages don't carry the data.
- **The Black Between: the family's gear** (2026-11-10, updates 4): six abilities the Mysterious One drops in white bags at 1% each (past 3% of his damage), each with a `<RelicPower>` worked in `Player.BetweenPowers.cs`: the Quiver of the Solar Cyclone (`SolarCyclone`: its Cyclone Arrow, on hitting an enemy, does 2,000 within 3 tiles and fires the quiver's second projectile, eight 300 sunsparks, `ServerPlayerShoot`), the Trinity Trap (`TrinityTrap`: at the target, 0.3 s later lightning 300 and Paralyzed 2 s, at 0.9 s 300 and Slowed 4 s, at 1.5 s 200 and a 450 bleed over 3 s), the Helm of the Dawn Blade (`DawnHelm`: three 1,200 swords, each hit heals 8% of its damage), the Prism of the Dusk Veil (`DuskVeil`: its decoy, from `Decoy.Tick`, fires three 320 dusk bolts at the nearest enemy within 11 tiles once a second), the Cloak of the Planar Rift (`PlanarRift`: Invisible and Teleport 13; where its wearer lands, 400 within 3 tiles, five 250 armour-piercing sunsparks and Armored 2 s) and the Vial of Cascading Dusk (`CascadeDusk`: 400 and a 3,000 bleed over 6 s (doubled in 2.6.1, when it also got its own looks, `ShowEffect` 41 looks 43-45), then four splashes 3.5 tiles out at half, then four 7 tiles out at a quarter). The items come from `tools/build_black_between.py` (`ITEM_SPECS`; `TOOLTIPS` gives the Vial and the Trinity Trap, which shoot nothing, their numbers as `ExtraTooltipData`). The wiki lists the Black Between from its card (`build_wiki.py`: no portal drops, so it says how it opens) and the Imprints guide has a Corruption section.
- **The Black Between: fixes after the gear** (2026-11-11, the owner's notes): every boss 20% tougher (288,000 / 336,000 / 504,000); Vesper's volleys silence, her copies' bolts 50, and from her last Veil the Gravity Well and her dusk mines never stop; Aurel's survival phases have twice the lightning, he fights from the middle during the Sword Lanes, his Noon has the Sunwheel, and his Cyclone ends with its last dash (`CycloneDoneTransition`; the old timer cut it short, sending his twin away mid-dash); pets are in stasis all through the Mysterious One's trial. A world can give players a larger least sight radius (`<MinSightRadius>`, 35 in the Black Between). The dungeon's music and the family's hit and death sounds come from `tools/black_between/sound.py` (numpy, lameenc). The anvil and the essence no longer explain corruption.
- **The Black Between: final touch-ups 1** (2026-11-11): Aurel armored in High Noon; corruption moves each value 1 to 3 at even odds, 60% up from below 0; the six abilities and the essence redrawn, the Cyclone Arrow a spinning whirl that sparks as it flies and bursts where it lands (`Player.BetweenShot`); trap and vial thrown, their stages and splashes ground marks; the helm gives Berserk and Speedy and shows its 6% heal; every Prism decoy casts and travels 9 tiles at most; the cloak's ten sparks come from where it lands; descriptions keep numbers and units together. Ground marks are drawn on the floor they came at (stacked floors).
- **The Black Between: the realm's heal** (2026-11-11): before each sickening survival phase the Mysterious One (or his herald) says "A heal, from your realm.", and everyone on the platform is made invincible and healed to full (`RealmHeal`); Aurel's lightning no longer aims under the players.
- **The Black Between: the path keeps clear of him** (2026-11-11): the Constellation Path's walk stays at least 5 tiles from the middle, where the Mysterious One stands, and never doubles back.
- **The Black Between: shots pierce** (2026-11-11): every enemy shot there (the three bosses, Vesper's copies, Aurel's echo and twin cyclone, the spectres, Dusk Mines and Gravity Points) is `<MultiHit/>`, the generator's `foe()` in `tools/build_black_between.py`, so it goes on through whoever it hits and a couple of players in front can't take the hits for the group. The Rust client already flies a MultiHit monster shot past another player and the server keeps each player's copy of it live, so it's data only; the client bundles the XML, so it needs the new client. The wiki's dungeon card says so (`DUNGEON_FIGHT_NOTES` in `tools/build_wiki.py`).
- **The Black Between: the bridge falls into the void** (2026-11-11): from the first trial until the Mysterious One falls the causeway is `Empty` ground (no ground, the void) rather than the burning `Black Between` ground, all but the pad at its south end (`CausewayPad` in `BehaviorDb.BlackBetween.cs`: from the row before the Spawn region, `SPAWN_ROWS` in the generator, to the end), so whoever arrives late (a `/help`, the Rift) lands safe on the pad but can't cross. `ClearTheCauseway` moves anyone between the platform and the pad onto the platform first. For a square to lose its ground in clients: the server sends 0xFF for a square the player was sent ground for (`Player.AddSightTile`, which never sent 0xFF before), and the Rust client's `World::set_tile` makes a 0xFF square unknown again (the sky shows, it can't be walked on).
- **The Black Between: two Unstable Essence for finishing** (2026-11-11): the Mysterious One's 1% threshold drops two Unstable Essence to everyone in it, then a third at 11.25% as before (`BehaviorDb.BlackBetween.cs`).
- **Boss health scales back down** (2026-11-11; `BossStats.cs`): a counted player leaving the world takes their share of a boss's added health off again, the boss keeping the same fraction of its health; walking out of range changes nothing.
- **Placed objects show** (2026-11-08; `PlaceObject.cs`): it set a square's object without an object id and never told the players round it to look again, so clients were never sent it: Oryx 5's Holy Gates and Oryx 3's gate stood in the way unseen. Each placed object now gets an id (`World.GetNextEntityId`) and players' squares are refreshed (`UpdateTiles`), as `RemoveObject` does; removal already sent the drop by id.
- **/realm goes to Realm 2** (2026-11-12; `UnrankedCommands.RealmCommand`, `Command.Realm2.EnterNexusRealm2`): `/realm` does what `/realm2` does outside a Realm 2, taking the player into the Nexus's Realm 2 (or saying it's still being built or full), instead of the busiest realm. `/godlands` does the same since 2.7.7, when Realm 1's portal went.
- **Realm news for the whole server** (2026-11-12; `RealmManager.CountingEvents`, `RealmWorld.CloseRealm`, `ChatManager.Realm`): every counted realm event (Realm 2's too) tells everyone on the world server outside that realm "<event> killed in realm <name>." (those inside already get the "[n/m]" line), and a realm closing (by its events, `/closerealm` or adopting a closed snapshot) tells everyone "Realm <name> closed.", as Realm lines in the chat. Each world server tells its own players, so during a hand-over nobody hears one twice; the admin-only Testing server tells only its own.
- **Other players' shots: a slider, and a tidier Visuals tab** (2026-11-12; Rust client `options.rs`
  `draw_visuals_tab`, `Settings::others_shots`, `particles.rs` `Particles::others`/`muting` and
  `Particle::dim`, `particles/relic.rs` `Decal::dim`/`Aura::muting`, `view.rs` `Show::others_shots`,
  `game.rs`; `bsk-world` `Impact::others`; `ShowEffect.SourceId` in `ShowEffect.cs` and
  `Player.RelicPowers.cs`): Options, Visuals is in three headed parts (World: Pets' shots,
  particles, shadows, health bars, damage numbers, crosshair; Other players: players, shots and
  spells, pets, pings, pets' effects, damage numbers, which moved from Gameplay; Chat: size,
  background, speech balloons). The "Other players' shots and spells" and "Other players' pets'
  shots" switches became one slider (`otherShotsOpacity`, 0 to 1 in steps of 5%; an old
  `allyShots=0` reads as 0, `petShots` is dropped): other players' projectiles (their pets' too),
  hit sparks, trails, spells and Necromantic powers are drawn that opaque, and hidden at 0. The
  Necromantic powers' `ShowEffect`s now carry the player whose power it is (`SourceId`, an int
  after `ObjectType`, written only when set; older clients leave it unread), so one shown on a
  monster fades with that player's shots; other effects still go by their target being another
  player, as before.
- **Behaviours checked against the original server's** (2026-11-13; `BehaviorDb.Midland.cs`,
  `Lowland.cs`, `UndeadLair.cs`, `SnakePit.cs`, `OceanTrench.cs`, `DavyJones.cs`): the official
  release 7.0 server data (about 2013; `data/reference/release-7.0` on the
  `docs/mpgh-behavior-reference` branch of dginovker/Open-RotMG-Server: XML `<Behavior>`s and
  `<State>`s, and `behavior.cc` for what they mean) was compared with ours, Shoot by Shoot. Its
  defaults differ from ours: an unset `cooldown` is 1 s (ours 0, which `Cooldown.Normalize` also
  makes 1 s), an unset `angle` is 9° (ours 360/count), and `type="auto"` fires at `defaultAngle`
  with the spread starting there (`angle - inc * (n / 2)`), where ours centres the spread on
  `fixedAngle`. Of the 736 monsters with behaviours there, 191 shoot as ours do; 271 differ, most
  of them bosses we run a later official rework of (the Tomb, Oryx 3, the Abyss, Mad Lab, Stheno)
  or our own changes, which were kept (Oryx 1, 2 and the castle were then taken: next entry). The 42 monsters with attacks there and no behaviour here are
  never spawned. Taken, where ours was a transcription slip and the projectiles are the same:
  Warrior Wasp `predictive: 200` (a chance, so every shot led the player) to 0.2; Weretiger 3 shots
  9° apart (was 1); Desert Werewolf enraged fires projectile 1 (Red Fire 20, never used) every 0.6 s
  at 0.5 predictive; Werelion's ring is projectile 1 (Black Missile 35, never used) at fixed 20° and
  42° (was `defaultAngle`, so it aimed at the player); Drake Baby's `cry_for_mama` shoots (one shot
  every 0.7 s for 0.8 s, then three 40° apart once); Giant Crab's beams `predictive: 1`; Lair
  Vampire and Lair Vampire King bite with projectile 1 (Green Bolt 100/120, never used) within 3
  tiles and aim their star ahead (range 9). Taken where ours did nothing: the Snakepit Dart
  Throwers, ordered to "Protect the Guard" by the Guard Spawner, now fire two Snakepit Darts
  (bleeding) east and west every 3 s ±1.5 s while the Guard lives (the Guard Spawner now orders
  them half a second after raising the Guard: ordered in the same tick, their "no Guard"
  transition saw none yet and sent them back to Idle at once); the wounded Thessal's "Fail"
  (12 s with no right answer) goes through "Rage", 6 s of the original's super attack (two 15-shot
  rings of Yellow Walls and Thunder Swirls, four 4-shot Super Trident crosses, a Coral Bomb Big at
  the nearest player every 1.6 s and four more on the diagonals every second), before she leaves;
  her question's transitions moved into a "Question" state so they end with it. The Ghost of Roger
  (it stood still firing a 3-shot burst) follows players, fires its bursts of three Roger Blasts at
  rising prediction, and below 40% calls up to two Violent Spirits and charges, with 5-shot Skull
  Bolt spreads (projectile 1, never used); it keeps our Lost Soul spawning (3, every 5 s), as ours
  shoot and the original's didn't. Elder versions follow (`E()`). The test bot's `--shots` logs
  every enemy volley (client-rs/AGENTS.md). Tested on an isolated stack (slot 130: Windows had
  reserved 1973-2172, every lower slot's world port) with `bsk-bot --shots`, each monster
  `/spawn`ed in a vault, the bosses with raised health and `--fight`: every attack above showed with
  its projectile, count and spread; the Werelion's ring (only while nobody is within 10 tiles)
  wasn't seen, the bot standing beside it.
- **Oryx 1, Oryx 2 and Oryx's Castle as the original server ran them** (2026-11-13;
  `BehaviorDb.OryxChamber.cs` (new: Oryx 1 and his helpers), `BehaviorDb.Oryx.cs` (Oryx 2 and the
  Wine Cellar), `BehaviorDb.OryxCastle.cs`, `BehaviorDb.OryxDoomed.cs`): from the same release 7.0
  data (`oryxChamber.xml`, `oryxWineCellar.xml`, `oryxCastle.xml`, and `testingObjects.xml` for
  Oryx 2 and the Henchman). NR-CORE (cp-nilly/NR-CORE) was looked at too, but its repository ships
  without behaviours (its README: they came in a forum resource pack); its descendants that carry
  them (Omniraptyr/Valor-Server, UniverseRealms/UTR-Source) and Nilly's older nillys-realm-phoenix
  have the same lineage as ours, simpler (UTR's Stone Guardians are a hand-made fight on fixed map
  coordinates), so nothing was taken from them. Our projectile data matches 7.0's for the chamber
  and cellar exactly, and the castle's slots (its damage is the later buffs'). Kept: our health
  (`BossStats`), loot, portals, announcements and Oryx 2's arena version. New pieces:
  `FreshRandomTransition` (goes to a random state, never one of the last N, history on the monster
  under a shared key; a prefix makes "Pre X" and "X" one) with `RememberPicks` (seeds it), and
  `KeepMinions` (keeps N of its own minions alive, one per cooldown: the original's MakeMinions;
  `Spawn` makes a fixed number per state entry and `Reproduce` only adds while no player is near,
  so the old Oryx 1's minion `Reproduce`s never fired in a fight). `Auto(n, inc, angle)` turns a
  7.0 `type="auto"` spread into our centred `fixedAngle`.
  - **Oryx 1:** opens with Fire Bolt fans, then at 97% Make Minions; after each attack (all
    invulnerable while choosing) 5 s invulnerable with a green flash and the next attack's line,
    then one drawn at random from his pools, never one of the last three (the opening counts
    Hadouken and Minion Toss as used): above 55% half the time {Circle Combat, Artifact Dance,
    Hadouken, Minion Toss, White Planet}, else {those but White Planet, plus Bullet Dance, Orbitals,
    Chase Course}; below 55% {Hadouken, Minion Toss, Bullet Dance, Orbitals, Chase Course, White
    Planet}. After the Hadouken the next comes at once (no pause). Shield cycles as the original's
    (e.g. 3.6 s shut, 1 s open). Below 6% "All In": every helper (`Order` "Final") fires a parting
    ring and dies; he heals 2500 every 0.4 s for 3 s, grows to 160, throws three Assassins, then
    hunts, Armored, keeping five Assassins and throwing minions. The helpers' "Final" holds its own
    end (`O1Final`), because `Order` re-orders every tick and a separate end state would be
    switched back. His helpers follow the original: Ring Elements (a warning ring of projectile 9,
    then projectile 0, 19 s), Minions (live 15 s, burst when he's gone), Assassins (orbit and
    charge, 20 s), Anti-Spectators (circle 12 tiles out at speed 4), Guardian Elements 1-4 (32 s:
    single shots, growing spin rings, a burst), Outer Guardian Elements, White and Black Planets,
    Black Moons and Chase Elements. The White Moon serves Oryx 1 (invulnerable, 13.4 tiles out) or
    Oryx 4 (see Oryx 4 below); Guardian Elements 3, 4 and the Outer one were
    Oryx 4 leftovers he no longer throws (he has his Infernal Elements).
  - **Oryx 2:** his six stars always, each at its own range and cooldown (Blade within 6); above
    30% up to three Henchmen (one per 12 s) and, once a player is within 12 or he's hit, two 8-shot
    Fire Bolt rings 20° apart every 3 s; at 30% (was our invulnerable "Guards" call at 55% and a
    20% rage) the Henchmen `Decay`, 3 s, then 7 s invulnerable with one 36-shot silencing ring
    (20 s) and one weakening ring (60 s), then strafing (circling 4 tiles out, a weakening ring each
    pass) and backing off, 9-shot rings, and six Scarab tosses every 2.4 s. The Henchman brings one
    of four trios (`KeepMinions`, 1 each, 7 s), alternating guarding Oryx (2.5 s) and following
    players (2 s); the Bile of Oryx (never spawned before) keeps 20 Purple Goos, each a 6 s puddle
    that sickens and slows; Vintner bursts of three Wine Bombs (was one every 0.25 s); Abomination's
    fans reach 6 tiles (were 1); Aberrant throws Blasters at players every 1.5 s (was one in a
    random direction every 5 s); Blasters and Scarabs go after 10 s and 5 s (they stayed for good).
    The map places 44 Henchmen, so the cellar now refills its minions as the original did.
  - **Castle:** the Stone Guardians wake together within 8 tiles (`OrderOnce` each other and the
    TaskMaster, 3 s glow); while both live each wanders (ring of projectile 2) or charges (75/25),
    and the TaskMaster, every 3 s, either lets them be (a third) or `OrderOnce`s both into one of
    four formations round itself: Circle (pairs four ways), Side (out 11 tiles, a sweeping pair of
    arms and grenades), Spin (out 4, two spiral arms) or Blast (7- and 8-shot rings of projectile 1
    and grenades). When one dies the other is invulnerable 5 s healing (1400 or 950 every 0.5 s,
    the original's share of its health), then fights alone, starting with the sword: home, a step
    in, it throws the Oryx Guardian Sword 10 tiles south and stays invulnerable until the sword is
    gone (the sword, at half health, flies back as a grenade and bursts; at most 20 s, our cap).
    The sword took over the old Oryx 5 helper's entry, which nothing used. Their phases by health
    (ours) are gone. Living floors: rings of 18 within 6 tiles, Quiet Bombs at players up to 15
    (Fire Down) or 13 tiles, and the Fire Down ones toss bombs about when nobody is near (ours: 4
    shots within 3 tiles). Suits of Armor wake within 4 tiles or when hit, follow, charge anyone
    who backs off, and guard and heal at 45% (was 20%); the original's 45% chance of a lifeless suit
    was left out. The Insect Commander keeps twelve minions and sends them in when you're within 4;
    they bite within 1.8 tiles (ours fired at 10). The Knight, Brute, Eye Warrior and Pet are
    unchanged: their 7.0 data is half-written (template placeholders, transitions to missing
    states).
  - **Oryx 4 (the Inferno) on the new Oryx 1:** Oryx 1's fight is now a builder,
    `OryxFight(OryxSpec)` in `BehaviorDb.OryxChamber.cs` (the "Fight" and "All In" states), and
    Oryx 4 fights it outside an arena, with `OryxSpec` changes: 4 s pauses (Oryx 1's 5 s), All In
    at 10% (6%), taunts in chat only, Infernal Elements and Infernal Outer Elements in the Artifact
    Dance, his All In line, heal 5000 a tick (2500) and size 220 (160); added throughout a Hellfire
    Bolt pair (projectile 2) every 2.4 s within 10 tiles; Make Minions also `KeepMinions` one
    Infernal Officer and one Brimstone Major (12 s); the hunt two Officers (8 s) and a Major (10 s),
    a predictive hellfire triple and his old rage lines. His intro (Dormant within 15, Awaken),
    health, loot, locked portal and announcement are kept; his old non-arena cycle (Hatred,
    Silence, Artifacts, Moons, Doom Ring, then Ascend and Rage below 25%) is gone. In an arena he
    keeps that cycle without the Silence (`O4Cycle`, now arena-only: the fight's tosses reach 22
    tiles). Oryx 1's helpers serve either Oryx: they orbit whichever is near (`OryxOrbit`, a
    `Prioritize` of an Orbit round each) and fall apart only when neither is within 40
    (`EntitiesNotExistsTransition`); the White Moon picks its Chamber or Inferno version by
    `ArenaTransition` (Oryx 4 in his Inferno now throws it in White Planet too). The Infernal
    Element runs `O1Guardian(null, O4)`, the Guardian Elements' dance with aimed single shots (its
    `fixedAngle` ones need one element per angle), and the Infernal Outer Element the Outer
    Guardian Element's orbit (3.2 speed, 8.5 tiles, 32 s); both keep their fixed rings in an arena.
    The Inferno's Pyre is about 17 tiles across each way, so the Chase Course's outer ring (22
    tiles) lands in the walls and is dropped (`TossObject` skips impassable tiles).
  - **Oryx 4 armoured, with minions of his own** (2026-11-14, release 2.5.9): `OryxSpec` gains
    `Shield` (the effect of every shield, warning and set-up moment: `Armored` for both since
    2026-12-02, release 2.6.12, when Oryx 1 stopped going invulnerable; he still is in "Wait" and
    "Intro", before the fight, test `Oryx1IsNeverInvulnerableInTheFight`), `ShutFor`/`OpenFor` (scales on the shields' shut and open spells; Oryx 4 0.5 and
    2.0), `Guarded` (the invulnerable stretches inside attacks; Oryx 4 false) and `Minion`/
    `Assassin` (whom he calls and throws). Oryx 4: `Pause` 2500, his Awaken, arena wake
    (`ArenaWake`'s new effect parameter) and arena Doom Ring armoured; only Dormant stays
    invulnerable (test `Oryx4IsNeverInvulnerableOnceAwake`). His minions are `Infernal Minion of
    Oryx` (0x5998) and `Infernal Assassin of Oryx` (0x5999), burnt copies made by
    `build_hash_cellar.py` (`BURNT_OBJECTS`, with `BURNT_FIELDS` for their health and defense and
    the new `BURNT_DAMAGE` for their shots: 8000 HP / 20 def / x1.4, 7000 / 18 / x1.35; the
    Minion's Green Star becomes the Hellfire Star). Their animated sprites are burnt rows on
    `hashCellarChars16x16` (right-facing, after the court's four) and the new
    `hashCellarCharsDown16x16` (down-facing; `gen_rs_manifest.RS_ONLY_CHARS`). Their behaviours are
    Oryx 1's minions' (`OryxMinion`, `OryxAssassin`) with cooldowns x0.75; the Minion keeps its loot.
  - **Oryx 4's own attacks and second phase** (2026-11-14, release 2.5.9): his spec is
    `O4Spec()` in `BehaviorDb.OryxDoomed.cs`. `OryxSpec` gains `Draws` (attacks of his own, added
    to every pool of `O1Chooser`), `Skips` (Oryx 1's he never draws; Oryx 4 skips the Bullet Dance
    and the Orbitals) and `Attacks` (their states, added to "Fight"). `O4Attacks`: "Hellfire
    Spiral" (15 s at his spawn: 4 Hellfire Bolts every 0.2 s turning 11 degrees a volley, reversing
    after 7 s; 12 slowing Hellfire Stars every 3 s), "Meteor Storm" (14 s: `Grenade` scatter 13
    every 0.25 s, a 3-tile slowing one on the nearest every 1.4 s, a Superblast every 2.6 s), "Soul
    Hunt" (12 s: `HuntRandomPlayer` and `Follow`, Fire Bolt triples at the prey, rotating Hellfire
    Star rings, and a `Grenade` of range 0 every 0.45 s, which lands where he was: a burning
    trail); each has a warning (`O1Pause`) and shields. "Ignite" comes once at 50% from anywhere in
    the fight (new `HpLessOnceTransition`): armoured 4 s, back to his spawn, grows to 195, rings of
    Superblasts, Hellfire Bolts and Hellfire Stars; then new `BelowHealth(0.5, ...)` keeps a
    two-armed Hellfire Bolt sweep (8 degrees a volley, every 0.5 s) going through the rest of
    "Fight".
  Tested on the isolated stack (slot 130) with `bsk-bot --shots --fight`, in the real dungeons
  (`/dungeon`, `/tppos`): Oryx 1 drew Make Minions, White Planet, Circle Combat, Hadouken,
  Artifact Dance, Bullet Dance, Orbitals, Hadouken, Chase Course, Minion Toss in four minutes, no
  repeat within three, no pause after each Hadouken, and every helper fired its projectiles;
  with his health lowered to 8000 for one run he went All In (12-shot burst, Assassins, the hunt;
  the White Moons and Planets burst) and died, leaving his portal. Oryx 2 went through every
  phase, his Henchmen bringing Vintners, Abominations, Biles' goo, Aberrants and Scarabs. The
  Stone Guardians did all four formations; with one dead, the other threw its sword, which the bot
  broke once (its 8-shot burst) and once left (the 20 s cap). The Insect Commander, a Fire Down
  floor, an Aberrant and a Bile were also `/spawn`ed in a vault. No exceptions in the world
  server's log.

- **Arena seasons** (2026-11-18; `Shared/database/leaderboard/ArenaSeasons.cs`, `DbArenaRuns`,
  `App/Controllers/ArenaController.cs`, `GameServer.Run`, `/leaderboard [season]` in
  `DoomedEconomyCommands.cs`, `ChampionSweep`; Rust client `npc.rs`, `signs.rs`,
  `bsk_net::account::parse_arena_board`): each season has its own sorted set. Season 1, *The Mad
  God's Trial*, keeps the old key `doomed.arenaLeaderboard` untouched (every run from before
  seasons); Season 2, *Rise of the Fallen*, is `doomed.arenaLeaderboard.s2`, with members
  `2|<unix ms>|<seconds>|<empowered slain>|<round it ended in>|<players>` (the same score). The
  hash `doomed.arenaSeasons` keeps when each season began (unix ms), set once by the first world
  server to start with it (`ArenaSeasons.Begin`); the season before ended then. `/arena/leaderboard`
  takes `season` (the current one without it, as older clients ask) and answers with
  `season`/`current` attributes, a `<Season number name start end>` per season, and the runs'
  `empowered` and `fell`. The Hall of Champions' two Arena boards rank the current season only. A
  new season: add it to `ArenaSeasons.All` with a new key; the last one is the current one. The
  Rust client's leaderboard window has a chip per season (an older server sends none: no chips),
  a line with the season's name and dates, and Season 2's Empowered count and where a run fell;
  the trophy's sign says "SEASON n RECORD".
- **Arena Season 2's rounds** (2026-11-18; the roster and the numbers have been Season 3's since 2.7.4, below; `core/worlds/impl/ArenaRounds.cs` (`ArenaRounds`,
  `ArenaPlanner`, `ArenaRound`, `ArenaFormat`, `ArenaTwist`), `DoomedBattleArena` in
  `DoomedWorlds.cs`, `ArenaPools` (Season 1's stages removed), `BossResurrection.InfoFor`,
  `ArenaRoundMessage` (ARENA_ROUND 170); Rust client `hud.rs` (`draw_arena_round`,
  `draw_arena_banner`, the vote box's preview), `game.rs`, `bsk_proto::ArenaRound`): each wave is a
  round planned in order by the game's `ArenaPlanner`: an encounter (a dungeon or realm corner:
  bosses, how many of them come, its monsters) from its tier's shuffled pile (tiers from waves 1,
  6, 12, 20, 30, 40), a shape (`ArenaFormat`: Horde, Clash, Boss Rush, Throwback; Showdown on every
  tenth wave from `Showdowns`; never the same non-standard shape twice running) and from wave 6 a
  twist (`ArenaTwist`, `TwistChance`, always from 40; never twice running). A quarter of the
  monsters come from the whole tier's pool. Bosses (not the Oryxes' arena versions) are held to
  the tier's `HealthCap` (18k to 260k, +3% a wave past 40; shared out when several come) every
  tick at the same share of their health, so their phases come as ever; Legendary and Epic ones
  get 2 and 1.5 times. A Boss Rush's bosses come one after another (`_relay`, 2.5 s apart). From
  wave 12 (`EmpoweredChance`: 3% rising to 8%, not on a Showdown, five waves apart) an Empowered
  Elder boss of the tier's `EmpoweredPool` rises 4 s into the fight through
  `BossResurrection.RaiseAt` (not the Forgotten King, whose rising rebuilds the floor), announced
  with `ChatManager.Arena`; slaying it pays 400 fame at the Arena's rate and counts on the run.
  Bounty doubles the wave's pot, Golden sets `LootRate` 1 for the fight, Blessing gives everyone
  Damaging and Berserk for 20 s, Frenzy makes monsters Speedy, Ironclad adds 12 defense once their
  behaviour has started, Elite makes bosses Epic and a third of the monsters Rare. The dragons'
  corpses and the Lost Sentry's spectre (`IsLeftover`) are taken away, since they never die. ARENA_ROUND goes to the clients
  that subscribed to the votes (ARENA_VOTE 255): the next fight while the votes are open (kind 0),
  a fight beginning (1), an Empowered boss rising (2), a boss rush's next boss (3). A new record of
  the season from wave 10 is announced (`DbArenaRuns.RankOf`). Admins test it in an Arena with
  `/arenatest wave <n>`, `/arenatest empowered [boss]`, `/arenatest plan [from] [to]` and
  `/arenatest probe [seconds] [text | #k/n]` (a game changed by these isn't recorded), which fights every boss of the season in the ring in
  turn, striking each and what it spawns for 2.5% of its health every half second, and logs how
  long each took, its longest untouchable stretch and anything left (`ArenaProbe`;
  `ArenaRoundsTests` checks every name has a behaviour). Every encounter passed the probe on an
  isolated stack. Sleeping bosses are woken into their dungeon's state as they spawn
  (`ArenaRounds.Wakes`: the Cult's lieutenants), and leftovers that never die
  are taken away (`IsLeftover`: the dragons' corpses, the Lost Sentry's spectre). Left out: the
  Mountain Temple (Daichi moves to fixed spots of his own map), the Forgotten King (his timer and
  crystals), the Marble Colossus (his rocks never die, so both Lost Halls) and Elder Malus
  (untouchable while his lieutenants are away); NM Green Dragon God Deux waits for Malphas Deux's
  death, so it only comes in the Battle for the Nexus Showdown.
- **Arena Season 3, the Shifting Ring** (2026-12; plan and as-built notes in
  `ARENA-SEASON-3-PLAN.md`): the Arena's map is `Arena Sky.jm` (`tools/build_arena_sky.py`),
  the old ring as an island in the sky (background 13). Every tenth wave, in the break before
  waves 11, 21, 31..., the floor inside the walls changes into a stage (`ArenaStages`: 21 in
  three tiers of seven, `PoolFor` by wave, each draw a seeded variant, form `"<stage>:<seed>"`),
  run by `FloorMorph` (the Crucible's floor engine, shared); `ArenaRoundMessage` kinds 5 (Shift)
  and 6 (Stage) tell the Rust client (`arena.rs`: sky, runes, light, shockwave, title card).
  Pickups (`ArenaPickups.cs`, `DoomedBattleArena.Pickups.cs`, objects `Arena Pickup <name>`
  0xC701 to 0xC70E, art from `tools/draw_arena_pickups.py`) give fourteen powers
  (`Player.ArenaPowers.cs`), told to the client with `ShowEffect` relic looks 118 to 121
  (`arenapowers.rs`). Twists 8 (Overflow) and 9 (Drought) join `ArenaTwist` from wave 11.
  `ArenaSeasons` Season 3 is `doomed.arenaLeaderboard.s3`; an admin-only world server neither
  begins a season nor records Arena runs. `/arenatest stage|stages|pickup|power` for admins.
- **Arena Season 3's own bosses and a steeper climb** (2026-12-12; `ArenaRounds.cs`, which was
  `ArenaSeason2.cs`; `BehaviorDb.Ringborn.cs`; `tools/build_arena_bosses.py`): six bosses made for
  the ring, the Ringborn (types 0xC740 to 0xC74B with their five kinds of helpers, XML
  `RingbornObjects.xml`, sheets `RingbornChars8x8/16x16.png`, all written by the tool): Zephyrine,
  Magmaw, the Ringwright, the Eclipse Twins (Solenne and Umbra, who fight apart when only one
  comes) and Axiom, the Showdown of every fiftieth wave (`CrownShowdown`, `IsCrown`), who stands in
  the middle as an Oryx does. About 20 of Season 2's encounters went and bosses already in the game
  but new to the Arena came in their place. The curve: tiers from waves 1, 5, 10, 17, 25 and 35;
  `HealthCap` runs smoothly from 22k at wave 1 to 415k at 45, then 3.5% more a wave; a boss has at
  least `FloorShare` (half) of its cap, raised once on its third tick (`Tune`), never an Oryx;
  `BossCount` bosses come at once (two from wave 5, three from 17, four from 35; one more in a
  Clash or a Showdown, two more in a Boss Rush's line, and Axiom alone), `ArenaPlanner.FillBosses`
  adding them from the round's encounter, then its tier, with at most one Oryx; up to 45 monsters
  a wave (`MinionCount`); twists from wave 5 and always from 35; waves combine two
  at most from wave 25 (`ArenaPools.CombineBeforeWave`, also in the client's vote box and Realm
  Pass page). Left out because they need their own maps: the Beekeeper, the King Bee, the Puppet
  Master's encore, the Son of Arachna, Daichi, the Duat's keepers and the Crucible's champions.
- **The Arena keeps its fights in the ring** (2026-11-20; `DoomedBattleArena` in
  `DoomedWorlds.cs`, `World.MonsterMayStand`, `Entity.ValidateAndMove`, `MoveTo`,
  `BehaviorDb.HauntedCemeteryGraves.cs`, `Dungeons/Admin Arena.jm`): while the gates are shut a
  monster's move that would leave the ring's inside (`_inside`, gateways not included) doesn't
  happen, and `MoveTo` to a spot of its own dungeon's map outside the ring is skipped (the Ghost of
  Skuld's teleports to (24, 18) and the like took him over the walls); anything out anyway (a
  teleport, a toss) is put back on the nearest floor each tick, where before it was taken away
  (so its wave ended without it). Once no boss (a fight name, `HealthBarBoss` or `Quest`) or
  monster of the fight's own pools is left and nothing more is to come, what's still about after
  `StragglerMs` (15 s) is taken away (`ClearStragglers`): the Grave Caretaker's blue flames waited
  where he left them once he died, holding the wave up. Those flames now hunt the players when no
  Caretaker is within 20 tiles (state `Hunt`, in the Cemetery too), and Skuld's always-invulnerable
  flame skulls are no longer in the Arena's monster lists (he brings his own). `/arenatest probe`
  shuts the gates as a game does and reports what ever went outside the ring. The map (also the
  Admin Arena's) is 8 tiles wider and taller: columns 46 and 70 and rows 50 and 74, plain floor
  between the side rooms and the middle, each copied four times without their decorations
  (132 × 135, was 124 × 127); monsters spawn within 22 tiles of the middle (was 18). Since
  2026-11-21 (`ClearUntouchable`): once no boss is left (a round's boss name, `HealthBarBoss` or
  `Quest`, nothing more to come), a monster untouchable (Invulnerable, Invincible, Stasis or
  Paused) for `UntouchableMs` (20 s) on end is taken away, even one of the fight's own pools: the
  Reef's Cnidarians, dealt from the tier's pool into wave 37's Cultist Hideout, stayed invulnerable
  with no Royal to free them. They now go to `Free` when no Royal Cnidarian is within 15 tiles
  (`BehaviorDb.CnidarianReef.cs`, in the Reef too).

- **Chat emoji brought up to date** (since 2026-11-21): the sheet (`Emotes.png`) held 880 emoji in
  2014's Apple-style art. `tools/update_emotes.py` redrew every plain emoji cell in Google's Noto
  Emoji art (Apache 2.0; flags from its region-flags, public domain) and appended the 1,032 emoji
  since, with gemoji's names plus `:salute:` for `:saluting_face:`; the sheet is 256 x 1920 now
  and `client/src/kabam/rotmg/emotes/Emotes.as` and the Rust manifest (`gen_rs_manifest.py`) list
  1,941 emotes. Every old cell keeps its number, so every old code and shortcut is unchanged.
  To add emoji after a future Unicode release, run `python tools\update_emotes.py --cache <folder>`
  (it fetches gemoji's list and the PNGs; codes already in `Emotes.as` keep their cell), then
  `python tools\gen_rs_manifest.py`.
- **The Empowered Marble Colossus's hall grows** (2026-11-22; `resurrection/ColossusArena.cs`, called
  from `EmpoweredGround.Widen`): raised in the Elder Lost Halls, he breaks his room open over about
  3.5 s, built like the Crucible's floors. From the room's controller (`Elder LH Monster Spawner`) it
  finds the room, its ring of walls and its way in (Hall Tile floor inside the new rim), lays floor
  on the void inside an oval (24 tiles each side, 19 north, 21 south) wherever nothing but its own
  is in the eight squares round it (the layout is shuffled each run) and two squares off the map's
  edge, breaks only the walls with floor all round, raises walls on the void round the new floor,
  relights the whole hall with the map's six Lit tiles and moves the braziers to the new rim. Only
  existing effects, so old clients draw it. Each step calls `Player.UpdateTiles()` (tiles otherwise
  reach a player only when they step onto another square); the Forgotten King's floor does too
  now. Placed objects need their `ObjDesc` and a new `ObjId`. World server only.
- **The Empowered Ghost of Skuld's graveyard grows, and he hits softer** (2026-12-03;
  `resurrection/SkuldArena.cs`, called from `EmpoweredGround.Widen`; `Empowered.cs` `Tunings`;
  `source/Tests/EmpoweredPhaseTests.cs` `EmpoweredSkuldIsSofter`): raised in the Elder Cemetery's
  last world (`Elder Cemetery Final Battle`), he finds the fence round him (tile objects whose ids
  start `Gate`, within 32 tiles, all on one rectangle's edge and at least 90% of it) and lays the
  graveyard out 7 tiles further each way (12-37 to 5-44 on the map; fewer where the map's edge,
  less 3 tiles, is nearer; none if under 3, so a second raise changes nothing), over about 3.5 s:
  the old fence is unplaced from its four gateways to the corners (pieces thrown out to the new
  line, bursts, lightning), the forest's objects inside the new fence go and the ground becomes
  Elder Cemetery Grass (some Yellow and Flowers), with the stone paths two wide through the middle;
  a row of `Arena Grave Stones` on Dirt Pile down each side's new ground at 5.5, 9.5 and 13.5 tiles
  either side of the middle (the old rows' places) and a `Monument 2`/`3` in each corner, each
  with a soul streamed into it; the new fence rises as the wave reaches it, each side's stretch
  between the old corners copied from the old side (its gateway and posts), posts at the corners
  and where the old ones stood, plain `Gate`/`Gate 2` between; and 3 tiles behind it become
  `Elder Cemetery Grass No Walk` with nothing on them (the forest's tall trees hid the rails).
  Objects from `TombCourt.Court` and `Steps`, effects targeted at the boss as `ColossusArena`'s.
  The Empowered Skuld's damage and haste are 1.1 / 1.2 and 1.15 / 1.3 (calm / enraged; the default
  1.3 / 1.45 and 1.25 / 1.45 put his Giga Ghost X at 422 enraged), which also scales his phases
  and soul shots. World server only; nothing in Redis.

- **Realm 2 is an island** (2026-11-26; `Realm2Generator` (`Version` 2), `RealmManager.Realm2.cs`'s
  `SweepWater`, `RealmSnapshot.Map`, `RealmManager.Snapshot.RestoreLayout`; test
  `source/Tests/Realm2MapTests.cs`): the starry void (`R2 Abyss`, kept in the XML but no longer
  drawn) is gone. The map is 640 by 480 (was 1024 by 768) and holds one continent, an oval
  stretched along the way out (its half-length the map's half-extent that way less 24, its
  half-breadth 172), its coast wandering by two layers of noise into bays and headlands and kept
  12-46 tiles off the map's edge; anything the coast cuts off from the spawn goes back to the sea.
  Along the way out (with ragged borders) it is the starter lands to 58 tiles past the start, the
  midlands to 150 (the highlands' terrain from about 108), then the Godlands to the far coast:
  about 160,000 tiles of land in all (the old map had about 185,000), the Godlands about 125,000.
  The sea is `Dark Water` (no walking) beyond 2-4 tiles of `Shallow Water` along every coast. The
  Godlands have mountain lakes (noise, never within 22 tiles of the way out's middle line, so the
  land always goes round them) and two or three rivers from deep inland that wind downhill (by
  distance to the sea) through any lake to the coast, widening to about 7 tiles, all shallow
  enough to wade; lakes and rivers are `AreaOf` -1. Snowy Rock thickens towards the far end (and
  its scenery is firs and grey rocks), Bright Grass thins out, and `Dark Sand` scree lines the
  Godlands' shores; the starter lands' shore and shore plains follow the coast rather than a ring.
  Three to five small islands (9-15 tiles across) sit off the Godlands' coast with a bridge or a
  pool, and the event lands' rules are unchanged: "the void" is now the water, so a land prefers
  the coast (sticking out over the sea, which it paints over) and a quarter go out in the sea
  joined by a bridge or pool where there's room. The stretches kept as they are are the Godlands'
  points furthest from the water near the middle line at 30%, 60% and 88% along it, 34 tiles in
  radius (was 40). Monsters over deep water off the land (not a quest or an event's) are removed,
  as they were over the void. A snapshot from the old map (`Map` 0) opens the Nexus's Realm 2 on
  the new map with its event count and order kept, but its lands, waystones and running land
  events dropped, those lands queued to come again. `Realm2MapTests` checks five seeds (no void,
  every walkable tile reachable from the spawn, the kept stretches) and with `R2_PREVIEW=<folder>`
  writes each map as a picture, with and without eleven event lands drawn in. World server only.
- **The Black Between: the path before the platform breaks** (2026-12-04): the Mysterious One's survival phases swap: the Black Between at 70% (first, silencing), over the whole platform (`T3 Black` and `T3 Eclipse` out of `T3 Broken`, the Eclipse's veil reaching `PlatformR`), and the Platform Breaks at 40% (last, sickening, after the realm's heal), so the rest of the fight is on the smaller platform. With the platform broken first, the path lit over the burnt rim and left players in the fire when it ended. The path moves 10% slower (363 ms a step).
- **The glow leaves daylight alone, and World brightness** (2026-12-18; Rust client `post.wgsl`
  `glow_at` and `brighten`, `bsk_render::Look`, `options.rs` `brightness`): the glow took wide bright
  ground (sand, shallow water, snow) for a light and lit it up to white, twice with HDR on. A wide
  pale stretch adds no glow now, only what is brighter than what's round it; strongly coloured ones
  (lava) do. The slider (Options, Graphics; `worldBrightness` in `settings.txt`, 0.5 to 1.5) dims the
  world by multiplying and brightens it by a gamma curve, so nothing clips; the interface isn't
  touched, and it never brightens what Blind hides.
- **Swapping weapons while shooting** (2026-12-16; `PlayerShootHandler.cs`, the Rust client's
  `swaps.rs`): a shot from an item that isn't equipped is passed over rather than disconnecting
  the player, its bullet id, volley and damage roll used up as for any refused shot. The client
  keeps a moved item's slots as shown until the server's `InvResult`, as a tick from before it
  can carry an earlier swap's slots.

## Classes, minigames and the economy

Where the newer classes, their items and pets, the minigames, the second behaviour engine and the
fame economy live. Edit these files directly; keep the server's and the client's copies of each
XML in step.

- **Items, pets and classes:** `custom/DoomedRealms.xml` (server and client copies) and
  `DoomedRealmsGrounds.xml`. Their type codes are 0xD000–0xDFFF: never renumber one, because
  characters store items by type code; give a new object an unused code. Their sprites are the
  sheets in `client/src/kabam/rotmg/assets/doomed` (`DoomedAssets.as`, registered with a `dr`
  prefix), which `tools/gen_rs_manifest.py` reads for the Rust client. They stay out of the random
  tier drops, apart from the newer classes' slot types (`TierLoot.DoomedClassSlots`,
  `DoomedPoolItems`).
- **Classes:** Mechanic, Ascendant, Summoner, Druid, Sharklord, Blademaster, King, Palemaster,
  Father, Adept, Monk, Pirate and Snowman, and the Vaelith (its own XML in
  `EmbeddedData_PlayersCXML.xml`, its wings in `CustomItems.xml`, its ability `Player.Judgement.cs`,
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
