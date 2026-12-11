---
title: Items
nav: 21
section: Classes, gear and pets
sprite: chest
eyebrow: Gear and stuff
summary: Item tiers and their colours, UT and ST items, keys and mystery boxes, your vault and potion storage, trading, the marketplace and the shops.
blurb: Item tiers and colours, keys, your vault, trading and the shops.
---
> **In short:**
> - Higher **tier** numbers are better. **UT** (untiered) items have no tier but special effects.
> - A **loot bag**'s colour tells how rare the best thing in it is.
> - Your **vault** keeps items safe when a character dies. Trade with players, or use the [Marketplace](marketplace.html).
> - **Keys** open their dungeon wherever you use them.

## Tiers and their colours

Weapons, armor, abilities and rings come in **tiers**: the higher the number, the better. Tiered
items drop from monsters all over the realm and from dungeon bosses; the tier is in the item's
name in its tooltip. Weapons and armor go much higher than rings and abilities, so a tier 4 ring
is already a good one.

The edge of an item's slot in your inventory shows what it is:

{{gen:tiers}}

Hover over an item for its tooltip. Every item's reads the same way, from the top:

- its name, then its tier, kind and class;
- its numbers, in yellow, or blue where your stats, imprints or corruption change them, with a
  green ▲ or a red ▼ where it's better or worse than what you're wearing;
- its keywords ("Ignores Defense", "Stacks"), then its MP cost and cooldown;
- its powers, each led by when it works (**On Use**, **On Hit**, **When Hit**, **On Kill**,
  **Passive**...), then its name, chance or cooldown, and what it does;
- **On Equip**: the stats it gives while worn; then its imprints and corruption;
- **Details**: what went into its numbers (hold **Shift** for all of them);
- last its story, whether it's Soulbound or Untradeable, who can use it, and who drew it.

Times are in seconds ("3s") or minutes ("15 min") and distances in tiles.

The [Gear](gear.html) pages list every weapon, ability, armor and ring in the game, by kind and
by class, with their numbers and where they come from.

## UT and ST items

- **Untiered (UT)** items have no tier. They come from specific bosses, each with its own effect
  or stats, and they're often better than tiered items of the same kind, or different in a way
  that suits a class. The [Dungeons](dungeons.html) page lists each boss's notable drops.
- **Set (ST)** items belong to a set of four for one class (weapon, ability, armor and ring).
  **None can be found for now**: no monster drops them and nothing sells them. They're future
  additions, like the untiered items with no source yet ([Gear](gear.html)).
- **Reward** items are given by the staff (their description says "Rewarded by DODMG"): nothing
  drops or sells them.

> **Set bonuses don't work yet.** The game's data lists extra stats for wearing two, three or all
> four pieces of a set, but this server doesn't apply them. Each piece's own stats count as
> normal.

## Loot bags

