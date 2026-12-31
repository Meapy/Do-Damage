# The website, the wiki, the gold store and the staff dashboard

`website/` is dodmg.com, built by `python tools\build_site.py` into `build\site`; every deploy builds
and installs it. To look at it here, `.claude/launch.json` has `site`, which serves `build\site` on port
8097 (the server status reads "unavailable" there: nothing answers `/api`).

- **Home page:** the live player count, the 24-hour peak and 7 days of uptime (`/api/app/status`, else
  `/api/app/serverList`), downloads, controls, the two newest versions, and a full changelog page from
  `client-rs/CHANGELOG.md`. The game's name is `site_name` in the VPS config.
- **Downloads** are the zips in `dist\` (`Do-Damage-<os>.zip`).
- **Screenshots:** `website/screenshots/<name>.webp` (1600x900 or 1280x720) and `<name>-small.webp`
  (640x360). Take new ones with the client's `--shot` on an isolated stack, with a test character
  renamed there, so no real login or player shows (docs/testing.md, "Other features"). A guide
  shows one with `image:` in its front matter or `![Title: caption](name)`.
- **Search engines:** `build_site.py --url` (the deploy passes it) writes canonical links, Open Graph
  tags, `sitemap.xml` and `robots.txt`. Titles say "RotMG", which people search for, in 47 letters
  before " | Do Damage wiki"; descriptions stop at about 160.
- **A page renamed or dropped goes in `website/moved.txt`** with the page that took its place: the
  deploy's Caddyfile sends the old address on for good, so its place in Google is kept, and the build
  stops if one points nowhere. Other missing addresses get `404.html`.

## Wiki

`python tools/build_wiki.py --out <folder>` builds it alone. It's the guides for players in
`website/wiki/*.md` and pages generated from the game's data.

- **A guide's front matter:** `title`, `nav` order, `section` of the sidebar, `icon` (an object id drawn
  as its sprite), `summary`, `head` (its search title), `shot` (its picture when shared). Its text takes
  `{{gen:<name>}}` (`GEN` in `wiki_site.py`) and `{{v:...}}` (numbers from the code).
- **The generators:** `tools/wiki_data.py` reads the XML, worlds and drops, `wiki_gear.py` items and
  pets, `wiki_quests.py`, `wiki_pass.py`, `wiki_dps.py` and `wiki_loot.py` theirs, and `wiki_site.py`
  lays the pages out. Item and monster sprites are crops of the client's sheets, found through
  `assets/manifest.json`.
- **Where pets drop** (`tools/wiki_pets.py`, on the dungeon pages and the Pets page) leaves out monsters that leave
  no loot: a `Spawn`'s own after the first ones, `KeepMinions` and `KeepChildren`. A dungeon whose code brings in a
  monster with a pet goes in its `CODE_PLACES`.
- **Lands** (`tools/wiki_lands.py`): who lives where in the realm and what opens there, from the tables the server's
  finder uses (`RealmFinder.cs`). It finds them by their shape in the C#, so after changing how `Realm2Themes`,
  `Realm2Camps`, `Rares` or `LuckyEvents` are written, compare the Lands page with
  `dotnet test source/Tests --filter FullyQualifiedName~RealmFinderTests.ListThem`.
- **Fights and ways through** come from the behaviours (`tools/wiki_behave.py`): it parses each
  monster's `.Init` block, groups its states into phases and words what each does. So:
  - a boss whose fight is in its own C# class (`RuthvenFight`, the Duat's keepers) reads as nothing:
    write it in `DUNGEON_FIGHT_NOTES` in `build_wiki.py`;
  - a new shape of helper may need teaching to it: compare the boss's page before and after;
  - it finds a behaviour by the string in `.Init(E("..."))`, and reads one projectile constant a
    declaration, one to a line;
  - a generated dungeon's monsters come from its fixed `.jm`, so keep a sample layout there.
- **Written by hand in `build_wiki.py`:** `COMMAND_HELP` (the build names any new player command that
  lacks its words) and `BOSS_OVERRIDE` (a boss a script spawns, which no map places).
- **The loot calculator** reads `tools/loot_tables.json`; source/AGENTS.md, "Generators and
  their checks", says how to write it
  again.

## Gold store

Players buy gold at https://dodmg.com/gold.html (`website/gold.html`, `gold.js`) with PayPal or a card.
The account server sells (`App/Controllers/GoldController.cs`, `App/PayPal.cs`,
`Shared/database/GoldStore.cs`): prices are set there, never by the page. It makes the PayPal order,
captures it once the buyer approves, checks the capture's amount, currency, account and pack with
PayPal, and pays the gold in with one Lua script, so an order is paid once however often it's
announced. An online player sees it at once (`WorldServer/core/GoldNews.cs`).

**Setting it up** (until then the page says the store is closed):

1. A PayPal **Business** account, and a REST app under it at https://developer.paypal.com (Sandbox has
   test keys and buyers; Live the real ones).
2. Copy `deploy/paypal.example.json` to `deploy/paypal.local.json` in the main checkout and fill in
   `mode` (`sandbox` or `live`), `clientId`, `secret` and `payeeEmail`. The store sells in euros; leave
   `packs` out for the defaults (`GoldStore.DefaultPacks`). For GitHub's deploys, put the same JSON in
   the `PAYPAL_CONFIG` secret. A deploy without either keeps the server's settings.
3. In the REST app, add the webhook `https://play.dodmg.com/api/gold/paypal-webhook` with
   `CHECKOUT.ORDER.APPROVED` and `PAYMENT.CAPTURE.COMPLETED`, `.PENDING`, `.REFUNDED` and `.REVERSED`.
   It pays orders whose page was closed or whose payment was held, and takes refunded gold back. Its
   body is never trusted: the server looks each event up at PayPal.
4. Deploy, and buy the smallest pack in sandbox before switching `mode` to `live`.

- **Records** (Redis): `gold.order.<id>` (unpaid ones expire after a day, paid ones are the payment
  records: never change one by hand), `gold.orders.<account>`, `gold.capture.<id>`, `gold.sales`,
  `gold.log` (the last 1,000, with buyers' PayPal addresses). The account server logs a "Gold:" line for
  each. A refund takes back what's left of the gold and logs what was spent (`missing`); a partial one is
  only logged.
- **Discounts:** a `GoldDiscount` in `GoldStore.cs` starts once, when an account server that has it first
  starts before its `LastStart`; `gold.discount.<id>` keeps when it ends. To end one early, set that key
  to a past time and restart `bsk-account`.
- **Testing without money:** `python tools\testclient\paypal_mock.py --port 18099`, then
  `iso_stack.py --slot N start --paypal http://127.0.0.1:18099`, then
  `python tools\testclient\gold_store_test.py --account http://127.0.0.1:<account port>` runs the whole
  flow; `dotnet test source\Tests --filter GoldStoreTests` tests the Redis side. On localhost the page
  takes `?mockpay=http://127.0.0.1:18099` for a button that pays at the stand-in.

## Staff dashboard

https://dodmg.com/admin.html (`website/admin.html`, `admin.js`), for accounts with the admin flag or
rank 6. It isn't linked from the website or in its sitemap; the client's main menu shows such accounts a
button. The account server checks the account at sign-in and on every request; the session is an
eight-hour, sliding, HttpOnly, Secure, SameSite=Strict cookie.

| View | From | Shows |
|---|---|---|
| Overview | `StaffCountry`, `FoundUsPoll`, the weekly counters | health, players, the week's activity, dungeons, countries, how players found us (an answer opens who gave it: `#found/<id>`, `found-us`), gold store totals |
| Online | `online` (`StaffOnline`) | who's in the game now, refreshed every 15 s |
| Chat | `chat`, `chat/conversations` (`ChatArchive`) | what's said in the game, PMs included, asked for every 2 s; writes in it too |
| Economy | `economy-players` (`AdminAnalytics`) | fame and gold earned and spent by day, source and player |
| Guilds, Players | `StaffDirectory` | members, characters, balances, activity, purchases, the Realm Pass |

- **It changes only four things:** what it writes in the chat and who is muted (below), reviving a dead character while its account is offline, and giving pass
  tiers or XP (`POST admin-dashboard/pass`; it waits in `pass.given.<account>` until the world server puts
  it on, and can't be taken back). The account server's log names the admin for a pass and for a revive.
- **What a revive takes back:** a character's first revival leaves the account the fame its death paid and the items it
  gave back; every later one takes the last death's back: fame as far as the account still has it, items from the Gift
  Chest or the Marketplace box, else off the character, and the spin's prize if the chest still has it (`CharacterRevival`; the page says what first).
- **Chat:** the world servers put every line on the Redis list `chat.queue` (`ChatManager.Log`, `ChatLog`:
  Local, All, Guild, Party, PMs, the Scrying Glass, help calls; no NPCs, market listings, commands or IPs).
  The account server takes them off each second into `logs/chat/<yyyy-MM-dd>.jsonl` (`ChatService`,
  `ChatArchive`), kept 30 days. Never keep chat in Redis: its backups' git history is for good. PMs aren't in
  the world servers' log files either.
  - `POST admin-dashboard/chat/send` says a line as the admin signed in, to All, their guild, a player in the
    game or one world with players in it (`ChatType.Local`), one a second. It's marked in the archive.
  - `/tell` refuses somebody out of the game, but a player staff wrote to from here can answer them for 24 hours
    (`chat.answer.<staff>.<player>`). The Chat tab's number counts conversations with an answer not yet read in
    that browser.
  - **Mute** beside a line (`chat/mute`, `chat/unmute`, as `/mute` and `/unmute` in the game; `Mutes`): the key
    `mutes:<ip>`, for up to a year or until it's lifted, for everyone at that address but admins. `Channel.Mute`
    tells the world servers (`MuteNews`). Both ends' logs name the admin.
- **The Watch tab** (`watch`, `watched`, `watchSet`, `watchOwn`, `watchMark`, `watchClear`) shows only when the
  account server has the private part, which sends all its words and controls: `admin.js` draws them by kind.
- **It never shows** emails, IPs, notes, PayPal addresses or payment ids.
- **Admins are left out** of its totals: their fame, gold and dungeon clears aren't logged, and the world
  servers leave them out of `WeeklyStats`. They're listed among players and those online, marked.
- **A new source** passed to `UpdateFame`, `UpdateCurrency` or `GiveFame` needs its words in `SOURCES` in
  `website/admin.js`.
- **A new answer to "how did you find us"** goes in `FoundUsPoll.Options` and `OPTIONS` in the client's
  `foundus.rs` (a test compares them); never reuse an id that's been live.
- **Countries** need the GeoLite2 database (docs/deploying.md, "On the VPS"), else players count as
  unknown.
- **Redis:** `admin.economy.<yyyyMMdd>`, `admin.economy.<account>.<yyyyMMdd>`, `admin.dungeons.<yyyyMMdd>`,
  `admin.dungeons.<account>.<yyyyMMdd>` (90 days), and `online.since.<account>` (renewed every 30 s, gone
  after 2 minutes, so a change of world or server keeps the session's time).
- **Guild numbers** are those of the members a guild has now, from before they joined too.
