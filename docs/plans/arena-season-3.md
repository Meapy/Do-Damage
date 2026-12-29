# Arena Season 3, "The Shifting Ring": plan and progress

Season 3 keeps everything Season 2 has (the encounters and tiers, the formats and twists,
Empowered bosses, the votes and combining, the chests, the Crucible's door at wave 50) and adds
three things:

- **A ring in the sky.** The Arena's map, built from the current one, is one island in an open
  sky: nothing on it floats on its own.
- **The ring changes shape every 10 waves** and holds still in between, with a big animated shift: the floor cracks, falls
  away and rises again as a new stage, in a wave out from the middle, using the Crucible's
  changing-floor engine.
- **Pickups:** relics appear on the floor during fights and give a timed power to whoever takes
  them.

Decisions taken (the owner can still change them):

1. **The current map, as one seamless island in the sky.** The walled ring, its tall walls,
   gateways, lava moat, rugs and tables stay as they are, with a band of the dead forest round the
   walls where players arrive; only what lies beyond that becomes sky. No bridges, landings or
   islets over the sky.
2. **A pickup belongs to whoever touches it first**, never shared.
3. **Stages are drawn at random, from harder pools as the waves go up** (no fixed order).
4. **No moving floors:** the layout changes only every 10 waves and holds still in between.
5. The season is called **The Shifting Ring** (`ArenaSeasons` number 3).
6. **Stages come in different sizes** (18 to 29.5 tiles out), and **nothing inside the walls
   opens to the sky:** what a stage leaves is the moat's lava, which runs on into the moat.
7. **It never goes stale:** 21 stages, seven to a tier, and no two draws of one alike: each draw
   is turned, mirrored, sized and counted afresh from a seed of its own.

Since 2.7.4 the season also has a roster, bosses (the Ringborn) and a difficulty curve of its own,
which this plan didn't have: docs/changes/2026-12.md, "Arena Season 3's own bosses and a steeper climb".

Tick a box when it's built and tested.

## 1. The ring in the sky (map)

- [x] `tools/build_arena_sky.py` builds `worlds/Dungeons/Arena Sky.jm` from `Admin Arena.jm`
      (the Admin Arena keeps the old map). Everything inside the walls is as it was. The dead
      forest (flooded in from the map's edges) stays for 11.5 tiles round the walls, its edge a
      little ragged, with the `Spawn` regions in it; beyond that is sky (no ground). Crumbs of
      ground with sky on three sides go too.
- [x] `DoomedRealmsWorlds.xml`: the Arena uses `Arena Sky.jm`, 132x135, `<Background>13</Background>`.
- [ ] Check in game that the gates still close properly (`FindGates` floods the inside from the
      middle, the walls and gateways bounding it), that players left outside are still moved in,
      and that nobody can be stranded in the forest.
- [x] Looked at with the client (`--shot`): one island, the Bloom and the Galaxy in the moat's
      lava.

## 2. The floor engine (shared with the Crucible)

- [x] `logic/behaviors/FloorMorph.cs`: the engine from `ArenaForm` (cracks, the spreading wave,
      rising pillars, throwing people off falling ground; the Crucible's moving forms too) as a class a
      world can run, centred anywhere, with an optional set of squares it owns and an optional
      host. It adds `Version` (counts floor changes), `Formed`, `ChangeMs`, `MainFloor()` and
      `Restore()`.
- [x] `ArenaForm` becomes a thin wrapper: `OnStateEntry` makes a `FloorMorph` round the Heart's
      spawn point with `ArenaForms.Layout` as its layout; `TickCore` calls `Tick(time,
      ArenaForms.FormOf(host), host)`; `OnStateExit` calls `Restore()`. The Crucible must behave
      exactly as before (`CrucibleTests`).
- [x] `Floor.Refresh(World)` beside `Floor.Refresh(Entity)` (`BlackBetween.cs`).

## 3. The stages

A stage is a form the ring's inner floor takes: every square within 30.5 tiles of the middle that
was ground in the map (`ArenaStages.Owned`); the moat beyond, the walls and the gateways never
change. Each stage has a size of its own (`ArenaStages.Size`, 18 to 29.5). **Nothing opens to the
sky:** what a stage leaves, between its shapes and round it, is the moat's lava (`Crystal Lava`,
`ArenaStages.Fill`), running on into the moat; players crossing to the floor are brought in by
`MoveInside` while the gates are shut, as before.
**Every draw is a variant** (`ArenaStages.Variant`, from the seed `ArenaStager` gives each stage
it draws): turned (by quarters for the stages laid on a grid, else freely) and mirrored, sized
±10% round the stage's size, its counts drawn (isles, petals, moons, arms, rivers, rings and
gaps), and its stone drawn from the stage's palettes (`Stones`), the hurting ground `Forge Lava`
or `Molten Grate`. The form FloorMorph runs is `<stage>:<seed>`; `/arenatest stage` draws anew
each time.
Every stage keeps a **solid dais of radius 6 in the middle with nothing standing on it**: the
chests (4 south), the Oryxes (the middle, and 8 tiles to each side) and the Empowered bosses
(3 north) always have floor.

The new code goes in `core/worlds/impl/ArenaStages.cs` (the stages, their tiers, their forms and
the drawing), driven by `DoomedBattleArena`.

### The stages, by tier

| Stage | Tier | Size | The floor | How it plays |
|---|---|---|---|---|
| **The Proving Ground** | start | to the walls | The ring as the map has it (waves 1–10) | The baseline |
| **The Shattered Isles** | 1 | 26.5 | The dais, six isles (radius 5.5) at 21 tiles, bridges 3 wide out to them; the rest lava | Fight on islands, chokepoints on the bridges |
| **The Crossroads** | 1 | 29.5 | A plus 9 wide, and a ring (radius 25–29.5) joining its ends; lava in the corners | Long lanes, a loop to kite round |
| **The Bloom** | 1 | 18 | A small round floor, with petals of pillars rising in two rings (radius 10 and 15), gaps between them | Close quarters round the pillars |
| **The Molten Cross** | 2 | 29.5 | The whole floor; lava (`Forge Lava`) along both diagonals, 3 wide, stepping plates across them | Hurting ground splits the floor in four |
| **The Tidal Ring** | 2 | 24 | The dais, a ring of `Deep Tide` (slows, hurts a little) from 9 to 16 crossed by four shallows, then floor out to the rim | Stand in the water slowed, or keep to the shallows |
| **The Frostglass** | 2 | 20 | A small floor of ice (`LH Ice Tile`, sliding), with patches of plain stone to stop on | Movement takes care |
| **The Narrow Halo** | 3 | 19.6 | The dais, a ring path 3 wide at radius 17–19.6, four bridges 3 wide joining them; the rest lava | Very little floor, nowhere to back off to |
| **The Serpent Coil** | 3 | 28 | One path 4 wide coiling out from the dais, lava (`Forge Lava`) along its inner edge | A long, narrow fight with hurting ground beside it |
| **The Shattered Crown** | 3 | 25.5 | The dais and eight small isles (radius 3.2) in two rings (12 and 22), joined by paths 1–2 wide through the lava | The hardest footing: small islands, narrow bridges |
| **The Twin Moons** | 1 | 28 | Two or three great round moons (radius 7–8.5) at the rim, roads 5 wide from the dais | Big rooms joined by lanes |
| **The Colonnade** | 1 | 24 | The whole floor, a grid of pillars 4–6 apart | Fighting between columns, cover everywhere |
| **The Orbits** | 1 | 27 | Two or three rings 3 wide, each joined to the one inside by 3–4 spokes, every level turned its own way | Loops to kite round, the way in shifting at each level |
| **The Courtyard** | 1 | 26 | A square court with four deep pools (`Deep Pool`, unwalkable) round the dais, braziers at the corners | Lanes between the pools |
| **The Lava Rivers** | 2 | 28 | The whole floor, two or three winding rivers of lava 3 wide, plates across | Hurting ground that winds |
| **The Ember Steps** | 2 | 22 | A grid of stone blocks 4–5 across, lava in the seams | Every step between blocks hurts |
| **The Marsh** | 2 | 27 | Pools of `Deep Tide` (slowing) in blobs from noise, shallows round them | Slowed wherever you stray |
| **The Glacier Maze** | 2 | 25 | Ice, with three rings of walls (pillars), each with 3–4 gaps | Sliding through a maze |
| **The Galaxy** | 3 | 27 | Three to five arms curling out from the dais, about 3.6 wide | Narrow curving lanes |
| **The Needle** | 3 | 26 | Three to six roads 3 wide out to small platforms at the rim | Thin roads and nothing else |
| **The Broken Rim** | 3 | 23.5 | A rim 4 wide broken by 3–5 gaps, reached by 2–3 spokes | A long way round |
| **The Archipelago** | 3 | 27 | Up to 15 isles (radius 2.3–3.5) scattered at random, joined in a tree by paths 2 wide | Small footing, a new map each time |

**No floor moves during a fight:** a stage's layout is set as the shift ends and holds still
until the next shift, ten waves later (`FloorMorph` is run with no moving forms).

Each draws its stone from the Crucible's floor tiles that suit it (`ArenaStages.Stones`: Apex,
Orrery, Bastion, Foundry, Sanctum, Threshold, Unbound), with their obstacles (obelisks, pylons,
pillars, braziers) for pillars. No new art is needed for the floors.

