---
title: Getting stronger
nav: 4
section: Getting stronger
sprite: potion
eyebrow: Progress
summary: Levels and experience, fame and rank stars, stat potions and maxing, the realm, the Godlands, quests and events, and what happens when you die.
blurb: Levels, fame, stat potions and maxing, and what happens when you die.
image: potion-storage
image_alt: Potion storage in the vault: store stat potions, drink them, or max a stat in one go.
---
> **In short:**
> - Kill monsters to level up to **20**; every 1,000 experience after that is a point of **fame**.
> - **Stat potions** raise a stat for good, up to your class's highest. All eight at their highest is "maxed" (8/8).
> - Keep spare potions in your **potion storage** in the vault, so none are wasted.
> - When a character dies it's gone with what it carries, but its fame goes to your account.

## Levels and experience

Killing monsters gives experience to every player nearby, not only the one who landed the last
shot. Levels go from 1 to **20**; it takes {{v:level20_xp}} experience to reach 20. Each level
raises your stats a little.

- One kill gives at most a tenth of what your next level needs, or half if it's your quest
  monster. That's why low-level characters gain more from a crowd of weak monsters than from one
  big one.
- **Elder** monsters (in the Elder dungeons) give twice the experience, and twice that cap.
- An **XP Booster** gives {{v:xp_boost}} more experience until level 20 (`/boosts` shows yours).
  `/gear` gives every new character one.
