"""Isolated test servers, next to the live ones and sharing nothing with them.

    python tools/testclient/iso_stack.py start [--fresh-data] [--no-build] [--data-from DIR] [--main-data]
    python tools/testclient/iso_stack.py stop [--take-over]
    python tools/testclient/iso_stack.py status

Redis 6380, account server 8081, world server 2052, all under build/iso/. Build the test client
with --port 8081 to use it.

- --slot N (before the command) runs another, independent stack on ports N higher, under
  build/iso<N>/: slot 1 is Redis 6381, account 8082, world 2053. Use it when another session's
  stack holds slot 0.
- --data-from DIR copies the Redis data from DIR instead of source/Redis/data (a worktree has no
  live data; point it at the main checkout's source/Redis/data).
- --main-data runs Redis on the main checkout's data for this slot (its build/iso<N>/redis), not
  this checkout's: a worktree's stack then has the same accounts and characters as the main
  checkout's, and what's done on either stays (Dev Test.bat uses it; in the main checkout it
  changes nothing). Only one stack holds a slot's ports at a time, so the two never run on that
  data at once. Not with --fresh-data, which would replace the main checkout's data.

- start builds App and WorldServer from the current source into build/iso (the live servers'
  bin folders are locked while they run, and are left alone), sets their ports, and starts them.
- The Redis data is a copy of the live database, made on the first start (or with --fresh-data),
  so test characters and accounts can be changed freely.
- Tester (account 1) is made an admin on each start (rank 6 and the admin flag, in this stack's
  copy only), so scripted runs can use admin commands.
- The world server runs with serverSettings.testStack: every character that enters a world is
  maxed (level 20, stats at their caps, full health and mana) with a Lil' Oryx pet, which heals
  health and mana, so tests never run dry. `start --no-max` leaves characters as they are, to test
  what a new player meets.
- The processes don't use the live servers' image names (App.exe, WorldServer.exe,
  redis-server.exe): Run Server.bat skips starting a server when a process with its name is
  already running, so a test stack with those names would stop the live servers from starting.
- stop only stops the processes this script started (their ids are in build/iso/pids.json), so a
  stack another checkout or worktree started on the same slot keeps running: start then refuses,
  naming what holds the slot's ports, rather than leave a client on that other stack's servers.
  `stop --take-over` stops that other stack too (Dev Test.bat uses it): whatever listens on the
  slot's ports, as long as it's a test stack's (its iso-redis-server.exe, `dotnet App.dll` or
  `dotnet WorldServer.dll`, the world proxy); anything else is named and left alone. Those other
  stacks' world servers are stopped without saving, as stop always does.
- --rolling (with start) puts the world server behind the world proxy, as the live one is: the
  proxy on the world port and world servers on slots a and b (tools/rolling_restart.py, under
  build/iso<N>/live). Try a deploy with `rolling_restart.py --iso N deploy`. stop stops them too.
"""
import argparse
import json
import os
import shutil
import socket
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
SOURCE = os.path.join(ROOT, "source")
ISO = os.path.join(ROOT, "build", "iso")
PIDS = os.path.join(ISO, "pids.json")
REDIS_PORT, APP_PORT, WORLD_PORT = 6380, 8081, 2052
SLOT = 0


def use_slot(slot):
    global ISO, PIDS, REDIS_PORT, APP_PORT, WORLD_PORT, SLOT
    SLOT = slot
    if slot:
        ISO = os.path.join(ROOT, "build", "iso%d" % slot)
        PIDS = os.path.join(ISO, "pids.json")
        REDIS_PORT, APP_PORT, WORLD_PORT = 6380 + slot, 8081 + slot, 2052 + slot


def set_json(path, fn):
    data = json.load(open(path, encoding="utf-8-sig"))
    fn(data)
    json.dump(data, open(path, "w", encoding="utf-8"), indent=2)


def build(project, out):
    subprocess.check_call(["dotnet", "build", os.path.join(SOURCE, project), "-c", "Debug", "-o", out,
                           "-v", "q", "--nologo"])


def running(pid):
    out = subprocess.run(["tasklist", "/FI", "PID eq %d" % pid, "/NH"], capture_output=True, text=True).stdout
    return str(pid) in out