### Drawing them: random, harder as the waves go up

- [x] Every tenth wave starts a new stage: waves 11–20 are the ring's second stage, 21–30 its
      third, and so on.
- [x] Which pool a stage comes from: **tier 1 for waves 11–30, tier 2 for 31–50, tier 3 from 51**.
      Each pool is dealt from a shuffled pile, as the encounters are, so no stage comes twice
      before the rest of its pool have; a new pile never starts with the stage just played.
      From wave 71 the pile mixes tiers 2 and 3.
- [x] The stage planned for each tenth wave is known ahead (`ArenaStager`, seeded with the
      planner), so the break before it can name it.

### The shift (what players see)

The shift happens in the break before the first wave of a new stage, whichever fight crossed
into it (a combined fight going 8–12 shifts before 13). About 8 seconds:

1. **The call (0–2.5 s):** "The ring shifts!" The ring's rim glows in the next stage's colour,
   runes race round it, a column of light rises from the middle and the screen starts to rumble.
2. **The cracks (2.5–4 s):** every square that will fall cracks and glows.
3. **The wave (4–6.5 s):** a shockwave rolls out from the middle; ground sinks into the lava,
   new ground and pillars rise, dust, shards and embers thrown up along it.
4. **The title (6.5–8 s):** a title card, *Stage III: The Molten Cross*, with its tier
   pips and a one-line hint ("The lava splits the ring in four."). The sky's colours blend into
   the stage's own.

