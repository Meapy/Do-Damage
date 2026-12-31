# Hard Mode characters: plan and progress

A character chosen as Hard Mode at creation plays self-found: no trading, no buying, nothing
out of any vault, no public bags. Death is final. In return its fame counts half again, white
bags drop twice as often, and it earns **Hard Mode marks** that change how the rank star looks.

Decisions taken (the owner can still change them):

1. 1.5x applies to **fame at death** (a "Hard Mode" line at the end of the fame bonuses).
2. **No shops**: a Hard Mode character buys no items, consumables included, but the Backpack
   (2026-12-12) and the Loot Drop Potion (2026-12-16), with one loot boost running at a time.
3. **No "abandon Hard Mode"**: the mode can't be dropped once chosen.
4. The name is **Hard Mode** everywhere players read it.

Tick a box when it is built and tested.

## 1. Server core

- [x] `DbChar.HardMode` (`"hard"`), chosen at creation, never changed.
- [x] CREATE message: an optional flags byte after the skin (bit 0: Hard Mode); older clients
      send none and make normal characters. `Database.CreateCharacter(..., hard)`.
- [x] One place for the rules and their texts: `WorldServer/core/HardModeRules.cs` (numbers in `Shared/resources/HardMode.cs`).
- [x] Trading refused with a Hard Mode character on either side (`RequestTradeHandler`,
      `AcceptTradeMessageHandler`, `ChangeTradeHandler`).
- [x] Marketplace: buying refused (offers, bids, buy orders, market stalls). Selling allowed since
      2.7.10 (listings, auctions, filling buy orders) at `Marketplace.HardModeTaxPercent`, 50% in
      either currency; what it lists and doesn't sell stays its own until it dies
      (`HardModeRules.MarketHolds`).
- [x] Shops refused: merchants, the Gold Store and anything bought (`BuyMessageHandler`).
- [x] Bags: a bag can be tied to one character (`Container.BagChar`). A Hard Mode character's
      loot bags and the bags it drops are tied to it; it takes from and puts into those only.
      No character but it takes from them.
- [x] Storage: nothing taken out of the vault chests, the vault window, gift chests, the Nexus
      vault chests, the guild vault or the special chest, but what it sealed itself in its own
      vault chests (since 2026-12-16) and the rewards it earned itself in its reward chest (since
      2.7.11). Putting in: its own vault chests only.
- [x] Sealing: an item a Hard Mode character puts in the vault is sealed to it
      (`ItemData.Sealed = charId`). No other character takes a sealed item out while that
      character lives; once it dies the seal is gone (checked on taking, so nothing scans Redis).
