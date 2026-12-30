"""Builds the betterSkillys servers and the browser client on this PC and installs them on a Linux
server (a VPS with Ubuntu 24.04) over ssh. Nothing is built on the server.

    python deploy/deploy.py                          # build, upload, install (deploy/vps.local.json)
    python deploy/deploy.py --import-data source/Redis/data   # first time: also copy the Redis data
    python deploy/deploy.py --skip-build             # upload the last build again
    python deploy/deploy.py --status                 # the services and world servers on the server
    python deploy/deploy.py --no-publish             # deploy without publishing the desktop client
    python deploy/deploy.py --dry-run --no-publish   # build and pack only: nothing reaches the server
    python deploy/deploy.py --client-only            # publish the client, upload it and the website only
    python deploy/deploy.py --testing-only           # only the Testing world server, from this checkout

Deploys normally come from GitHub Actions (.github/workflows/deploy.yml), on each merge to main,
from a fresh checkout with no dist/. --fetch-from-server lists what the server has published
(/opt/bsk/dist/client) and copies only its latest.json, which the client check below needs, and
the website's downloads (dist/Do-Damage-<os>.zip) for the site's download links. --publish-only
publishes the desktop client when it changed and stops there (the workflow does that on Windows,
then deploys from Linux with what it published). --client-only publishes the client and installs
only the releases and the website (deploy/remote/install-client.sh), leaving the servers as they
are. Upload and install hold a lock on the server (/opt/bsk/deploy.lock), so deploys from a PC and
from the workflow never overlap.

--testing-only builds only the world server and installs it as Testing, the website machine's
admin-only world server (install-site.sh --testing-only, a rolling deploy), leaving everything
else as it is: what .github/workflows/testing.yml does for each pull request. The next full
deploy (a merge to main) puts main's world server back on Testing. Testing plays on the live
Redis, so a pull request's code reaches live data there (docs/deploying.md, "Pull requests on
Testing").

Client releases (183 MB by 2.3.2) move only as what's new. Each run lists the server's release
files: publishing writes only the blobs the server lacks (bsk-publish --known), the bundle carries
only those and the latest lists, and deploy/remote/add-releases.sh adds them beside the server's
own. A deploy from a PC whose dist/client is older than the server's (the workflow published
since) first fetches the files it lacks (sync_releases), so it never puts an older release back.

Before building, it publishes the desktop client (tools/build_client_rs.py --package --publish,
with --account https://<site>/api, or http://<public_address>:<account port> without a site) when the
client changed since the newest release in dist/client: anything under client-rs/ or assets/
(its assets) since that release's commit. That needs the main checkout on main with those folders
committed (the release is signed with build/client-update.key, which only the main checkout has),
and a version in client-rs/Cargo.toml above the release's, with its changelog section named.
Otherwise it stops before building anything; --no-publish deploys the client releases as they are.

The settings are in deploy/vps.local.json (copy deploy/vps.example.json; --config picks another):

    target          "ssh" (a VPS) or "wsl" (a WSL distro on this PC, for testing: "wsl": its name)
    ssh             user@host; the user needs sudo without a password (OVH's "ubuntu" has it)
    ssh_options     extra ssh arguments, such as ["-i", "C:/Users/me/.ssh/vps", "-p", "22"]
    site            Caddy's site address: the domain players open in a browser (https), or ""
                    for no Caddy
    site_name       the game's name on the website (default Do Damage)
    site_redirects  other names that redirect to the site, such as ["www.example.com"]
    public_address  the host players' clients connect to: the world server address in the server
                    list, and the account server is http://<public_address>:<account port>
    ports           redis, account, world, gateway (the gateway only listens on 127.0.0.1; its
                    three slots take that port and the next two)
    forward_address true: the gateway tells the world servers each player's address (players in
                    a browser, and desktop clients on https). Needs the world proxy from
                    2026-10-16 or later running (bsk-world restarted since): an older one sends
                    those connections to the active world server whatever their Hello asks for
    build_wsl       on Windows: the WSL distro (with Rust) that builds the Linux gateway
    backup_repo     the private git repository the database is backed up to every 6 hours
                    (git@github.com:<owner>/<repo>.git); see deploy/backup.py
    other_worlds    world servers on other machines that players reach through this gateway
                    (["169.58.244.146:2051"])
    website         the website and the Discord bot on another machine than the game (since
                    2026-11-07: the game on play.dodmg.com, the website on dodmg.com), an object:
                      ssh, ssh_options  as above, for that machine
                      site              its address (dodmg.com): the website, /play redirected to
                                        the game's site, /api and /ws forwarded there (for clients
                                        built for it)
                      site_redirects    other names for it (["www.dodmg.com"])
                      testing           its public address (169.58.244.146) to run the admin-only
                                        "Testing" world server there too, on the game's Redis
                                        through an SSH tunnel (bsk-redis-tunnel); everyone else
                                        signing in there is sent to the game's server
                      game_address      the game machine's IP, which the tunnel goes to and whose
                                        gateway Testing trusts for players' addresses
                    The game's own "site" then only serves the game (/play, /api, /ws) and sends
                    everything else to the website. See docs/deploying.md, "Two machines".

What it builds (in build/vps/bundle), then unpacks into /opt/bsk/incoming and installs with
deploy/remote/install.sh as root:
- app/          dotnet publish of source/App for linux-x64 (needs the .NET runtime, which
                install.sh puts on the server), with server.json set to the ports
- worldserver/  the same for source/WorldServer, with wServer.json set to the ports and address
- web/          tools/build_client_rs.py --web
- site/         tools/build_site.py: the website at the site's root (the browser client is /play/)
- bin/          bsk-gateway, built for Linux (in WSL when run on Windows); install.sh copies it and
                web/ into the gateway slot it starts
- tools/        world_proxy.py, rolling_restart.py and the Discord bot (tools/discord); deploy/: the
                units, redis.conf, install.sh
- discord.env   the Discord bot's settings, from deploy/discord.local.env (when there is one)
- client/       dist/client, the published desktop client releases (unless --no-releases)
- redis-data/   with --import-data: dump.rdb and appendonly.aof from that folder
"""
import argparse
import importlib.util
import io
import json
import os
import shutil
import subprocess
import sys
import tarfile
import time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "build", "vps")
STAGE = os.path.join(OUT, "bundle")
BUNDLE = os.path.join(OUT, "bundle.tar.gz")
# the website machine's part, with "website" in the config (install-site.sh)
SITE_STAGE = os.path.join(OUT, "site-bundle")
SITE_BUNDLE = os.path.join(OUT, "site-bundle.tar.gz")
REMOTE = "/opt/bsk"
WINDOWS = os.name == "nt"


