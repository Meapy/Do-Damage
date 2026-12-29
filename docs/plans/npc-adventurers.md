# NPC adventurers and First Steps: plan

A small band of named NPCs, the **Lantern Company** (working name), who live in the Nexus and
Realm 2: they stroll, talk to each other, walk into the realm's portal, wander its lands, fight
ordinary monsters slowly, and over hours push an empty realm toward closing. They're there so the
place feels lived in, and never to compete with players or be mistaken for them.

They also lead new players through their first evening, into an Elder dungeon and to a pet of their own: **Part 2**, from section 9.

**Built 2026-12-21** (docs/changes/2026-12.md, "The Lantern Company" and "First Steps"), with every decision below
at its recommendation. One thing changed as it was built: the owner wanted them to act as players do, so
in Realm 2 they are one party that goes from event to event and fights there (section 3). Since
2026-12-22 the minimap shows them, to teleport to. Since 2026-12-23 they play with people rather than
beside them, as the owner asked: they hunt the Godlands, teleport to players near events, come along
into dungeons and Oryx's chain, answer `/help`, heal and shout a little, and may finish a monster a
player has hit (it pays the player). Where the sections below say otherwise, this is what holds.

## Decisions for the owner

The plan assumes the recommended answer; each can change without redoing the rest.

1. **May they close a realm on their own?** Recommended: only one no player has helped with, and
   only while nobody is in it or in a dungeon opened from it (section 4).
2. **Do their kills fill the bar while players are there?** Recommended: a little, at most one
   event's worth in a realm.