- [x] Players are invulnerable through the shift, and anyone on falling ground is set on the
      nearest floor that stays (no damage in the Arena).
- [x] The next wave can't start before the shift is done: a Next vote cuts the countdown to
      whatever the shift still needs (at least 3 s), and the break is never shorter than the shift.
- [x] Monsters spawn only on the stage's main floor: `_inside` and `_floor` are worked out again
      whenever `FloorMorph.Version` changes (only during a shift).
- [x] When the game ends (everyone leaves), the floor goes back to the Proving Ground.

## 4. Pickups

Relics on the floor, each with a light beam and a bobbing glow (its colour by rarity). Walking
onto one takes it. **Only whoever touches it first gets it.**

### What they do

Each gives a timed power, a visible aura on the character, and an icon with a timer on the HUD
(for everyone in the Arena, so a group sees who has what).

| Pickup | Rarity | Lasts | Power |
|---|---|---|---|
| **Ember Heart** | common | 12 s | Berserk; you leave a trail of fire that burns monsters walking through it (150 a second) |
| **Stormcaller** | common | 12 s | Every 4th shot chains lightning to the 3 nearest monsters (300 each) |
| **Quicksilver** | common | 10 s | Speedy, and you can't be slowed or paralysed |
| **Vampiric Fang** | common | 12 s | Heal 4% of the damage you deal |
| **Frost Crown** | common | 12 s | Your shots slow what they hit for 2 s |
| **Titan's Blood** | rare | 12 s | You grow to 1.5× size, +25 defence, and monsters you touch are knocked back |
| **Phantom Veil** | rare | 6 s | Monsters lose you (Invisible); your first hit after it ends does triple damage |
| **Mirror Shard** | rare | 15 s | A ghostly copy of you fights beside you with your weapon at half damage |
| **Overcharge** | rare | 10 s | Your ability's cooldown is reset and it costs no MP |
| **Golden Idol** | rare | 20 s | Double fame from kills, and your loot as if the wave were Golden |
| **Gambler's Skull** | cursed | 15 s | You deal double damage and take double damage (it glows red) |
| **Aegis Altar** | legendary | 10 s | A dome where it was taken: everyone inside takes half damage |
| **Chrono Hourglass** | legendary | 8 s | Every monster in the ring is slowed |
| **Starfall** | legendary | 10 s | A meteor strikes a monster near you every half second (800 each) |

Only one major power at a time (rare, cursed and legendary ones): taking another replaces it.
Common ones stack with it and with each other, taking the same again starts its time over.
Numbers are a first guess, to tune in testing.

### When and where they appear

- [x] During fights only: the first 8 s into a fight, then one every 20–30 s.
- [x] On the stage's main floor, at least 6 tiles from every player, never on hurting or sliding
      ground, never on the dais.