def run(cmd, **kw):
    print(">", " ".join(cmd), flush=True)
    subprocess.run(cmd, check=True, **kw)


def load_config(path):
    with open(path, encoding="utf-8") as f:
        cfg = json.load(f)
    cfg.setdefault("target", "ssh")
    cfg.setdefault("ssh_options", [])
    cfg.setdefault("site", "")
    ports = {"redis": 6379, "account": 8080, "world": 2051, "gateway": 8095}
    ports.update(cfg.get("ports", {}))
    cfg["ports"] = ports
    if not cfg.get("public_address"):
        sys.exit("%s: public_address is missing" % path)
    if cfg["target"] == "ssh" and not cfg.get("ssh"):
        sys.exit("%s: ssh (user@host) is missing" % path)
    if cfg["target"] == "wsl" and not cfg.get("wsl"):
        sys.exit("%s: wsl (the distro's name) is missing" % path)
    web = cfg.get("website")
    if web:
        web.setdefault("target", "ssh")
        web.setdefault("ssh_options", cfg["ssh_options"])
        web.setdefault("site_redirects", [])
        if not web.get("ssh") or not web.get("site"):
            sys.exit("%s: website needs ssh and site" % path)
        if not cfg["site"]:
            sys.exit("%s: with a website machine, site (the game's own https address) is needed too" % path)
        if web.get("testing"):
            if not web.get("game_address"):
                sys.exit("%s: website.testing needs website.game_address (the game machine's IP)" % path)
            world = "%s:%d" % (web["testing"], cfg["ports"]["world"])
            if world not in cfg.setdefault("other_worlds", []):
                cfg["other_worlds"].append(world)
    return cfg


def website(cfg):
    """The machine with the website and the Discord bot: the website one, else the game's."""
    return cfg.get("website") or cfg


def set_json(path, fn):
    with open(path, encoding="utf-8-sig") as f:
        data = json.load(f)
    fn(data)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2)


def write_lf(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text.replace("\r\n", "\n"))


def copy_lf(src, dst):
    with open(src, encoding="utf-8") as f:
        write_lf(dst, f.read())


def wsl_path(distro, path):
    out = subprocess.run(["wsl", "-d", distro, "--", "wslpath", "-a", path.replace("\\", "/")],
                         check=True, capture_output=True, text=True)
    return out.stdout.strip()


def build_gateway(cfg):
    dest = os.path.join(STAGE, "bin")
    os.makedirs(dest, exist_ok=True)
    manifest = os.path.join(ROOT, "client-rs", "Cargo.toml")
    if not WINDOWS:
        run(["cargo", "build", "--release", "-p", "bsk-gateway", "--manifest-path", manifest])
        shutil.copy2(os.path.join(ROOT, "client-rs", "target", "release", "bsk-gateway"), dest)
        return
    distro = cfg.get("build_wsl") or "Ubuntu-24.04"
    # Cargo builds a copy of client-rs on WSL's own disk, not on /mnt/c: reading the sources
    # through /mnt/c is slow, and WSL pops up its "Performance Tip" whenever cargo runs there.
    # The sources go in as a tar on stdin (mtimes kept, so unchanged crates aren't rebuilt).
    buf = io.BytesIO()
    src = os.path.join(ROOT, "client-rs")
    with tarfile.open(fileobj=buf, mode="w") as tar:
        tar.add(src, arcname=".",
                filter=lambda t: None if os.path.basename(t.name) in ("target", ".git") else t)
    script = ('set -e; cd "$HOME"; . "$HOME/.cargo/env" 2>/dev/null || true; '
              'src="$HOME/.cache/bsk-gateway-src"; rm -rf "$src"; mkdir -p "$src"; tar -xf - -C "$src"; '
              'cd "$src"; '
              'cargo build --release -p bsk-gateway --target-dir "$HOME/.cache/bsk-gateway"; '
              'cp "$HOME/.cache/bsk-gateway/release/bsk-gateway" "%s/"'
              % wsl_path(distro, dest))
    # -e: run bash directly (with --, wsl hands the line to a shell first, which expands $)
    run(["wsl", "-d", distro, "--cd", "~", "-e", "bash", "-c", script], input=buf.getvalue())


def git(*args):
    r = subprocess.run(["git"] + list(args), cwd=ROOT, capture_output=True, text=True)
    return r.returncode, r.stdout.strip()


def version_key(v):
    return tuple(int(p) for p in v.split("."))


def client_version():
    """The client's version as tools/build_client_rs.py publishes it."""
    spec = importlib.util.spec_from_file_location("build_client_rs", os.path.join(ROOT, "tools", "build_client_rs.py"))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod.version()


def player_account(cfg):
    """The account server players' desktop clients use: the site's gateway (https), else the
    account server itself."""
    if cfg["site"]:
        return "https://%s/api" % cfg["site"]
    return "http://%s:%d" % (cfg["public_address"], cfg["ports"]["account"])


CLIENT_PATHS = ["client-rs", "assets"]


def client_change():
    """(published version, its commit, why) when the client changed since the newest release in
    dist/client, else None."""
    latest = os.path.join(ROOT, "dist", "client", "windows", "latest.json")
    published, published_commit = None, ""
    if os.path.exists(latest):
        with open(latest, encoding="utf-8") as f:
            data = json.load(f)
        published, published_commit = data["version"], data.get("commit", "")
    if published:
        known = published_commit and git("cat-file", "-e", published_commit + "^{commit}")[0] == 0
        if known and git("diff", "--quiet", published_commit, "HEAD", "--", *CLIENT_PATHS)[0] == 0:
            print("client: unchanged since %s (%s), not publishing" % (published, published_commit))
            return None
    why = "client: changed since %s (%s)" % (published, published_commit) if published else "client: no release yet"
    return published, published_commit, why


