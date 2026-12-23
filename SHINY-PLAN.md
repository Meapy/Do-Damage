# Shiny UTs: plan

When a monster drops a UT for you, there's a small chance it comes out **Shiny**: a rarer version
that is always better than the plain item, by amounts rolled for that one copy. Two Shinies of the
same item are almost never the same.

In production Realm a Shiny is a rare alternate look of a UT from the same places. Ours keeps the
rarity, the look and the "shine", and adds the stats.

**Built in 2.7.8, switched off:** `shinyChance` is 0 until the owner sets it (section 8). A box is
ticked when its part is built; `PR-BODY.md` and section 7 say what was tested.

## Decisions (the owner can change them)

| # | Decision | Proposed |
|---|---|---|
| 1 | Chance | **1 in 40** of each UT drop, one server setting (`shinyChance`) |
| 2 | Which items | Untiered weapons, abilities, armour and rings (347 in the Collection today, 8 ST pieces among them). Not Enthroned, consumables or admin items. A Realmforged item is only Shiny if made from a Shiny |
| 3 | Sources | Monster loot only. Not the forge, mystery boxes, quests, the Realm Pass, gifts or the death spin |
| 4 | Loot boosts | Don't raise the 1 in 40: they already raise the UT's own chance, so they'd count twice |
| 5 | Trading | Tradeable and sellable, as the plain item is |
| 6 | Downsides | Often one roll is worse than the plain item, never the whole: a draw that isn't better all in all is drawn again |
| 7 | Rerolls | None. A Shiny is what it dropped as |

What 1 in 40 means: the middle UT has a 0.6% chance a kill, so *that* item Shiny is about 1 in 6,700
kills before boosts. *Any* Shiny is one in every 40 UTs a player finds.

## 1. The rolls

Each value is the average of two random numbers in its range, so most land in the middle and a
near-perfect one is rare. Percentages are kept in tenths (+8.3%).

| Item | Rolled | When that's the worse one | Bonus stats |
|---|---|---|---|
| Weapon | damage +4 to 12%, rate of fire +2 to 8%, range +2 to 8% | damage or rate -1 to -4%, range -2 to -8% | 5 to 7 points over 2 random stats |
| Ability | power +6 to 16%, mana cost -5 to -15% | power -1 to -5%, or mana cost +3 to 10% | 5 to 7 points over 2 random stats |
| Armour, ring | each stat it raises +8 to 25% (at least +1) | one it raises by 4 or more, -5 to -15% | 8 to 11 points over 3 random stats |