3. **The name.** "The Lantern Company": each carries a lit lantern, which also marks them as NPCs
   at a glance. (Not "Wanderers": the Hidden Interregnum's boss is the Wanderer.)

And for the new players' steps (Part 2):

4. **One guide, or a different one each step?** Recommended: a different one, so new players meet the whole
   Company. One guide throughout would be simpler and closer, but the rest stay strangers.
5. **The pet.** Recommended: a lantern of its own with the Lantern Wisp's numbers, which can't be traded. The
   Lantern Wisp itself is a Realm 2 drop and a Realm Pass reward that players sell, so giving one to every
   new account would sink its price (section 13).
6. **Save a new player from death?** Recommended: twice, once on the way to level 20 and once in the Sprite
   Worlds (sections 12 and 14).
7. **Double experience until level 20** for a first character: **decided, yes** (2026-12-21; section 11).
8. **What to do with the version already built.** Recommended: hold it and ship it with the guides (section 18).

## 1. What keeps them from being invasive

These are the rules the code is held to, with a test for each that can be tested.

| Rule | How |
|---|---|
| Never mistaken for a player | Own sprites with a lantern; name in teal with an "NPC" tag where a player's rank star goes; no guild, a minimap dot of their own colour and shape, no health bar |
| Never counted as a player | They're not `Player`s: the portal's count, server status, Discord, event health, events needed and the damage list all count players only |
| Never take a kill | They leave alone any monster a player has hit or stands within 8 tiles of, and break off the moment a player hits theirs |
| Never take or give rewards | Their kills give no experience, loot, fame, quest or pass progress to anyone, and don't count in the weekly statistics |
| Never decide a fight | They fight events, but never take one below half its health, and what they do is on nobody's damage list; they leave camps, guardians and land quests alone; they give no healing or buffs; monsters don't target them, so they can't be used as decoys |
| Never in the way | Nobody collides with them, shots and abilities pass through, and they step aside for a player who stops on them |
| Never spam | Balloons only, never chat lines; at most one balloon every 45 s near a player, none while someone near is in combat |
| Never a crowd | At most 3 in sight of each other; fewer as players arrive, none in a busy realm |
| Can be turned off | An option hides them for you; a server setting and an admin command turn them off for everyone |

A new player's own guide (Part 2) bends some of these for that player alone, and nobody else sees them.

How many are in Realm 2, by the players in it:

| Players | 0-4 | 5-9 | 10-19 | 20+ |
|---|---|---|---|---|
| Adventurers | 5 | 3 | 2 | 0 |

The rest are in the Nexus, at most 3 there; others are "away". They leave only out of sight or
through a portal.

## 2. Who they are

Eight characters, each always the same person, in one place at a time. Someone met on the shore is
later seen in the Nexus, which does more for the feel than numbers would.

| Name | Class look | Manner |
|---|---|---|
| Bram | Knight | The careful one. Counts everybody twice. |
| Tilly | Archer | Everything is the best thing she has ever seen. |
| Old Fenn | Wizard | Forgets which spell it was. |
| Sister Oda | Priest | Worries about people's boots. |
| Pip | Rogue | Found it like that. |
| Dorrin | Warrior | Loud, brave, usually lost. |
| Kestrel | Huntress | Few words, and they're about tracks. |
| Morrow | Necromancer | Cheerful about graves. |

- Each has a favourite land, a friend they pair up with, and 12 to 15 lines: idle, with a friend,
  greeting, after a kill, on seeing an event fall, going home.
- Lines give small true hints now and then (waystones heal, camps exist, `/realm2`), so new players
  get something from them.
- English only, in balloons, as all NPC speech is (client-rs/AGENTS.md, "Languages"). A new player's
  guide is the exception (section 15).

## 3. A day in the life

1. **Nexus** (4 to 8 min): walks between the waypoints, chats, looks at the stalls or the bar.
2. Walks to the Realm 2 portal and goes in; appears on the shore.
3. **Realm**: with the others, as one party. To the nearest event together at a run, shooting what's in
   the way; round its boss, in and out, each with their own weapon; about the place for 20 s once it has
   fallen, with a cheer; then the next. With no event up they stroll, rest, chat and hunt.
4. With no player come to it, they leave an event at half its health: the rest is a player's.
5. They skip ahead on a long way only when no player can see them go or arrive.
6. After 15 to 30 min, back to the Nexus, and another comes.

**Fighting.** Slow on purpose: a god takes one of them about 45 s. Their shots are real to look at
and harmless to players. An event takes the whole party about four minutes to get to half.

## 4. Closing the realm

What the game does today (`RealmManager`, `RealmManager.Score.cs`): Realm 2 closes after 13 events or
more; kills, camps and quests fill in for at most five; at least eight must be beaten. A kill no
player hit counts for nothing (`CountKill` checks `TotalDamage`), so the Company's kills need
their own, capped, way in.

**With a player in the realm, or in a dungeon off it**
- Each of their kills adds 1 to a counter of their own, up to 200 (one event's worth) a realm, inside
  the five-event cap. Eight events must still be beaten.
- They never defeat an event and never cause the last push: the bar waits for a player.

**With nobody there for 10 minutes**
- They beat one running event every 12 minutes, off screen: its monsters leave, it drops nothing and
  opens nothing, the bar moves on.
- **A realm players have helped with** (`_eventHelpers` isn't empty): at most 3 events, and never the
  last one. Nobody who steps out for a dungeon or for the night loses their close or its cache.
- **A realm nobody has helped with**: they may finish it, in about two and three quarter hours, and a
  new one opens. It costs nobody anything, as only players inside get the close's rewards.
- The moment a player enters, this stops.

**News.** One line to the server when they close a realm, none for each event. Closes by them stay out
of the Herald's weekly count (`WeeklyStats.RealmsClosed`).

A side effect to know about: someone may arrive to a realm already far along. The close's cache pays by
events helped with, so there's little to gain by waiting for one, but the "in a realm as it closed"
quest and its pass experience would come a bit easier.

## 5. How it's built

**What they are on the server.** A new `Adventurer : StaticObject` with `Walks = true`, as the market's
walking NPCs are, **not** an `Enemy` as the Nexus villagers are. In a realm that difference matters: a
Scepter's lightning picks its first target without checking for `Invincible`, and poison ignores it
(`Enemy.Damage`, `itsPoison`), so an `Enemy` would soak up abilities and could be killed. Static
objects are also left alone when a land, camp or waystone clears the monsters under it, and when the
realm empties to close.

**Not bots.** Logging in headless clients (`bsk-bot`) would be the quick way to get "players", but they'd
hold accounts and slots, raise event health and events needed, take loot, and show in the player
count: everything section 1 rules out.

| Piece | Where |
|---|---|
| Who's who, where each one is, their lines | `core/adventurers/Company.cs`, `CompanyLines.cs`: one roster a server, locked, as the Nexus and the realm run on different threads; moves between worlds go through `World.Post` |
| The numbers and rules, no game code | `core/adventurers/CompanyRules.cs`: how many, may this monster be fought, what the bar gains, may an event be taken, may the realm close |
| In the realm | `core/adventurers/RealmCompany.cs`, updated by `RealmWorld` beside `RealmManager` |
| In the Nexus | Walkers added to `NexusVillagers` (its paths, bridges and balloons), with the portal as a place to go |
| Walking | Short searches in a 40 by 40 window round them, one a tick at most, over dry ground with no damage; `NexusVillagers.FindPath` is the model |
| Far from players (45 tiles) | No paths, shots or talk; only their timers run |
| Shots | `AllyShootMessage` with the adventurer as owner: today's client already draws it from any object, plays the attack and deals no damage. They follow the "other players' shots" slider |
| Damage | A new `Enemy.Wear(amount)`: health only, no `DamageCounter`, no `Player`. At nothing it sets `GivesNoXp` and dies, so nobody is paid |
| The bar | `RealmManager.Company.cs`: the counter, the empty-realm clock, taking an event, `CloseRealm(byCompany)` |
| Kept across deploys | `CompanyKills`, `CompanyEvents` in `RealmSnapshot` (older servers ignore them). A server handing over (`Draining`) takes no events |
| Off switch | `serverSettings.adventurers` in `wServer.json`; `/company on`, `off`, `status`, `here`, `empty` (acts as if the realm had been empty for 10 minutes, for tests) |

**Client.** New objects (server's and client's XML, `Class` GameObject, `<ShowName/>`, `<NoMiniMap/>`, a
`<Company/>` mark), one sprite sheet, the teal name and "NPC" tag in `view.rs`, and an option in
Gameplay, "NPC adventurers", that hides them with their balloons and shots. The two new texts go in
every `lang/*.json`. World server and client ship together; no message changes.

**Art.** Eight sprites with walk and attack frames in the classes' chunky style, each with the lantern
and a shared teal scarf. This is the largest single piece of work. They are not the class sprites
recoloured: those would read as players.

**Cost.** Five objects and a few short searches. Target: under 0.2 ms a tick, read from "Tick stats".

## 6. Steps

Each step can ship by itself, and stopping after any of them leaves something whole.

### Step 1: they're about (looks only, no effect on play)
- [x] `Company`, `CompanyRules`, the eight characters and their lines
- [x] Sprites, XML on both sides, the name and tag, the option, translations
- [x] Nexus strolls, going in by the portal, realm beats, balloons, numbers by player count
- [x] Server setting and `/company`

### Step 2: they lead new players
- [x] First Steps with the Company: parts A to E in section 20

### Step 3: they fight
- [x] Choosing a monster (`Enemy.Wear` comes with step 2), breaking off for a player, shots
- [x] Cheering an event, and since fighting it

### Step 4: they move the realm on
- [x] The kills' share of the bar, with its cap
- [x] The empty realm: taking events, the limits for a realm players helped with, closing one
- [x] Clearing an event with nothing left behind, for every event: the Pentaract's towers, the
      hive's bees, the statues' altar, the shrine's skulls
- [x] Snapshot fields, deploy hand-over, the news line

### Step 5: later, if players like them
- [ ] Greeting regulars by name; remembering the last event you beat together
- [ ] Lines for the seasons; a lantern left at a player's grave for a minute
- [ ] One quest to find all eight

## 7. Checks

- **Unit tests** (`CompanyTests.cs`): numbers by players; no fighting what a player hit, stands by, or
  that belongs to an event, camp or quest; the bar's cap; at least eight events still needed; never
  the last push with a player there; never the last event of a realm someone helped with; every
  character has lines for every occasion; type codes are free (`TypeCodeTests` covers it).
- **One run on an isolated stack**, with a bot in the realm: the portal's count and event health
  unchanged by them, a Scepter and a poison pass them by, one kill of theirs pays the bot nothing.
  Then `/company empty` to watch a realm go from 0 to closed and a new one open.
- **A `--shot`** of one beside a player, in the Nexus and the realm, and with the option off.
- Changelog, the wiki's Nexus and enemies pages, SETUP-LOCAL.md and PR-BODY.md with each step.

## 8. Risks

| Risk | Answer |
|---|---|
| They feel like filler after a week | Few, named, with a lot of lines each and long silences; step 5 if they earn it |
| Players think the server fakes its population | The tag, the lantern, a changelog line that says what they are, and counts that never include them |
| A monster ignores the one fighting it, which looks odd | Accepted: letting monsters target them makes them decoys. They circle at range, so it reads as skirmishing |
| An event taken off screen leaves pieces behind | The per-event check in step 4, and why that step comes last |

---

# Part 2: First Steps, with the Company

A new player's first evening, led by the adventurers. They meet you at the spawn, get you armed and to
level 20 quickly, and show you the way out and your vault. Then they take you somewhere new players
don't normally see for weeks: an Elder dungeon, where you raise its boss from the dead with a
Necromantic Relic and beat it again. At the end you get a lantern of your own: a pet, and your place
among them.

## 9. The idea in short

- **Ten steps, one at a time**, each with one character and one thing to learn. Each pays as it's done.
- **Level 20 by step 3**, so most of it is played with a grown character.
- **A taste of the endgame** in steps 7 to 9: a Sprite World, then its Elder form, then its boss raised.
  Kept survivable by a Potion of Max Defense beforehand and the whole Company beside you.
- **Your guide is yours.** Only you see them, so ten new players at once are ten quiet walks, not a
  crowd. Whoever is guiding you, you don't also see as the ordinary adventurer: there is only ever one Tilly.
- **You meet all eight**, so the adventurers strolling about afterwards are people you know.
- **Nothing is forced.** Steps count whether you follow the guide or not. "I know my way" sends them off,
  and the rewards stay.

## 10. The steps

| # | Step | Who | What happens | Done when | Reward |
|---|---|---|---|---|---|
| 1 | **A friendly face** | Tilly | Waves from beside the spawn. Talk to her and she hands over your starter gear (`/gear`) | You have your gear | 50 fame |
| 2 | **First levels** | Tilly | Walks you to the pond and shoots at the XP ducks with you | Level 10 | 50 fame, Loot Drop Potion |
| 3 | **All grown up** | Bram, Kestrel | Bram leads you to the realm's portal. Kestrel meets you on the shore and takes you inland as you grow | **Level 20** | 200 fame, Potion of Life |
| 4 | **The way out** | Sister Oda | Tells you when to leave a fight, and has you do it | You're back in the Nexus | 50 fame |
| 5 | **Safe keeping** | Pip | Waits in your vault beside the gift chest, where your rewards have been arriving | You've been in your vault | 100 fame, Lucky Clover |
| 6 | **Godslayer** | Old Fenn | Meets you at the edge of the Godlands, says what gods are and to stay near others | 5 gods | 250 fame, Potion of Attack, Potion of Dexterity |
| 7 | **The bright place** | Dorrin | Takes you into a Sprite World and shows you Limon's fight at its ordinary strength | Limon the Sprite God beaten | 250 fame, **Potion of Max Defense** |
| 8 | **The Elder door** | Morrow | Has you drink the potion, gives you a **Necromantic Relic**, and takes you into an **Elder Sprite World** of your own | Elder Limon beaten | 400 fame |
| 9 | **Get up again** | all of them | Limon's remains lie there, the souls calling your name. Use the relic: he rises **Empowered**, and the whole Company steps out to fight beside you | Empowered Limon beaten | 500 fame, 2 Pet Biscuits, and whatever he drops |
| 10 | **Your own lantern** | all of them | Back in the Nexus they stand round the spawn, lanterns lit. Talk to Tilly | You've talked to her | **Your lantern: the pet** |

1,850 fame in all. Rewards are the owner's to tune, in `quests.json`.

**Why the ordinary Sprite World first.** It's the same place and the same fight, softer: Limon has 9,000
health and hits for 70, where Elder Limon has 18,000 and hits for 91. By step 8 you know the dance.

**If your character dies** in between, steps done stay done, and Morrow (who's cheerful about graves) meets
the next one at the spawn. `/gear` works again. Steps 6 to 9 then ask for level 20 first, and Morrow has
another potion and relic, since yours went with you.

## 11. Level 20 by step 3

A kill gives a tenth of its health in experience, but never more than a tenth of the level you're on. With
the booster `/gear` already gives (half again as much), level 20 takes about 130 good kills, and each duck is
worth 90 at most: a whole pond of 100, alone, gets you to about level 12.

**Decided: double experience during steps 2 and 3**, only for a first character on its First Steps.
- Level 10 is then about 35 ducks.
- From there to 20 is 35 to 50 kills of things with 1,000 to 2,000 health, more of the small ones.
- It ends at level 20, so it never makes fame.

(From the game's own formulas, not played. The time it takes needs a real run.) An outright "make me level
20" would be faster, but skips the only stretch where a new player learns to dodge.

Kestrel keeps the pace: the shore until level 12, the middle lands until 17, the edge of the Godlands after.

## 12. Surviving the Elder Sprite World

What a Wizard fresh at level 20 (about 550 health, starter gear) takes from one hit, before and after the potion:

| Hit | Before | After Max Defense |
|---|---|---|
| A small sprite (22) | 14 | 3 |
| Elder Sprite God (130) | 122 | 97 |
| Elder Limon (91) | 83 | 58 |
| Empowered Limon (118) | 110 | 85 |
| ... below 30% health (132) | 124 | 99 |

So the potion makes the way there easy and the boss clearly kinder, but Empowered Limon still takes such a
character down in about 6 hits instead of 5. **It isn't enough by itself.** With it:

1. **The dungeon is yours alone**, opened by Morrow. Nobody else can come in, so none of this help reaches
   another player's fight or loot.
2. **Sister Oda heals you** a little every few seconds while you're near her, in there only.
3. **The Company fights the raised Limon with you.** Between them they take off up to a third of his health,
   and never the last tenth: the kill, and its loot, is yours.
4. **The remains wait for you.** Normally they fade after 75 seconds; here until you use the relic. Step
   away, heal and read first.
5. **One rescue** (decision 6): the first blow that would kill you in steps 7 to 9 sends you to the Nexus
   instead, and Morrow takes you back in when you're ready.

On paper that Wizard needs about half a minute of steady hits for Elder Limon (18,000 health) and well over
a minute for the raised one (45,000), less with the Company's third. Classes with short range will find it
harder, so the test run includes a Knight, and Oda's healing and the Company's share are the two numbers to
tune.

**Trying again** is free, but Limon's loot drops only the first time he falls to you in there.

## 13. The gifts can't be passed on

A relic, a Max Defense potion and a pet can all be traded in this game: "soulbound" here only means a private
loot bag. Given to every new account, they'd be worth making accounts for. So all three are **copies of their
own that can't be traded, sold or dropped for others**:

| Gift | What it is |
|---|---|
| The Necromantic Relic | Looks and works the same, on the Limon of your own Elder Sprite World only |
| The Potion of Max Defense | The same potion. At full defense already it still puts 10 defense potions in your storage |
| Your lantern | A pet of its own with the Lantern Wisp's numbers (Medium, 250 damage a second, heals 23 health every 3 s and 19 magic every 4 s), its flame in the Company's teal |

The lantern has to be its own pet for another reason too: swapping pets gives the old one's generator back,
which would be the ordinary, tradable Lantern Wisp.

Loot from the two Limons is ordinary loot and theirs to keep or sell. It's the first real drop many will see.

## 14. How a guide behaves

**Meeting.** On your first time in the Nexus Tilly walks up to about 4 tiles away, waves, and says one
line. Nothing opens by itself. Near her, the usual NPC panel (the one the Tinkerer uses) offers
**Show me around**, and **I know my way** beside it.

**Leading** (steps 2 and 3). They walk about 5 tiles ahead, stop and turn round when you're more than 8 away,
and walk back to you past 16. If you teleport or take `/realm` yourself, they're there when you arrive.

**Taking you somewhere** (steps 7 and 8). The panel's button does it: **Take me there**. They come along a
step behind; the quest arrow already points to the boss.

**Talking.** One balloon to open a step, one when it's done, at most two reminders between (after 60 s,
then 3 min without progress), then silence. Never while you're under attack, except Oda's warning. Talk to
them to hear the line again.

**In the realm** (step 3).
- Kestrel wears down a monster that's after you to a third of its health and never lower, so every kill and
  its experience is yours. Only until level 12, and never one another player has hit.
- On your first arrivals monsters don't notice you for 10 s rather than the usual 3. While testing the version
  without NPCs, a level 1 character left standing in the realm went from 128 health to 12 within seconds. (An
  admin command had skipped it past the ducks, but anyone can type `/realm` at level 1.)
- Under 40% health, Oda's warning: "Out! Type /nexus, now!", and the box's button becomes **To the Nexus**.
- One rescue here as well (decision 6), with Oda explaining that next time is for good.

**Sending them off.** "I know my way" ends the guiding, not the steps: the box folds and the quest log's
First Steps tab goes on. **Bring my guide back** there, or Tilly in the Nexus, has them again. Morrow still opens
the Elder door in step 8, as there's no other way to do it.

**With others.** Friends each see their own guide. Spectators and death replays show none.

## 15. What they say

A draft, to be tuned when it's heard in the game. `{n}` is how many, or which level, the step asks for. Reminders are in italics.

| Step | Opening | Done |
|---|---|---|
| 1 Tilly | "Oh! A new one! Hello! Come here, you can't go out dressed like that." *"Over here! By the spawn! I'm waving!"* | "Look at you! That's the best gear I've ever seen. It's all the best." |
| 2 Tilly | "See the ducks? They don't mind. Shoot some till you're level {n}." *"More ducks! There are always more ducks."* | "Level {n}! I'm so proud. Go and find Bram, he counts people." |
| 3 Bram | "One. Just the one of you? One. Right. Follow me, and don't fall in the pond." | "One went in. I'll write that down." (at the portal) |
| 3 Kestrel | "Tracks. Easy ones, here by the water. Further in when you're ready." *"Not inland. Not yet."* | "Level {n}. There's nothing left for me to teach you. Except quiet." |
| 4 Oda | "You're scuffed. Home first, heroics later: type /nexus." *"/nexus, dear. It works from anywhere."* | "There. Do that every time it goes badly. Nobody comes back from too late." |
| 5 Pip | "Found your vault. It was like this. Type /vault." *"I haven't touched anything."* | "What's in here stays, even when you don't. Presents come to that chest. Go on, look." |
| 6 Old Fenn | "Gods, my dear. {n} of them. Large, cross, and best met in company. Type /godlands." *"Was it fire? I think it was fire."* | "Five! Or six. No, five. Now, Dorrin has an idea. I'm sorry in advance." |
| 7 Dorrin | "SPRITES! I know exactly where they live. You go first, though." *"Left. No. The other left."* | "HA! Did you see us? Mostly you. Here, drink this before you meet his older brother." |
| 8 Morrow | "You've met Limon. Lovely. He has an Elder form, and I have a relic. Drink up first." *"Remains don't raise themselves. Well. Some do."* | "Down he goes! Now for the good part. Stand by him and use the relic." |
| 9 Morrow | "Rise and shine, Limon! Everyone, lanterns up!" | "Twice in one day. He'll never forgive you. I'm delighted." |
| 10 Tilly | "We all got you something. Well, we all carried it a bit." | "It's a lantern. It follows you. You're one of us now." |
| After a death | Morrow: "First one? They get nicer. Your things are in the vault, and Tilly has more gear." | |
| After a rescue | Oda: "I had one of those. I don't have two. Next time is for good." | |

**In every language.** Part 1's adventurers speak English only, as all NPCs do. A guide has to be
understood, so these lines (about 35) are the client's own, translated in every `lang/*.json`, and the
server sends which line rather than its words. Commands such as `/nexus` stay as they are.

## 16. What's on the screen

- **The box** at the top left, already built: the step, its count, what it pays and its button. It gains the
  guide's face, and folds by itself beside a boss.
- **A mark over the guide's head** when there's something new to hear, in the Company's teal.
- **A chip at the edge of the screen** pointing to the guide when they're out of sight in the same world. (The
  dungeon guide's trail of arrows is a Gilded pass perk and stays one.)
- **The quest log's First Steps tab**, already built, plus "I know my way" or "Bring my guide back".
- **On a phone**: the same, folded to its header to begin with.

No windows pop up, nothing blocks the view, and nothing asks for a click.

## 17. How it's built

**The guide.** `Companion : Adventurer` with an `Owner`. It's made in whatever world the owner enters and
goes when they leave, so nothing moves between worlds, and it's kept out of the roster and the numbers in
section 1.

**Only the owner sees it.** `Entity.CanBeSeenBy(Player)` exists and answers yes for everything but
players; `Player.GetNewObjects` just doesn't ask it for the objects in `EnemiesCollision`, where a walking
static object is. One condition there, with the opposite answer from the ordinary adventurer of the same name,
gives one Tilly per viewer.

| Piece | Where |
|---|---|
| The steps: order, goals, rewards | `quests.json` `newcomer` (built), with a `guide` for each. Steps 7 to 9 are `kill` with the boss's name, which the filter already takes |
| Counting, paying, guests | `QuestBook`, `QuestTracker.TickNewcomer` (built) |
| A new event, `talk` (step 10), whether the guide was sent off, the two rescues, whether Limon's loot was had | `QuestEvents`, `NewcomerState` |
| The guide's rules, no game code: lead, wait, remind, wear down, heal, warn | `core/adventurers/GuideRules.cs` |
| The guide in a world | `core/adventurers/Companion.cs`, updated from the owner's own tick |
| Walking | the window search from section 5; in a dungeon it follows in the owner's footsteps |
| Talking to them | an `NpcKind::Guide` panel in the client (with room for a second button, which NPC panels don't have today) whose buttons say `/guide talk`, `/guide go`, `/guide off` and `/guide on`: commands, so no new message to the server |
| Which line to say | one new server message (object, step, moment), sent only to a client that has said it knows it; others get the English balloon |
| Wearing a monster down | `Enemy.Wear(amount, floor)`, from section 5: no `DamageCounter`, so it can't take credit |
| Double experience | beside the booster in `logic/DamageCounter.cs`, off at level 20 |
| Your own dungeon | `CreateNewWorldAsync("Sprite World" / "Elder Sprite World", ...)` with an owner who alone may enter (`AllowedAccess`, as vaults and guild halls decide it) |
| Raising him there | `BossRemains` keeps still in an owned world; `BossResurrection.Holds` and the use check also know the gift relic. The ritual, the Empowered form and the souls calling your name are the game's own, unchanged |
| The gifts | three items and one pet, in the server's and client's XML; a new `<Untradeable/>` element in `Item.cs` and the client's `untradeable()`, which only know admin and Realmforged items today |
| The rescue | `Player.Death`, ahead of `TryResurrect` so it never uses up an item that saves you, recorded on the account before anything else |

**When the Company is off** (the server's setting, or the player's option), steps 1 to 6 go on with the box, the
chat lines and the Support Bot, as built now, and the box's button does Dorrin's and Morrow's part in 7 to 10.
An older client gets the same through `/guide go`.

## 18. What's there already, and what changes

A version without NPCs, nine steps ending with five gods, is finished in this worktree, tested on an
isolated stack as a guest who registered halfway, and **neither committed nor live**.

| Keep as it is | Change | Redo |
|---|---|---|
| The steps' engine, saving and paying | The list of steps and rewards: ten, in this order | The steps' wording, in all ten languages |
| Guests' rewards held until they register | The Support Bot greets newcomers only when the Company is off | The changelog, wiki, SETUP-LOCAL.md and PR-BODY.md parts, which describe the nine steps |
| The box and the quest log's tab | The box gets a face, Oda's button and Take me there | The pet: a lantern of its own, not the Lantern Wisp |
| `/questadmin step` and `reset`, `iso_stack.py start --no-max` | | |

## 19. Who gets it

- A new account, and any account that never had a character at level 20 (as built; reaching 20 on the way
  doesn't end it). Those already partway are offered it once.
- Guests too. What they earn waits until they register: "We'll keep it lit for you." The potion and the relic
  are the exception, as steps 8 and 9 need them: they can't be passed on, so a guest gets them at once.
- Hard Mode characters get the steps and the guides, but no rescue, no healing and no wearing down.
- Test worlds have none of it.

## 20. Building it

Needs Part 1's step 1 (the characters, their sprites and walking). In order, each whole by itself:

- [x] **A. Tilly and the Nexus** (steps 1 and 2): `Companion`, who sees whom, meeting, leading, the panel,
      `/guide`, the lines and their translations
- [x] **B. To level 20** (steps 3 to 6): Bram, Kestrel, Oda, Pip, Fenn, double experience, `Enemy.Wear` with its
      floor, the cover on arrival, the warning, the first rescue
- [x] **C. The gifts**: `<Untradeable/>`, the relic, the potion, the lantern and its sprite
- [x] **D. The Sprite Worlds** (steps 7 to 9): dungeons of your own, remains that wait, the Company's fight,
      Oda's healing, the second rescue
- [x] **E. The end** (step 10): the gathering, the lantern, Morrow after a death

Ship A to E together, so nobody's guide vanishes halfway.

**Checks**
- Unit tests: leading, waiting and reminding by the clock; never below a health floor; never a monster another
  player has hit; each rescue once only, also across a reconnect; Limon's loot once only; the gift relic
  refused anywhere else; no gift can be traded, sold, or dropped for others, on the server and in the
  client; one of each character per viewer; every step has its guide and every line its translations.
- One run on an isolated stack (`--no-max`): two new accounts side by side and one old one. Each new one sees
  only their own guide, the old one sees neither, and all ten steps play through.
- **Steps 7 to 9 played for real** by a level 20 Wizard and a Knight in starter gear with the potion drunk: it
  should feel close and be won. This decides the healing and the Company's share.
- A `--shot` of the meeting, the raising and the gathering, on a desktop and a phone's size.

**Risks**

| Risk | Answer |
|---|---|
| Empowered Limon is too much for a first evening | Two numbers to tune (section 12), a rescue, free retries, and an ordinary Limon to practise on |
| ... or too easy, and raising a boss stops feeling special | The help exists only in that one dungeon, once. Every other Elder boss is as hard as ever |
| It's long | Nothing expires, and it can be left and picked up at any step. Steps 1 to 5 stand by themselves as the tutorial |
| A guide gets stuck on a bridge or a tree | After 5 s without getting closer it steps out of sight and back beside you |
| It feels like being nagged | Two reminders a step, then silence; one click ends it |
| Accounts made for the loot | Gifts can't leave the account, Limon pays once, and it takes level 20 and five gods to reach him |
| The rescue teaches that death is cheap | Two in all, and Oda says so plainly |