def publish_client(cfg):
    """Publishes the desktop client when it changed since the newest release (see the top).
    Returns whether it published."""
    change = client_change()
    if not change:
        return False
    published, published_commit, why = change
    current = client_version()
    stop = " Fix it, or deploy with --no-publish to leave the client releases as they are."
    if not os.path.exists(os.path.join(ROOT, "build", "client-update.key")):
        sys.exit(why + ", but this checkout has no build/client-update.key: publish from the main checkout"
                 " (a new key would strand every player)." + stop)
    if git("branch", "--show-current")[1] != "main":
        sys.exit(why + ", but this checkout isn't on main: releases are published from main, after the"
                 " release's pull request is merged." + stop)
    if git("status", "--porcelain", "--", *CLIENT_PATHS)[1]:
        sys.exit(why + ", but client-rs/ or assets/ has uncommitted changes." + stop)
    if published and version_key(current) <= version_key(published):
        sys.exit(why + ", but client-rs/Cargo.toml still says %s: raise the version and name its"
                 " changelog section." % current + stop)
    expected = os.environ.get("BSK_UPDATE_PUBLIC_KEY", "").strip().lower()
    if expected:
        # CI: the key came from a secret; a wrong one would sign a release no client takes
        print("client: checking the signing key against BSK_UPDATE_PUBLIC_KEY (builds bsk-publish)", flush=True)
        out = subprocess.run(["cargo", "run", "--release", "-p", "bsk-publish", "--", "key", "--key",
                              os.path.join(ROOT, "build", "client-update.key")],
                             cwd=os.path.join(ROOT, "client-rs"), check=True, stdout=subprocess.PIPE, text=True)
        if out.stdout.strip().lower() != expected:
            sys.exit(why + ", but build/client-update.key isn't the key players' clients trust"
                     " (its public key isn't BSK_UPDATE_PUBLIC_KEY)." + stop)
    print(why + ": publishing %s" % current, flush=True)
    # --package too: the website's download (dist/Do-Damage-<os>.zip) is the same release
    # only new blobs are written when the server's list is known (the rest are there already)
    run([sys.executable, os.path.join(ROOT, "tools", "build_client_rs.py"),
         "--account", player_account(cfg), "--package", "--publish"]
        + (["--known", SERVER_FILES] if server_listing is not None else []))
    return True


def local_release():
    """The newest client release in this checkout's dist/client, or None."""
    latest = os.path.join(ROOT, "dist", "client", "windows", "latest.json")
    if not os.path.exists(latest):
        return None
    with open(latest, encoding="utf-8") as f:
        return json.load(f)["version"]


# What the server has published (path under dist/client: size), once listed in this run: only
# what it lacks is published, uploaded or fetched, never the whole set (183 MB by 2.3.2).
SERVER_FILES = os.path.join(OUT, "server-files.txt")
server_listing = None


def list_server(cfg, folder, save=None):
    """{path: size} of the files under <REMOTE>/<folder> on the server ({} when it isn't there)."""
    os.makedirs(OUT, exist_ok=True)
    out = save or os.path.join(OUT, "listing.txt")
    with open(out, "wb") as f:
        code = remote(cfg, "cd %s/%s 2>/dev/null || exit 0; find . -type f -printf '%%P %%s\\n'" % (REMOTE, folder), stdout=f)
    if code:
        sys.exit("listing %s on the server failed" % folder)
    files = {}
    with open(out, encoding="utf-8") as f:
        for line in f:
            name, _, size = line.strip().rpartition(" ")
            if name:
                files[name] = int(size)
    if not save:
        os.remove(out)
    return files


def list_server_releases(cfg):
    global server_listing
    server_listing = list_server(cfg, "dist/client", SERVER_FILES)
    return server_listing


def fetch_files(cfg, folder, names, dest):
    """Copies these files (paths under <REMOTE>/<folder>) from the server into dest."""
    if not names:
        return 0
    os.makedirs(OUT, exist_ok=True)
    wanted = os.path.join(OUT, "fetch-list.txt")
    write_lf(wanted, "\n".join(sorted(names)) + "\n")
    got = os.path.join(OUT, "fetched.tar.gz")
    with open(got, "wb") as f:
        code = remote(cfg, "set -e; cd %s/%s; tar czf - -T -" % (REMOTE, folder), stdin=wanted, stdout=f)
    if code:
        sys.exit("fetching from %s on the server failed" % folder)
    n = 0
    with tarfile.open(got) as tar:
        for m in tar.getmembers():
            if not m.isfile() or m.name.startswith("/") or ".." in m.name.split("/"):
                continue
            target = os.path.join(dest, *m.name.split("/"))
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with tar.extractfile(m) as src, open(target, "wb") as out:
                shutil.copyfileobj(src, out)
            n += 1
    os.remove(got)
    os.remove(wanted)
    return n


def fetch_downloads(cfg):
    """The website's downloads (Do-Damage-<os>.zip, about 10 MB each) into dist/, so the site built
    here offers what the server's does."""
    web = website(cfg)
    zips = [n for n in list_server(web, "site/downloads") if n.endswith(".zip") and "/" not in n]
    fetch_files(web, "site/downloads", zips, os.path.join(ROOT, "dist"))
    print("fetched the website's downloads: %s" % (", ".join(zips) or "none"), flush=True)


def latest_lists(files):
    return [n for n in files if os.path.basename(n) in ("latest.json", "latest.json.sig")]


def fetch_from_server(cfg, downloads=True):
    """A checkout without dist/client (GitHub Actions): lists what the server has published and
    copies only its latest lists (what the client check and publishing need), plus the website's
    downloads unless it's about to publish new ones."""
    if os.path.exists(os.path.join(ROOT, "dist", "client")):
        sys.exit("--fetch-from-server: dist/client is already here; it's for a checkout without one")
    files = list_server_releases(cfg)
    fetch_files(cfg, "dist/client", latest_lists(files), os.path.join(ROOT, "dist", "client"))
    if downloads:
        fetch_downloads(cfg)
    print("the server has %d release files (%.0f MB); its newest client release is %s"
          % (len(files), sum(files.values()) / 1e6, local_release() or "none"), flush=True)


def sync_releases(cfg):
    """Deploys from GitHub publish client releases this checkout doesn't have. When the server's
    newest release is newer than dist/client's, take the files dist/client lacks and the server's
    latest lists (and its website downloads) before publishing or uploading, so a deploy from here
    never puts an older release back."""
    files = list_server_releases(cfg)
    if "windows/latest.json" not in files:
        return
    tmp = os.path.join(OUT, "server-latest")
    if os.path.exists(tmp):
        shutil.rmtree(tmp)
    fetch_files(cfg, "dist/client", ["windows/latest.json"], tmp)
    with open(os.path.join(tmp, "windows", "latest.json"), encoding="utf-8") as f:
        server = json.load(f)["version"]
    shutil.rmtree(tmp)
    local = local_release()
    if local and version_key(server) <= version_key(local):
        return
    dist = os.path.join(ROOT, "dist", "client")
    missing = [n for n in files if not os.path.exists(os.path.join(dist, *n.split("/")))]
    n = fetch_files(cfg, "dist/client", set(missing) | set(latest_lists(files)), dist)
    print("client releases: the server has %s, dist/client had %s: fetched the %d files it lacked"
          % (server, local or "none", n), flush=True)
    fetch_downloads(cfg)