- [x] At most 2 + (players ÷ 2) on the floor at once.
- [x] A pickup fades after 20 s, blinking through its last 5.
- [x] Bosses drop one 1 time in 4; elite (rare, epic) monsters 1 in 15.
- [x] Rarity by wave: common only before 11; rare from 11, cursed from 21, **legendary from 21**,
      more of the better ones the further the run goes.
- [x] Every showdown opens with one legendary in the middle of the floor.
- [x] Each stage leans to its own: the Molten Cross gives more Ember Hearts, the Tidal Ring and the
      Frostglass more Frost Crowns, the Isles and the Shattered Crown more Quicksilver.
- [x] Two new twists: **Overflow** (a pickup every 8 s, two more allowed on the floor) and
      **Drought** (none, what's on the floor gone, and the wave pays half again the fame). Both
      from wave 11 (`ArenaPlanner.PickTwist`, twists 8 and 9); no Drought in a showdown, which
      keeps its legendary. A combined fight with both overflows.
- [x] Each stage leans further than the plan said: every one of the 21 has a power it gives three
      times as often (`ArenaPickups.Leans`).

### How it's built (server)

- [x] As built: the rules (rarity, weights, leans, times, words) in `worlds/impl/ArenaPickups.cs`;
      the pickups on the floor in `doomed/DoomedBattleArena.Pickups.cs` (plain static objects, no
      class of their own). Each tick the Arena checks players within 0.8 tiles of each pickup; the
      first in takes it (ties go to whoever has fewer powers running, then the nearest).
- [x] The objects in `CustomObjects.xml` (both copies), `Arena Pickup <name>`, types `0xC701` to
      `0xC70E` (`0xC700` + the power, which the client counts on).
- [x] `core/objects/player/Player.ArenaPowers.cs`: the powers running and their timers, cleared on
      leaving the Arena. Hooks where damage happens: `Player.EnemyHit` (the player's shots) and
      `Enemy.Damage` (everything else) for Stormcaller, Vampiric Fang, Frost Crown, Gambler's
      Skull and Phantom Veil's triple hit; the player's own damage taken for Gambler's Skull and
      Aegis Altar. Existing conditions where they fit: Berserk, Speedy, Invisible, Armored.
      As built: players' shots never reach `Enemy.Damage`, so the hits are counted in
      `Player.EnemyHit`'s weapon branch (`ArenaHit`), and Stormcaller counts **hits**, not shots.
      Damage taken goes through `ArenaTaken` in both `PlayerHit` and `Player.Damage`. Titan's
      Blood's +25 defence is Armored instead. Golden Idol: kill fame ×2 (`DamageCounter`) and
      full loot (`Loots`); Overcharge: no mana and no cooldown (`MpCostOf`, `UseItem`).
- [x] Mirror Shard: as built it reuses the Ka of the Mirror (`DuatGear.cs`, a copy of the player
      that walks beside them and fires their weapon at half damage), not the Mechanic's turrets. Chrono Hourglass slows monsters' movement only (bullets are worked out by
      the client, so slowing them would be a much bigger change).
- [x] No new message: as built the server sends `ShowEffect` relic looks the particles leave alone
      (118 a power starting or ending on a player, 119 one taken, 120 a bolt, 121 one put down;
      the object type carries the power, the duration its time). Older clients ignore them. The
      rest reuse looks that exist: Starfall the Meteor Mortar's blasts, the Chrono Hourglass the
      Hours' clock, the Aegis Altar the forcefield dome (look 32, its 50 % shield, so the client's
      damage prediction already halves hits inside).
- [x] Admin test commands: `/arenatest pickup <name>` (one at your feet) and
      `/arenatest power <name>` (given to you).

### Pickup sprites

- [x] Fourteen 8×8 sprites in the house style, drawn by a new `tools/draw_arena_pickups.py`, with a
      `--shot` of each in the ring.

## 5. The client (Rust)

- [x] **The shift:** `ArenaRoundMessage` gets two kinds: **Shift** (a stage is coming: its id,
      tier, title and the wave it starts at, sent as the shift begins) and **Stage** (the stage
      now, to someone just arrived, no animation). Both use the message's existing fields, so no
      new message is needed: the round's title for the stage's name, its format byte for the
      stage id and its twist byte for the tier. Older clients ignore kinds they don't know.
- [x] `app/src/arena.rs` (sky colours, the shift's effects and the title card in one module;
      the Crucible's sky draws it in the stage's colours): `SKY_ARENA = 13`. An evening sky like the Crucible's, its colours
      per stage (dusk gold for the Proving Ground, pale dawn for the Isles, deep blue for the
      Tidal Ring, smoke and fire for the Molten Cross, a starry night for the Narrow Halo…),
      blending into the next during the shift. `islands.rs` gets an `ARENA` style for the
      ring's underside; `view.rs` picks both for background 13.
- [x] In `arena.rs`: the column of light, the runes round the rim, the
      shockwave ring, dust and shards where squares fall, the screen's rumble, coloured by
      stage.
- [x] The title card.
- [ ] The stage named in the Arena box under the wave and time (`hud.rs` `draw_arena`), with the
      next stage named in the vote panel's preview before a shift.
- [x] Pickups: their beam and glow, a burst as one is taken, an aura per power on the character
      (`app/src/arenapowers.rs`), a row of power icons with timers along the bottom, a banner with
      the power's rarity, name and words, and marks over other players' heads. The client's
      damage prediction doubles hits under the Gambler's Skull, and the ability key skips the cost
      and the wait under Overcharge.
- [x] Every line players read through `tr` / `tf!`, in every `app/lang/*.json` (the stages so far).

## 6. The season itself

- [x] `ArenaSeasons`: `(3, "The Shifting Ring", "doomed.arenaLeaderboard.s3")`. Seasons 1 and 2
      stay on the leaderboards. The season starts the first time a server with it starts
      (`StartsKey`), so it's switched on only when everything above ships. An admin-only world
      server (Testing, on the live Redis) neither begins a season nor records runs, so a pull
      request's run there can't start it early.
- [x] Runs record the stage they fell on (beside the round's title, `DbArenaRuns`), shown on the
      leaderboard.
- [ ] Arena firsts (`ArenaFirsts`): the first to reach each tier of stages (waves 31 and 51),
      and the first to clear a stage of each tier without anyone dying.
- [ ] Quests and the Realm Pass: a `ArenaPickup` quest event (count of pickups taken), for a
      daily quest and an achievement, numbers in `quests.json`.
- [x] Crucible access stays as it is (`CrucibleAccess.Reached`, from the wave reached).

## 7. Testing

- [x] `Tests/ArenaSeason3Tests.cs`, for every stage: the dais is solid with nothing on it; it lies
      on the ring's floor and is big enough to spawn on (at least 250 squares within 22 tiles);
      the Oryx spots and the chests' squares are floor; nothing opens to the sky; all over 24
      draws of each stage. No two of 8 draws alike; seven stages a tier; the stages' sizes
      differ. `BSK_STAGE_DUMP=<folder>` writes three draws of each as text.
- [x] The drawing: a stage every tenth wave, from its tier's pool, no repeats before its pool is
      through. (A combined fight crossing a tenth wave shifts once: checked by reading, not tested.)
- [x] Pickups (`ArenaPickupsTests`): every power's object and words; rarity by wave; stages'
      leans; one major power at a time; never on hurting, sinking or icy ground. (Powers running
      out and ending outside the Arena: by reading and in game, not tested.)
- [x] `CrucibleTests` and the Crucible's fights unchanged by the engine moving.
- [x] `/arenatest stage <name>` shifts the ring to a stage at once (and `/arenatest stages`); still to come: `/arenatest pickup` and
      `/arenatest power` as above (done).
- [ ] One run on an isolated stack with the Rust client's scripted flags: a `--shot` of the
      floating ring, of each stage and of a shift halfway through, and a pickup taken.
- [ ] Testing pitfalls found on the way go in source/AGENTS.md and client-rs/AGENTS.md.

## 8. Order of work

1. The floating map, the engine shared with the Crucible, the stages and the shift on the server
   (sections 1–3), with the client's sky, shift effect and title card (section 5's first four).
2. Pickups and powers, server and client (section 4 and the rest of section 5).
3. The season switch, leaderboard, firsts, quests (section 6), then the wiki, changelog and
   PR-BODY.md, all in the release that ships it.

## 9. Shipping

- Client and server ship together: the new map needs the client's sky (background 13), and
  pickups need the new objects and `ARENA_POWER`. An older client still plays the Arena, only
  without the sky, the shift's effects and the power icons.
- A deploy kicks nobody (docs/deploying.md, "Deploys that kick nobody").
- Redis: the new season's leaderboard key `doomed.arenaLeaderboard.s3`; nothing migrated.
- Wiki: the Arena page (`website/wiki/`) gets the stages and the pickups.
- Changelog: one entry under `## Unreleased`, in the Arena's group.
