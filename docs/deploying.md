# Deploying the live game

Merging a release into `main` deploys it: GitHub Actions builds everything with `deploy/deploy.py`,
copies it over ssh and installs it. The VPSes only run it. The same script deploys from this PC as a
fallback. Ask the owner before any deploy or restart ([AGENTS.md](../AGENTS.md)).

## Two machines

The website machine's host pauses the whole VM for up to 300 ms at a time, so everything players feel
runs on the game machine.

| | Game machine: `play.dodmg.com` | Website machine: `dodmg.com` |
|---|---|---|
| Host | Contabo KVM, 91.90.80.8, 6 cores, 12 GB | Contabo VMware, 169.58.244.146 |
| Runs | Redis, account server, world proxy and Europe 2, gateway slots, Caddy, backups | Caddy: the website, `/play` redirected, `/api` and `/ws` forwarded for older clients; the Discord bot; Testing |
| ssh | root, `~/.ssh/dodmg_ed25519` | the same |

| Service (systemd) | What | Port |
|---|---|---|
| `bsk-redis` | Ubuntu's Redis 7, `deploy/remote/redis.conf`, data in `/opt/bsk/redis/data` | 6379, VPS only |
| `bsk-account` | Account server, `/opt/bsk/app` | 8080 |
| `bsk-world` | World proxy and world servers (`rolling_restart.py serve`), `/opt/bsk/build/live` | 2051 (slots 12051 / 22051, VPS only) |
| `bsk-gateway@a`, `@b`, `@c` | Web client and WebSocket bridge, `/opt/bsk/gateway/<slot>` | 8095-8097, VPS only |
| `caddy` | https with its own Let's Encrypt certificate: the website from `/opt/bsk/site`; `/play/`, `/api/` and `/ws/` to the gateway slot whose `/healthz` says ok. 2.7 or later, from Caddy's own apt repository | 80, 443 |

- **Config:** `deploy/vps.local.json` (not tracked; the same file is the `VPS_CONFIG` secret) names the
  game machine and, under `website`, the other. The keys are in `deploy.py`'s docstring. One deploy
  installs the game machine first (`install.sh`), then the website machine (`install-site.sh`).
- **Clients:** releases have `https://play.dodmg.com/api` built in. Older ones, built for dodmg.com or
  for port 8080, still work and update at their next portal. A browser keeps saved data per address,
  so the play page's first load takes over what it kept for dodmg.com through a hidden frame
  (`storage-handover.html`; `client-rs/web/index.html`, `takeOver`).
- **Server list:** admin-only servers come last, so a client with no choice saved takes Europe 2. The
  account server gives 127.0.0.1 only for world servers with its own address (`BSK_PUBLIC_ADDRESS`).
- **Testing** is the admin-only world server on the website machine (`wServer.json` written by
  deploy.py: `adminOnly`, `realmsKey` "realms:Testing", `sendPlayersTo`). Anyone but an admin is sent
  on to Europe 2. It plays on the game's live Redis through `bsk-redis-tunnel`, an SSH tunnel whose
  key may only forward to the game machine's Redis (`bsk-tunnel` there, no shell). The key is
  `/opt/bsk/.ssh/redis_tunnel` on the website machine, the user `bsk`'s; without it Testing isn't installed.

## Deploying from GitHub

`.github/workflows/deploy.yml` runs on a push to `main`, or from the Actions tab ("Run workflow", with
"dry run" and "publish the client" boxes):

1. `client` (Windows) copies the VPS's `latest.json`. When `client-rs/` or `assets/` changed since that
   release, it checks the signing key against `CLIENT_UPDATE_PUBLIC_KEY` and publishes the new one
   (`--publish-only`); the version must be raised and its changelog section named, or the whole deploy
   stops here. Only the blobs the VPS lacks are written.
2. `deploy` (Linux) builds the servers, the gateway, the web client and the website, and installs them
   with the new release's files (`deploy/remote/add-releases.sh`).
3. `deploy.py --status` shows the services and slots.

- **On a pull request** `deploy.py --dry-run` builds the whole bundle and sends nothing, and its world
  server goes on Testing (below). `ci.yml` checks pull requests and release branches: `cargo test`, the
  wasm build, `dotnet build` and `dotnet test`, and the website. It builds the Docker images for pull
  requests, and on a push only when what they alone are made of changed.