def stage_releases(dest):
    """Copies dist/client's release files into the bundle: only those the server lacks, and the
    latest lists (all of them without a listing, for a first install). install.sh adds them beside
    the server's own."""
    src = os.path.join(ROOT, "dist", "client")
    n = size = 0
    for folder, _, names in os.walk(src):
        for name in names:
            full = os.path.join(folder, name)
            rel = os.path.relpath(full, src).replace(os.sep, "/")
            if server_listing is not None and rel in server_listing and name not in ("latest.json", "latest.json.sig"):
                continue
            os.makedirs(os.path.join(dest, os.path.dirname(rel)), exist_ok=True)
            shutil.copy2(full, os.path.join(dest, *rel.split("/")))
            n += 1
            size += os.path.getsize(full)
    print("client releases: %d files (%.1f MB) to send" % (n, size / 1e6), flush=True)


def build(cfg, args):
    if os.path.exists(STAGE):
        shutil.rmtree(STAGE)
    os.makedirs(STAGE)
    ports = cfg["ports"]
    source = os.path.join(ROOT, "source")

    dotnet_publish("App", os.path.join(STAGE, "app"))
    stage_world(cfg)

    def account(d):
        d["dbInfo"]["port"] = ports["redis"]
        d["serverInfo"]["port"] = ports["account"]
        # what the Discord bot proves itself with (linked accounts); without the bot's settings
        # here, install.sh keeps the one the server has
        secret = discord_link_secret()
        if secret:
            d["serverSettings"]["discordSecret"] = secret
        # the gold store's PayPal keys (docs/website.md, "Gold store"); without
        # deploy/paypal.local.json, install.sh keeps the ones the server has
        paypal = paypal_settings()
        if paypal:
            d["serverSettings"]["paypal"] = paypal
    shutil.copyfile(os.path.join(source, "App", "server.json"), os.path.join(STAGE, "app", "server.json"))
    set_json(os.path.join(STAGE, "app", "server.json"), account)

    run([sys.executable, os.path.join(ROOT, "tools", "build_client_rs.py"), "--web"])
    shutil.copytree(os.path.join(ROOT, "build", "client-rs", "web"), os.path.join(STAGE, "web"))
    build_gateway(cfg)
    if not cfg.get("website"):
        build_site(cfg, STAGE)

    for name in ("world_proxy.py", "rolling_restart.py"):
        copy_lf(os.path.join(ROOT, "tools", name), os.path.join(STAGE, "tools", name))
    for name in ("bot.py", "dodmg.py", "requirements.txt"):
        copy_lf(os.path.join(ROOT, "tools", "discord", name), os.path.join(STAGE, "tools", "discord", name))
    for name in os.listdir(os.path.join(HERE, "remote")):
        copy_lf(os.path.join(HERE, "remote", name), os.path.join(STAGE, "deploy", name))
    for name in os.listdir(os.path.join(HERE, "systemd")):
        copy_lf(os.path.join(HERE, "systemd", name), os.path.join(STAGE, "deploy", "systemd", name))

    write_lf(os.path.join(STAGE, "bsk.env"),
             "# Written by deploy/deploy.py from %s: change it there.\n"
             "BSK_PUBLIC_ADDRESS=%s\nBSK_REDIS_PORT=%d\nBSK_ACCOUNT_PORT=%d\nBSK_WORLD_PORT=%d\nBSK_GATEWAY_PORT=%d\n"
             "BSK_GEOIP_DATABASE=/opt/bsk/GeoLite2-Country.mmdb\n"
             # quoted: install.sh sources this file with bash (several flags are several words);
             # systemd's EnvironmentFile strips the quotes, and $BSK_GATEWAY_FLAGS splits them
             "BSK_GATEWAY_FLAGS=\"%s\"\n"
             % (os.path.basename(args.config), cfg["public_address"], ports["redis"], ports["account"],
                ports["world"], ports["gateway"],
                # other servers in the list (Europe 2: "other_worlds": ["91.90.80.8:2051"]) that
                # browser and wss players reach through this gateway
                " ".join((["--forward-address"] if cfg.get("forward_address") else [])
                         + ["--allow %s" % w for w in cfg.get("other_worlds", [])])))
    # kept out of bsk.env, whose every change means a new gateway slot and an account restart
    write_lf(os.path.join(STAGE, "backup.env"),
             "# Written by deploy/deploy.py from %s: change it there.\nBSK_BACKUP_REPO=%s\n"
             % (os.path.basename(args.config), cfg.get("backup_repo", "")))
    web = cfg.get("website")
    if not web:
        discord_env(cfg, STAGE)
    if cfg["site"]:
        # Caddy gets the certificate for the site by itself (ports 80 and 443 must be open);
        # WebSockets pass through reverse_proxy as they are. The website is the site's root. The
        # browser client is the gateway's page at /play/: it asks for play/api (beside its page)
        # and /ws (from the root), which both reach the gateway as /api and /ws. The website's
        # server status asks /api too, and /realmdex/stats (players online, plain text, for RealmDex's
        # server list) is the account server's realmdex/stats, through /api.
        #
        # The gateway runs in three slots (bsk-gateway@a/b/c); a deploy starts the new one and the
        # old one hands over, its /healthz turning 503. Caddy checks each slot's every second and
        # sends requests to the first healthy one, retrying another while none answers, so a
        # gateway swap needs no reload. stream_close_delay keeps open WebSockets (the game)
        # through a reload, which would otherwise close them all (Caddy 2.7 or later). The slots
        # that aren't running fail their checks every second: those lines stay out of the log.
        #
        # With a website machine, this site only serves the game: the rest goes to the website.
        # Its Caddy forwards /api and /ws here for clients built for its address: trusted, so the
        # gateway gets the player's address (client_ip) rather than that machine's.
        gateways = " ".join("127.0.0.1:%d" % (ports["gateway"] + i) for i in range(3))
        if web:
            elsewhere = "\thandle {\n\t\tredir https://%s{uri}\n\t}\n" % web["site"]
            trusted = "\tservers {\n\t\ttrusted_proxies static %s\n\t}\n" % ssh_host(web)
            client_ip = "\t\t\theader_up X-Forwarded-For {client_ip}\n"
        else:
            elsewhere = site_pages()
            trusted = client_ip = ""
        write_lf(os.path.join(STAGE, "Caddyfile"),
                 "# Written by deploy/deploy.py: the website, and the browser client over https (wss for the game).\n"
                 "{\n"
                 "\tlog default {\n\t\texclude http.handlers.reverse_proxy.health_checker.active\n\t}\n"
                 + trusted +
                 "}\n"
                 "%(site)s {\n"
                 "\tencode zstd gzip\n"
                 "\tredir /play /play/\n"
                 "\trewrite /realmdex/stats /api/realmdex/stats\n"
                 "\t@gateway path /play/* /api/* /ws/*\n"
                 "\thandle @gateway {\n"
                 "\t\turi strip_prefix /play\n"
                 "\t\treverse_proxy %(gateways)s {\n"
                 "\t\t\tlb_policy first\n"
                 "\t\t\tlb_try_duration 10s\n"
                 "\t\t\tlb_try_interval 250ms\n"
                 "\t\t\tfail_duration 5s\n"
                 "\t\t\thealth_uri /healthz\n"
                 "\t\t\thealth_interval 1s\n"
                 "\t\t\thealth_timeout 2s\n"
                 "\t\t\tstream_close_delay 3h\n"
                 "%(client_ip)s"
                 "\t\t}\n"
                 "\t}\n"
                 "%(elsewhere)s"
                 "}\n" % {"site": cfg["site"], "gateways": gateways, "client_ip": client_ip, "elsewhere": elsewhere}
                 # other names for the site (www.) send visitors to it, each with its own certificate
                 + "".join("%s {\n\tredir https://%s{uri} permanent\n}\n" % (alias, cfg["site"])
                           for alias in cfg.get("site_redirects", [])))

    if not args.no_releases and os.path.isdir(os.path.join(ROOT, "dist", "client")):
        stage_releases(os.path.join(STAGE, "client"))
    if web:
        build_website(cfg, args)