def holder(port):
    """What is listening on a local port: "pid <n>, <program>" (Windows), else "something"."""
    if os.name != "nt":
        return "something"
    ps = ("Get-NetTCPConnection -State Listen -LocalPort %d -ErrorAction SilentlyContinue | Select-Object -First 1 | "
          "ForEach-Object { $p = Get-CimInstance Win32_Process -Filter ('ProcessId=' + $_.OwningProcess); "
          "'pid ' + $_.OwningProcess + ', ' + $p.ExecutablePath + ' (' + $p.CommandLine + ')' }" % port)
    out = subprocess.run(["powershell", "-NoProfile", "-Command", ps], capture_output=True, text=True).stdout.strip()
    return out or "something"


def listener(port):
    """What listens on a local port: (pid, executable, command line), or None (Windows only)."""
    if os.name != "nt":
        return None
    ps = ("Get-NetTCPConnection -State Listen -LocalPort %d -ErrorAction SilentlyContinue | Select-Object -First 1 | "
          "ForEach-Object { $p = Get-CimInstance Win32_Process -Filter ('ProcessId=' + $_.OwningProcess); "
          "'' + $_.OwningProcess + '|' + $p.ExecutablePath + '|' + $p.CommandLine }" % port)
    out = subprocess.run(["powershell", "-NoProfile", "-Command", ps], capture_output=True, text=True).stdout.strip()
    pid, _, rest = out.partition("|")
    if not pid.strip().isdigit():
        return None
    exe, _, cmd = rest.partition("|")
    return int(pid), exe.strip(), cmd.strip()


def test_stack_process(exe, cmd):
    """Whether a process is a test stack's: never a live server, Doomed Realms or anything else."""
    name = os.path.basename(exe).lower()
    low = cmd.lower()
    if name == "iso-redis-server.exe":
        return True
    if name == "dotnet.exe":
        return any(dll in low for dll in ("app.dll", "worldserver.dll"))
    if name.startswith("python"):
        return "world_proxy.py" in low
    return False


def take_over():
    """Stop whatever test stack (another checkout's or worktree's) holds this slot's ports."""
    for name, port in (("Redis", REDIS_PORT), ("account", APP_PORT), ("world", WORLD_PORT)):
        held = listener(port)
        if held is None:
            continue
        pid, exe, cmd = held
        if not test_stack_process(exe, cmd):
            print("%s port %d is held by pid %d, %s (%s): not a test stack's, left running" % (name, port, pid, exe, cmd))
            continue
        subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True)
        print("stopped %s on port %d: pid %d, %s (%s), another checkout's test stack" % (name, port, pid, exe, cmd))
    # the ports free up a moment after their processes go
    for _ in range(20):
        if not ports_taken_quick():
            return
        time.sleep(0.5)


def ports_taken_quick():
    taken = False
    for port in (REDIS_PORT, APP_PORT, WORLD_PORT):
        try:
            socket.create_connection(("127.0.0.1", port), timeout=0.3).close()
            taken = True
        except OSError:
            pass
    return taken


def ports_taken():
    """The stack's ports something already listens on: another checkout's stack on the same slot
    (each checkout's stop only stops its own), whose servers a client would reach instead."""
    taken = []
    for name, port in (("Redis", REDIS_PORT), ("account", APP_PORT), ("world", WORLD_PORT)):
        try:
            socket.create_connection(("127.0.0.1", port), timeout=0.5).close()
            taken.append("%s port %d: %s" % (name, port, holder(port)))
        except OSError:
            pass
    return taken