- **Watching it:** `gh run list --repo Meapy/Do-Damage --workflow Deploy`, then `gh run watch <id>`.
  Afterwards `https://dodmg.com/api/client/windows/latest.json` names the new version and the Discord
  bot posts it.
- **One at a time:** runs are never cancelled half way, and every deploy, from GitHub or a PC, holds
  `/opt/bsk/deploy.lock` on the VPS. A failed `client` job stops the deploy before anything reaches the
  VPS; a gateway that doesn't start leaves the old one running.
- **If it fails:** fix the cause on the next release branch and release again. If players need it
  before that, run `python deploy\deploy.py` from the main checkout, on `main`.
- **Turning it off:** `gh variable set DEPLOY_ENABLED --repo Meapy/Do-Damage --body false`. Merges then
  only dry-run.

**Secrets and settings.** `deploy/ci_setup.py` writes them into the git-ignored files `deploy.py`
reads, and each job deletes them at its end. The logs are public: never print one.

| Name | Kind | What it holds |
|---|---|---|
| `VPS_SSH_KEY` | secret | a key just for GitHub (`~\.ssh\dodmg_github` on the PC, `github-deploy` in the VPSes' `authorized_keys`) |
| `VPS_KNOWN_HOSTS` | secret | both machines' host keys, under names and IPs |
| `VPS_CONFIG` | secret | `deploy/vps.local.json` |
| `DISCORD_ENV` | secret | `deploy/discord.local.env`; without it the bot keeps the settings it has |
| `PAYPAL_CONFIG` | secret | `deploy/paypal.local.json`; without it the store keeps the settings it has |
| `CLIENT_UPDATE_KEY` | secret | `build/client-update.key`: whoever holds it can ship code to every player's PC |
| `CLIENT_UPDATE_PUBLIC_KEY` | variable | its public half (`cargo run -q --release -p bsk-publish -- key --key ..\build\client-update.key`) |
| `PRIVATE_REPO`, `PRIVATE_REPO_KEY` | variable, secret | the private part's repository, and the private half of its read-only deploy key |
| `DEPLOY_ENABLED`, `TESTING_DEPLOY_ENABLED` | variables | `true`: merges and pull requests deploy |

- Replace one by piping its file, so nothing is on a command line:
  `Get-Content -Raw deploy\vps.local.json | gh secret set VPS_CONFIG --repo Meapy/Do-Damage`.
- **Where they are:** `PRIVATE_REPO_KEY` is in the `production` environment; the rest are repository
  secrets, which a workflow on any branch pushed here can read, the signing key included. Moving them
  into `production`, limited to `main` (and, for Testing, a key of its own that reaches only the website
  machine into `testing`), would narrow that. It's the owner's to do.
- **Without `CLIENT_UPDATE_KEY`** GitHub deploys everything but the client, and
  `python deploy\deploy.py --client-only` from the main checkout publishes it.
- **The servers' private part** is C# in a private repository, compiled in through
  `source/Directory.Build.targets`; the hooks here do nothing without it. The `deploy` job checks it
  out into `private/`; pull requests, CI and Testing never have it. Keep it free of compiler warnings,
  as they name its files in the public log.

### Pull requests on Testing

Each pull request's world server goes on Testing (`.github/workflows/testing.yml`,
`deploy.py --testing-only`), so it can be played before it's merged. Nothing else is deployed.

- **When:** opening, pushing to, reopening or marking one ready. Drafts and forks don't. Closing one
  unmerged puts `main` back; a merge deploys `main` everywhere. "Run workflow" puts the branch it's run on
  there. With several open, the last pushed is on Testing; `deploy.py --status` says which.
- **Trying it:** the run's `client` job builds that commit's desktop client: download the
  `Do-Damage-testing-pr<number>` artifact (kept 14 days), start `betterskillys.exe`, sign in as an
  admin and pick "Testing (admin)". It's unsigned, so it never updates. It signs in at the variable
  `TESTING_CLIENT_ACCOUNT`, by default `http://play.dodmg.com:8080`, where the password goes
  unencrypted; `https://play.dodmg.com/api` goes through the gateway instead. The live account server
  serves only the released sounds, so a new one is silent there.
- **It's live data.** Keep changes to what's saved (new or renamed Redis keys, migrations, rewritten
  accounts or characters) off Testing until they've been tried on an isolated stack, and leave such a
  pull request a draft. A character given an item only the pull request has carries it back into
  Europe 2, which doesn't know it.

## Deploying from this PC

