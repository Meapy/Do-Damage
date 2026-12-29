# betterSkillys: working notes

A Realm of the Mad God private server (C#, .NET 8) and its client (Rust), for a small group of players.
Players know it as **Do Damage**; `betterSkillys` is the repository's and the code's name. Read the
guide for what you change:

| Guide | For |
|---|---|
| [source/AGENTS.md](source/AGENTS.md) | the servers: build, tests, worlds, content, behaviours, Redis |
| [client-rs/AGENTS.md](client-rs/AGENTS.md) | the client (desktop and browser), its languages, the gateway |
| [docs/testing.md](docs/testing.md) | trying a change in the game: test stacks, the bot, scripted runs, pitfalls |
| [docs/deploying.md](docs/deploying.md) | the two VPSes, deploys, GitHub Actions, Testing |
| [docs/website.md](docs/website.md) | the website, the wiki, the gold store, the staff dashboard |
| [docs/discord.md](docs/discord.md) | the Discord bot and linked accounts |
| [SETUP-LOCAL.md](SETUP-LOCAL.md) | a copy of the game on this PC, Docker, ranks, the code's history |
| [docs/changes/](docs/changes/) | what each change did, why and where it lives, a file a month |
| [docs/plans/](docs/plans/) | the designs of larger features, all built |

`assets/` holds the one copy of the game's art, fonts, translations and XML that the servers, the
client and the wiki read. A new file is listed in `assets/manifest.json` by hand, a line an entry (a
test finds what's missing).

## What runs where

Two Ubuntu 24.04 VPSes with systemd services, installed together by one deploy.

| Machine | Part | Port |
|---|---|---|
| **Game**, play.dodmg.com (91.90.80.8) | Caddy: browser play at `/play/`, `/api` and `/ws` to the gateway | 80, 443 |
| | Gateway (`bsk-gateway@a`/`b`/`c`): one slot takes new players, another may be handing over | 8095-8097, local |
| | Account server (`bsk-account`), open for older desktop clients | 8080 |
| | World proxy and servers (`bsk-world`): **Europe 2**, the main server | 2051 (slots 12051 / 22051, local) |
| | Redis (`bsk-redis`), data in `/opt/bsk/redis/data`; `bsk-backup.timer` | 6379, local |
| **Website**, dodmg.com (169.58.244.146) | Caddy: the website; forwards `/api`, `/ws` and 8080 for older clients. Its host pauses: nothing latency-sensitive here | 80, 443, 8080 |
| | Discord bot (`bsk-discord`) | none |
| | **Testing** (`bsk-world`, `bsk-redis-tunnel`): admin-only, on the game's live Redis; each pull request's world server goes here | 2051 |

The website machine's old Redis, account server and gateways are masked: their data isn't live.

**This PC:** the old live servers are stopped; `source/Redis/data` is the test copy (2026-10-16), not
live. Isolated test servers use 6380 / 8081 / 2052, slot N adding N (`tools/testclient/iso_stack.py`,
under `build/iso*/`). Another server here uses 8888, 2050 and 843: don't take those ports.
`tools/update_relay.py` may run on 8080. `Run Server.bat` starts a copy on the old data, so it asks
first. Never run test copies under the live process names (`redis-server.exe`, `App.exe`,
`WorldServer.exe`). `world_proxy.py` and `rolling_restart.py` must work on Windows and Linux.

## Ground rules

- **Real people play on the live servers.** A deploy, publish or restart is the owner's call: ask
  first, every time, unless they just asked for it. Test on an isolated stack.
  - A deploy (each merge to `main`) kicks nobody.
  - Restarting `bsk-world` kicks everyone (saved first).
  - Restarting a gateway slot or Caddy drops nearly everyone on it; the client takes them back to the
    Nexus by itself.
- **Stopping a world server** saves everyone on Ctrl+C (Windows) or SIGTERM (Linux). `taskkill /F`
  (what `rolling_restart.py stop` uses on Windows) skips the save; from a script, attach to its
  console and send Ctrl+C (`AttachConsole`, `GenerateConsoleCtrlEvent`).
- **Never drive a player's window** ("Do Damage"). Test with the client's scripted flags, in its own
  window, on an isolated stack. In game, test only what the tests and builds can't show, in one run.
- **Client and server ship together** when a message changes. Keep old clients working with a new
  server where possible, and say in the commit which side needs redeploying.
- **Client releases** are published by the deploy only, signed with the `CLIENT_UPDATE_KEY` secret.
  The other copy is the main checkout's `build/client-update.key`. Publishing from a worktree or a
  fresh clone makes a new key and strands every player: never do it.
- **Releases post to Discord** once per version, pinging people. Tests never post: publish test
  releases with `--publish-to`, try the bot with `bot.py --dry-run` or in a private channel deleted after.
- **Secrets** stay in git-ignored files (`*.local.txt`, `deploy/*.local.json`,
  `deploy/discord.local.env`, `build/`, `~/.ssh/dodmg_ed25519`) and GitHub's secrets; never print
  them in a workflow (the logs are public). Never sign in with a password pasted into a chat: ask the
  owner for a key.
- **Content is edited in place:** the XML, maps and C# are the source, but for a file whose first line
  says "Generated by tools/<script>": change that script and rerun it. In docs and player text never
  call content Doomed Realms' ("the newer classes", "the minigames"); leave the `Doomed` names in
  code, files and Redis keys.
- **DNS** for dodmg.com is at Register365 with a one-day TTL: check several resolvers before relying
  on a change.

## What goes with a change, in the same commit

- **Changelog:** what players can notice gets a line in [client-rs/CHANGELOG.md](client-rs/CHANGELOG.md)
  under `## Unreleased`, in its `### ` group, in plain words for players, summed up with what's there.
  Publishing renames the section, so hold back lines that aren't live yet.
- **Change notes:** an entry at the top of this month's file in `docs/changes/` when behaviour or
  content changes. Search those files by name before changing something old.
- **PR-BODY.md:** its part for the release ("Git", below).
- **Languages:** the client's text goes through `tr` / `tf!` / `tn!` with a translation in every
  `client-rs/app/lang/*.json`; new names, speech and server lines get theirs in `assets/lang/*.json`
  (`python tools/lang_content.py --missing`). See client-rs/AGENTS.md, "Languages".
- **Wiki:** build it (`python tools/build_wiki.py --out <scratch folder>`), read the pages the change
  touches, fix the generator when it misses the change, and edit the guides (`website/wiki/*.md`). A
  renamed or dropped page goes in `website/moved.txt`. See docs/website.md, "Wiki".
- **Guides:** they say how things are now. Change what your change made untrue, and write down testing
  pitfalls in docs/testing.md, folded into the note they belong with.

## Git

- **`main` gets one squashed commit per released version**, through a pull request; nothing else.
- **Collecting work:** finished work goes into the next version's branch, `release/<version>`, named
  for the version after `main`'s newest "Release x.y.z" commit (`git branch --list 'release/*'`;
  older ones may linger and take nothing). With none, create it from `main` and reset PR-BODY.md to
  the title line, `## For players`, `## Details` and `## Checks`.
- **[PR-BODY.md](PR-BODY.md)** is the release's pull request body, **at most 65,536 characters**
  (GitHub refuses a longer one), so write briefly. For players: the piece in its group. Details: a `### ` part
  a piece: what and why, main files, which side redeploys, who is disconnected, Redis data, what the
  owner must do, what's not done. Checks: how it was tested and what wasn't.
- **Worktrees:** sessions work under `.claude/worktrees/`, rebase onto the release branch (keeping both
  sides' notes), then fast-forward it: `git -C <main checkout> merge --ff-only <branch>` when the main
  checkout has it checked out, else `git -C <main checkout> fetch . <branch>:release/<version>`
  (`fetch` into a checked-out branch leaves its files stale). A hook stops edits into the main
  checkout from a worktree.
- **A release squashed mid-session:** `git rebase --onto release/<new> <old release tip>`, then redo
  the PR-BODY.md and CHANGELOG.md parts in the new sections.
- **Clean up once it's in:** check `git status --short` is clean (`__pycache__` and `TODO.MD` don't
  count) and `git merge-base --is-ancestor <branch> release/<version>`, then
  `git -C <main checkout> worktree remove <worktree>` and `branch -D <branch>`. Look at changes rather
  than reach for `--force`. On Windows the folder stays until its session closes.
- **No merge commits**; don't rewrite commits pushed to `origin` unless the owner asks.
- **Another session may be editing the same tree:** stage and commit explicit paths only (never
  `git add -A` or `commit -a`), and check `git status` for changes that aren't yours.
- **Line endings:** the repository stores LF, many working files are CRLF (`core.autocrlf`). Scripts
  that patch text keep each file's own: check with Python (`b"\r\n" in open(f, "rb").read()`), as Git
  Bash's `grep` hides them and its `sed -i` can change them.
- `origin` is [Meapy/Do-Damage](https://github.com/Meapy/Do-Damage), **public**. Never push the local
  branch `full-history`, and never `git merge` the remotes `aurusenth` and `upstream`: copy or
  cherry-pick (SETUP-LOCAL.md, "Code history").
- Commit messages and authors name the change, not the tool that made it.

### Releasing (when the owner asks)

1. `python tools\community_sprites.py check` on the release branch. While it lists sprites approved in
   the Sprite Editor, take them in with `python tools\community_sprites.py apply --commit` (in a
   worktree rebased onto the branch; `rework` fixes the XML), look at them in a `--shot`, and check
   again. One it calls an unchanged copy isn't taken: ask the owner to turn it down in the editor's
   Review tab. Do this before naming the changelog section (`apply` writes under `## Unreleased`).
2. Name the changelog section as players should read it, raise the version (client-rs/AGENTS.md,
   "Versions and updates"), and check the client tests, `python tools\build_site.py`, the server builds and that
   dated events still have their full run.
3. `git push -u origin release/<version>`, check PR-BODY.md against `git log main..release/<version>`
   (the version and what deploys in its first line) and its length, then
   `gh pr create --base main --head release/<version> --body-file PR-BODY.md`.
4. `gh pr merge --squash --delete-branch` (title naming the version), then in the main checkout
   `switch main`, `pull --ff-only`, `branch -D release/<version>`, and remove the worktrees and
   branches it carried.
5. The merge deploys (docs/deploying.md, "Deploying from GitHub"). Watch it with
   `gh run watch --repo Meapy/Do-Damage <id>` (`gh run list --repo Meapy/Do-Damage --workflow Deploy
   --limit 1` names it), then check `https://dodmg.com/api/client/windows/latest.json` names the new
   version. Don't also deploy from the PC. If it fails, fix it on the next release branch; only if
   players need it now, run `python deploy\deploy.py` from the main checkout.

## Tools

- Python 3 (`tools/`, `deploy/`), the .NET 8 SDK (servers), Rust stable with
  `wasm32-unknown-unknown` and `wasm-bindgen-cli` (`client-rs/`), and WSL Ubuntu 24.04 with Rust (the
  Linux gateway).
- **Git Bash** rewrites arguments starting with `/` into Windows paths: prefix `MSYS_NO_PATHCONV=1`
  for slash commands, and give Windows programs `C:/Users/...` paths, not `/c/Users/...`.
- Write long scripts and text full of backticks or quotes to a file and run that, rather than passing
  them through a shell heredoc.