- The Support Bot's **XP gifts** in the Nexus are free experience: see
  [Getting started](getting-started.html#the-support-bot).

## Fame, rank stars and class quests

Every 1,000 experience a character earns is one **fame** on that character, and experience keeps
counting after level 20. At level 20 every kill gives 10% more experience, so more fame. A kill
usually gives at most a tenth of a level's experience (half for your quest), but at level 20 a
boss (Oryx and his chain, realm events, dungeon bosses) gives its whole experience twice over, up
to 50 fame: Oryx 2 gives about 15 fame. At level 20 the Arena and the Admin Arena give three
quarters of the usual experience for a kill, so three quarters of the fame (levelling there is as
fast as anywhere). When the character dies, its fame, plus bonuses (for your equipment, for
beating your best with that class, for being there when Oryx the Ascended God falls and so on), is
added to your account. Account fame is what you spend in the Nexus Bazaar, the shops, the
marketplace and on upgrades.

To see what a death would give now, open the **Records** tab of your character card (beside the
HUD): its foot says **Death fame** and the total. Click it for the breakdown: your fame, each bonus
earned so far and what it adds (each counts on the fame and the bonuses before it), then the bonuses
not earned yet and what each needs, such as **Chain Breaker** (+10%) for being there when Oryx the
Ascended God falls at the end of his chain, and **Bane of the Mad God** (+10% more) for five
chains. Hover one for its description. A bonus that counts towards a goal says how far along you
are (3/14), and hovering one that asks for a set of dungeons names those still to clear.

Each bonus counts on your fame and the bonuses before it, in this order. A dungeon counts once
you're credited with its clear (near one of its bosses when the last falls); the dungeons and
realm event bosses only count from the 2026-12 update on.

{{gen:fame_bonuses}}

Each class has {{v:star_count}} **class quests**: having a character of that class reach
{{v:stars}} fame. Fame counts while the character is alive, so you don't have to die to complete
them. Every class quest you complete is one **rank star**, so with {{v:class_count}} classes there
are {{v:max_stars}} stars in all. Your star's colour moves through nine colours as you go:
light blue, blue, violet, red, red-orange, orange, gold and pale yellow, spread evenly up to the
top, and white only when every class quest of every class is done ({{v:max_stars}} stars).

- The character screen shows your rank (hover over it for the colours), each character's next
  class quest and how many of its 8 stats are maxed (a gold **8/8** when all are). Type to search
  it by class (or skin) name, <kbd>Enter</kbd> playing the first match; show **All**, only the
  **8/8** characters or those **Not 8/8**; and sort them by **Recently played** (the default),
  **Most fame**, **Most stats maxed**, **Class** or **Newest**.
- Your star shows next to your name in chat and over your head.
- Trading with `/trade` needs 2 stars.

## Stat potions and maxing

Each class has a highest value for each stat. The [Classes](classes.html) page lists them.
Stat potions raise one stat for good:

{{gen:stat-potions}}

A character with every stat at its highest is "maxed" (8/8). A potion drunk on a maxed stat is
wasted, so keep spares in your **potion storage**, in your vault: it holds {{v:storage_base}} of
each potion to start, and each upgrade ({{v:storage_cost}} fame) adds {{v:storage_step}} more. From
its window you can store, take out, drink, or drink just enough to max a stat.

**Infernal potions**, forged at the Divine Forge from an Infernal shard and 100 of a stat's potions
(see [Forge](forge.html#forge-shards-and-the-forge-storage)), go further: drunk with that stat
maxed, one adds what the stat's own potion adds past your class's highest (5 Life or Mana, 1 of
the others), up to five of them: 5 Defense, say, or 25 Life over. A stat past its highest shows in
orange rather than gold, and stays there.

A **Potion of Max** Life, Mana, Attack, Defense, Speed, Dexterity, Vitality or Wisdom (each Elder
dungeon's boss drops one, listed on [Dungeons](dungeons.html#elder-dungeons); Max Life from the
Elder Tomb's) fills that stat to your class's highest at
once; if it's already there, it puts 6 of that stat's potions into your potion storage, as many as
fit. If that storage is full, the potion isn't drunk and stays with you.

A **Potion of Oryx** counts as all eight potions at once. It's rare from the deepest Oryx stages
and can be forged from one of each stat potion (at the Divine Forge). For a stat that's already maxed, its
potion goes to your potion storage instead (the message says which). If that storage is full, the
Potion of Oryx isn't drunk at all: it stays, and the message says which storage to empty.

Health and magic potions (not stat potions) stack up to {{v:potion_stack}} in the HP and MP slots
next to your inventory; drag one there or double-click it, or walk over a loot bag that holds them
and they go on the stacks by themselves (what doesn't fit stays in the bag). <kbd>F</kbd> and <kbd>V</kbd> drink
them.

## The realm

A realm is the big shared map where most of the game happens. You arrive on its beaches, and the
monsters get stronger the further inland you go: from the shore, through the lowlands, midlands and
highlands, up to the grey **Godlands** in the middle.

Dungeon portals drop from many realm monsters; take them. Each realm portal in the Nexus (the caverns in the shrine's floor, on the island south of the spawn, down the stone bridge) shows
how many players are inside; `/realm` takes you into Realm 2.

[Realm 2](realm-2.html) is another kind of realm, always open from the Nexus and made afresh each time,
with a land of its own for every realm event.

### The Godlands

![The Godlands: the realm's grey heart, where its gods roam](godlands)

The Godlands are the realm's highest ground and its richest. The gods that live there:

{{gen:godlands}}

They drop the realm's best gear and stat potions, and several drop dungeon portals. Each god drops
one kind of potion, more often the tougher it is: about one in 25 from a small god that comes in a
group, up to one in seven from Fenrir.

Among them walk five gods out of the old myths, each alone and each a fight of its own:

- **Loki** plays a trick every few seconds: a wheel of knives, green fire under your feet,
  illusions of himself (they burst into knives when hit), a feint, a spiral of seidr. One trick in
  six backfires and leaves him stunned and open: that's the time to hit him.
- **Chronos** sweeps the hands of time round him, two streams turning opposite ways, and on the hour
  strikes everything near him and throws a ring of scythes: get away when he tolls. Below half
  health, time runs fast.
- **Raijin**'s lightning lands where you stand when it's called (the ground is marked first), so
  keep moving. Now and then he stops to beat his drums in rings of lightning.
- **Apollo and Artemis** come together, the twins: his sunfire, her arrows and the dark of the
  moon. Kill one and the other grieves and turns wrathful, so bring them down together.
- **Fenrir** runs you down, leaps where you're heading and bites, and brings his pups. Below 40%
  his chain breaks and he howls.
`/godlands` takes you straight there from anywhere (outside a realm, to the busiest realm first).
Be at least level 20 and bring friends.

### Quests and the quest arrow

Your **quest** is a strong monster near your level. An arrow at the edge of the screen points at
it, and it shows at the top left of the screen with its health and the five players doing the most
damage to it.
In a dungeon your quest is its boss, whatever your level: the arrow leads to the nearest one,
however far it is.
Killing it gives a bigger share of experience. `/getquest` names it.

### Realm events

Every so often a realm event appears and is announced to the realm: a boss or a group of them,
worth more loot than anything around it. They're the realm's main quests.

{{gen:realm-events}}

Some of them play differently from the rest:

- **The Gilded Thief** counts its stolen hoard until someone comes near, then runs. It stays
  away from you, blinks off in a puff of smoke leaving a decoy that looks just like it (a gold ring
  on the ground shows where it will come out, a moment before; decoys burst
  into coins when hit), and throws gold bombs that land where their mark shows. Each time it loses
  a quarter of its health it drops a **Gilded Coffer** full of potions, and a third of those are
  mimics that bite when you come close. Catch it within three minutes of being seen, or it gets
  away with the rest: then it doesn't count towards closing the realm.
- **The Starborn Colossus** lies glowing in its crater until someone comes near, then wakes in a
  rain of meteors (each lands where its mark fills). Four moons orbit it and harden its skin; shoot
  them all down and it lies open to heavy damage for a while before raising more. At half health it
  goes supernova, then fights on with spiralling stars and fragments of itself, and near the end
  collapses into rings of dark stars.
- **The Blight Mother** seeds **Spore Pods** round her. Each pod heals her while it stands and,
  left to ripen, bursts into a ring of spores and a Sporeling, so someone has to weed while the
  rest fight. Her spore clouds make you Sick (no healing). At 60% she tears up her roots and stalks
  you, and at 25% every pod she has ripens at once.
- **The Rime Herald**, the Frozen Court's herald, walks a barrow of snow and old graves throwing
  ice lances, rings of snowflakes and hail that slows you. At 65% it raises four **Frozen
  Sarcophagi** round it and is Armored until they are broken, each letting out one of its dead,
  and raises them again every 20 seconds or so. Below 30% it calls a whiteout and runs you down
  under falling hail. It always leaves the portal to the **Ice Tomb**.
- **The Rock Dragon** (the Dragon Head) roams its tiled ground untouchable until you come within
  20 tiles, then lays out a body of seven segments and flies at you in long curving lines,
  breathing fire ahead of it, faster as its body falls. Each segment burns what it touches and
  leaves a bomb when it dies. With the body broken the head grows and can be hurt; at half health
  it lays a new body of seven eye segments that fire out of both sides, and once those fall it
  fights to the end. Bats come from the ground's corners and burst beside you. It leaves the
  portal to the **Lair of Draconis**, and half the time the Lair of Shaitan's.

**Empowered events.** One event in twenty (more in a busy realm, up to one in eight) arrives
**Empowered**, the realm's restless dead pouring into it. A banner tells the realm, and it shows
pink in the event list and on the minimap. Its boss glows, stands bigger with souls swirling
round it, fights faster and hits harder, and fights as an [Empowered boss](necromantic-relic.html#the-empowered-form)
does: the souls' bolts and rings, Wailing Souls, and the souls' phases as the whole event's health
falls. Below half its health it unleashes an attack of its own, named over it as it begins (the
list above names each one): the Cube God's Hypercube (cells that burst round you, the middle
last), the statues' Twin Judgement (one half of the ground, then the other), the Avatar's
Lockdown (turning beams and blasts that lock on) and so on. The rest of an event's monsters (the
Pentaract's towers, the other statue, the guardian bees, the moons) come Empowered too: stronger,
without the souls. An Empowered event gives **double cores**, **three times the chance** of its
Realmforged item, and every chance of its loot doubled as an Empowered boss's is. A dungeon
portal it leaves opens the dungeon's **Elder** form where there is one: the Grand Sphinx's the
Elder Tomb, the Hermit God's the Elder Ocean Trench, the Ghost Ship's the Elder Davy Jones'
Locker, the Lord of the Lost Lands' the Elder Ice Cave, the Avatar's the Elder Shatters and the
Dragon Head's the Lair of Elder Draconis. When its boss falls the souls go free. An event that was Empowered comes back so after a server update.

Every event also has a **signature line**, a UT and a Realmforged item it drops, and gives
the players who helped with it **Realmstone** and its own **core** in their own loot bags; used,
they go into the forge storage, for the [Realmforge](forge.html#the-realmforge) to make them from.

Each drops weapons found nowhere else: the Heart of Gold Prism, Keychain Cutlass and Dueling
Daggers (the Gilded Thief), the Comet of Calamity, Starlight Recurve and Moonbeam Blade (the
Starborn Colossus) and the Gaseous Glaive, Corrosion Cutter and Sewer Cocktail (the Blight
Mother). The Rime Herald drops the Ice Tomb's Frozen Wand, Arctic Bow and Tome of Frigid
Protection instead.

Events scale with the players around them. An event boss has 60% of its health when 1 or 2
players fight it, and 20% more for each extra player who comes near, up to three times its health;
it never loses health it has gained, and one below its full health gives that share of the
experience. The next event appears 15 seconds after the last is defeated, out of sight but near a
player. Busy realms run two events at once from 6 players and three from 12, and an event nobody
fights for 10 minutes lets another one come. The Avatar of the Forgotten King, who opens the
Shatters, only comes as an event to a realm that has had 5 or more players, but every realm has one
waiting from the start in its arena in the mountains, ringed by four Killer Pillars.

Each event killed counts towards closing the realm, which takes {{v:realm_close}}; the chat shows
the count (for example "[3/8]"), and everyone elsewhere is told which event was killed in which
realm ("Medusa killed in realm Titan."), and when a realm closes ("Realm Titan closed."). The count, the realm's name and the events up carry on through
server updates and restarts. Then Oryx closes
the realm, and a little later everyone still inside is sent to **Oryx's Castle**, the start of the
[Oryx chain](endgame.html).

### Loot

Monsters drop loot in bags. The bag's colour says how good it is, from brown up to white, the
rarest, which is announced to everyone. Bags of good loot are soulbound: they're yours alone, and
you need to have done enough of the damage to get one. Doing more of the damage also raises your
chance at every drop.

**Healers and buffers get loot too.** Healing players with your ability while they fight, or
buffing them (Berserk, Damaging, a tome's or seal's Healing, a seal's boost and so on), gives you
**assist credit** on whatever they hit: half of each hit they land while your buff lasts, or for up
to 5 seconds after a heal. Debuffing a monster yourself (Curse, Slow, Paralyze and the like) gives
you a quarter of the hits other players land on it while the debuff lasts. Assist credit counts
like damage for drops and soulbound bags, on top of any damage you do yourself, but:

- it counts for at most a fifth of the monster's damage, and never takes you past its top damage
  dealer;
- healing someone at full health, or yourself, gives nothing, and a small heal gives less than a
  big one (healing a tenth of their health or more gives the full 5 seconds);
- it only comes while you're actually helping: standing near a group gives nothing;
- the damage dealers' own shares and loot don't change.

The boss panel at the top left shows each player's assist credit in green (+1,850) beside their
damage, counted as it counts for loot, and their share includes it.

- On weekends every drop is 30% more likely.
- A **Loot Drop Potion** (Nexus Bazaar) raises your drop chances for a while.

## The Arena

The Arena is waves of monsters that get harder as you go, until everyone has fallen. It plays in
**seasons**, each with its own leaderboard: Season 1 (*The Mad God's Trial*) is over and kept as it
ended, and **Season 2, *Rise of the Fallen***, is being played. The players of Season 1's #1 solo
run and #1 group run keep a hot pink glow for good, picked in the Customize window (see the
[Hall of Champions](champions.html)).

### Season 2: rounds

Every wave is a **round** from one of nearly 80 dungeons and corners of the realm: its boss or
bosses and its own monsters. The waves fall into six tiers, and each tier deals its rounds from a
shuffled pile, so you won't meet the same dungeon twice before the rest of its tier have come.

| Waves | Tier | Where the rounds come from |
|---|---|---|
| 1-5 | The realm | the realm's gods (the Lich, the Ent Ancient, the Oasis Giant, the Deathmage) and Realm 2's bosses |
| 6-11 | The Godlands | the Godlands' gods, Realm 2's events, the Snake Pit, the Undead Lair, the Abyss, Candyland, the Sewers, the Mad Lab, the Ruins and more |
| 12-19 | Dungeons | the Manor, the Woodland Labyrinth, the Deadwater Docks, the Cave of a Thousand Treasures, the Ice Cave, the Library, the Cemetery, the Sphinx, the Ocean Trench, the Puppet Master and more |
| 20-29 | Hard and Elder dungeons | the Tomb, the Ice Tomb, Oryx's Castle, the Crystal Prisoner, the Lost Lands, the Parasite Chambers, the Cult's lieutenants, the Elder Cemetery and dragons and the other Elder dungeons |
| 30-39 | The end of the realm | Oryx 2 and 3, the Shatters, the Lost Sentry, the Cultist Hideout, the Void, the Cnidarian Reef, the Doorwarden, the Elder Ocean Trench, Tomb and Graveyard |
| 40 and on | Legends | Oryx 4 and the Ascended God with their courts, the Elder Shatters, Cult and Void, the Elder Snake Pit's, Undead Lair's and Abyss's gods all at once, Limoz, the Ivory Wyvern |

Bosses are kept to their tier's health, so a raid boss in the ring is a hard fight rather than a
long one. From wave 40 they grow tougher every wave.

**Shapes.** A round may come in another shape (never the same one twice in a row):

- **Horde:** no boss, but three times the monsters, some of them Rare.
- **Clash:** two dungeons at once, each with its boss.
- **Boss Rush:** three bosses of the tier, one after another: the next comes as the last falls.
- **Throwback:** a boss from two tiers back returns Legendary, with more of its monsters.
- **Showdown:** every tenth wave, a fight of its own: the Godlands' four gods together (10), the
  Tomb's three guardians (20), the Battle for the Nexus's four bosses (30), and from 40 Oryx's
  court, the Elder Cult and the Elder Tomb in turn.

**Twists.** From wave 6 a round may have a twist, more often as you go and always from wave 40:

| Twist | What it does |
|---|---|
| Elite | the bosses are Epic (half again their health, more defense), a third of the monsters Rare |
| Swarm | twice the monsters |
| Ironclad | every monster has more defense |
| Frenzy | the monsters move half again as fast |
| Bounty | the wave pays twice the fame |
| Blessing | you hit harder and faster for the wave's first 20 seconds |
| Golden | the wave's loot isn't halved |

**Empowered bosses.** From wave 12 a fight may bring an Empowered Elder boss, as a
[Necromantic Relic](necromantic-relic.html) raises one: the souls stir, and four seconds later it
rises in the middle of the ring, with its souls' attacks and its Empowered loot. It's rare (3% a
fight at wave 12, rising to 8%, never on a Showdown and never within five waves of the last one),
and the chat tells the whole server. Slaying it pays everyone in the Arena 200 fame, and the
leaderboard counts the Empowered bosses each run slew. Which ones can rise grows with the tiers:
the Snake Pit's, Undead Lair's, Abyss's, Jungle's, Manor's and Pirate Cave's Elders first, then the
Cemetery's, the Beach's and Draconis's dragons, then the Ocean Trench's, the Tomb's and Skuld.

**Seeing what's coming.** A banner shows each round as it begins (its wave, its name, its shape
and twist and what they do, and its bosses), and the box under the wave counter keeps its name
while you fight. Between waves the vote panel shows what the next fight will be. An Empowered
boss rising and a boss rush's next boss get banners of their own.

### Playing the Arena

- **Oryx in the Arena** appears in the middle and is invulnerable for his first 5 seconds. He has
  less health than in his own dungeon and only fights his first phase, over and over: no calls
  for help, shields or rage.
- **The ring:** you arrive in the forest outside a walled ring and walk in through one of its four
  gateways while the countdown runs. When the game starts the gates shut, and anyone still outside
  or in a gateway is moved just inside. Mind the lava inside the walls. Once the gates are shut,
  monsters stay inside the ring too: none can cross its walls, and one that gets out anyway is put
  back on the nearest floor. Once a wave's bosses and its own monsters are dead, whatever they
  summoned that's still about 15 seconds later fades away, so the next wave isn't held up; and
  once no boss is left, a monster that has stayed untouchable for 20 seconds fades too.
- **Where:** the **Arena** portal, a sand pit sunk into the floor of the Nexus's shrine of the
  realm portals (north-west of the spawn, west of Realm 2's vortex), or `/arena` from anywhere: both lead
  to the same game. Everyone who goes in before a game's countdown ends plays that game. Once a
  game has started, the portal (and `/arena`) opens a new one. `/arenas` lists the games running.
- **Less fame** in the Arena and the Admin Arena. The Arena pays fame after every wave: five times
  the wave alone, or half that in a group (wave 10 pays 50 alone, 25 each in a group), half of
  what it used to. At level 20 kills there give three quarters of the usual experience, so three
  quarters of the fame on your character, and of the death bonuses that come from it. Levelling below 20 is as fast as anywhere, and the
  quest and achievement rewards for Arena waves are unchanged.
- **Loot is halved** in the Arena and the Admin Arena, since losing there costs nothing (a Golden
  wave's isn't). A boss (a wave's boss, or Oryx) drops loot as often as anywhere else, but half the items, rounded up: if
  you'd have got 4 items you get 2, and 1 stays 1. Oryx 3, 4 and 5 also drop each item half as
  often, so they give about a quarter of their usual loot. Any other monster drops each item half
  as often. Pets are halved again on top of that: each pet drops half as often as the rest of
  the loot there. Loot boosts (weekend, Loot Drop Potion, events, the Legends) still count on top.
- **Between waves** you rest for 5 seconds, 15 from wave 10 and 20 from wave 20. Everyone is
  invulnerable for the first 2.5 seconds of each wave, 5 when an Oryx comes.
- **Voting** (the panel under the wave box, before the first wave and between waves):
  - **Next wave** starts the next wave (or the game) in 3 seconds once at least half of the players
    have pressed it: 1 of 1 or 2, 2 of 3 or 4. Press it again to take your vote back. Typing **GO**
    in chat counts as pressing it. If not enough vote, the rest runs out and the wave starts anyway.
  - **+1, +2, +5** combine waves into one fight: +5 brings the next five waves' rounds all at
    once. It takes more than half of the players (2 of 2, 2 of 3, 3 of 4), and the fight brings the
    most waves that many picked at least, so with picks of +5, +2 and none it's 2 waves. Alone, you
    decide. Your pick stays from break to break until you change it (+1 is no combining).
  - A combined fight pays each wave's fame and counts each wave for quests and achievements, the
    same as playing them one by one: it only saves time. Up to five waves combine before wave 30;
    from wave 28 on (Oryx's stage) a fight brings at most two, and when more than one has an
    Oryx, the others stand a few tiles to the sides of the middle. With a Gilded
    [Realm Pass](realm-pass.html) your own pick can be +5 at any wave, past wave 30 too; the
    others' picks keep their limit, so in a group it takes most of you gilded to fight five.
- **The Arena Chests:** two chests stand just south of the middle. Anyone in that Arena can put
  items in or take them out, and they don't vanish like loot bags. They're gone with the Arena,
  though: anything still inside when everyone has left is lost. Soulbound items can't go in.
- **Losing doesn't kill you.** A hit that would kill you in the Arena sends you to the Nexus at full
  health, with your gear and fame: no grave, and it doesn't count as a death.
- **The leaderboard:** the golden trophy beside the Arena portal shows the current season's best
  run (its wave, how long it took, who took part and the Empowered bosses it slew) as you walk by;
  stand on it for the top ten, with a tab for each season and solo and group runs on their own
  tabs. A Season 2 run also shows the round it fell at. `/leaderboard` lists the current season,
  `/leaderboard 1` Season 1. A new best of the season (from wave 10) is announced to everyone. The
  best solo and group players of the current season also stand in the
  [Hall of Champions](champions.html).

## Dying

Death is permanent. When a character dies, it's gone, with everything it was wearing and carrying,
and a gravestone marks the spot. The world stops for a few seconds and greys, the screen tells you
what killed you (a click or a key skips it), and then comes the death screen, counting up your
fame. What you keep:

- its **fame**, added to your account with bonuses;
- everything in your **vault**, your potion storage and your gift chests;
- your rank stars and class quests.

The Legends screen (on the character screen) has the top characters and a **Recent Deaths** tab:
the last 20 characters to die, with what killed them and where. A player with a character in the
top 20 of the week, the month or all time is a legend: their characters glow red in the game and
get a 1% loot boost (`/boosts` shows it), from the next time they enter a world. Pushed off every
top 20, they lose both the same way.

Every death can be **replayed**: on the death screen (your own, a grave in your Graveyard, or anyone's
in Recent Deaths), **Watch replay** shows the character's last 20 seconds or so as they saw them.
Pause it, slow it down, step through it a second at a time or drag along its timeline. Every hit they
took lands on them as its shot strikes, is marked on the timeline and listed beside the picture:
what dealt it, its damage before and after defense, and the health left, with the killing blow outlined, so you can see exactly what
killed you (and tell the staff if something looks wrong). In the corner of the picture are the keys
they held: the four ways they walked, the mouse while they shot, the ability and the Nexus key, each
lit while held (shown as your own keys; older replays have none). **Download** saves the replay as a file
that plays again when you drop it on the game's window. Replays are kept for 30 days, and for good
when the death makes the all-time Legends.

A death that doesn't happen is kept too. When an amulet that resurrects (or a ring's
[Guardian Angel](imprints.html)) carries a character off from a killing blow, those last seconds
are saved as a replay, and the Legends' **Deaths Saved** tab lists the server's latest 30 (admins' left out): who,
what would have killed them and where, the item that saved them, and the blow they lived through
(its damage against the health they had left). Click one to watch it; it ends in gold, with what
saved them. The tab also counts every death cheated on the server.

Every replay has a **Comments** tab beside its hits (the C key switches to it): what other
players thought of the death or the close call. Anyone signed in to an account can add a line
(140 characters at most, one every few seconds); comments last as long as their replay does.

The living have their own boards: the [Hall of Champions](champions.html) in the Nexus, whose top 10s
hold rewards of their own.

So store what you can't afford to lose before a risky run, and don't take your best gear
somewhere you aren't ready for.

### The death spin

A character that dies with at least 20 **base fame** (its fame before the death bonuses) spins a
loot reel on the death screen. Its base fame sets the tier, and the tier the chance of each
rarity:

| Tier | Base fame | Common | Uncommon | Rare | Epic | Legendary | Divine |
|---|---|---|---|---|---|---|---|
| Bronze | 20 | 55% | 33% | 9.8% | 2% | - | 0.2% |
| Silver | 150 | 30% | 40% | 22.6% | 6% | 1% | 0.4% |
| Gold | 500 | 10% | 32% | 39.5% | 15% | 2.7% | 0.8% |
| Platinum | 1,500 | - | 15% | 44.5% | 33% | 6% | 1.5% |
| Diamond | 4,000 | - | - | 34.5% | 50% | 13% | 2.5% |
| Mythic | 10,000 | - | - | 14.5% | 55% | 26.5% | 4% |

- **Common:** stat potions, Lucky Clovers and loot potions, small pets, T10-T11 weapons and armor.
- **Uncommon:** Greater stat potions, Potions of Oryx, Superburgers, Golden Lucky Clovers, Mystery
  ST Shards, medium pets, T12 gear.
- **Rare:** Potions of Max (one stat), T13 gear, the smaller boss pets, Mystery ST Chests,
  Ambrosia.
- **Epic:** Potions of Max, T14 gear, boss pets (Malphas, Geb, Bes, Septavius and more), Character
  Slot and Vault Chest Unlockers.
- **Legendary:** Infernal potions, the Sphinx, Cube and Cookie pets, Potions of Maxy, unlockers.
- **Divine:** a white-bag item, gear of tier 15 and up, a Lil' Oryx or a Potion of Maxy.

A Legendary or Divine prize is announced to everyone online.

**Getting your items back.** Some of what the character was carrying (equipment, inventory and
backpack, picked at random) comes back as well. Health and magic potions (Minor, regular and
Greater) never come back. The first item comes back a quarter of the time,
each further one at half the chance of the one before, and each step of base fame doubles every
chance:

| Base fame | Sure to come back | Then |
|---|---|---|
| Under 400 | none | 25% chance of one, 12.5% of a second... |
| 400 | none | 50% chance of one, 25% of a second... |
| 800 | 1 | 50% chance of a second, 25% of a third... |
| 1,600 | 2 | 50% chance of a third... |
| 3,000 | 3 | 50% chance of a fourth... |
| 6,000 | 4 | 50% chance of a fifth... |
| 12,000 | 5 | 50% chance of a sixth... |
| 20,000 | 7 | 50% chance of an eighth... |

The prize and the items go to your **gift chest**, in your vault. Imprints on returned items are
lost. Deaths that don't count (the Arena, test worlds, a broken resurrection item) don't spin.