`python deploy\deploy.py`, from the main checkout on `main`, replaces only what changed. It first
fetches releases the VPS has and `dist\client` lacks, then publishes the client when it changed, and
stops instead when it can't (another branch, uncommitted client changes, the version not raised).

| Flag | What |
|---|---|
| `--status` | the services, world server slots, gateway slots (with their connections) and what Testing runs |
| `--dry-run --no-publish` | build and pack, without touching the VPS; without `--no-publish` a changed client is still published into `dist\client` |
| `--skip-build` | upload the last build again |
| `--no-publish`, `--no-releases` | don't publish the client; leave `dist\client` out |
| `--client-only` | only the client's release and the website (`install-client.sh`) |

## Deploys that kick nobody

What `deploy/remote/install.sh` does with each part:

- **World server:** a rolling deploy (SETUP-LOCAL.md, "Updating the world server without kicking
  anyone"): players switch at their next trip to the Nexus or a realm, an hour at most.
- **Gateway:** a new build or web client starts in a free slot, and once it answers, the old one gets
  SIGUSR1 and hands over. Caddy checks every slot's `/healthz` each second, so new connections go to the new
  one; the old keeps its connections until they close (every world change opens a new one), for 3 hours at
  most (`--drain-limit`). With both other slots still handing over, the older is stopped and drops whoever
  is left: leave 3 hours before a third gateway change. `/opt/bsk/gateway/active` names the slot taking
  players. `curl 127.0.0.1:8095/healthz` says `ok <connections>` or `draining <connections>`.
- **Account server:** restarts when its files or settings changed. Sign-ins pause for a few seconds,
  and the gateway holds https ones meanwhile (up to 20 s).
- **Caddy** reloads only when its Caddyfile changed, and keeps WebSockets open through it
  (`stream_close_delay 3h`).
- **Units and settings:** a changed `bsk-gateway@` unit or `bsk.env` means a new gateway slot. A changed
  `bsk-world` or `bsk-redis` unit, **or a changed `world_proxy.py`**, waits for that service's next
  restart, which a deploy never does.
- **Package upgrades** never restart the game's services (`/etc/needrestart/conf.d/bsk.conf`).
- **If a connection drops anyway,** the client takes the player back to the Nexus by itself, trying for
  about two minutes.

## On the VPS

```
sudo systemctl status bsk-world                       # also bsk-redis, bsk-account, 'bsk-gateway@*', caddy
sudo journalctl -u bsk-world -f                       # the proxy and the world servers' console
sudo -u bsk python3 /opt/bsk/tools/rolling_restart.py status
sudo -u bsk python3 /opt/bsk/tools/rolling_restart.py request deploy --reuse   # a rolling restart
sudo systemctl restart bsk-world                      # kicks everyone (they're saved first)
redis-cli -p 6379 hget names MEAPY
```

- **Logs:** `/opt/bsk/build/live/<slot>/logs/wServer/`, `/opt/bsk/build/live/proxy.log` and
  `deploy.log`, `/opt/bsk/app/logs/` (`chat/` in it is the dashboard's, docs/website.md), and the journal.
- **Deploys inside the service:** the world servers belong to `bsk-world`, so a deploy starts the new
  one through the proxy (`rolling_restart.py request update`, `deploy.request` in
  `/opt/bsk/build/live`).
- **Ports and address** come from `/opt/bsk/bsk.env`, written by `deploy.py`. Changing the Redis port
  needs `systemctl restart bsk-redis` by hand.
- **The gateway** connects to world servers on the VPS itself (`--allow <public>:2051=127.0.0.1:2051`),
  and with `--world-state /opt/bsk/build/live` straight to the slot the Hello belongs to, so only
  clients on TCP 2051 pass through `world_proxy.py`.
- **Memory:** a world server uses about 800 MB, two run during a hand-over; the account server about
  250 MB. `install.sh` adds 2 GB of swap when there's none.
- **Countries** on the staff dashboard need MaxMind's `/opt/bsk/GeoLite2-Country.mmdb` on the game machine,
  put there by hand and kept up to date; it isn't in git or the deploys.
- **Backups:** `bsk-backup.timer` pushes a snapshot of the database every 6 hours to the private repository
  `backup_repo` in the config (`deploy/remote/backup.sh`), with a key that can write only there.
  `python deploy\backup.py --setup` installs it (with `gh` signed in), `--now` backs up at once, `--status`
  shows the last runs. Keep that repository private: it holds emails and password hashes.

## Encrypted connections

- **A client whose account address ends in `/api`** treats it as a site's gateway: account requests over
  https and the game over `wss://<site>/ws/<host>:<port>` (`client-rs/crates/net`: `tls.rs`,
  `socket.rs`). Any other address is the account server itself, with the game over plain TCP.
- **Ports 8080 and 2051** are still open to the internet for older clients, whose passwords cross in
  the clear. Close them in the firewall once nobody plays one.
- **Players' addresses:** with `"forward_address": true` in the config, the gateway sends the player's
  address as a PROXY_INFO message and `world_proxy.py` passes it on, so IP bans don't hit everyone at
  once.
- **The Hello key:** the Hello's email and password are sealed with a key the servers make themselves
  (RSA 2048, OAEP; `helloKey` in Redis, never in git), whose public half `/char/list` hands out. Older
  clients use the legacy pair in `networking/RSA.cs`, which is well known and hides nothing.
- **Trying it on this PC:** a test stack, a gateway in front of it and `tls_front.py`, a stand-in for
  Caddy with a test certificate that the client trusts only with `BSK_CA`:

  ```
  python tools\testclient\iso_stack.py --slot 3 start --rolling --data-from <main>\source\Redis\data
  client-rs\target\debug\bsk-gateway --web build\iso3\web --account http://127.0.0.1:8084 --allow 127.0.0.1:2055 --bind 127.0.0.1:8198 --forward-address
  python tools\testclient\tls_front.py --listen 8443 --to 8198 --dir build\iso3\tls --forwarded-for 203.0.113.7
  set BSK_CA=build\iso3\tls\ca.pem
  client-rs\target\debug\betterskillys --account https://127.0.0.1:8443/api --credentials test-account.local.txt
  ```

## Setting up a new VPS

1. Ubuntu 24.04 with a domain whose A record points at it, TCP 22, 80, 443, 8080 and 2051 open, and ssh
   by key as a user with passwordless `sudo` (the first deploy turns password sign-ins off,
   `keys-only-ssh.sh`). 4 GB of RAM is enough, 8 GB comfortable.
2. On the PC: the .NET 8 SDK, Rust with `wasm32-unknown-unknown` and `wasm-bindgen-cli`, and WSL Ubuntu
   24.04 with Rust and `build-essential`, which builds the Linux gateway.
3. Copy `deploy/vps.example.json` to `deploy/vps.local.json` and fill it in.
4. Bring the data and deploy: `python deploy\backup.py --pull build\db-backup` (`--at <commit>` for an
   older snapshot), then `python deploy\deploy.py --import-data build\db-backup`. It refuses to
   overwrite data already there; `--force-data` replaces it, keeping the old folder as
   `data.before-import.<time>`. A lone `dump.rdb` is loaded with AOF off and the AOF written from it
   (`install.sh`): with AOF on, Redis 7 ignores it and starts empty.
5. `python deploy\backup.py --setup` for the new VPS's own key, and publish the client for the new
   address (`--account https://<site>/api`).

**Moving a running game** to it:

- Before step 4, with players told: on the old machine stop `bsk-world` (it saves everyone), `bsk-account`
  and the gateways, then `python deploy\backup.py --now` while the config still names that machine. Without
  it everything since the last snapshot, up to 6 hours, is lost.
- Clients built for the old address keep looking for updates there: after publishing, run `deploy.py` again so
  the new machine serves the release, and put the same release on the old address until they've switched.
- `deploy.py --retire-game` masks the **website** machine's own Redis, account server, gateways and backups. On
  any other machine the game leaves, stop and mask them by hand, so they never start again on old data.

**Trying an install on this PC:** `deploy.py` can install into a WSL distro. Put
`{"target": "wsl", "wsl": "Ubuntu-24.04", "site": "http://localhost:8444", "public_address":
"127.0.0.1", "ports": {"redis": 6399, "account": 8099, "world": 2099, "gateway": 8191},
"forward_address": true}` in `deploy/wsl-test.local.json` and run
`python deploy\deploy.py --config deploy\wsl-test.local.json`, with `wsl -d Ubuntu-24.04 -- sleep 14400`
running meanwhile, or the distro shuts down. To check that deploys kick nobody, play the bot through it
(`--account http://localhost:8444/api --gateway ws://localhost:8444/ws --seconds 600`) while deploying
changed builds.