def start(args):
    if os.path.exists(PIDS) and any(running(p) for p in json.load(open(PIDS)).values()):
        sys.exit("already running (python tools/testclient/iso_stack.py stop)")
    taken = ports_taken()
    if taken:
        sys.exit("slot %d's ports are taken, most likely by a stack started from another checkout or worktree "
                 "(this one's stop only stops its own): stop it there (python tools/testclient/iso_stack.py "
                 "--slot %d stop) or use another --slot.%s" % (SLOT, SLOT, "".join("\n  " + t for t in taken)))
    redis_dir = os.path.join(main_checkout() if args.main_data else ROOT, os.path.relpath(ISO, ROOT), "redis")
    if args.main_data and args.fresh_data and os.path.normcase(redis_dir) != os.path.normcase(os.path.join(ISO, "redis")):
        sys.exit("--fresh-data with --main-data would replace the main checkout's test data: leave one out")
    app_dir = os.path.join(ISO, "app")
    world_dir = os.path.join(ISO, "ws")
    os.makedirs(redis_dir, exist_ok=True)

    if args.fresh_data or not os.path.exists(os.path.join(redis_dir, "appendonly.aof")):
        for name in ("dump.rdb", "appendonly.aof"):
            live = os.path.join(args.data_from or os.path.join(SOURCE, "Redis", "data"), name)
            if os.path.exists(live):
                shutil.copyfile(live, os.path.join(redis_dir, name))
    shutil.copyfile(os.path.join(SOURCE, "Redis", "redis-server.exe"), os.path.join(redis_dir, "iso-redis-server.exe"))
    with open(os.path.join(redis_dir, "redis.conf"), "w") as f:
        f.write("bind 127.0.0.1\nport %d\nprotected-mode yes\ndir ./\ndbfilename dump.rdb\n"
                "appendonly yes\nappendfilename \"appendonly.aof\"\nappendfsync everysec\n" % REDIS_PORT)

    if not args.no_build:
        build(os.path.join("App", "App.csproj"), app_dir)
        if not args.rolling:
            build(os.path.join("WorldServer", "WorldServer.csproj"), world_dir)

    def app_cfg(d):
        d["dbInfo"]["port"] = REDIS_PORT
        d["serverInfo"]["port"] = APP_PORT
        # Its own published client (build_client_rs.py --publish-to build/iso<N>/client).
        d["serverSettings"]["clientFolder"] = os.path.join(ISO, "client")
        # The gold store on a stand-in PayPal (tools/testclient/paypal_mock.py), never the real one
        d["serverSettings"]["paypal"] = ({"clientId": "mock", "secret": "mock", "apiBase": args.paypal}
                                         if args.paypal else {})
    set_json(os.path.join(app_dir, "server.json"), app_cfg)

    def world_cfg(d):
        d["dbInfo"]["port"] = REDIS_PORT
        d["serverInfo"]["port"] = WORLD_PORT
        d["serverInfo"]["address"] = "127.0.0.1"
        # every character maxed, with a Lil' Oryx (Player.TestStackStart)
        d["serverSettings"]["testStack"] = not args.no_max
        # which season's maps play (MapEvents.cs): the calendar's unless one is named
        d["serverSettings"]["mapEvent"] = args.map_event
    if not args.rolling:
        set_json(os.path.join(world_dir, "wServer.json"), world_cfg)

    flags = subprocess.CREATE_NO_WINDOW
    pids = {}
    pids["redis"] = subprocess.Popen([os.path.join(redis_dir, "iso-redis-server.exe"), "redis.conf"], cwd=redis_dir,
                                     stdout=open(os.path.join(redis_dir, "redis.out"), "w"),
                                     stderr=subprocess.STDOUT, creationflags=flags).pid
    time.sleep(2)
    make_tester_admin()
    pids["app"] =subprocess.Popen(["dotnet", "App.dll"], cwd=app_dir,
                                   stdout=open(os.path.join(app_dir, "app.out"), "w"),
                                   stderr=subprocess.STDOUT, creationflags=flags).pid
    if args.rolling:
        json.dump(pids, open(PIDS, "w"))
        subprocess.check_call([sys.executable, os.path.join(ROOT, "tools", "rolling_restart.py"), "--iso", str(SLOT), "up"]
                              + (["--no-build"] if args.no_build else []))
    else:
        pids["world"] = subprocess.Popen(["dotnet", "WorldServer.dll"], cwd=world_dir,
                                         stdout=open(os.path.join(world_dir, "ws.out"), "w"),
                                         stderr=subprocess.STDOUT, creationflags=flags).pid
    json.dump(pids, open(PIDS, "w"))
    print("started", pids, "- Redis %d, account %d, world %d; world log %s"
          % (REDIS_PORT, APP_PORT, WORLD_PORT, os.path.relpath(os.path.join(world_dir, "ws.out"), ROOT)))


def main_checkout():
    """The main checkout's folder (this one's, outside a worktree): where git's common folder is."""
    common = subprocess.run(["git", "rev-parse", "--git-common-dir"], cwd=ROOT, capture_output=True, text=True).stdout.strip()
    if not common:
        sys.exit("--main-data: git couldn't name the main checkout")
    return os.path.dirname(os.path.abspath(os.path.join(ROOT, common)))