def dotnet_publish(project, dest):
    # Debug, as Run Server.bat builds: Optimize is on for WorldServer and Shared in Debug too
    run(["dotnet", "publish", os.path.join(ROOT, "source", project, project + ".csproj"), "-c", "Debug",
         "-r", "linux-x64", "--self-contained", "false", "-o", dest, "-v", "q", "--nologo"])


def stage_world(cfg):
    """source/WorldServer for linux-x64 in build/vps/bundle/worldserver, wServer.json set to the
    ports and the game's address."""
    ports = cfg["ports"]
    dest = os.path.join(STAGE, "worldserver")
    dotnet_publish("WorldServer", dest)

    def world(d):
        d["dbInfo"]["port"] = ports["redis"]
        d["serverInfo"]["port"] = ports["world"]
        d["serverInfo"]["address"] = cfg["public_address"]
    shutil.copyfile(os.path.join(ROOT, "source", "WorldServer", "wServer.json"), os.path.join(dest, "wServer.json"))
    set_json(os.path.join(dest, "wServer.json"), world)


def ssh_host(machine):
    """The host part of a machine's ssh (root@169.58.244.146 -> 169.58.244.146)."""
    return machine["ssh"].rpartition("@")[2]


def site_pages():
    """The Caddyfile lines that serve the website's files: the pages that moved (website/moved.txt)
    as permanent redirects, so search engines and old links find the new ones; files asked for with
    their build's ?v= kept by browsers for a year (a new build asks for new ones), and the pages
    themselves checked for a newer one each time; and 404.html for an address with nothing behind it."""
    with open(os.path.join(ROOT, "website", "moved.txt"), encoding="utf-8") as f:
        moved = [line.split() for line in f if line.strip() and not line.startswith("#")]
    return ("".join("\tredir %s %s permanent\n" % (old, new) for old, new in moved)
            + "\thandle {\n"
              "\t\troot * %(root)s/site\n"
              "\t\t@versioned {\n\t\t\tquery v=*\n\t\t\tfile\n\t\t}\n"
              "\t\theader @versioned Cache-Control \"public, max-age=31536000, immutable\"\n"
              "\t\t@page {\n\t\t\tpath */ *.html\n\t\t\tnot query v=*\n\t\t}\n"
              "\t\theader @page Cache-Control no-cache\n"
              "\t\tfile_server\n"
              "\t}\n"
              "\thandle_errors {\n"
              "\t\t@missing expression {http.error.status_code} == 404\n"
              "\t\thandle @missing {\n"
              "\t\t\troot * %(root)s/site\n"
              "\t\t\trewrite * /404.html\n"
              "\t\t\tfile_server\n"
              "\t\t}\n"
              "\t}\n" % {"root": REMOTE})


def build_site(cfg, stage):
    web = website(cfg)
    run([sys.executable, os.path.join(ROOT, "tools", "build_site.py"),
         "--name", cfg.get("site_name") or "Do Damage", "--url", "https://%s/" % web["site"],
         "--out", os.path.join(stage, "site")])


