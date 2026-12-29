# Running Do Damage on this PC

The live game runs on two Linux VPSes ([docs/deploying.md](docs/deploying.md)). This is for a copy on
a Windows PC, beside another server that uses ports 8888, 2050 and 843. To try a change, use an
isolated test stack instead ([docs/testing.md](docs/testing.md), or `Dev Test.bat`).

| Part | Port |
|---|---|
| Redis (`source/Redis/redis.local.conf`, data in `source/Redis/data/`) | 6379, this PC only |
| Account server (`source/App`) | 8080 |
| World proxy (`tools/world_proxy.py`) | 2051 |
| World server (`source/WorldServer`, settings in `wServer.json`), run from `build/live/a` or `b` | 12051 / 22051, this PC only |

`Run Server.bat` publishes the client (for `dodmg.com:8080`) to `dist\client`, rebuilds the servers unless
one is running (needs the .NET 8 SDK) and opens a window for each part. Run again while they're up, it
updates the world server without kicking anyone; the account server keeps its old build. Closing the windows
stops the servers. Play with `cd client-rs; cargo run --release -p bsk-client`.

## Updating the world server without kicking anyone

The world proxy owns port 2051 and forwards each player to slot a or b, each with its own build in
`build/live/<slot>`. The VPSes work the same way.

```
python tools\rolling_restart.py update          # start them if they aren't running, else deploy
python tools\rolling_restart.py deploy          # build source/WorldServer into the free slot and switch to it
python tools\rolling_restart.py status          # which slot is active, and how many players the old one still has
```

- **What players see:** the new server takes the Nexus and every new login at once; players in the old
  Nexus move there straight away. Everyone else keeps their world, gets a chat message that an update
  is waiting, and switches at their next trip to the Nexus or a realm. After 60 minutes (`--minutes`)
  whoever is left is moved, warned 5 and 1 minutes before, and the old server stops by itself.
- **The scheduled restart**, every 8 hours (`restartTime` in `wServer.json`), works the same way with
  the same build (`deploy --reuse`). A request during another deploy waits for it; a server that wasn't
  replaced asks again every 30 minutes; a restart still going after 2 hours is given up.
- **A world server that doesn't come up** within 10 minutes is stopped again. `state.json` lists it as
  `starting` from the first moment, so the next deploy stops one a dead tool left.
- **A second deploy during a hand-over** waits for the old server to empty; `deploy --now` moves its
  players first.
- **Only the world server is deployed this way.** Restarting the account server kicks nobody in game.
- **Logs:** `build/live/<slot>/logs/wServer/`, and `build/live/proxy.log` (at 5 MB it moves to
  `proxy.log.1`).
- **Uptime:** `/uptime` shows the game's (`core/GameUptime.cs`), not this world server's: each public
  server refreshes `worlds:alive` in Redis every 15 s (60 s expiry), and `worlds:upSince` is set again
  only by one that starts while that's gone. A rolling deploy keeps the time; stopping them all starts
  it again.

### Realm state across restarts

Each realm the Nexus opens keeps a snapshot in the Redis hash `realms`, a JSON field a realm
(`core/worlds/RealmSnapshots.cs`, `RealmManager.Snapshot.cs`, `RealmSnapshotsTests`):