def make_tester_admin():
    """Tester (account 1, the throwaway test account) is an admin on every test stack, so admin
    commands (/dungeon, /tq, /empower, /spawn...) work in scripted runs. Only on this stack's own
    copy of the data, and only if the account is there (a fresh database has none yet)."""
    cli = os.path.join(SOURCE, "Redis", "redis-cli.exe")
    if not os.path.exists(cli):
        return
    base = [cli, "-p", str(REDIS_PORT)]
    try:
        # Redis answers LOADING until it has read its data: wait for that first
        for _ in range(60):
            if "LOADING" not in subprocess.run(base + ["ping"], capture_output=True, text=True, timeout=10).stdout:
                break
            time.sleep(0.5)
        if subprocess.run(base + ["exists", "account.1"], capture_output=True, text=True, timeout=10).stdout.strip() != "1":
            print("no account 1 in this stack's data: Tester isn't made an admin")
            return
        subprocess.run(base + ["-x", "hset", "account.1", "admin"], input=b"\x01", capture_output=True, timeout=10)
        subprocess.run(base + ["hset", "account.1", "rank", "6"], capture_output=True, timeout=10)
    except (OSError, subprocess.SubprocessError) as e:
        print("couldn't make Tester an admin:", e)


def strays():
    """Processes still running from this stack's folder that pids.json doesn't list (a world server
    started by hand from build/iso<N>/ws, one that restarted itself as `dotnet WorldServer.dll`, or
    one left by a lost pids.json): (pid, path). They hold its files, so the next build can't replace
    them. Windows only."""
    if os.name != "nt":
        return []
    ps = ("$d = '%s'; Get-CimInstance Win32_Process | Where-Object { "
          "($_.ExecutablePath -and $_.ExecutablePath.StartsWith($d, 'OrdinalIgnoreCase')) -or "
          "($_.Name -eq 'dotnet.exe' -and $_.CommandLine -and $_.CommandLine.IndexOf($d, [StringComparison]::OrdinalIgnoreCase) -ge 0) } | "
          "ForEach-Object { \"$($_.ProcessId)|$($_.CommandLine)\" }" % (os.path.abspath(ISO) + os.sep))
    out = subprocess.run(["powershell", "-NoProfile", "-Command", ps], capture_output=True, text=True).stdout
    listed = set(json.load(open(PIDS)).values()) if os.path.exists(PIDS) else set()
    return [(int(p), path.strip()) for p, _, path in (line.partition("|") for line in out.splitlines())
            if p.strip().isdigit() and int(p) not in listed]


def stop(args):
    if os.path.exists(os.path.join(ISO, "live", "state.json")):
        subprocess.run([sys.executable, os.path.join(ROOT, "tools", "rolling_restart.py"), "--iso", str(SLOT), "stop"])
    if os.path.exists(PIDS):
        for name, pid in json.load(open(PIDS)).items():
            if running(pid):
                subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True)
                print("stopped", name, pid)
        os.remove(PIDS)
    else:
        print("not running")
    for pid, path in strays():
        subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True)
        print("stopped", pid, path, "(not started by this script)")
    if getattr(args, "take_over", False):
        take_over()


def status(_):
    if not os.path.exists(PIDS):
        print("not running")
    else:
        for name, pid in json.load(open(PIDS)).items():
            print(name, pid, "running" if running(pid) else "stopped")
    for pid, path in strays():
        print("also running:", pid, path, "(a world server that restarted itself, or one started by hand)")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--slot", type=int, default=0, help="run stack N, on ports N higher (default 0)")
    sub = ap.add_subparsers(dest="cmd", required=True)
    s = sub.add_parser("start")
    s.add_argument("--fresh-data", action="store_true", help="copy the live database again")
    s.add_argument("--no-max", action="store_true", help="leave characters as they are, not at level 20 with a Lil' Oryx")
    s.add_argument("--map-event", default="", help="play this season's maps whatever the date: Christmas, or none for the everyday ones")
    s.add_argument("--no-build", action="store_true", help="reuse the last build in build/iso")
    s.add_argument("--data-from", help="copy the Redis data from this folder")
    s.add_argument("--main-data", action="store_true",
                   help="use the main checkout's data for this slot (from a worktree: the same accounts and characters)")
    s.add_argument("--rolling", action="store_true", help="the world server behind the world proxy (rolling_restart.py)")
    s.add_argument("--paypal", metavar="URL",
                   help="the gold store's PayPal API: a stand-in such as tools/testclient/paypal_mock.py "
                        "(http://127.0.0.1:18099); without it the store is closed")
    st = sub.add_parser("stop")
    st.add_argument("--take-over", action="store_true",
                    help="also stop another checkout's or worktree's test stack holding this slot's ports")
    sub.add_parser("status")
    args = ap.parse_args()
    use_slot(args.slot)
    {"start": start, "stop": stop, "status": status}[args.cmd](args)


if __name__ == "__main__":
    main()