def build_website(cfg, args):
    """The website machine's bundle (deploy/remote/install-site.sh): the website and its Caddy, the
    Discord bot, and with website.testing the admin-only Testing world server. Built after the game's
    bundle, whose world server it reuses."""
    web = cfg["website"]
    if os.path.exists(SITE_STAGE):
        shutil.rmtree(SITE_STAGE)
    os.makedirs(SITE_STAGE)
    build_site(cfg, SITE_STAGE)
    game = cfg["site"]
    discord_env(cfg, SITE_STAGE, releases="https://%s/api/client/windows/latest.json" % game)
    for name in ("bot.py", "dodmg.py", "requirements.txt"):
        copy_lf(os.path.join(ROOT, "tools", "discord", name), os.path.join(SITE_STAGE, "tools", "discord", name))
    for name in ("install-site.sh", "keys-only-ssh.sh"):
        copy_lf(os.path.join(HERE, "remote", name), os.path.join(SITE_STAGE, "deploy", name))
    units = ["bsk-discord.service"]

    # The website at the root. Browser play is the game machine's (/play there, so the game never
    # crosses this machine); /api and /ws are forwarded there for desktop clients built for this
    # address until they update, and for the website's own server status.
    write_lf(os.path.join(SITE_STAGE, "Caddyfile"),
             "# Written by deploy/deploy.py: the website; the game is at https://%(game)s.\n"
             "%(site)s {\n"
             "\tencode zstd gzip\n"
             "\trewrite /realmdex/stats /api/realmdex/stats\n"
             "\tredir /play https://%(game)s/play/\n"
             "\t@play path /play/*\n"
             "\tredir @play https://%(game)s{uri}\n"
             "\t@game path /api/* /ws/*\n"
             "\thandle @game {\n"
             "\t\treverse_proxy https://%(game)s {\n"
             "\t\t\theader_up Host %(game)s\n"
             "\t\t\tstream_close_delay 3h\n"
             "\t\t}\n"
             "\t}\n"
             "%(pages)s"
             "}\n"
             # the oldest desktop clients sign in over plain http on the account port: forwarded
             # to the game's, whose server list then sends them straight to its world servers
             "http://:%(account)d {\n"
             "\treverse_proxy http://%(game)s:%(account)d\n"
             "}\n" % {"site": web["site"], "game": game, "pages": site_pages(), "account": cfg["ports"]["account"]}
             + "".join("%s {\n\tredir https://%s{uri} permanent\n}\n" % (alias, web["site"])
                       for alias in web.get("site_redirects", [])))

    if web.get("testing"):
        stage_testing(cfg, args)
    for name in units:
        copy_lf(os.path.join(HERE, "systemd", name), os.path.join(SITE_STAGE, "deploy", "systemd", name))


def stage_testing(cfg, args):
    """Testing in the website machine's bundle: the game's world server (build/vps/bundle/worldserver),
    admin-only, on the game's Redis through the tunnel (local port redis + 1, so it never meets a
    Redis of that machine's own), with its units, tools and bsk.env."""
    web = cfg["website"]
    ports = cfg["ports"]
    shutil.copytree(os.path.join(STAGE, "worldserver"), os.path.join(SITE_STAGE, "worldserver"))

    def testing(d):
        d["serverInfo"]["name"] = "Testing"
        d["serverInfo"]["adminOnly"] = True
        d["serverInfo"]["address"] = web["testing"]
        d["serverSettings"]["realmsKey"] = "realms:Testing"
        d["serverSettings"]["sendPlayersTo"] = "%s:%d" % (cfg["public_address"], ports["world"])
    set_json(os.path.join(SITE_STAGE, "worldserver", "wServer.json"), testing)
    for name in ("world_proxy.py", "rolling_restart.py"):
        copy_lf(os.path.join(ROOT, "tools", name), os.path.join(SITE_STAGE, "tools", name))
    # Testing's Redis is the tunnel, not a bsk-redis of this machine's
    with open(os.path.join(HERE, "systemd", "bsk-world.service"), encoding="utf-8") as f:
        unit = f.read().replace("\r\n", "\n")
    unit = unit.replace("Wants=bsk-redis.service", "Wants=bsk-redis-tunnel.service")
    unit = unit.replace("After=network.target bsk-redis.service bsk-account.service",
                        "After=network.target bsk-redis-tunnel.service")
    write_lf(os.path.join(SITE_STAGE, "deploy", "systemd", "bsk-world.service"), unit)
    write_lf(os.path.join(SITE_STAGE, "bsk.env"),
             "# Written by deploy/deploy.py from %s: Testing, on this machine.\n"
             "BSK_PUBLIC_ADDRESS=%s\nBSK_REDIS_PORT=%d\nBSK_WORLD_PORT=%d\nBSK_TRUSTED_GATEWAYS=%s\n"
             % (os.path.basename(args.config), web["testing"], ports["redis"] + 1, ports["world"], web["game_address"]))
    write_lf(os.path.join(SITE_STAGE, "deploy", "systemd", "bsk-redis-tunnel.service"),
             "# Written by deploy/deploy.py: Testing reaches the game's Redis through this SSH tunnel\n"
             "# (127.0.0.1:%(local)d here). On the game machine the bsk-tunnel user's key may only\n"
             "# forward to its 127.0.0.1:%(redis)d (docs/deploying.md, \"Two machines\").\n"
             "[Unit]\nDescription=betterSkillys Redis tunnel to the game machine\n"
             "After=network-online.target\nWants=network-online.target\nBefore=bsk-world.service\n"
             "ConditionPathExists=%(r)s/.ssh/redis_tunnel\n\n"
             "[Service]\nUser=bsk\n"
             "ExecStart=/usr/bin/ssh -N -i %(r)s/.ssh/redis_tunnel -o UserKnownHostsFile=%(r)s/.ssh/known_hosts"
             " -o StrictHostKeyChecking=yes -o BatchMode=yes -o ExitOnForwardFailure=yes"
             " -o ServerAliveInterval=10 -o ServerAliveCountMax=3"
             " -L 127.0.0.1:%(local)d:127.0.0.1:%(redis)d bsk-tunnel@%(game)s\n"
             "Restart=always\nRestartSec=3\n\n[Install]\nWantedBy=multi-user.target\n"
             % {"local": ports["redis"] + 1, "redis": ports["redis"], "r": REMOTE, "game": web["game_address"]})
    # what Testing runs, for --status: a pull request's build (BSK_TESTING_LABEL, from
    # .github/workflows/testing.yml) or the commit
    _, commit = git("rev-parse", "--short=10", "HEAD")
    label = os.environ.get("BSK_TESTING_LABEL") or "commit %s" % commit
    write_lf(os.path.join(SITE_STAGE, "testing.txt"), "%s, built %s\n" % (label, time.strftime("%Y-%m-%d %H:%M UTC", time.gmtime())))


def build_testing(cfg, args):
    """--testing-only: the website machine's bundle with only Testing (install-site.sh --testing-only)."""
    for stage in (STAGE, SITE_STAGE):
        if os.path.exists(stage):
            shutil.rmtree(stage)
    os.makedirs(SITE_STAGE)
    stage_world(cfg)
    stage_testing(cfg, args)
    copy_lf(os.path.join(HERE, "remote", "install-site.sh"), os.path.join(SITE_STAGE, "deploy", "install-site.sh"))