- [x] The forge and the Enchanter: what it carries only, nothing of the vault, forge storage or
      potion storage (the Realmforge's materials aside); sealed items are safe from other characters'
      forging too.
- [x] Potion storage: putting potions in only; taking out, drinking from it and "max" refused.

## 2. Stakes and rewards

- [x] A section of its own in the vault: its chests stand in their own court, hold only what Hard
      Mode characters put in, and an empty one moves in or out (`HardVault.cs`). Locked items say
      which character locked them.
- [x] One chest of vault space: at most 8 items sealed to a Hard Mode character at once
  (`HardMode.VaultSpace`, `HardModeRules.SealedCount`), two chests' (16) while the account's Realm
  Pass is Gilded (since 2.7.11); `/hardmode` shows how many.
- [x] Rewards of its own (since 2.7.11): what it did all of itself, of quests, First Steps and community
  goals, pays into its reward chest when it claims it (`HardGifts.cs`, `QuestBook.HardChar`,
  `CommunityData.HardEarned`); the rest goes to the account's gift chest.
- [x] The weekly top 10: the Hard Mode characters that earn the most base fame in the champions'
  week (`DbHardModeWeek`, `hardmode:week:<week>`) are paid 100, 75, 75, 50, 50, 40, 30, 20, 10, 10
  gold (10th place given 10 too) by the account server's `ChampionsService`, once
  (`hardmode:paid:<week>`); `/hardmode` shows the board and last week's winners.

- [x] Fame at death x1.5: a "Hard Mode" bonus line after the others (`FameStats`), shown on the
      death screen and in the death-fame preview.
- [x] White bags twice as likely: an item that drops in a white bag (`BagType == 6`) has its own
      chance doubled before boosts (`Loots.cs`), Crucible white bags too.
- [x] Necromantic Relics 1.5 times as likely (`HardMode.RelicMultiplier`, `HardModeRules.DropRate`).
- [x] Pets at half strength: `Pet.Hit`, `Pet.Rated`, `Pet.RatedMs` scaled by the owner's rate.
- [x] Death is final: resurrection items don't save a Hard Mode character.
- [x] No way home: the Crucible and the Battle Arena kill a Hard Mode character for good
      (`HardModeRules.DiesIn`), with a warning on arrival.
- [x] Death spin one tier higher (`Player.DeathSpin`).
- [x] A Hard Mode death is announced in the server's chat.
- [x] `DbDeath`, `DbRecentDeath` carry the Hard Mode flag.

## 3. Hard Mode marks (the star)

Five per class, on a Hard Mode character's base fame: **200 · 1,500 · 4,000 · 8,000 · 20,000**
(ten times the class quests). A class's best Hard Mode base fame is kept in `DbClassStats`
(`HardBest`), counted while the character lives, kept after it dies. The star's colour never
changes; its shape does:

| Reached | The star |
|---|---|
| Any mark | a thin dark-iron rim round its disc |
| A class at 20k (all five) | five iron spikes between the star's points: the Ironclad star |
| Every class at 8k | the rim notched into a crown ring |
| Every class at 20k | a slow sheen running along its edges, in its own colour |

- [x] Marks counted on the server; a player stat (`HardMarks`) so others see the star.
- [x] `Text` and `ChatMsg` carry the marks, so the star in chat matches.
- [x] The outline's metal climbs with the account's marks: iron, bronze (10%), silver (30%),
      gold (60%), platinum (every mark of every class), each with its own effects.
- [x] The account XML: `<HardBest>` per class, `<HardMode/>` per character.

## 4. Client (client-rs)

- [x] Protocol: `Create { .., hard }`, the `HardMarks` stat, the character list's new fields.
- [x] Class page: a Normal / Hard Mode switch above Create, the rules panel, a crimson
      "Create Hard Mode <class>" and a confirmation.
- [x] Character list: a crimson frame and skull on Hard Mode cards; a Hard Mode filter.
- [x] In game: a Hard Mode badge on the HUD; sealed items marked in the vault and their tooltip.
- [x] Stars: the four shapes in `stars.rs`; the tooltip's marks line; the class page's next mark.
- [x] Every new text in every `lang/*.json`.

## 5. Later (not in the first build)

- [x] Account-wide cosmetics for Hard Mode milestones: the wardrobe, each metal reached a dye for
      every character (`/hardmode dye`). (Ironclad skins left for art the owner picks.)
- [x] The Hall of Champions' Hard Mode Week board (`ChampionTab.HardModeWeek`): the week's top 10.
- [x] A Hard Mode tab in Legends (`legends:hard:byFame`) and the website's Hall of Iron (`/fame/hard`).
- [x] Hard Mode quests (one a period, for accounts that play it) and a Hard Mode achievement category.
- [x] Discord post for a Hard Mode death past a fame bar: #hall-of-iron, 1,500 base fame.

## 6. Shipping

- [x] Tests: `source/Tests/HardModeTests.cs`, client tests for the protocol and the marks.
- [x] Server and client builds; one run on an isolated stack.
- [x] `client-rs/CHANGELOG.md`, `website/wiki/hard-mode.md`, PR-BODY.md.
- Both sides redeploy. Old clients keep working (no Hard Mode creation, plain star).