**Worse rolls.** Half of Shinies have one of the rolls in the third column, never two. Besides that,
one in three (two in three when the item has no roll that could be worse) loses 1 to 3 points of
another stat and gets as many more in its bonus stats. So about two in three are worse at something.
The whole is still always better, or it's drawn again: a weapon does at least 3% more damage a second
(and isn't behind against a defense that halves its shots), an ability at least 5% more for its mana,
armour and rings give at least 4 points more than they take.

- A point is 1 of a stat, or about 10 HP or MP (rolled to the single point).
- **Power** is the ability's damage, healing and shields. Durations, ranges, counts and cooldowns stay
  the same, so no buff becomes permanent. An ability with none of those (a cloak, a Teleport
  prism) rolls mana cost and 9 points over 3 stats.
- Penalties an item carries (-DEX and so on) are left alone.
- **Quality**, 0 to 100%, is how close its rolls are to perfect. It's only shown, never used.

Measured over every untiered item in the game's data, the chance that two Shinies of the same item match exactly:

| Kind | Items | Typical | Worst item |
|---|---|---|---|
| Weapon | 241 | under 1 in 10 million | under 1 in 10 million |
| Ability | 330 | 1 in 6 million | 1 in 73,000 |
| Armour | 97 | 1 in 400,000 | 1 in 45,000 |
| Ring | 125 | 1 in 460,000 | 1 in 42,000 |

(With 2 bonus stats, a ring or armour with no stats of its own repeated 1 time in 196: hence 3.)

**Strength:** a Shiny weapon does 3% more DPS at least, 12% in the middle, 17% at the 95th percentile
and 21% at most, plus its stats. A fully tempered Realmforged weapon has +20% damage, so a Shiny sits below or
beside it.

**Stacking:** a Shiny Realmforged weapon has both (temper x Realm Bond x Shiny), up to 1.6 times the
base UT in a realm, against 1.32 now. If that's too strong, halve the Shiny part on Realmforged items.

## 2. How it's stored

No new items in the XML. A Shiny is the same item with extra data on that copy (`ItemData`), as
imprints and corruption are. Vault, trades, the Marketplace and bags already carry it.

```
"Shiny":[1, damage, rate, range, power, mana]   version, then tenths of a percent
"ShinyStats":[stat, amount, stat, amount, ...]  bonus stats and the item's own raised ones
"ShinyNo":14                                    the 14th Shiny of this item ever found
"ShinyBy":"Name"                                who found it
```

The amounts are stored, not a seed, so changing the ranges later never changes items players own.
The number comes from a Redis counter (`shiny:count:<type>`); it also makes a duplicated item easy to spot.

**Danger: older servers erase it.** A server that doesn't know these fields drops them when it saves
that chest or character. During a rolling deploy the old slot still runs, and the Testing server
on dodmg.com uses the live Redis. So the fields ship **one release before** the first Shiny can drop: 2.7.8 has them with the chance at 0.

## 3. Phase 1: storage, drops off (first release)

- [x] `ItemData`: the four fields, and `[JsonExtensionData]`, so any later field survives an older server.
- [x] `ImprintHandlers.WithImprint` copies fields one by one: copy the whole item data instead.
- [x] `ServerSettings.shinyChance`, default 0.
- [ ] Bring the Testing server up to this version too (before the chance goes above 0).

## 4. Phase 2: server rules

**Rolling** (`Shared/resources/ShinyRolls.cs`: ranges, `KindOf`, `Roll`, `Better`; no server code, so it can be tested)

- [x] `Loot.ProcessSoulbound` rolls before the bag is picked, and `DropBag` takes the data with the
      items. This covers monster drops, Oryx's untiered pool and the Arena.
- [x] `Duat.cs` builds its own bags and would never give a Shiny: use the same helper.
- [x] A Shiny always comes in a white bag at least (61 of the UTs normally use bag 4).
- [x] Chat: `Name has obtained: [Shiny Dirk of Cronus] (87%), No. 14!`

**Effects**

- [x] Weapon: `ImprintShot.Shined`, on every weapon path (plain, corrupted, Realmforged), last in
      order. Damage and range in whole thousandths, so client and server agree to the point.
- [x] Ability: `AbilityDamage` and `WisAllyPercent` (all ability damage, summons, turrets),
      `RealmAbilityShot` (its own shots), the heal and shield amounts, and `MpCostOf`.
- [x] Stats: beside corruption's in `Player.ImprintStats`. The Guardian Angel imprint only fits
      Enthroned rings, so the two never meet.

**Never lose one by accident**

- [x] **Death:** items returned by the death spin go through the gift chest, which stores only item
      types, so a Shiny would come back plain. Send items with data to the Marketplace's Collection
      box, which keeps it. This also fixes imprinted and corrupted gear, which is lost this way today.
- [x] **Divine Forge:** never takes a Shiny from the vault (`ForgeVault.Usable`), and refuses one from
      the inventory, for forging and selling.
- [x] **Break down:** refused.
- [x] **Realmforge:** forging from a Shiny UT keeps its rolls, number and finder. With both a plain and
      a Shiny one carried and none picked, it takes the plain one.
- [x] **Buy orders:** a Shiny can't fill an order for the plain item, from inventory or vault.
- [x] **Average prices:** Shiny sales aren't counted in the plain item's average.

**Admin**

- [x] `/shiny [slot]` makes the item in a slot Shiny for tests, with no number (0).

## 5. Phase 3: client (client-rs)

- [x] `crates/data/src/shiny.rs`: reads the data; the same shot, mana and quality rules as the server.
- [x] `combat.rs`: weapon and ability shots. `game.rs`: mana cost. Rate of fire must match the server's
      or shots are refused.
- [x] **Tooltip:** the name "Shiny ..." in its own colour, the tag "Shiny UT", the item's numbers with
      the rolls counted in, and a Shiny section: each roll, bonus stats, quality, "No. 14, found by Name".
      Compare against the worn item *with* its rolls (today it compares only the plain items).
- [x] **Icon:** a bright glint sweeping across the sprite and a sparkle in the corner, everywhere
      `draw_data_marks` is used. The ring stays for imprints and corruption.
- [x] **In the world:** a sparkle on a bag holding one, a shine on the player when it's equipped, and a
      tint on its weapon's shots. Others see it too: worn items' data is already sent to everyone.
- [x] Its own bag sound and a gold and white flash (`whitebag.rs`).
- [x] **Marketplace:** a "Shiny only" filter and the quality on each listing.
- [x] Every line in all ten `app/lang/*.json`.

All of the look is drawn by code, so 347 sprites needn't be redrawn. Hand-made ones can be added
later, an item at a time (`<ShinyTexture>`).

**Old clients** keep working: the server decides the damage. They show the plain numbers and shoot at
the plain rate and range until they update.

## 6. Phase 4: extras (can wait)

- [x] The Collection: a Shiny mark on each item, and a count.
- [x] An achievement, and the best found with `/shinies` (a Hall of Champions board needs a reward and a
      statue: not built).
- [x] Shiny listings marked in Discord's #marketplace.
- [x] A weekend event that raises the chance (`ServerEvents`).

## 7. Tests

- [x] Unit (`ShinyTests.cs`): every eligible item rolled 10,000 times stays in range and is never
      worse than the plain one; two alike at most 1 in 3,000; the chance itself; saving and loading;
      an unknown field survives.
- [x] The same table of rolls and results checked in C# and Rust, as corruption's are.
- [ ] Safety: forge, vault forge, breakdown, buy order, Realmforge, trade, vault, death return (see `PR-BODY.md`).
- [x] One run on an isolated stack with the chance at 1: a drop, its bag and tooltip, a weapon fired
      with no refused shots, an ability cast, a relog.

## 8. Shipping

1. **2.7.8:** everything, client and server together, with the chance 0. Nothing visible, so no changelog line.
2. Once most players have updated, set `shinyChance` to 0.025 in `source/WorldServer/wServer.json`. That
   file ships with a deploy, so it's a small release of its own, and the one to announce. Setting it
   back to 0 stops new ones; those found stay as they are.

Docs in the same commits: `CHANGELOG.md`, `PR-BODY.md`, `SETUP-LOCAL.md`, the wiki's `equipment.md`
(what a Shiny is, the ranges) and `marketplace.md`.