def discord_link_secret():
    """What the Discord bot and the account server share for linked accounts (docs/discord.md,
    "Linked accounts"): BSK_LINK_SECRET from deploy/discord.local.env, else made from the bot's token
    there, as the bot makes it (tools/discord/dodmg.py). '' without that file."""
    local = os.path.join(HERE, "discord.local.env")
    if not os.path.exists(local):
        return ""
    spec = importlib.util.spec_from_file_location("dodmg", os.path.join(ROOT, "tools", "discord", "dodmg.py"))
    dodmg = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(dodmg)
    return dodmg.link_secret(dodmg.load_env(local))


def paypal_settings():
    """The gold store's PayPal settings (serverSettings.paypal) from deploy/paypal.local.json
    (git-ignored; deploy/paypal.example.json shows them), or None without that file. It must
    have a client id and secret: a store half set up is refused here rather than on the server."""
    local = os.path.join(HERE, "paypal.local.json")
    if not os.path.exists(local):
        return None
    with open(local, encoding="utf-8-sig") as f:
        cfg = json.load(f)
    cfg = {k: v for k, v in cfg.items() if not k.startswith("_")}
    if not cfg.get("clientId") or not cfg.get("secret"):
        sys.exit("deploy/paypal.local.json needs a clientId and a secret (docs/website.md, \"Gold store\")")
    if cfg.get("mode", "sandbox") not in ("sandbox", "live"):
        sys.exit("deploy/paypal.local.json: mode is \"sandbox\" or \"live\"")
    # never the keys or the payee's address: GitHub's deploy logs are public
    print("gold store: PayPal %s" % cfg.get("mode", "sandbox"))
    return cfg


def discord_env(cfg, stage, releases=None):
    """The Discord bot's settings (docs/discord.md): deploy/discord.local.env, with where
    the releases and the site are on the server. Without that file there's no discord.env in the
    bundle, and install.sh leaves the bot as it is. releases: the published latest.json's address
    when it's on another machine (the website machine's bot reads the game's over https)."""
    releases = releases or "%s/dist/client/windows/latest.json" % REMOTE
    site = website(cfg)["site"]
    # install-site.sh puts these in the bot's settings already there when there's no discord.env
    write_lf(os.path.join(stage, "discord-where.env"), "BSK_RELEASES=%s\nBSK_SITE=%s\n"
             % (releases, "https://" + site if site else ""))
    local = os.path.join(HERE, "discord.local.env")
    if not os.path.exists(local):
        print("discord: no deploy/discord.local.env, leaving the bot as it is")
        return
    with open(local, encoding="utf-8-sig") as f:
        lines = [l.rstrip() for l in f if l.split("=", 1)[0].strip() not in ("BSK_RELEASES", "BSK_SITE", "DISCORD_STATE")]
    lines += ["BSK_RELEASES=%s" % releases,
              "BSK_SITE=%s" % ("https://" + site if site else ""),
              "DISCORD_STATE=%s/discord/state.json" % REMOTE]
    write_lf(os.path.join(stage, "discord.env"), "\n".join(lines) + "\n")


def add_data(folder):
    dest = os.path.join(STAGE, "redis-data")
    if os.path.exists(dest):
        shutil.rmtree(dest)
    os.makedirs(dest)
    found = False
    for name in ("dump.rdb", "appendonly.aof", "appendonlydir"):
        src = os.path.join(folder, name)
        if os.path.isdir(src):
            shutil.copytree(src, os.path.join(dest, name))
            found = True
        elif os.path.isfile(src):
            shutil.copy2(src, dest)
            found = True
    if not found:
        sys.exit("no dump.rdb or appendonly.aof in %s" % folder)


def pack(stage=STAGE, bundle=BUNDLE):
    def norm(info):
        info.uid = info.gid = 0
        info.uname = info.gname = "root"
        if info.isdir():
            info.mode = 0o755
        else:
            executable = info.name.startswith("bin/") or info.name.endswith(".sh")
            info.mode = 0o755 if executable else 0o600 if info.name == "discord.env" else 0o644
        return info
    with tarfile.open(bundle, "w:gz", compresslevel=6) as tar:
        for name in sorted(os.listdir(stage)):
            tar.add(os.path.join(stage, name), arcname=name, filter=norm)
    print("bundle: %s (%.1f MB)" % (os.path.relpath(bundle, ROOT), os.path.getsize(bundle) / 1e6))