Loot drops in bags. Their colour says how rare the best thing inside is, from brown for common
loot up to **white**, the rarest: a white bag is announced to everyone. Bags with
good loot are **soulbound**: only you can see and open them, and you need to have done enough of
the monster's damage to get one. Healing and buffing the players fighting it counts too (see
[Progression](progression.html#loot)). The Oryx set, the tier 16 armours, Oryx 4's and Oryx 5's untiered items and
the Sword of Dark Enchantment drop in white bags; Potions of Oryx and Potions of Power in their own special bag.

## Potions

- **Health and magic potions** heal you. They stack up to {{v:potion_stack}} in the HP and MP slots;
  <kbd>F</kbd> and <kbd>V</kbd> drink them. Walking over a loot bag puts its health and magic potions
  on the stacks until they're full.
- **Super elixirs** (of Health and of Magic, from the arena's [community goal](community-goals.html))
  give 250 HP or MP a drink and hold 9999 doses; each drink takes one off, and the slot shows
  how many are left.
- **Stat potions** raise a stat for good, up to your class's highest. See
  [Getting stronger](progression.html#stat-potions-and-maxing).
- **Potion storage**, in your vault, keeps stat potions safe: {{v:storage_base}} of each to start,
  {{v:storage_step}} more per upgrade ({{v:storage_cost}} fame).

## Your vault

Your vault is a garden on an island of its own, in the look of the Nexus, with cherry blossom
falling all over it: `/vault` or the Vault portal on the Nexus spawn's island. In it:

- **Vault chests**, eight slots each, in rows on the raked gravel beyond the torii, that keep
  items safe when a character dies. A new account has
  {{v:vault_chests}}; walk up to a closed chest to buy another for {{v:vault_chest_price}} fame or
  {{v:vault_gold}} gold, or use a Vault Chest Unlocker. The fame price doubles every
  {{v:unlock_doubles}} chests bought with fame ({{v:vault_chest_price}}, then twice that from the
  next {{v:unlock_doubles}}...); the gold price stays the same and doesn't count towards it. The
  garden has room for 120 chests.
- (Not in your vault but in the Nexus: four **shared vault chests** in the vault yard, north
  across the spawn's pond, that every player can put items in and every registered player can
  take them from: a guest can put items in, but needs to register to take any out. They keep
  their items through restarts.)
- **Gift chests**, 42 of them in the two fenced yards either side of the path, where things sent to you arrive. You can take items out but not put them in. When you have more gifts than they hold, an emptied gift chest fills straight up with the next ones.
- The **Potion Storage**, the Armoire and the Guild Chronicle.
- The **Collection**, a golden trophy left of the spawn: every piece of gear (weapons, abilities,
  armor and rings) there is to get, in colour once your account has had it and dark until then.
  A piece counts as soon as it's in any of your characters' slots (picked up, forged, traded, or
  taken from your vault or gift chests); the first time you open it, everything your account holds
  counts. **All** lists every piece, and its outlines along the top show one kind at a time (staves,
  robes, rings...). **Dungeons** lists the untiered gear by where it drops, hardest dungeon first,
  then the unique items from Empowered Elder bosses under **Drops from Necromantic Boss**, the
  realm's, and the Divine Forge's; a piece from two places shows in both. Hover a piece for its
  tooltip.
- A **Training Dummy** beside the spawn. Shoot it and, 5 seconds after your first hit, the chat
  tells you (and only you) your damage and damage a second, your pet's included. It never dies and
  gives no experience. [Gear statistics](gear-statistics.html) has every class's numbers on it.

**The vault window:** in your vault, the chest button beside Quests in the side bar, or K (it can
be rebound in Options), opens every vault chest at once, numbered as they stand from the spawn
outwards, then your gift chests, then any gifts still waiting for a gift chest (**Waiting
gifts**: empty a gift chest to bring them out). Drag items between chests, or between a chest and your inventory
beside the window; a click sends an item across (from a chest to your inventory, or from your
inventory into the first free chest slot). Gifts only come out, into an empty inventory slot.
**Sort by** lays everything out chest by chest, or as one grid by type (weapons, abilities,
armour, rings, then the rest), by tier (Enthroned gear, untiered, then the highest tier down) or
by name, each item marked with its chest's number (G for a gift chest). Type to search by name:
the window shows only what matches and says which chests hold it. A right-click marks an item's
chest with a gold ring and its number.

A **Backpack** (1,000 fame in the Nexus's Specials shop, where one stall always has it) gives a character eight more inventory slots; <kbd>B</kbd>
switches between them (and the side bar's Inventory and Backpack tabs, which work with the vault
window open too; there <kbd>Ctrl</kbd>+<kbd>B</kbd>, as <kbd>B</kbd> types into its search). Like everything a character carries, it's lost when the character dies.

## Trading and the marketplace

**Trading:** click a player's name (in the nearby list, on the minimap or in chat) and choose
Trade, or type `/trade <name>` (which needs 2 rank stars). Both of you put items in and accept;
your backpack's items show in the trade window too, and what you get can go into your backpack
when your inventory is full. Almost every item can be traded, sold and dropped for other players,
Soulbound ones included. Only admin items and a few overpowered or test items can't: their
tooltips say "Untradeable".

**The [Marketplace](marketplace.html)** sells items to other players for fame, even while you're
offline. Talk to the **Market Broker** in the market square of the Nexus's market island, west of the spawn, (or `/market`
from anywhere): list items from your inventory or your vault, browse and buy what others sell, and
collect what you bought. Listings also stand at the market's stalls, where anyone can walk
up and buy them. The Broker keeps 5% of each sale. Untradeable items can't be listed.

## The shops

Every shop here sells for fame, except the gold shops: the **Elder keys** (`/shop elderkeys`, and
the Bazaar's Elder key stalls), the patterned cloths in `/shop dyes`, `/shop donor`,
`/shop donorpets` and `/shop america`. Gold isn't
earned in game: it's bought in the [Gold Store](../gold.html) on this site (€1 for 100 gold, with
bonus gold on bigger packs), with PayPal or a card, and reaches your account at once, even while
you play.

Every Elder dungeon's key is sold for gold only, from 10 gold (the Elder Pirate Cave and Spider
Den) to 100 (the Elder Lost Halls); they still drop in their dungeons. Each dungeon's page lists
its key's price.

- The **Nexus Bazaar**, the stalls along the shopping street of the Nexus's market island: stat potions, consumables,
  specials, dungeon and minigame keys, Elder keys (for gold), pet generators
  ({{v:pet_price}} fame) and clothing and accessories (cloths and dyes). Each shop has fewer stalls
  than items: the stalls take turns through its items, a few minutes each (a stall says when its
  item goes). Guests can't buy.
- `/shop` opens the shops: weapons, abilities, armor, rings, consumables, dyes, keys
  (every dungeon's key at the Bazaar's prices) and pets for fame, and the gold shops.
  `/shop dyes` has every dye and cloth: the solid colours for 20 fame each, the patterned cloths
  (stripes, rainbows, stars and the rest) for 20 gold each. Words after the shop's name show
  only what has them: `/shop dyes dark blue`, `/shop dyes rainbow`.
- The Divine Forge in the Nexus buys items for fame (its Sell for fame tab).

The Nexus Bazaar's specials and consumables:

{{gen:shop}}

Dungeon keys and their prices are on the [Dungeons](dungeons.html) page, and stat potions under
[Getting stronger](progression.html#stat-potions-and-maxing).

## Enchanted Keys and mystery boxes

An **Enchanted Key** opens its dungeon like the regular key **and** gives you a **Mystery ST
Crate**, into your inventory (or your gift chests if it's full). The Nexus Bazaar doesn't sell them
any more, as set (ST) pieces can't be found for now; one you already have still works.

Using a **Mystery ST Crate** gives one of these, with these chances:

{{gen:crate}}

- The **Mystery ST Chest** gives any set (ST) piece.
- **Mystery ST Shards** join: drop one onto another and they become one of their sum (a x3 onto a
  x3 makes a x6), up to x15; what's past 15 stays where the dropped one was. Double-click a x15
  to turn it into a Mystery ST Chest. Other tokens that show a count in their name (Hearts, the
  fragments, the coupons) join the same way.
- A **Mystery Key** opens a random dungeon's portal where you use it, as that dungeon's key would.
  Bronze opens the easy ones, Silver the middling ones, Gold the hardest, and now and then (10%)
  Oryx's Castle instead:

{{gen:mystery_keys}}

- A **Mystery Pet Stone** gives a random pet generator: Bronze a Tiny or Small pet, Silver a Medium
  one, Gold a Large one.
- The Bazaar's **Mystery Dyes** give a random clothing or accessory dye.
- **Lucky Clovers**, the **Loot Drop Potion** and **XP Boosters** start a boost when used
  (`/boosts` shows yours). The **Loot Tier Potion** doesn't do anything yet.

Items whose effect the server can't carry out yet (some boxes, pet skins and the like) say "This
item doesn't work yet." and stay in your inventory, instead of being used up for nothing.

## Keys

A **dungeon key** opens a portal to its dungeon where you use it. Every dungeon that has a key
lists it on the [Dungeons](dungeons.html) page, with where it drops and its price in the Bazaar.
**Incantations** are different: they open the locked portal Oryx 3 or Oryx 4 leaves behind, and
only beside it ([The Oryx chain](endgame.html#incantations)).

## Draw your own sprites: the Sprite Editor

**Sprite Editor** on the main menu lets you draw how an item looks. Pick an item and it starts
from the item's sprite as the game draws it, or choose **A new item** to draw the art for one that
doesn't exist yet (give it a name and say what kind of item it is). Draw at 8×8 or 16×16, the
game's item sizes, with a pencil, an eraser, a fill and a colour picker (B, E, G and I), both sides
at once with Mirror (M), and Ctrl+Z to undo. The preview shows it outlined in a slot, as it will
look in your inventory, beside the item's sprite now.

**Send in for review** sends it to the admins (you need a registered account; up to 5 can wait at
once). **My sprites** follows each one: waiting for review, approved, turned down (with the admins'
reason) or in the game. A sprite the admins approve comes with the next update, and the item's
tooltip, and its card on the [Gear](gear.html) pages, say **Sprite by** and your name. Art for a new
item waits until the admins make that item, credited to you.