- **Kept:** the name, the events defeated, running (name and place, not health) and to come, and who
  helped (`Helped`, for the close's caches). For Realm 2 also the map's seed and generator, every land
  drawn, its waystones and the order of events.
- **Written** within 2 s of a change and every 30 s, from the realm's own thread, without waiting for
  Redis.
- **Read** at start-up (`WorldManager.Initialize`, `RealmManager.Restore`). One older than 10 minutes
  or unreadable is dropped and the realm starts afresh; what doesn't fit this version is left out.
- **During a hand-over** both servers hold the same realm: each reads its field every 10 s and takes up
  a higher count, and a realm closed on one closes on the other (`Closed`, never written over).
- **Not kept:** bosses' health, ordinary monsters, loot on the ground, the realm's own set pieces,
  Oryx's Castle, dungeons and portals, and a Realm 2 opened with a key. Admin-only servers keep nothing.

## Letting other people play

- `serverInfo.address` in `source/WorldServer/wServer.json` is the public IP. Clients on this PC get
  127.0.0.1 and those on its network the LAN address. If the IP changes, update it and rebuild.
- Run `Allow Remote Players.bat` as administrator once (it opens TCP 8080 and 2051), and forward both
  ports on the router.
- Package the client with that address built in; players need the zip once, as it then updates itself
  from `dist\client` (`/client/` on the account server):

  ```
  python tools\build_client_rs.py --account http://<public ip>:8080 --package   # dist\Do-Damage-windows.zip
  python tools\build_client_rs.py --account http://<public ip>:8080 --publish   # dist\client
  ```

- **Not from the checkout that deploys the live game:** a later `deploy.py` there could send this release to
  every player. Use a separate clone, with a key of its own.
- **Signing:** releases are signed with `build/client-update.key`. Keep it and back it up: clients only
  take releases signed with the key they were built with.
- **Rolling back:** `cargo run -p bsk-publish -- rollback --to dist/client --version <x.y.z>` (in
  `client-rs`) makes an earlier version the latest again.

## Docker

`docker/Dockerfile` builds an image for each service (`account`, `world`, `gateway`, `discord`) and
`docker-compose.yml` runs them with Redis, for development on one machine. The live VPSes don't use
them.

```
docker compose up -d --build        # Redis, account server, world proxy + world servers, gateway
docker compose logs -f world
docker compose exec world python3 /opt/bsk/tools/rolling_restart.py status
docker compose down                 # the world servers save everyone first; -v also deletes the data
```

- **Ports**, all on 127.0.0.1: account server 8180, world 2160, gateway (the web client) 8190. The data
  is the `redis-data` volume, empty at first: register an account. Play with the desktop client's
  `--account http://127.0.0.1:8180`, or a browser at `http://127.0.0.1:8190/`.
- **Settings** come from the environment at each start (`docker/configure.py`): `BSK_REDIS_HOST`,
  `BSK_REDIS_PORT`, `BSK_ACCOUNT_PORT`, `BSK_WORLD_PORT`, `BSK_PUBLIC_ADDRESS`, and `BSK_LAN_ADDRESS`,
  the address to give clients from a private network (in Docker, every client).
- **The world container** runs `rolling_restart.py serve` as `bsk-world` does, so a rolling deploy works
  inside it (copy a build into `/opt/bsk/worldserver`, then `rolling_restart.py request update`), and
  `docker stop` saves everyone (`docker/world.sh`).
- **The Discord bot** starts only when asked (`docker compose --profile discord up -d discord`) and
  posts to the real Discord: try it with `docker run --rm dodmg/discord:dev --dry-run`.
- **Nothing secret** goes into an image (`.dockerignore`).
- **On Windows:** Docker Desktop, or Docker Engine in a WSL distro (keep it running with
  `wsl -d <distro> -e sleep 7200`).
- **Moving the VPS to Docker** isn't planned. It would need `install.sh`'s slots, rolling deploy and
  lock rewritten for containers, and disconnect everyone once: replacing the world container kicks
  everyone, so new builds would have to go into a running one, and a gateway hand-over needs two
  gateway containers side by side.

## Admin

Rank is the `rank` field of the account in Redis: 0 regular, 1 donator, 2 supporter, 3 sponsor,
4 sandbox, 5 moderator, 6 admin. It applies from the next login. A separate `admin` flag, a single
byte 0x01, passes every command check, fires items from any slot and visits other players' vaults.

```
source\Redis\redis-cli.exe hget names MEAPY      # account id for a name (upper case)
source\Redis\redis-cli.exe hset account.2 rank 6
echo HSET account.2 admin "\x01" | source\Redis\redis-cli.exe
```

## Code history

[Meapy/Do-Damage](https://github.com/Meapy/Do-Damage) is a standalone repository. It began as a fork of
HaloCelsius/betterSkillys (from runes02/betterSkillys and Slendergo's TK-Reborn), merged with
[Aurusenth/betterSkillys](https://github.com/Aurusenth/betterSkillys).

On 2026-10-18 its 1,416 commits were condensed to one per milestone, each holding the exact files of
the commit that ended it and listing the changes it replaces, then one per client release from 1.1.0
on. The full history is the local branch `full-history` (never pushed) and the old fork,
Meapy/betterSkillys. Move a branch cut before then with `git rebase --onto main full-history <branch>`.

The remotes `upstream` (HaloCelsius) and `aurusenth` share no history with `main`: bring in a later
change of theirs by `git cherry-pick` or a copy, never `git merge`.