def remote(cfg, script, stdin=None, stdout=None):
    """Runs a bash script as root on the server."""
    if cfg["target"] == "wsl":
        # -e: run bash directly (with --, wsl hands the line to a shell first, which expands $)
        cmd = ["wsl", "-d", cfg["wsl"], "-u", "root", "-e", "bash", "-c", script]
    else:
        quoted = "'" + script.replace("'", "'\\''") + "'"
        root = cfg["ssh"].split("@")[0] == "root"
        cmd = ["ssh"] + cfg["ssh_options"] + [cfg["ssh"], ("bash -c " if root else "sudo bash -c ") + quoted]
    print(">", script if len(script) < 200 else script[:200] + "...", flush=True)
    if stdin is None:
        return subprocess.run(cmd, stdout=stdout).returncode
    with open(stdin, "rb") as f:
        return subprocess.run(cmd, stdin=f, stdout=stdout).returncode


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--config", default=os.path.join(HERE, "vps.local.json"))
    ap.add_argument("--skip-build", action="store_true", help="upload build/vps/bundle as it is")
    ap.add_argument("--no-releases", action="store_true", help="leave out dist/client (desktop client releases)")
    ap.add_argument("--no-publish", action="store_true", help="don't publish the desktop client, even if it changed")
    ap.add_argument("--import-data", metavar="DIR", help="also copy this Redis data folder (first install)")
    ap.add_argument("--force-data", action="store_true", help="with --import-data: replace data already there")
    ap.add_argument("--status", action="store_true", help="only show the services' state")
    ap.add_argument("--fetch-from-server", action="store_true",
                    help="first copy the server's client releases and website downloads into dist/ (CI)")
    ap.add_argument("--publish-only", action="store_true",
                    help="publish the desktop client if it changed, then stop (no build, no upload)")
    ap.add_argument("--client-only", action="store_true",
                    help="publish the desktop client if it changed and upload only it and the website")
    ap.add_argument("--force-client", action="store_true",
                    help="with --client-only: upload the releases and the website even if nothing was published")
    ap.add_argument("--testing-only", action="store_true",
                    help="build only the world server and install it as Testing on the website machine"
                         " (pull requests; docs/deploying.md, \"Pull requests on Testing\")")
    ap.add_argument("--dry-run", action="store_true", help="build and pack, but don't touch the server")
    ap.add_argument("--retire-game", action="store_true",
                    help="with a website machine: stop and mask its own Redis, account server, gateways and"
                         " backups first (the move to two machines, once; docs/deploying.md, \"Two machines\")")
    args = ap.parse_args()
    if not os.path.exists(args.config):
        sys.exit("no %s: copy deploy/vps.example.json there and fill it in" % args.config)
    cfg = load_config(args.config)

    if args.status:
        web = cfg.get("website")
        if web:
            print("== the website machine (%s)" % web["ssh"], flush=True)
            remote(web, "systemctl --no-pager --lines=0 status caddy bsk-discord bsk-redis-tunnel bsk-world"
                        " | grep -E '[.]service - |^ *Active'; [ -f %(r)s/worldserver/wServer.json ] &&"
                        " runuser -u bsk -- python3 %(r)s/tools/rolling_restart.py status;"
                        " [ -f %(r)s/testing.txt ] && echo \"Testing runs: $(cat %(r)s/testing.txt)\"; true" % {"r": REMOTE})
            print("== the game machine (%s)" % cfg["ssh"], flush=True)
        sys.exit(remote(cfg, "systemctl --no-pager --lines=0 status bsk-redis bsk-account bsk-world 'bsk-gateway@*' caddy bsk-discord"
                             " | grep -E '[.]service - |^ *Active'; runuser -u bsk -- python3 %(r)s/tools/rolling_restart.py status;"
                             " . %(r)s/bsk.env; echo \"active gateway slot: $(cat %(r)s/gateway/active 2>/dev/null)\";"
                             " p=$BSK_GATEWAY_PORT; for s in a b c; do"
                             " h=$(curl -s --max-time 2 http://127.0.0.1:$p/healthz) && echo \"gateway slot $s (port $p): $h\"; p=$((p + 1)); done"
                        % {"r": REMOTE}))
    if args.testing_only:
        web = cfg.get("website") or {}
        if not web.get("testing"):
            sys.exit("%s: --testing-only needs website.testing (the website machine runs Testing)" % args.config)
        build_testing(cfg, args)
        pack(SITE_STAGE, SITE_BUNDLE)
        if args.dry_run:
            print("dry run: nothing sent to the server")
            return
        print("== Testing, on the website machine (%s)" % web["ssh"], flush=True)
        upload_and_install(web, "install-site.sh --testing-only", SITE_BUNDLE)
        return
    if args.fetch_from_server:
        fetch_from_server(cfg, downloads=not args.publish_only)
    elif not args.dry_run and not args.skip_build and not args.no_releases:
        sync_releases(cfg)
    if args.publish_only or args.client_only:
        published = publish_client(cfg)
        if os.environ.get("GITHUB_OUTPUT"):
            with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as f:
                f.write("published=%s\n" % ("true" if published else "false"))
        if args.publish_only:
            return
        if not published and not args.force_client:
            print("nothing to upload (--force-client uploads the releases and the website anyway)")
            return
        build_client_bundle(cfg)
        pack()
        if cfg.get("website"):
            pack(SITE_STAGE, SITE_BUNDLE)
        if not args.dry_run:
            upload_and_install(cfg, "install-client.sh")
            if cfg.get("website"):
                upload_and_install(cfg["website"], "install-client.sh", SITE_BUNDLE)
        return
    if not args.skip_build:
        if not (args.no_publish or args.no_releases):
            publish_client(cfg)
        else:
            change = os.path.isdir(os.path.join(ROOT, "dist", "client")) and client_change()
            if change:
                note = change[2] + ", but it isn't being published: players keep that release until it is"
                print(("::warning::" if os.environ.get("GITHUB_ACTIONS") else "") + note, flush=True)
        build(cfg, args)
    elif not os.path.isdir(STAGE):
        sys.exit("nothing built yet: run without --skip-build")
    if args.import_data:
        add_data(args.import_data)
    elif os.path.exists(os.path.join(STAGE, "redis-data")):
        shutil.rmtree(os.path.join(STAGE, "redis-data"))
    pack()
    if cfg.get("website"):
        pack(SITE_STAGE, SITE_BUNDLE)
    if args.dry_run:
        print("dry run: nothing sent to the server")
        return

    flags = (" --import-data" if args.import_data else "") + (" --force-data" if args.force_data else "")
    upload_and_install(cfg, "install.sh" + flags)
    if cfg.get("website"):
        # after the game's: the website forwards to it, and Testing uses its Redis
        print("== the website machine (%s)" % cfg["website"]["ssh"], flush=True)
        upload_and_install(cfg["website"], "install-site.sh" + (" --retire-game" if args.retire_game else ""), SITE_BUNDLE)


def upload_and_install(cfg, install, bundle=BUNDLE):
    """Unpacks the bundle into /opt/bsk/incoming and runs deploy/<install> from it. One deploy at a
    time on the server, whoever runs it (a PC or GitHub Actions): the upload and the install hold
    a lock together, so a second deploy waits for the first to finish."""
    incoming = REMOTE + "/incoming"
    script = ("set -e; mkdir -p %(r)s; exec 9>%(r)s/deploy.lock;"
              " flock -w 1800 9 || { echo 'another deploy is still running' >&2; exit 1; };"
              " rm -rf %(i)s; mkdir -p %(i)s; tar xzf - -C %(i)s; bash %(i)s/deploy/%(s)s </dev/null"
              % {"r": REMOTE, "i": incoming, "s": install})
    code = remote(cfg, script, bundle)
    if code:
        sys.exit("the deploy failed (%d): see the output above" % code)


def build_client_bundle(cfg):
    """--client-only: the published client releases and the website (whose download is the new
    release), for deploy/remote/install-client.sh. The servers and the gateway stay as they are.
    With a website machine, the releases go to the game's and the website to that one."""
    for stage in (STAGE, SITE_STAGE):
        if os.path.exists(stage):
            shutil.rmtree(stage)
    os.makedirs(STAGE)
    stage_releases(os.path.join(STAGE, "client"))
    site_stage = SITE_STAGE if cfg.get("website") else STAGE
    os.makedirs(site_stage, exist_ok=True)
    build_site(cfg, site_stage)
    for stage in {STAGE, site_stage}:
        for name in ("install-client.sh", "add-releases.sh"):
            copy_lf(os.path.join(HERE, "remote", name), os.path.join(stage, "deploy", name))


if __name__ == "__main__":
    main()
