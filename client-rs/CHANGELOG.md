# Changelog

What changed in the game, in plain words for players: the client, the servers and the content.
The game shows this in its Changelog window. Newest first.

Every change goes under `## Unreleased` at the top as soon as it lands. Publishing a client
version (`python tools/build_client_rs.py --publish`) needs a section for that version and
refuses while an `Unreleased` one is left, so rename it to `## <version> (<date>)` then. The
version number itself is in `client-rs/Cargo.toml`.

Keep each version short: changes go under `### ` group headings (Oryx 5, Arena, Items, Game and so
on), one line per change players notice, summed up rather than item by item (the wiki has the
details). Add to a group's line when a change adds to it, rather than adding another line.

## 2.7.11 (2026-12-29)

### The realm
- **Track what you want to find:** the new Track button by the map (or T) lists every dungeon, monster and land of the realm. Pick a dungeon to see who opens it, the best chance first, and whether they're in your realm now. Track it and an arrow leads you to the nearest, then to the portal once it's open, with a Teleport button when a waystone is closer. It goes with you from realm to realm, and `/track beachzone` in the chat does it too.
- **Every land is there from the start:** all eighteen lands of Realm 2, with their monsters, quests and dungeons, before their events come. The island is bigger for it, and the Godlands still lie between them. Each event now comes to its own land.
- **Lands have their names on:** you see a land's name and its dungeons as you walk in, and the map names them.
- **The wiki says where to go:** a new Lands page has each land's event, quests, monsters and dungeons, every dungeon's page names the land of whoever drops it, and a Track button copies the command for you.

### Dungeons
- **The Lost Halls made whole:** new halls every visit, some 25 rooms of Crusaders, Oryx's army, golems and the Grotto. Break the flame pots: the third flame wakes the Agonized Titan, and his death opens the Cultist Hideout. The Marble Defender guards the way to the Marble Colossus, who walls the room up behind you. He has over twenty phases, with pillars, lasers and Marble Cores to break, and then a second life in which the Void takes him piece by piece.
- **The Cultist Hideout made whole:** new corridors every visit, now and then with two graves off them. Malus, Argus, Gaius, Basaran and Dirge fight you together for three rounds, call the demons Molek and Balaam between them, and at the end become one.
- **The Void made whole:** the Void Entity circles its platform while rivers cut the floor in four and its rim sinks ring by ring, so don't take too long. At a tenth of its health it heals and sends out four copies of itself, and it dies through the shapes of five other bosses.
- **Their Elder versions too**, faster and with the Elder bosses' own phases: the Reckoning, the Pentagram and the Singularity. Health and drop chances are as they were; the three bosses' Marks, a pile of Gravel and a Mini Malus skin for the Sorcerer are new drops.
- **The Elder Tomb's last god goes to its hall:** a god raised with a Necromantic Relic once all three were dead stayed in the tomb. Now it opens the way to the Hall of Judgement as the others do.
- **The Nightmare Colony can always be beaten:** in the Parasite Chambers a trap or a summon could destroy a barrel as it came back, and with both of the boss's barrels gone its shield never opened again. Barrels now always return. The boss flashes blue whenever it takes a barrel to hurt it, and no hit skips a phase.
- **Bigger Oryxes in the Sanctuary and the Inferno:** Oryx the Celestial Mad God and Oryx the Infernal Mad God stand a fifth larger. Their fights are the same.

### Palemaster
- **A class of its own:** it no longer plays like the Necromancer. In place of a skull it wears a **Graft**, a dead hand: aim at an enemy up to 9 tiles away and the hand drags its soul out, towards you. Everyone's shots at the soul hurt the body, against only half its defense. Hurt it enough in time and it tears, bursting on the body and all around it. If the body dies first, the hand goes on to the next enemy's soul. There's no cooldown, only the MP cost, and it doesn't heal.
- **Twelve Grafts:** nine tiers, and three untiered ones from Septavius the Ghost God, Davy Jones and the Void. The skull your Palemaster wears moves to its inventory, and it gets a Graft of the same tier.
- **A new look, and five skins in the Armoire:** the Plague Physician, the Pale Bride, the Old Gravedigger and the Moonmoth Priest, and the larger Soulreaver.

### Sharklord
- **The Sharklord's spells no longer heal:** the Maw of the Deep, the Megalodon and Rimejaw give no health for what they bite. Their damage and Frenzy are the same.

### Items
- **Log Slog and Sword Shield:** the Elder Spider Queen drops each a fifth as often, and the Divine Forge pays 100 fame for one instead of 500.
- **The Tome of the Mushroom Tribes works:** its Healing Mushroom only stood there and never healed anyone. Now it heals up to 10 players within 6.5 tiles, the most hurt first, for 55 health at once and twice more over the next two seconds. The Priest's Wisdom raises it, as with other tomes. Plant it where your party needs it.
- **Three more items work:** what each of these throws never did anything. The **Orb of Aether** opens a rift for 4 seconds that paralyzes enemies near its middle and slows those further out. The **Perennial Cranium** grows a flower that hurts enemies and heals your party for 5 seconds. **Hanagasaku**'s star plants a bud that bursts for 900 after a second and a half.
- **Many more items do what they say:** what these threw or summoned only stood there, or never came.
  - **Traps:** the Honeytomb Snare, Mimicry Trap (its decoy lasts 3 seconds), Lifebringing Lotus, Painbow (much stronger: 70 to 130 damage twelve times) and Blacklight Artifice, which now lands where you aim and reaches 6 tiles.
  - **Other abilities:** the Slurpian Sea Scroll (it bursts twice), Wavecrest Concertina, Pharaoh's Requiem (its mask rises where you aim), Chief's War Horn, Orb of Conquest, Tyrant's Toxin, Demon Lord's Skull, Tome of the Tarnished Gods and Fractured Gemstone Wakizashi.
  - **Worn:** Soul's Guidance, the Tiara of Eggscellent Sturdiness, the Oryxmas Ornaments and Ornaments of Unity, the Performer's Hat, the Diplomatic Robe (125 damage a zap, not 250), the decoys and poisons of the Alien Cores and the Entropy Reactor, and Toxic Terror.
  - **Used up:** a Drake Egg's drake fights by you for 30 seconds, one of each colour at a time, and Rock Candy explodes.

### Realm Pass
- **No more gold in the Wayfarer's Cache:** the 50 gold is out of it, so everything else in it comes a little more often.

### Hard Mode
- **Twice the vault with a Gilded Realm Pass:** while your pass is Gilded, each of your Hard Mode characters can keep 16 items in your vault instead of 8. When the season ends they keep what's there, and can put more in once they're back under 8. A second chest's worth needs a second Hard Mode chest: turn any empty one into it from the vault window.
- **Rewards it can use:** what a Hard Mode character earns all by itself is its own: quests, First Steps, period bonuses and the Warcaller's community goals. Claim it on that character and the items wait in its own **reward chest**, in the Hard Mode court of your vault. The rest goes to your gift chest as before. The quest log and the Warcaller show what this character did itself, and ask before a reward goes where it can't use it. If it dies, what's left in its reward chest goes to your gift chest. Its own count starts with this version.
- **Clearer about resurrection:** the rules shown when you make a Hard Mode character now say that resurrection rings and amulets don't work.

### Game
- **Portals pressed twice let you in:** since 2.7.10, pressing a portal again before you had left could throw you out with "Invalid reconnect key." Now only the first press counts.
- **The browser's loading screen tells the truth:** it said "Downloading" and 68 MB on every visit, though your browser keeps the game and only fetches what changed. Now it says how far it is, and how much it really downloaded, if anything.
- **Guests can always register:** once the game had updated itself, a guest had no Register button and was offered Link Discord, which refuses guests. Register now stays. A guest who starts the game with no connection no longer loses their characters either.
- **Low health shows round the screen:** below 40% health, blood creeps in from the sides and corners of the view, further and beating faster the less you have left. It draws back as you heal.
- **Purple damage on broken armor:** every hit on an Armor Broken enemy shows its damage in purple, as armor piercing shots do, so you can see when its defense is gone.
- **Fame and items go back when a character is revived again:** the first time staff bring a character back, you keep the fame its death paid and the items it gave back. From the second time on, both are taken back, and so is the death spin's prize if it's still in your Gift Chest.

### Pets
- **The Lil' Oryxes redrawn:** all six look like the Oryx they come from again. The Celestial, Infernal and Ascended ones are small copies of the new Oryx 3, 4 and 5; Lil' Oryx, the Wine Cellar one and Christmas Oryx are drawn as finely, and the Wine Cellar one moves now. Their generators have finer icons, and Christmas Oryx has his own. What they do hasn't changed.
- **Pet drop rates on the wiki:** each dungeon's page lists the pets that drop in it, from which monster and how often, and the Pets page says it for every pet, in the realm and the Crucible too.
- **Six pets that never dropped now do:** Werewolves, Mini Werewolves and Zombie Hulks join the first area of the Haunted Cemetery and the Elder Cemetery, with the Black Wolf, Lil' Werewolf, Grey Wolf and Kythal the Skull. In the Toxic Sewers you may find the Master Rat: answer his riddle and he throws in four turtles, which can drop the Skunk and the Turtle.

### Key & Pet Storage
- **Storage upgrades cost twice the fame again:** 2,000 instead of 1,000, for the Potion Storage and for each half of the Key & Pet Storage. The Key & Pet Storage's price in gold is still 100.

## 2.7.10 (2026-12-29)

### Events
- **White Winter**, until the end of 12 January (UTC): everything that drops in a white bag drops 1.5 times as often, everywhere, and so do Necromantic Relics from the Elder bosses.

### Dungeons
- **The Forest Maze, remade:** 17 to 21 clearings, joined in a new way each visit by dark passages that hide whoever is in them, under a canopy of leaves. Its goblins and squirrels are tougher and have tricks of their own: leaf magic that silences you, acorns that stun you. They drop loot now, and Mama Megamoth has two items of her own, the **Bramble Bow** and the **Cocoon Quiver**. The realms' hobbits, elves, goblins, nymphs, Sandsmen and Dwarf Kings can open the way in.
- **Realm Portals lead to Realm 2:** the portal a dungeon's boss leaves now always takes you to Realm 2, never to one of the old realms: back to the one you came from, or to the Nexus's.

### The realm
- **Set pieces' chests have loot again:** the chests that stand in some of the realm's ruins and lairs were empty. Now they hold what they were meant to.

### Realm 2
- **No more crowds of Metal Golems:** the grey golems made more of themselves wherever players were, each with four satellites, until they filled the forests. Now there are only as many as of any other golem.

### Arena
- **No more giants filling the ring:** Rare, Epic and Legendary monsters could come several times their proper size. Now they're only somewhat bigger than the ordinary ones: a quarter at most for Rare, half for Epic, three quarters for Legendary.
- **No more freeze as a big wave begins:** the game stood still for a moment when several waves of monsters came at once.

### Bosses and monsters
- **Fights that skipped a part:** the Marble Colossus's outer rocks fly out in every direction, not only to the right; the Ghost Ship, Giant Crabs and Horned Drakes play each of their attacks in full instead of cutting into a later one; and Oryx the Ascended God uses his three opening patterns in the arenas, as he was meant to, rather than those of his last stand.

### The Crucible
- **Second Ascent**, until the end of 12 January (UTC): climb the Crucible twice as often, two climbs a day, or four with a Gilded Realm Pass.
- **The leaderboard shows more of you:** each place now brings somebody new, so one player's or one group's repeat climbs no longer fill the top ten; everyone's best climb still counts, old five-floor ones included. The Hall of Champions' Crucible boards go by the same places. The best climb says how high it got ("Floor 5 of 10"), and `/crucible status` tells the best solo and the best group climb.
- **In the Collection:** the vault's Collection has all ten champions' white bags, the upper five's new to it, together under The Crucible.
- **Cleared floors are safe at once:** from the fifth floor up, your climb goes on the board as each champion falls, not when everyone has left. When a group splits up, each floor names everyone who cleared it, those who climbed on as well.

### King
- **Assist damage for the King:** he now earns assists as other helpers do, for what others deal to the enemies he Condemns and for what players carrying his Tribute deal to anything. They count towards his loot and show on the quest damage list.

### Ninja
- **No more negative mana:** holding a star as your mana ran out could take it below zero, where you couldn't let go of the star and got no mana back. Now the star stops at zero and your mana comes back as usual.
- **Let go and the drain stops:** the Daybreak Chakram, and the Knight's Crystal Shield, kept draining your mana after you let go, until it was nearly gone.

### Items
- **Celestial God's Horn:** its boost comes at 90% health or more, as its description says, not only at full health.
- **Pet generators fit their slots:** the Kitsune Spirit, Jade Golem, Oni Warlord, Abyssal Krakenling, Ember Matriarch, Ember Wyrmling, Lantern Wisp and Pyramid Artifact Generators no longer spill over the items around them in the vault, your bags and everywhere else.
- **Tidier pet descriptions:** the line under a pet's name no longer runs through its picture.

### Key & Pet Storage
- **The Ivory Wyvern Key goes in:** the storage now takes it like any other dungeon key, and the Mad God Mayhem Key too.
- **Storage upgrades cost twice the fame:** 1,000 instead of 500, for the Potion Storage and for each half of the Key & Pet Storage. The Key & Pet Storage's price in gold is still 100.

### Hard Mode
- **Hard Mode characters can sell on the Marketplace:** list items, auction them or fill buy orders, at a 50% tax. They still can't buy, and what doesn't sell stays theirs alone while they live.

### Nexus
- **A full pond for new characters:** whenever a level 1 character comes to the Nexus, the XP ducks on the pond are back up to 100, even if some of the last ones are still swimming.
- **How did you find us?** A small card in the corner of the Nexus asks, once. Pick an answer or close it, and it doesn't come back.

### Languages
- **Seven new languages:** Korean, Japanese, Chinese (Simplified and Traditional), Thai, Vietnamese and Indonesian, eighteen in all. The game starts in your computer's language; change it in Options, under Language.
- **The whole game, not just the menus:** items, monsters, dungeons, pets and skins, item descriptions, quests and achievements, what the bosses and villagers say, and the server's messages are now in your language too. An item's tooltip has its English name under its own, and searching in the Marketplace, the vault and the forge finds either. Prefer the English names? Options, Language has a switch.
- **Every translation gone over:** the ten there were have had thousands of lines corrected: words that said the wrong thing, the same thing called by two names, and stiff or broken sentences.
- **Chat in your own script:** everyone now sees Korean, Japanese and Chinese in chat, whatever language they play in, and you can type them in the desktop game with your keyboard's usual input. Quick lines in any alphabet but the Latin one are no longer dropped as spam.

### Chat
- **Click away without losing your message:** a click outside the chat box still closes it, but what you were typing is there when you open chat again. Escape throws it away.

### First Steps
- **Everyone can beat the raised Elder Limon:** the whole Lantern Company comes running as you use Morrow's Relic, even if you sent your guide away. They fight him to the end now, instead of stopping at a third of his health, and hunt the souls and sprites that chase you, while Bram's shield, Dorrin's shout and Sister Oda's bigger heals keep you going. Land some hits of your own for his loot.
- **You can't die in your own Elder Sprite World:** a blow that would kill you puts you back at full health where you stand, every time. Not in Hard Mode.

### Joining other players
- **No more "Invalid Access Permissions":** trying to join a new player in the Sprite World or Elder Sprite World of their First Steps threw you out of the game. Those are theirs alone, and now you're told so when you ask, as they are when they call for help or invite their party. Any other place that can't take you, such as a realm just closing, leaves you where you are or in the Nexus and says why.

### Legends
- **Revived characters leave the Legends:** when staff bring a character back, its death goes from every Legends board, Recent Deaths and the Scrying Glass's replays, as it does from your graveyard. Characters revived before now are taken off too.

### Quests and goals
- **This month's gift is a Lil' Bes:** until the end of 25 January (UTC), every account can claim a free Bes pet on the quest log's Daily Rewards tab (from 5 stars). His generator comes to your vault's gift chest: use it to make him your pet.
- **Half the fame:** quests, their bonuses, achievements and the Warcaller's goals now pay about half the fame they did, in round numbers. Their items and loot rolls are the same, and so are the daily login rewards and First Steps. A reward you've earned but not claimed yet pays the new amount.

### Elder dungeons
- **The Elder Ice Tomb:** the Frozen Court returns in a darker tomb, redrawn, lit by cold braziers, its dead overgrown with old ice, with twice the health, harder hits and better gear to drop. The three seals' keepers each make a last stand, each of the Court has a new phase, and the last one standing calls the Long Night, fighting with the fallen two's attacks as well as its own. The last of the regular Court to fall leaves the portal half the time, an Empowered Rime Herald opens it, and its key is 50 gold in the Bazaar.
- **Raise the Frozen Court:** Kaldrun, Ysolde and Hrimgar can each be raised with a Necromantic Relic, dead bodies full of soul-fire, with attacks of their own and one new white bag each: a Ninja's star that brings down an avalanche, an Adept's quill that steals light and looses it, and a Bard's lute that sets the hounds on the strongest enemy near.
- **The Elder Mad Lab:** Dr Terrible's lab after dark, redrawn, lit by work lamps and laid out anew each visit, with twice the health, harder hits and better gear to drop. Near death Dr Terrible floods all but a quarter of his room with gas, and the Horrific Creation overcharges itself, so that only water can stop it. The regular Dr Terrible leaves the portal half the time, and its key is 30 gold in the Bazaar.
- **Raise the mad doctor and his Creation:** each comes back for a Necromantic Relic with attacks of its own and one new white bag: a Mechanic's turret whose coils burn whatever stands between them, and a Monk's fists that throw lightning from enemy to enemy after a full Flowing Strike.
- **Attacks that look right:** the Elder and Necromantic bosses and their dungeons' monsters no longer throw a big painted cannonball, breath or slash out to one side whichever way they shoot. Now a small flash goes off at the hand, mouth or weapon, and the shots coming at you are the only ones there are. Their glowing eyes are smooth instead of chequered.
- **The Elder Ivory Wyvern cleaned up:** the four dragons' powers and its own are now five round orbs held over its back, its flash is in its jaws, its eye is clear and its horns burn properly. The altar's blue light no longer shows through it, in the regular fight too.
- **Elder Thessal cleaned up:** low waves lap at her feet instead of a solid blue tail, her whirling hair is no longer hidden behind blue bands, and her eyes stay lit. Her crown and bubbles look like what they are, and the neon edges on her skin are gone.
- **Elder Limon cleaned up:** the two faces are clear and stay on their own sides instead of swapping with every shot, and the two gems below swell and flash as the fireballs leave. The fire keeps to the shoulders, off the crown. The Necromantic Limon's gems flash violet, like its fireballs.
- **The Ghost of Skuld stays in sight:** after the last of each round of hops he fought on unseen for eight seconds, the regular, Elder and Necromantic one alike. Now he's back in view as soon as he starts to shoot.
- **Elder Skuld cleaned up:** his eyes are dark sockets with an ember in them again, his green fire burns round the hem of his robe instead of over his hair, and a ball of ghost fire goes off over his hand as the crosses leave (violet on the Necromantic one).
- **Speech above their heads:** what an Elder or Necromantic boss says shows over it, not across its face.
- **A clear way over the lava:** in the Elder Abyss, the path that keeps you out of the lava was red squares on red lava. Now it's pale stone slabs, so you can see at a glance where it's safe to walk.

### Oryx 3, 4 and 5
- **His three worlds redrawn:** Oryx's Sanctuary, Inferno and Elysium look as good as the Elder dungeons now, each in its own colours: floors, walls, rugs, banners and torches, the Inferno's lava, the Elysium's sea and island, all three Oryxes and their courts, and their shots. Oryx is drawn at four times the detail in the Inferno and the Elysium, the Inferno's banners hang in burning tatters, the Elysium's court wears halos, and the Inferno's monsters throw fire of their own instead of everyone's bolts. The floors are calmer, so shots are easier to see. The fights haven't changed.

### Skins
- **The Realm Pass's skins redrawn:** each has something nobody else has, from the Archmage's crown of ice and the Stargazer's telescope to the heart burning on Pyreheart's chest, and most have eyes that glow in the dark of a hood or helm.
- **The big Armoire skins redrawn:** the ten sold for 800 gold each have a shape of their own and a clear face.
- **Old set skins redrawn:** the Rosen Blade, Lost Golem, Horrific Sorcerer, Parasitic Host and Crystal Kunoichi now look like what they're called. The Twilight Archmage, Ghost Archer and Acidified Assassin have clearer shapes and eyes.
- **Smaller attacks:** all the redrawn skins, the First White Star and the Asura of a Thousand Cuts strike with a weapon that stays in the hand and points where they face, not a huge swing beside them.

### Game
- **Smoother and lighter:** fights with many monsters and shots run more smoothly, entering a realm takes hundreds of megabytes less memory, and the game opens a little sooner.
- **Quicker controls with a frame rate limit:** what you press takes effect in the very next frame.
- **Windows keep to themselves:** the Marketplace and the Forge close when you leave the game or change character, and the mouse wheel, pings and an ability on the right mouse button no longer act on the world behind an open window.
- **Hidden staff don't get in your way:** `/invite`, `/tp` and `/trade` stopped working for everyone whenever somebody hidden was online.
- **"Entering..."** on the way into a world is in your language.

### Scrying Glass
- **A Mechanic's turret** fires from its barrel, as in the game.

### Graphics
- **No more ghost shots:** monsters' shots in the Crucible, the Ice Tomb, Realm 2 and the Elder dungeons no longer drag faded copies of themselves behind them, which looked like a double image and like more shots than there were. Their wakes, sparks and glow stay.

### Phones and tablets
- **The keyboard stays open on Android:** tapping a box to register or sign in opened the keyboard and closed it again at once. Now it stays, the form keeps its size, and the box you're typing in scrolls into view.
- **Touch controls can't be lost on a phone:** Touch controls in Options could be slid down to Never, which left a phone with no way to move, aim or open the menu. Phones and tablets no longer have that choice, and if you had picked it, your controls are back.

### Website and wiki
- **A DPS calculator:** in the wiki, pick your class, weapon and what you're fighting to see your damage a second, how long a boss would take you, and which of your weapons does the most. You can share your setup with a link.
- **A loot calculator:** in the wiki, look up any item or boss to see your chance of each drop and how many kills it takes, with your share of the damage and your boosts. Open bags to see how lucky you'd be, and keep a wish list that tells you which bosses to go to.
- **What a raised Elder boss drops:** every Elder dungeon's wiki page now shows the item each of its bosses drops when you raise it with a Necromantic Relic, and the chance.
- **Class pages are back:** every class has its own wiki page with its stats, its ability and damage a second (DPS) tier by tier, and the special gear it can use. The Classes page compares every class's DPS.
- **Old wiki links work again:** links and bookmarks from before the wiki was remade now go to the right page. The home page also says you can play on a phone.

## 2.7.9 (2026-12-26)

### The Crucible
- **The tower goes on past Vaelith:** the way up now builds itself on from the Apex, to harder champions, each with a trick of their own that you can turn against them. A portal home opens after the fifth floor, and your climb counts for every floor you cleared, even if you fall further up.
- **VI. The Stormspire, Tavrex, the Storm Warden:** his lightning follows you. Lead it to the storm rods, and three charged rods strike him instead. He drops a Life potion for certain, a new Sorcerer scepter, **Tavrex's Conductor**, which plants a rod your next casts burst from, and a pet, Lil' Tavrex.
- **VII. The Lightless Gallery, Nocthul, the Unlit:** he floods the floor with living ink, and wherever you walk it turns to light. Light enough of it and he is laid bare. He drops a Mana potion for certain, a new Ninja star, **Nocthul's Brush**, which paints a trail that hurts enemies and speeds up allies while you hold it, and a pet, Lil' Nocthul.
- **VIII. The Wyrmcoil, Ouroveth, the Sky-Eater:** a serpent as long as the arena who eats the floor out from under you, and then eats you: part of the fight is inside him, against his heart. Burst the length of him a bite went into and the floor falls back. He drops a Life potion for certain, a new Summoner's summon, **Ouroveth's Fang**, a young sky-eater that grows with everything it's fed, and a pet, Lil' Ouroveth.
- **IX. The Gilded Table, Mirabel, the Last Wager:** she deals three cards, each with a gain for you and one for her, and you choose by standing on one. Ride her roulette wheel, and catch her cheating: stay on the marked card and you call her bluff. She drops a Mana potion for certain, a new Trickster prism, **Mirabel's Marked Deck**, which deals a different suit each time you use it and shows you the next, and a pet, Lil' Mirabel.
- **X. The Summit, Caedryn, the First Climber:** the top of the tower, with the sun coming up as you fight. He knows your class's craft and uses it on you. Dodge it and he's off balance. Then the whole tower comes back to fight beside him, and there's one more stair to climb while it falls away behind you. He drops a Life potion for certain, a new ring for any class, **The First Climber's Band**, which makes you stronger for every few seconds you go unhurt, and a pet, Lil' Caedryn.
- **Hear them:** all ten champions now have music of their own, sounds for what they do and a voice as they speak, from Ferrogrim's marching anvils, Nerissa's siren song, Pyrrhax's drums, Chronarch's clockwork fugue (played backwards when he turns time back) and Vaelith's great organ, which brings back the tune of each champion she calls up, to a storm in drums and guitars, a music box in the dark, a hunt that goes quiet inside the serpent, a swing band, and the tower's own theme rising with the sun.
- **The first five champions, redrawn:** Ferrogrim, Nerissa, Pyrrhax, Chronarch and Vaelith now stand as tall and as detailed as the champions above them, in every form they take, and all thirty of their shots are new and animated. Their pets, and their echoes on the Apex, wear the new look too.

### The Ice Tomb
- **Redrawn from the door to the thrones:** Kaldrun, Ysolde and Hrimgar are drawn as finely as the Crucible's champions, in the ice, out of it and in their second forms. So are the Seal Keepers, every monster, relic, seal, coffin and brazier, and all fourteen kinds of shot, which are animated now. Their pets wear the new look too. The fights, loot and everything's size are the same.

### Elder dungeons
- **The Elder bosses, sharper and fiercer:** all 29 are the bosses you know, in twice the detail and a little bigger, with burning eyes, fire, frost and smoke about them, and a proper strike: Dreadstump's pistol goes off, Stheno's snakes lash out, the dragons breathe right across the room. Raise one with a Necromantic Relic and the same boss comes back grey and cracked, soul-fire burning in it. They fight the same.
- **Their dungeons' monsters too:** the pirates, demons, skeletons, cultists, snakes, sprites and the rest, more than 350 of them, are the ones you know in twice the detail, with lit eyes, embers and spirits about them and a strike of their own. Many that slid about on a single picture now walk, float, flap or slither. The smallest stand a little taller so you can see them; all hit and are hit as before.
- **Shots of their own:** each Elder dungeon's monsters now throw things of its own, all animated: doubloons and boarding cutlasses in the Pirate Cave, coffins and blood bats in the Manor, ankhs and khopeshes in the Tomb, trapped breath and coral tridents in the Trench. Each has a faint light and a short trail. A raised boss fires the dead version of the same shot, in soul-green and grave-violet. They hit as they did.
- **Floors and walls that suit the place:** no more brown stone everywhere. Every floor is laid out as one big picture in quiet colours: paving with serpents, suns and skulls carved into it, dunes, planks, meadows, marble with gold running through. Lava, seas and the void flow. Walls stand in heavy courses under dark tops, so you can see at a glance where you can walk: mossy jade in the Snake Pit, cold crypts in the Undead Lair, glowing seams in the Abyss, portraits in the Manor, each dragon's scales in the Lair of Draconis.

### Realm 2
- **Every one of its own monsters redrawn:** all 167, each with a drawing of its own, far more detail and its own way of striking. That's both quest bosses of every land, from the Tesseract and the Abyssal Kraken to the Tyrant King; the Plague Doctor, Possessed Pumpkin and Ancient Kaiju; the bosses waiting in the camps and by the waystones; Loki, Chronos, Raijin, Apollo, Artemis and Fenrir; and everything smaller, down to the Cubelets. Bosses stand as tall as they did and the smallest a little taller so you can see them; all hit and are hit as before. Pets made in their likeness match.
- **Its lands and shots redrawn too:** all 192 of its monsters' shots are new and animated, and so are the trees, ruins, corals, tombs and braziers of every land, its floors and its walls. Floors now fade into one another where they meet.

### Realm Pass
- **Frostfall's skins remade:** the Frostcrown Archmage, the Winterguard and the Aurora Ranger are drawn anew, each still its class at a glance: a crown of ice shards and a snowflake staff, horns of ice and a sword hewn from a glacier, a fox's ears and a tail of northern lights. They walk, wind up and strike in every direction, each in a way of its own.
- **Auras and skin effects in finer light:** all six auras and the effects of the season skins are redrawn, with snowflakes, standing crystals, real flames and stars that pass behind you and in front. The Phoenix Reborn has new wings.

### The Nexus
- **The gardens stand up in 3D:** every tree, bush, rock and lantern, the Elder Sakura over the realm portal, the banners, statue, drums and shrines, the Armoire and the Guild Register are solid now and turn with your camera, no two trees in a grove quite alike. So is everything in the snow: the firs and their lights, the presents, snowmen, holly and candy canes. The guild halls and vaults they stand in change with them.

### Your vault
- **Key & Pet Storage takes more:** Vials of Pure Darkness, Oryx's incantations (the Inferno's and Elysium's among them) and the Sword, Shield and Helmet Runes now go in with your keys.

### Game
- **Ghosts shake off what killed them:** lingering at your grave, you no longer stay slowed, paralyzed or under any other effect you died with.

## 2.7.8 (2026-12-23)

### Your vault
- **Key & Pet Storage:** a new cabinet beside the Potion Storage, in your vault and in the larger guild halls, keeps your dungeon keys and pets out of your chests. It holds 1 of each key and 1 of each pet, and pets keep their level. Hold 1 more of each key, or of each pet, for 500 fame or 100 gold; the two are upgraded separately, and the fame price doubles after every five bought with fame.

### New players
- **The Lantern Company:** eight NPC adventurers now live among us: Bram, Tilly, Old Fenn, Sister Oda, Pip, Dorrin, Kestrel and Morrow. They stroll the Nexus, hunt the Godlands together, and teleport to you when you come near an event, to fight it with you. Take a portal with them beside you and they come along, through dungeons and Oryx's castle, chamber and beyond. /help calls some of them to your dungeon, or to your side in the realm, and /dismiss sends them off. Sister Oda heals you a little, Dorrin's shout and Bram's shield help in a fight, and they answer a hello. The minimap shows each as a teal dot: click one to teleport to them, or type /tp and their name. They are marked NPC and never count as players. The loot is all yours, and so is every boss's last quarter. The busier it is, the fewer of them. In an empty realm they slowly beat its events, so it isn't the same stale one all night. Options can hide them.
- **First Steps:** the Company guides every new account through ten steps: free gear, level 20 with double experience, the vault, the gods, a Sprite World and an Elder Sprite World of your own, and raising Elder Limon with a relic while all eight fight beside you. Each step pays as you do it: 1,850 fame in all, stat potions, a potion that maxes your defense, and at the end a lantern pet of your own. A small box says what to do next and which key takes you back to the Nexus. Guests can do them too: their rewards wait until they register.

### Realm 2
- **No more crowds of the same boss:** a land's boss, such as the Hornet Queen, could come again every minute while the last still lived, until dozens stood on one spot. Each land keeps one of each now.

### Dungeons
- **A new dungeon, The Machine:** a round room adrift in falling code, where Null keeps The Servers. He wakes a different group of them each run, sets the edge of the floor on fire, and disconnects a quarter of the room under your feet. The way in is **The Glitch**: when an event falls in a realm it sometimes breaks in there, jumping about and leaving patches of nothing that burst. Beat it and the portal is yours. The Machine Key is sold for fame, and the Gold Mystery Key can open it.
- **The Beachzone's crabs stay on the court:** Captain Pinch and his crew could turn up on the grass, where the giant beach ball never goes, and the match couldn't be won. They keep inside the lines now, in the Elder Beach Zone too.
- **The Lair of Draconis can be finished again:** Limoz, the green dragon, stayed behind his shields for good and couldn't be hurt. He now comes out once four of them are gone. The miasma that hurts you in Feargus's room and round the Ivory Wyvern couldn't be seen; now it can.

### Items
- **Your own gear comes back as it was:** an imprinted, corrupted or Realmforged item you got back after dying came back plain. It now keeps everything and waits in your Marketplace box.
- **Null's mistakes, fixed:** twenty-four untiered items from The Machine, each odd in its own way and all worth wearing: six weapons, thirteen abilities, the Omni-Impotence Ring, and the Golden Archer's bow, quiver, leather and ring. Two of the same weapon make its second version at the Divine Forge, such as the K.I.D.D. Force 2.0 and the Blade of Blooming, with a look of its own.
- **New shots for the Enthroned weapons:** the Sword, Dagger, Bow, Wand, Katana, Dual Blades and Staff each fire two shots of their own, a pink one and then a teal one that pierces and ignores defense, in place of the violet Rift they all shared. Their numbers are the same.
- **The Valentine's Mystery Item opens:** Belladonna's box said it didn't work yet. It now gives one of the Valentine's Day Archer Set's four pieces, each as likely: the Heartstruck Bow, the Quiver of Dazing Love, Cupid's Garments or the Ring of Unbound Love. One you kept works too, and the four are in the Collection.

## 2.7.7 (2026-12-18)

### Realm 2
- **One way in:** the Nexus has one realm portal now, Realm 2's: Realm 1's is gone. `/godlands` takes you to Realm 2's Godlands too, from anywhere outside a realm.
- **Three new lands, three new realm events:** the Plague Doctor brings the Plaguebound Church, the Possessed Pumpkin the Haunted Hollow, and the Ancient Kaiju the Primeval Jungle. Each has two quests and three monsters of its own, scenery in 3D and a pool to keep out of. Break the Doctor's cures and stand in what spills: they work. The three come in the ordinary realms too, sometimes Empowered, and each drops a core and an untiered item for the Realmforge: the Doctor's Flask of the Last Cure (Assassin), the Pumpkin's Jack-o'-Lantern Trap (Huntress) and the Kaiju's Titan's Backplate (Knight), each with two Realmforged forms. A Realm 2 now draws its eleven lands from eighteen.
- **Camps to find:** eleven camps stand in every Realm 2, from the lowlands to the Godlands, each held by a small boss with a fight and loot of its own: a pirates' tavern, a werewolf pack, an animal smuggler, a sword in a stone, a rebel outpost, a critter brood, an infernal ironsmith and a dragon asleep on its gold, each in solid scenery round a great painted floor. Come close and one goes on the map and the events list; new ones come as others are cleared.
- **Sealed waystones:** three stand in the Godlands from the start, each held by a guardian: the Iron Marshal and his marching soldiers, the Gilded Magistrate behind his walls of shots, and the Pale Prophet with his sun and moon. Beat one and its waystone opens for everyone. Waystones look grander, and resting beside one heals you.
- **Better fights in every land:** the thirty quests of Realm 2's older lands are drawn big and fight anew, each with an idea of its own: the Star Prism sweeps a rainbow across you, the Comet Wraith streaks through you, the Rotcap Elder grows fairy rings and the Marrow Fiend stops to feed. Each waits in its own lair, with the land's emblem across the floor and new landmarks round it. Fifteen of the lands' monsters have a new trick too. Bosses' helpers no longer pile up through a long fight, and leave when their boss falls.
- **Everything counts a little:** events still close the realm, but waystones, camps, the lands' quests, gods and the lands' monsters now fill the bar too, up to five events' worth. Killing things also brings the next event sooner.

### Dungeons
- **The Lair of Draconis, rebuilt:** one great hall, four dragons' rooms and the order is yours: break a dragon's statue to choose it. Each dragon you slay changes the others' rooms and lends them its shots, every dragon has a new fight in stages, and its soul carries its loot back to the hall. Once all four are free, the Ivory Wyvern rises where the Altar stood, behind barriers its statues raise, with the last dragon you slew at its side. The Ivory Wyvern Key opens straight onto that last fight. The Elder lair and the Elder Ivory Wyvern are the same dungeon now, darker, with twice the health, harder hits and quicker attacks, and the Elder Wyvern waits at the end of the Elder lair. Every Elder dragon still leaves its remains for a Necromantic Relic. The Arena's dragons are as they were.
- **The Beachzone is a party now:** a new island with three games on it, in any order. Beat Captain Pinch's crabs at volleyball by shooting the giant beach ball at them, last three rounds at the Tiki Barkeep's bar, and find the gaps in the Big Kahuna's waves. Each win lights a torch; with all three lit, the Masked Party God finally fights: stand on the colour he calls (he bluffs later on), break up his conga line, pop his beach balls and finish him before his last song ends. The Elder Beach Zone is the same party, darker, with twice the health, harder hits and quicker attacks. The god always leaves a Potion of Speed and one of Dexterity, and can now drop the Beach Party Necromancer Skin.
- **Belladonna's Garden, in full:** a gate, a hedged walk and a round grove, and at last her whole fight, in nine stages: seeds that circle her, flowers blooming under your feet, four buds that sweep the garden with spears, and her lunges at the end. The Hornet Queen and the Royal Guard Bee in Realm 2 can open the way, and so can a Silver Mystery Key. She now drops the Perennial Cranium, the Hanagasaku and five skins.
- **A new dungeon, the Hidden Interregnum:** one round room where the Wanderer's Syndicate meets. Black Blade Ozuchi, Izel the Grand Shaman, Pirate Queen Ramm and Nefret the Pharaoh join the fight one after another, then take you on together, and the Wanderer himself steps out with four named attacks and a finale. Sixteen new items to find: six weapons, four abilities, three armors and three rings. The Oni Warlord, Phantom Quartermaster and Tomb Pharaoh in Realm 2 can open the way, as can the Gold Mystery Key, and the key is in the Bazaar.

### The Realm
- **Oryx has opinions:** he speaks up as each event comes, taunts you while it stands and complains once it falls, by name if you land the last hit. In Realm 2 too.

### Classes
- **The Blademaster, remade:** your jacket now cuts with both blades, and your feet choose the cut. Walk toward your aim and crossed blades of wind fly out; sideways, you cut everything round you and are Armored; away, a cross opens where you aim and you run faster; stand still for one heavy cut. Do three different cuts in a row and **Thousand Cuts** open where you aim, with the jacket's other powers. Marks over your head show your chain, and an arc at your feet which cut comes next. All of it ignores defense.
- **Jackets and looks:** every jacket has new numbers and its own picture. The Jacket of Balance carries you into its Thousand Cuts, and the Coat of Stolen Hours and the Coat of the Lost Lands save their powers for them. The Blademaster is redrawn with a blade in each hand, with five new skins at the Armoire: the Straw Hat Wanderer, the Oni Duelist, the Snow Fox, the Viper and the Asura of a Thousand Cuts.

### Graphics
- **Bright places aren't blown out any more:** sand, shallow water and snow no longer light themselves up until they turn white, which was worst with HDR on. Lava, fire, spells and shots glow as before.
- **World brightness:** a new slider in Options, Graphics, from 50% to 150%. Turning it up lifts the dark parts and leaves white as it is.

### Fixes
- **The Nexus no longer freezes:** after a server hiccup, a villager halfway over a bridge could lose the path and stop the whole Nexus, so you arrived to a black screen.

## 2.7.6 (2026-12-17)

### Game
- **The First White Star's statue stands clear:** it moved back in the Arena court, centred between the Arena's and the Crucible's records, so their signs no longer cover it.
- **The First White Star skin moves like a champion:** his stone cape is fuller, with folds and a scalloped gold hem, and he marches with his arms swinging and the cape flying, and heaves his greatsword overhead before cutting an arc of golden light. The white star turns in a ring of gold under him, and stars glint where he steps.
- **Swapping weapons while shooting:** swapping two weapons back and forth as you fired could disconnect you. It no longer does, and the weapon you put away doesn't jump back into your hand for a moment on a slow connection.

### Hard Mode
- **Take back your own:** a Hard Mode character can take out of the Hard Mode chests what it put in itself. What your other Hard Mode characters sealed stays locked to them.
- **Loot boosts:** it can buy Loot Drop Potions in the Specials shop, but has one loot boost at a time: another potion or clover can't be used until the first runs out.

### Dungeons
- **The Woodland Labyrinth, remade:** laid out anew each visit, in autumn colours: 20 to 26 rooms joined by covered passages that hide whoever is in them. The Megamoth Larva pukes pools that burn, then rises as the Mammoth Megamoth, then as the Murderous Megamoth, each with new attacks, and larvae killed near them come back as moths. Down a dark passage a Swarm Tree sleeps, with loot of its own for whoever wakes it.
- **Invisible monsters fixed:** most of the Deadwater Docks' crew, Bartholomew among them, the Crawling Depths' bigger spiders and two of the Druid's puppets weren't being drawn. They are now.

### Phones and tablets
- **A big Nexus button:** a round button by your right thumb, over Auto, takes you back to the Nexus. The small one in the bar shows its picture larger, without the keyboard's key.

### Arena
- **Two bosses that couldn't be beaten:** the Horrific Creation and the Nightmare Colony could only be hurt with their own dungeons' vats and barrels, so a wave with either never ended. In the Arena you can hurt them now, except for a moment as the Creation charges up and between the Colony's phases. And should a wave ever be left with nothing that can be hurt, it ends by itself after a minute.
- **No more monsters hiding in the corners:** monsters fled the lava into the Arena's four corner towers and stayed there, out of reach. They keep out now, bosses too, unless you go in yourself.

### The Realm Pass
- **Emberwake and Starfall are ready:** the January season starts on 1 January and February's on 1 February, at midnight UTC, each with 60 tiers of its own, four new skins and a pet.
- **Eight new skins, each with its own weapon and attack:** the Cinderblade Ronin, the Slagborn Knight, Pyreheart and the Phoenix Reborn in Emberwake; the Stargazer, Voidstep, the Moonlit Huntress and the Living Constellation in Starfall. They walk, wind up and strike in full, with effects that follow them around.
- **Season pets:** the Cinderling and the Starling, at Gilded tier 56.
- **Shorter seasons cost less:** a tier takes 1,500 XP in Emberwake and 1,350 in Starfall, down from 2,000.
- **A season's change is seamless:** the new one opens while you play, and everything you reached but didn't claim is paid to you on the spot. In a season's last week the pass shows what's coming next.

## 2.7.5 (2026-12-15)

### Game
- **The First White Star:** a marble statue of Shoop, the first player to earn the white star (every class quest of every class), now stands in the middle of the Arena court: a 3D knight in a crested helm and cape with a white star on his chest, both hands on a gilded greatsword, on a stepped marble plinth with SHOOP and FIRST WHITE STAR in raised gold letters, the white star turning over his head. The court's samurai statue moved out beside the path in. Shoop also gets **The First White Star**, a Paladin skin of the statue come to life (a marble knight with a gilded greatsword, a ring of gold light under him); it isn't sold.
- **The Hall of Champions' statues face you:** the champions on the tower's plinths showed their backs; they now face out.
- **Replays show you in the blast that hit you:** when a boss's blast or strike lands (Aurel's divine lightning, say), a death replay now shows you where the server had you as it landed, so you're seen standing in it rather than a step or two outside.

### Dungeons
- **Candyland's glades fill up again wherever you are:** a glade you've cleared refills every 20 seconds while no one is in it, even across the map, not only the glades near you.
- **The Cursed Library, remade:** laid out anew each visit, with new monsters on its shelves. Avalon the Archivist now flies between the squares of her reading room leaving Book Bombs behind, then throws them from the middle and calls the Soulless. Press the corrupted switches at the ends of the library's branches, beat Avalon, and the Realm Eye calls you back to the entrance, where the Corruption Phantom rises: beat it and its wisps to free the Eye.
- **The Puppet Master's Theatre, remade:** a new set of rooms each visit, with a puppet of every class (Druids and Summoners among them) fighting the way that class does. The Puppet Master fights in rounds, hides among his clones and calls his helpers back for a final act; and most visits a side room holds an Oryx Puppet with guardians of its own.
- **The Deadwater Docks, remade:** islands and ships joined by walkways, laid out anew each visit, with new floors, walls and crew (Cooks, Doctors, Cannoneers, Buccaneers and more). Jon Bilgewater now fights on his own ship at the end and wrecks it as the fight goes on, sets his parrot Bartholomew on you, and the Calamity Crab roams the islands. Watch the explosive barrels and the cannons, and clear the officers to open Bilgewater's Booty.
- **The Tomb of the Ancients, remade:** laid out anew each visit. You start in the gods' hall and head out to five sarcophagi, each opened by killing its priests; break three and Bes, Geb and Nut wake. Watch for bomb traps on the floor (a switch nearby disarms them), and one visit in two a treasure room hides canopic jars and loot.
- **The Nest, remade:** laid out anew each visit, a way of hives from the entrance to the Killer Bee Queen, sealed off by breakable walls, with branches of bee rooms and the Beekeeper's laboratory off it. The Queen floods her room with venom as she wakes, leaving a ring of floor to stand on that closes and opens again, sets hives around the room that hatch bees as they break, and grows her Beehemoths. Find the laboratory to meet the Beekeeper himself, and the mini hives now swarm and spiral when angered.
- **The Crawling Depths, remade:** new web-strewn tunnels with new spiders: Hunters, Weavers, Creepers, Stalkers and Goliaths. Eggs hatch by colour. The Son of Arachna now sleeps in her web until you come near, then fights in four rounds: break one of her giant egg sacs to end each shielded opening, while her web's spokes fire along their lines and new spiders join her.
- **The Magic Woods, remade:** laid out anew each visit, glades of fairies joined by paths through the forest, every fairy with a fight of its own. The Fountain Spirit now sleeps under her fountain until you strike her waters, throws water from behind it while her small fountains send out fairies, then rises from it to fight.
- **The Mad Lab, remade:** laid out anew each visit, rooms of vats, cages and Tesla Coils. Dr Terrible fights in rounds of gas, potions and turrets, then hides in his bubble while his cages let monsters out. His death wakes the Horrific Creation behind a secret wall that opens once every Tesla Coil is broken; lure its leap into a green vat to hurt it.
- **The Parasite Chambers, remade:** laid out anew each visit, sometimes with a treasure room. Walk into a barrel to roll it: it bursts on whatever it hits, and it's the only way through the colonies' and the Nightmare Colony's shields. The Nightmare Colony now sleeps in the wall until a barrel wakes it, then fights in seven phases, its maws pouring rays and rows of shots.
- **Fuller boss fights:** Mama Megamoth (Forest Maze) now trails stunning dust, hides behind her Mini Megamoths at half health and ends with a stunning ring and turning shotguns. Dreadstump (Pirate Cave) keeps away, circles and eats cannonballs, then calls cannons that fire across his room. Septavius (Undead Lair) can't be hurt until his ghosts are dead, and rises twice more. Stheno (Snake Pit) fights in rounds of daggers, bomb patterns and a ring of eyes, resting between them behind her swarm. In the Fungal Cavern, the mushroom war bands and cave crawlers slam, lob bombs, dash and fire turning bursts, and each band's leader turns untouchable at a share of its health and fights on harder.

### Arena
- **Less lava, more fighting:** the Shifting Ring's stages leave far more floor to stand on. The stages built over lava keep a broad stone floor round the middle, and their isles, roads, rings and arms are about twice as wide, so a wave is about the monsters rather than keeping your footing. The Bloom, the Frostglass and the Ember Steps reach further out before the lava starts.
- **Lava burns monsters too:** in the Arena the lava hurts monsters as it hurts you, so they keep off it, walking round by the floor and the Ember Steps' new stone steps. One kept at the edge too long crosses anyway, burning as it goes. Bosses don't mind it.

### Phones and tablets
- **Autofire aims for you:** with Auto on and your thumb off the aim stick, shots go at the nearest enemy in range instead of the last way you aimed (with no enemy near, they keep the last way). Holding the stick still aims by hand.
- **More of what's ahead on a phone:** playing by touch, you now stand lower on the screen rather than in the middle. Options' Touch tab has its own Center on player to put you back.
- **The whole screen, and more of the world:** the game now fills the screen edge to edge, the world running under an iPhone's notch and home bar while the buttons, lists, chat and bar keep clear of them; the bar sits against the edge away from the notch. A phone shows 20 tiles from top to bottom instead of 16, and chat that comes in while you play keeps to a short strip instead of covering the move stick (tap Chat to see it all).

## 2.7.4 (2026-12-12)

### Game
- **Potions stack by hand again:** dragging a Health or Magic Potion onto its stack, or one back out into your inventory, works again. Since 2.7.3 it gave an error and disconnected you.
- **New characters on the Testing server:** making one there now takes you to Europe 2 and makes it, instead of "Failed to load character".
- **Aurel stays in the Black Between:** his Solar Cyclone no longer sometimes flies off the platform and out of the map.

### Realms
- **Pirates lead to the Pirate Cave:** the Pirates and Piratesses on the beaches now open a Pirate Cave portal 3% of the time.

### Dungeons
- **The Forbidden Jungle, finished:** it was one clearing; now a winding trail of clearings, laid out anew each visit, leads through the Mask tribe and its fires, basilisks and spirit-calling totems to Mixcoatl. He sleeps until struck, dances unhurt while his totems call spirits, and from half health their walls of fire close in as he chases you.
- **Its loot:** Mixcoatl now also drops weapons, armor, Pollen Powder and four untiered items (the Staff of the Crystal Serpent, Cracked Crystal Skull, Robe of the Tlatoani and Crystal Bone Ring), and his tribe has small drops of its own. The Elder Jungle has all of it, its monsters attacking a third more often.
- **The Secluded Thicket, finished:** three bosses now, one behind another. Tezcacoatl calls up six Adult Basilisks and can't be hurt while they hold his web; El Dorado sends his three tribesmen after you while the masks in the walls shoot and the floor turns on you; and Xolotl, the Lightning God, waits at the end. Last of all nothing hurts him but his own lightning: when he's out of breath, lead it onto him.
- **The Thicket's loot is split between them:** the Cracked Crystal Skull comes from El Dorado, the Mask of Lightning, Lightning in a Bottle and a sure Potion of Life from Xolotl, the rest from Tezcacoatl. The way out opens when Xolotl falls.

### Empowered bosses
- **Fewer Potions of Max and keys:** raised Elder bosses' bonus loot now has a 10% chance of a Potion of Max (5% each from bosses with two, 7.5% for Mana, 5% for Life), where most had 20% or more, and half the chance of a key, the Snake Pit's and Sprite World's down from 20% to 2%.

### Hard Mode
- **More Necromantic Relics:** Elder bosses drop them 1.5 times as often for Hard Mode characters.
- **The forge takes only what you carry:** a Hard Mode character no longer forges or imprints with items and shards from your vault, forge storage or potion storage. The Realmforge still uses the materials in your forge storage.
- **Sealed means sealed:** your other characters can no longer forge with items a living Hard Mode character sealed in your vault.
- **Backpacks for Hard Mode:** a Hard Mode character can buy the Backpack in the Specials shop.
- **A vault court of its own:** what your Hard Mode characters put in the vault now goes in Hard Mode chests, in a new court east of your vault, and everything they already had there has been moved in. The first chest is free, and an empty chest can move between the court and the garden with its button in the vault window; a marker shows where it went.
- **Locked by whom:** a locked item says which of your Hard Mode characters holds it, with its level and fame.
- **No selling sealed items:** the Marketplace no longer sells what a living Hard Mode character sealed in your vault.

### Pets
- **Feeding costs twice the fame:** the Pen Keeper now asks 6 fame for each 100 food at level 1 (was 3), still rising as your pet levels. Pet Biscuits, Hearty Pet Stews and Royal Pet Feasts still cost none.

### Phones and tablets
- **No more freezing on iPhones and iPads:** pressing your ability, a potion or any other round button could stop the game for good. It doesn't any more.
- **Presses land where you tap from the start:** you no longer have to turn the phone upright and back first. The first tap on Chat opens it, and signing in by touch types into the box you tapped.
- **Nothing drawn over your stats:** with the character card open, the round buttons move beside it. In the vault the Quests button is full size again, on computers too.

### Classes
- **The Adept, remade:** Adepts now fight with an arcane quill. Use it and you run faster for 4 seconds, a line of light behind you; cross your own line and it closes into a glyph that hits every enemy inside and Slows them. You can close up to three in one go, each stronger, and the third, the **Grand Glyph**, breaks their armor too.
- **Four untiered quills,** each with a trick of its own:
  - **Quill of the Plumed Serpent** (Mixcoatl): five glyphs in one line instead of three.
  - **The Devil's Signature** (Elder Malphas): the ground you run over burns.
  - **Nevermore** (the Ghost of Skuld): glyphs stay as pools of ink that hurt and Slow.
  - **Quill of the Last Archivist** (Avalon the Archivist): glyphs heal you and allies near them.
- **Quills and looks:** nine tiered quills, from the Goose Quill to the Quill of the First Word, drop where other abilities do. A ring round your feet shows how long your line has left, and each glyph chimes as it closes. The Adept is redrawn, with five new skins at the Armoire. Adepts you already have get a quill of their spell's tier, and the spell goes to their inventory (Adepts can't use spells any more).
- **The Sharklord starts at the bottom:** a new Sharklord now starts with the Reef Tooth (tier 0) instead of the Jaws of the Abyss (tier 7). Sharklords you already have keep what they hold.

### Arena
- **Season 3 has bosses of its own, the Ringborn:** Zephyrine, the Gale Dancer dashes across the ring with a wall of feathers behind her; Magmaw, the Moat Dweller bursts the floor with lava and bares its throat to breathe fire; the Ringwright marches walls of stone at you while his obelisks stand; and Solenne and Umbra, the Eclipse Twins, should fall together, as the one left takes the other's light. At wave 50 waits **Axiom, the Shifting Crown**, who fights as the ring's stages do.
- **New rounds:** some 20 of Season 2's rounds are gone, and bosses the Arena never had take their place, among them Loki, Chronos, Raijin, Apollo and Fenrir, Botany Bella, the Frozen Court's old guard, the Blight Mother and the Starborn Colossus. The Showdowns have changed too: the Old Myths at wave 10, and the Long Winter and Wind, Fire and Stone further on.
- **A steeper climb:** harder dungeons come sooner (Oryx from wave 25, the legends from 35), more bosses fight you at once (two from wave 5, three from 17, four from 35, and one more in a Clash or a Showdown) with more monsters round them, bosses gain health every wave rather than in steps, weak ones are brought up to the wave they come in, and twists come more often. At most two waves can be combined from wave 25, not 30.

## 2.7.3 (2026-12-12)

### Phones and tablets
- **Play in your phone's or tablet's browser:** open play.dodmg.com, hold the phone sideways and play by touch. A move stick appears under your left thumb; drag on the right to aim and shoot (or shoot where you touch), with aim assist nudging shots onto an enemy near your aim; round buttons for your ability (tap to use it ahead, or drag it to place it), your potions with their counts, autofire, the menu, chat, pings (tap Ping, then the spot; hold for the ping wheel) and fullscreen. Drag sideways across the minimap to turn the view, and tap it twice to turn it back. On a phone the bar on the right holds your bars, gear, potions and inventory at fingertip size, the minimap sits beside it, and tapping the bars shows your character; windows (the Marketplace, your vault, quests, options and the rest) and the screens before the game (signing in, your characters, the class pages) open big enough to read and scroll like a page when they're taller than the screen. A phone shows 16 tiles of the world from top to bottom (the World zoom slider still works), the minimap's + and − sit under it at fingertip size, and your gold and fame beside it are on a dark backing, readable on snow. Tapping works as a click, holding an item shows its tooltip and drags it, dragging a list scrolls it, and text boxes bring up the phone's keyboard. Added to the home screen, the game opens fullscreen like an app. Options has a Touch tab for when the controls show, their size and opacity, aiming, aim assist, left-handed controls and vibration.

### Arena
- **Season 3, The Shifting Ring:** the Arena is an island in the sky now, its walls, moat and forest kept. Every tenth wave the floor inside the walls breaks up and builds itself again as a new stage, with runes, a column of light and a shockwave, its own sky and a title card: 21 stages, from the Shattered Isles and the Twin Moons to the Molten Cross, the Frostglass and the Galaxy, harder ones as the waves go up, and never the same stage laid out the same way twice. Season 2's leaderboard is kept as it ended, and runs now note the stage they fell on.
- **Season 2's champions glow ghostly cyan:** everyone in Season 2's #1 solo run and #1 group run can now pick a ghostly cyan glow in the Customize window, theirs for good, as Season 1's #1s have hot pink. Each Arena season's #1s will get a colour of their own when it ends, and anyone who came first in more than one can pick between them.
- **Pickups and their powers:** during fights the ring puts down pickups in a column of light; walk over one to take its power for a few seconds. Fourteen of them: Ember Heart, Stormcaller, Quicksilver, Vampiric Fang and Frost Crown from the start; Titan's Blood, Phantom Veil, Mirror Shard, Overcharge and Golden Idol from wave 11; the cursed Gambler's Skull and the legendary Aegis Altar, Chrono Hourglass and Starfall from wave 21. Bosses and elite monsters may drop them too, every Showdown opens with a legendary in the middle, and each stage favours a power of its own. Your powers show along the bottom of the screen with their time left.
- **Two new twists:** from wave 11 a round may be an **Overflow** (a pickup every 8 seconds) or a **Drought** (no pickups, and half again the fame).

### Hard Mode
- **Hard Mode characters:** pick Hard Mode on a class's page when you make a character. It finds everything itself: no trading, no Marketplace, no shops, only the bags it finds or drops, and nothing out of any vault. It can keep 8 items in your vault, sealed until it dies; its pet does half as much, and its death is final. In return its fame at death counts 1.5 times, white bags drop for it twice as often, its death spin is a tier better, and the 10 Hard Mode characters that earn the most fame each week are paid 10 to 100 gold. The Hall of Champions has a Hard Mode Week board for them, and `/hardmode` shows it too.
- **Hard Mode quests and achievements:** once you play Hard Mode, the quest log can draw you a Hard Mode quest, at most one a day, a week and a month, counting only what a Hard Mode character does and paying more than its ordinary match (up to 2,250 fame and a Lucky Clover). Seven Hard Mode achievements count your Hard Mode characters' marks, fame, levels, dungeons, gods, Oryx kills and white bags.
- **Hard Mode marks:** five a class, at 200 to 20,000 base fame on a Hard Mode character. They change your star's shape, never its colour: a rim, the Ironclad spikes once a class has all five, a crown, then a light running round its edges. All of it is drawn in a metal that climbs with your marks, from iron through bronze, silver and gold to platinum once every class is finished, each shinier than the last. Your star shows its shape and metal in chat too.
- **Hard Mode in the Crucible and the Arena:** they no longer send a fallen Hard Mode character back to the Nexus. It dies there for good, as anywhere else, and is warned as it arrives.
- **The Hard Mode wardrobe:** `/hardmode dye <metal>` dyes the character you're on, Hard Mode or not, in any metal your marks have reached: its clothing in the metal and its accessory in the metal's shine. `/hardmode dye` lists yours and what the next needs.
- **Hard Mode legends:** Legends has a **Hard Mode** tab: the Hard Mode characters with the most fame at death, of all time. The website's home page shows the top 10 as the Hall of Iron, and a Hard Mode character that falls with 1,500 base fame or more is posted in the Discord's new #hall-of-iron.
- **The rank tooltip** lines its numbers up in columns, and the white star's range shows the one number it needs.

### The Duat
- **The Black Between: Part II is open:** when the Mysterious One fades, his Rift on the north rim opens onto the Duat, a temple of lapis and gold hung over a river of stars, where Kheperu, the Many-Formed, waits. An opening crawl tells his story, then he fights from his dais in rounds of boss phases and between them sends you to his five keepers, each a trial on its own platform against the clock: the Weigher of Stars, the Starwright, the Hour Keeper, the Mirror of the Ka and the Warden of the Seal. Each failed trial leaves everyone Unmade, 20% off every stat for the rest of the run, and a third failure ends it. Pets do a tenth of their work there. Get through his Rebirth to win. One player faces 60% of his and his keepers' health, and each player after adds 45%.
- **Its loot:** each keeper beaten gives everyone there a chance at an Infernal Potion and a 1 in 50 chance at its own white: the Seal of the Weighing (Paladin), the Cannon of the Star-Forge (Pirate), the Star of the Turning Hours (Ninja), the Scroll of the Ka (Summoner) and the Shield of the Broken Wall (Knight). Kheperu leaves Infernal and Greater Potions, five Unstable Essence beside a Cosmic Anvil and a 1 in 50 chance each at his Bow of the Rolling Sun and Dagger of the Two Eternities, and the first time an account beats him an Essence Stabilizer, which makes that account's Cosmic Anvil turn corruptions for the better more often, for good.
- **The keepers' whites, stronger:** the Star of the Turning Hours pours thirty sparks in six streams (was twenty in four), and the Cannon of the Star-Forge's sparks do 90 each (were 64). The Shield of the Broken Wall's wall holds back 800 damage (was 500), with 40 defense against every shot, and when it breaks each of its three squares hurls three slams of the seal in a straight line at the enemy near it with the most health, 500 each through any armour. While the Scroll of the Ka's clones are out, nothing gives you mana back, your pet and potions included.
- **The keepers and Kheperu retuned:** the Hour Keeper's aimed shots and pendulum hit 15% softer and come less often, its small inner loop is gone, its arena is smaller, and every 8 to 12 seconds it flashes silver and everything turning round it turns back the other way; it has 120,000 health (was 110,000). The Mirror of the Ka's shots hit 25% softer and it has 75% more health, the Starwright's shots hit 10% harder, and the Warden of the Seal's beams reach the edge of its arena. Kheperu has 10% more health. He can't be hurt in the Narrow Way until its beads start falling, nor in the Many Forms until his forms' first beams fly (which now always open that phase), and nothing he fires in his Rebirth's circle of light makes you Sick.

### The Black Between
- **The Vial of Cascading Dusk's poison stacks:** each splash's poison now ticks on its own, as every other poison's does, so throwing the vial again adds to the poison already on an enemy rather than replacing what it still had to do.
- **The family's and the Duat's whites are listed as untiered gear:** the wiki shows them among the UTs, with who drops them, not under future additions, and the Collection has them, the Black Between's six and the Duat's seven.
- **Realmforged items at the Cosmic Anvil for Christmas:** until the end of December the anvil corrupts Realmforged items too, as it does UTs. A Realmforged weapon's corruption adds to its temper and the Realm Bond, and stays after Christmas.

### Dungeons
- **The Manor of the Immortals, finished:** Lord Ruthven throws four coffins round his hall and flies unseen from corner to corner, open to hurt only once he lands; at half health his coffins open while he can't be hurt, and with them broken he circles the middle. Armor Guards turn as they shoot and leave their helmets to hunt on, and the Manor is laid out anew each visit, rooms and branches on the way to his hall: in about a third of runs breakable shelves in a room's north wall hide a treasure room with a Coffin (Nosferatu and bats inside), and closets of shelves hide a Nosferatu or a smaller Coffin Deux.
- **Davy Jones' Locker, finished:** Davy hides until you come near, then chases you; light all eight lanterns in his cabin (they mend themselves, and go dark again) and he can be hurt for a quarter of his health at a time, while Ghost Pirate Srs rise out of the deck to fight for him. Lil' Ghost Pirates hide all over the ship and rise as you pass, Violent Spirits come back once, and some rooms hold a Sunken Treasure that spills lost souls. The ship is laid out anew each visit: wide halls with cabins off them behind coloured doors, the Purple Key in your starting cabin and each key in a cabin the one before it opens, Davy behind the yellow doors. The Elder Manor and Elder Locker are dark and Elder-coloured throughout.
- Both fights are the same in their Elder dungeons, a quarter quicker.
- **Candyland, remade:** its glades are laid out anew each visit in a peppermint forest, and they fill up again after you leave them. Killing a Unicorn, Wishing Troll, Big Creampuff, Rototo or Beefy Fairy may call its boss to the boss glade, where the gnome announces it. Every candy monster fights in a new way. With all five bosses beaten, the Cupcake takes the Portal of Cowardice's place at the start.

### Realm events
- **The Rock Dragon flies:** the Dragon Head lays out its body as you come near and flies at you in long curving lines, breathing fire; break its seven segments to hurt the head, then at half health its body grows back with eyes that fire out of its sides. Bats come from its ground's corners, and their spinning rocks slow you rather than confuse you.

### Classes
- **The Sharklord walks:** walking, he and his skins now move more than their feet, a hand swinging and a shoulder turning, the staff moving with them, and they lean into their blows as the King does. The Megalodon swings its arms as it walks, its trident bobbing and, facing right, its tail sweeping.
- **The Priest heals less:** every tome's heal, and the time its Healing lasts, is three quarters of what it was (the Tome of Sacred Thought heals 180, was 240, and gives Healing for 6 s, was 8).
- **The Father's censers swing faster:** every censer can be swung once every 2 seconds (was 4), the whites included.
- **The Bard's songs make music:** the lute is heard now, played on a real recorded harp. A song strikes up with a sweep of the strings, and under your own Bard the beat plays to keep time by, a hand drum and the harp's bass, joined by a tambourine, the chord and shakes as the Crescendo climbs, and a cymbal rolling up into the next beat when the Finale is ready. Each note is heard the moment you press it and climbs the chord as the Crescendo does: a Perfect one rings out, a Good one is damped and a Miss slips flat with a dull knock. Perfect notes in a row (kept from one song to the next) sound fuller and fuller, with a harmony, a glockenspiel, flourishes and echoes, then a bell tree, and the Finale ends on the harp swept from bottom to top with a bass drum, cymbal and glockenspiel, grander still after a flawless song. Other Bards near you are heard more quietly. It all follows your sound effects setting.

### Marketplace
- **Sell to buy orders from your vault:** the Wanted tab now finds what buy orders want in your vault too, so you can sell it from there without fetching it first.
- **An Equipable filter:** the Browse tab's **Equipable** chip shows only gear the character you're playing can wear.

### Items
- **The Backpack is always on sale:** it took turns with the other specials in the Nexus's Specials shop, so it was often nowhere to be found. Now one of the shop's stalls always has it, at the same 1,000 fame; the other two stalls take turns with the rest.
- **Every item's tooltip reads the same way:** its name, tier, kind and class (every kind named, the Katana, Shuriken and the newer classes' too); its numbers, blue where your stats, imprints or corruption change them, with ▲ or ▼ against what you wear; its keywords; its powers, each led by when it works (On Use, On Hit, When Hit, Passive...) and its chance or cooldown; On Equip; Details (hold Shift for all of them); and last its story and who drew it. Descriptions are only the item's story now, what it does having moved into its rows; times read in seconds or minutes and distances in tiles, and a bleed shows its damage. The wiki's gear cards show the same.
- **Poisons hit harder:** every poison's splash does 20% more and its poison 30% more, rounded to the nearest 10: the Assassin's poisons, tiered and untiered, the Tome of Poison, the Orb of the Time Capsule and the poisons the Alien Cores and the Virulent Venom throw when you're hit. The Vial of Cascading Dusk stays as it was.
- **The Azure Tempest Seal calls a storm:** it strikes the four enemies nearest where you aim for 400, then holds a storm there for 4 seconds, its bolts leaping from enemy to enemy through armour, and ends in a thunderclap for 450 round it: about 2,100 on a boss a cast (it was 350). Thunderheads, rain, forking bolts and the thunderclap all look the part.
- New sprites drawn by players in the Sprite Editor: Helm of the Dawn Blade (by Burned), Vaelith's Final Aria (by pooflinger), Rimesong Lute (by pooflinger), Realmforged Rimesong Lute (by pooflinger), Staff of Natural Essence (by pooflinger), Admin Sword (by Baki), Quiver of the Solar Cyclone (by Trenchant), Armor of the Leaf (by Trenchant).

### Realm Pass
- **One rally a week:** a Gilded pass rallies one community goal a week, as it was meant to, rather than every goal running: once you've rallied one, the others' Rally buttons grey out and say when your next comes (with the new week's goals).

### Signing in
- **"Remember me" no longer keeps your password:** it keeps a sign-in key for that computer or browser instead, which lasts as long as you play at least once every 90 days, and a password kept by an older version is swapped for one the next time you start the game. Signing out ends that device's key, and changing your password ends them all, so you sign in again everywhere. When you join the game, your email and password are now sealed with the servers' own key, not one anyone could look up.

### Pets
- **Feed several things at once:** in the Pen Keeper's window, pick as many things as you like and feed them all together, the window saying what they come to and for how much fame. Feed now asks first: a second click, on **Confirm**, feeds.

### Website
- **A new, simpler wiki:** getting started, how to play, the classes and Hard Mode; the endgame (the Godlands, realm events, the Oryx chain and raising Elder bosses); a page for every dungeon with the way through it, its boss's fight phase by phase, what each enemy does and its loot; every boss from the easiest to Oryx; the realm's enemies land by land; every weapon, ability, armor and ring you can find; and everything in the Nexus: crafting, the Marketplace, quests and community goals, the Realm Pass, the Arena and the Crucible, every pet with its stats when you point at it, guilds, the Hall of Champions, your vault and the shops. All with the game's own sprites.

### Fixes
- **A ghost's death stays as it was paid:** waiting as a ghost at your grave no longer goes on earning fame, kills and quest progress from the fights around it, which then showed on the death's Legends page beside a total that didn't count them.
- **The XP ducks are back in the Christmas Nexus:** the pond froze over and the ducks went with it; now they waddle on the ice in Santa hats and red scarves, with the same experience and potions.
- **No health potion wasted while Sick:** drinking a potion that only heals while you're Sick, when it would heal nothing, is refused and leaves the potion where it was; potions that do more, such as Holy Water, still work.

## 2.7.2 (2026-12-09)

### Classes
- **The King and the Vaelith move as they fight:** walking, their arms swing and the scepter or sword moves with them (the Vaelith's wings beat), and their attacks draw back and swing through, the King leaning into the thrust, so shooting on the move no longer leaves them still but for the weapon. Facing north, the King's blow (and the Apex Sovereign's) now swings down past his side, as the other classes' do.
- **Wisdom makes abilities hit harder:** every class's damaging ability gains up to 30% damage from Wisdom at the class's highest Wisdom (up to 37.5% with Wisdom past it), and abilities whose shots Attack already raises, such as quivers, shields and stars, gain half that. Each ability's tooltip shows your bonus.

### The realm
- **A realm's closing cache for fewer events too:** helping with three of its events still gives the full 5 Realmstone and 3 cores; one or two now give part of it (2 Realmstone and a core, or 3 and 2) rather than nothing. An event of several bosses counts once.
- **Realmstone and cores used from loot bags by themselves:** a new option in Options, Gameplay, "Use Realmstone and cores from loot bags", puts the realm events' Realmstone and cores in a bag you stand on into your forge storage, as the stat potions option drinks potions. It's off unless you turn it on.
- **Empowered events open Elder dungeons:** an Empowered event that leaves a dungeon's portal now opens its Elder form instead, where it has one: the Grand Sphinx the Elder Tomb, the Hermit God the Elder Ocean Trench, the Ghost Ship the Elder Davy Jones' Locker, the Lord of the Lost Lands the Elder Ice Cave, the Avatar the Elder Shatters and the Dragon Head the Lair of Elder Draconis.

### The Crucible
- **champion pets:** adjusted each champion's pet drops 

### The Black Between
- **The Mysterious One's phases swapped:** the Black Between now comes at 70%, over the whole platform, and the platform breaks at 40%, so the path no longer leaves you standing in the fire of the burnt edge and the fight ends on the smaller platform. The path also moves 10% slower.
- **Unstable Essence comes in a cyan bag** now, not a white one.
- **Untiered gear at the Cosmic Anvil for Christmas:** until the end of December the anvil corrupts untiered gear (UTs) as well as Enthroned gear. A UT corrupted now keeps its corruption after Christmas.
- **The family's gear, stronger:** the Trinity Trap does twice the damage (lightning and veil 600 each, the rift 400 and a 900 bleed) and gives +6 Dexterity. The Quiver of the Solar Cyclone does twice the damage (a 4,000 burst, 600 sunsparks) with no cooldown, and its arrow comes down where you aim, or bursts on the first wall, flying through trees and the like. The Prism of the Dusk Veil's decoys' bolts go through armour, and it gives +8 Dexterity. The Cloak of the Planar Rift makes you invulnerable for 1.5 s. The Vial of Cascading Dusk's splashes fall close round where it lands, so all nine hit what you throw it at and their poison adds up; the circles that marked them before they fell are gone. Each drops more often: 1 in 75 (was 1 in 100).
- **The family's gear redrawn:** the six pieces have new, finer icons, the quiver's arrow is drawn anew, and the gear's sparks, bolts and swords are its own now rather than the bosses'. Each power has a look of its own: Aurel's tornado bursting where the quiver's arrow comes down, the Trinity Trap flying and lying where it lands as its three stages come (lightning out of the sky, Vesper's veil rising round it, their father's rift torn in the floor), a rift opening where the Cloak lands you, the Helm's three swords rising from its crest, and Vesper's veil turning round the Prism's decoys as they cast.

### The Elder Undead Lair and the Elder Abyss
- **Elder Septavius and Elder Malphas fight anew:** Elder Septavius first sends his ghost heroes, then rises again and again behind spirit orbs that circle him, soul bombs, crosses and his Ghost summons; Elder Malphas grows with each phase, circling his arena with his protectors in a ring round him, then his hounds and lava bombs, and at the end dashes across it. The Elder Lair's traps light up before they go off. New in them: suits of Living Armor and heaps of bones that rise as you pass, the Spectral Skeleton (a miniboss throwing squares of bones), boomerang, silence, spiral and split traps, and in the Elder Abyss Malphas's hounds, Red Demons, Magi and Sorceresses. The regular dungeons are unchanged.

### The Elder Lost Halls
- **The Marble Colossus's loot reachable:** a Colossus killed quickly no longer leaves its marble cores and rocks behind, circling and shooting over its loot.

### Realm Pass
- **Hiding from the Scrying Glass is a Gilded perk:** `/glass off` now needs a Gilded pass, and keeps you off the glass only while your pass is Gilded; everyone else may be shown there.

### The Nexus
- **A Christmas Nexus all December:** the Nexus is snowed in until the end of the month: snow falls, the islands are frosted and the pond frozen under a winter night with northern lights, a full moon and the odd sleigh crossing it, the cherry trees are firs hung with lights and baubles, with presents, snowmen, candy canes and holly about, and the elder cherry is the Great Christmas Tree, ten tiles of snowy boughs with twinkling lights and a star. On 1 January the Nexus is itself again.

### The Oryx chain
- **Oryx the Christmas God takes Oryx 1's place through December:** fight the full Oryx 1 encounter in his winter regalia, then continue to the Wine Cellar as usual. He has twice Oryx 1's health (200,000). His Chamber is snowbound too, with falling snow, an icy arena ring and Christmas firs, presents, snowmen, holly and candy canes around the outer paths. Oryx is larger, and the Lil' Christmas Oryx companion is properly pet-sized. His holiday loot includes a 1% chance at one random untiered gear item, with the rarest items weighted half as much, and the Lil' Christmas Oryx generator: a 3% base chance the first time you get one that season, then 0.5% for the rest of December. It grants a level-30 Huge pet. Oryx 1 returns on 1 January.

### Items
- **The lowest tiers drop again:** the Pirate Cave drops the Ring of Minor Defense (no monster dropped it), tier 2 abilities and rings, and the Spiral Shuriken and Firebrand Staff more often; the shore's pirates, snakes and scorpions drop tier 0 gear, the Bandits tier 1 and 2 abilities, and the lowland mages, the Sandsman King and the Giant Crab tier 2 abilities and rings, in the realm and Realm 2's low lands alike.
- **No item takes your Speed:** the Book of Geb's, the Botany Book's and Holy Water's tooltips said they removed Speedy, which they never did; the line is gone.
- **Misc imprints are orange, and corruption shows in the ring:** Misc imprints are orange now, not purple, and corruption is a purple part of the slot's ring beside the imprints' colours (all of it with none), so a fully imprinted, corrupted piece shows five colours, where it had a black edge you could hardly see. It shows wherever gear does: your inventory, the Enchanter and the Cosmic Anvil, other players' gear, trades, the character list and the death screen.
- **Icons in the Forge:** the Forge's kinds of weapon, ability, armor and ring are shown by their icons, as in the Collection, and so is the gear each imprint fits; hover one for its name.
- **Tidier ability tooltips:** reaches and durations are rounded to two places (the Bard's Finale said 4.800000000000001 sqrs).
- **Dreadstump's Drowned Cutlass weaker:** its Broadside cannonball, every 6th hit, now deals 1.5 times the hit rather than 3 times.
- **Mystery ST Shards join up:** drop one shard onto another to join them (a x3 onto a x3 makes a x6), up to x15, which you double-click for a Mystery ST Chest; what's past 15 stays behind. Before, shards never joined, so none could ever become a chest. The other counted tokens (Hearts, the fragments, the coupons) join the same way.

### Game
- **Backpacks cost 1,000 fame** in the Nexus Bazaar.
- **Death fame on the Records tab:** your character card's Records tab shows what the character's death would give now; click it for the breakdown, each bonus earned and what it adds, and the ones not earned yet with what they need.
- **Fame for Oryx chains:** being there when Oryx the Ascended God falls gives a death bonus, Chain Breaker (+10%), and five chains give Bane of the Mad God (+10% more).
- **New death bonuses for dungeons, events and maxed stats:** Spelunker, Pathfinder and Conqueror (+10%, +10% and +15%) for clearing every one of the realm's lesser, greater and hardest dungeons past Tunnel Rat's ten, Elder Tunnel Rat and Elder Conqueror (+10% and +15%) for the ten classic dungeons' Elder versions and every other Elder dungeon, Elder Delver (+10%) for 10 Elder dungeons, Event Hunter (+10%) for helping defeat 50 realm event bosses and Maxed (+10%) for all 8 stats maxed. Ancestor, Pacifist, Thirsty and Mundane are gone. The Records' Death fame shows how far along each is, and hovering one that asks for dungeons names those still to clear. Dungeons and events count from this update on.
- **`/commands` in groups:** everyone's commands, then supporters' and, for admins, the admin commands, each on its own line; test tools are left out.
- **Deaths Saved without admins:** the Legends' Deaths Saved no longer lists admins.
- **The white rank star is for 150 stars:** your star only turns white when every class quest of every class is done (150 stars); the eight colours below it are spread evenly up to there.
- **Death replays show the keys pressed:** in the corner of the picture, the way they walked, the mouse while they shot, the ability and the Nexus key light up as they were held, so you can see whether they tried to get out.
- **Choose what the chat shows:** while you type, the menu button (three bars) at the right end of the chat box opens **Show in chat**: All, Local, Guild, Party, Whispers and System (the game's own lines: notices such as a dungeon opening, what NPCs and bosses say, the Support Bot, help). All are ticked; untick one to hide its lines, and it stays that way. The answer to a command you've just typed always shows. The tabs above the box, which still pick where you speak, are bigger and brighter.
- **Open sea round your vault:** the vault's island lies in open sea now, so no black shows past its shores on a wide screen.
- **Monsters and loot stay on screen round corners:** in a dungeon, a monster, loot bag or portal you've seen no longer vanishes when a wall, a corner or a pillar comes between you: it stays on screen, moving, while it's within your view. One you haven't seen yet still shows only once you can see it.

### Fixes
- **Character lists handle newer fame records:** signing in no longer gets stuck when a character has fame stats the account server doesn't recognize.
- Groups were disconnected together ("An error occurred while processing data from your client") when a shot hit something near the edge of the map.
- Monsters' turning shot patterns (spirals, wheels, rotating rings) no longer turn together for every monster of a kind or carry on where the last phase left off: each monster turns its own from the start of each phase, as the fight was written.
- Monsters that wait for words (the Haunted Cemetery's "ready", the Master Rat's riddles, the Ocean Trench's prize) now go by what's said to each of them: words said earlier, or by a player in another dungeon, no longer set one off or cancel it.

## 2.7.1 (2026-12-04)

### The realm
- **The realm is the place to grind now:** every realm event you help with drops Realmstone and that event's own core in your loot bag (twice the cores for the day's bounty event); use them to put them in your forge storage. Being there when a realm closes after helping with three of its events gives a cache of more. Only the events' own bosses drop them, not the Lucky gods or other quest monsters.
- **13 new UTs from the realm's events,** for the classes that had the fewest: a halo for the Ascendant, a coat and twinblades for the Blademaster, a cannon for the Pirate, wraps and a fountain for the Monk, a pearl for the Druid, a censer for the Father, a wakizashi for the Samurai, a turret for the Mechanic, wings for the Vaelith, a scroll for the Summoner and a lute for the Bard. Each event drops its own, and the Realmforge makes them from its cores.
- **The Realmforge, a new tab at the Divine Forge in the Nexus:** forge an event's UT into its Realmforged version (the Dirk of Cronus and the Kageboshi too) in one of two forms that change how it plays, each with its own look; switch forms whenever you like. Temper it up to rank V for more damage (or a stronger, cheaper ability), and at rank III its form awakens. In a realm it's stronger still (the Realm Bond). A Realmforged item can't be traded, carries the name of whoever forged it and keeps a Chronicle of the bosses it has helped defeat. The events drop them too, rarely.
- **Empowered events:** now and then (one in twenty, more often when the realm is busy) a realm event arrives Empowered, the realm's restless dead pouring into it: it glows, swells and swirls with souls, hits harder and faster, fires the souls' bolts and rings, raises Wailing Souls, and below half its health unleashes an attack of its own (the Cube God's Hypercube, the Ghost Ship's Broadside, the statues' Twin Judgement, the Avatar's Lockdown and more, one for every event). A banner and a pink entry in the event list say when one comes; it gives double cores, three times the chance of its Realmforged item and the Empowered bosses' better loot.
- **New quests and achievements:** Realmstone to gather and a Realmforged item to temper each week, and something to forge at the Realmforge each month; every realm event you help with also gives Realm Pass XP. Four new achievements: Soulbreaker (Empowered event bosses), Realm Hoarder (Realmstone and cores stored), Realmforger (forging at the Realmforge) and Tempered Steel (an item's highest rank).

### The Godlands
- **Five new gods out of the old myths:** Loki and his tricks (one in six backfires), Chronos and the hands of time, Raijin and his lightning (keep moving), the twins Apollo and Artemis (each grieves when the other falls) and Fenrir and his pups. Each fights alone and drops more than the older gods. The older gods' potions are spread more evenly across the stats and come more often from the tougher gods, the Headless Horseman's above all.

### Realm Pass
- **Two new Gilded perks:** `/back` takes you back into the last dungeon (or Arena) you left, once for each dungeon and on top of your `/visit` and `/summon` trips; a dungeon you leave stays open 5 minutes for it, so you can come back after a death on your next character. And in the Arena you can pick +5 at any wave, past wave 30 too (in a group, the others' picks keep their limit).
- **A Gilded role on Discord:** link your game account to Discord (`/link`) and while your pass is Gilded you have the gold **Gilded** role in the Do Damage Discord, shown apart in the member list. It comes within a few minutes of gilding your pass and goes when the season ends.

### Dungeons
- **The Empowered Ghost of Skuld is fairer and his graveyard grows:** raised, he tears his graveyard open (the fence bursts apart, the dead forest withers back, new rows of graves and monuments claw up out of the ground and the fence rises again seven tiles further out on every side), so there's room to dodge, and his shots hit softer and he fights a little slower than before.

### Game
- **Updated /pause and /afk mechanics.**
- **Apotheosis imprints show what they do to your stats:** an item's tooltip and the Enchanter's list now say how much an Apotheosis imprint raises and lowers each stat with the gear you wear, such as +20 Maximum HP, -10 Vitality, -12 Wisdom.
- **A closer look at other players:** a player's card (right-click them in Nearby players) shows them as they look, skin and all, beside their name, their pet beside their gear (hover it for its details), and hovering one of their stats shows its value, such as "55 DEX". The Scrying Glass shows the pet too, and zooms in and out with its − and + buttons or the mouse wheel over the picture.
- **Ignoring asks first, and ignored players show red:** Ignore in a player's menu now asks you to click again to confirm. Players you ignore have red names in Nearby players and over their heads, and the Nearby players list now shows names in their proper colours: your party in pink, your guild in green, locked players in gold, and everyone else in their chat name colour.

### Vaelith
- **The Wings of Judgement throw your enemies' shots back:** folding your wings now makes you untouchable for a moment (half a second at T0 up to nearly a second at T8), then takes far less from every hit as before, for 2 to 2.4 seconds in all. Everything that hits your wings in that time is caught, and when they open every shot flies back as a lance at whoever fired it, for 100% (T0) up to 180% (T8) of its damage, along with your own lances and the burst. The wings now have a 5-second cooldown, and casting again no longer opens them early.

### Bard
- **The Bard plays a Ballad:** a lute now strikes up a song with a beat every three quarters of a second. On every beat your allies are Inspired (their shots fly a quarter further, as before) and enemies round you take a pulse of damage; a ring closing in on the staff round your feet shows when the next beat falls. Press the ability again on the beat (10 MP) to play a note: a sound wave where you aim and a step of the Crescendo, up to four, each step sending your allies' shots 5% further still and giving them Attack and Dexterity. A note off the beat loses a step. Play in time at the top for the Finale: a great blast, the party healed and Berserk, their shots at full reach a while longer. Every lute sings, untiered ones too, and Vaelith's Final Aria ends its song in her aria.
- **The Bard redrawn, with five skins at the Armoire:** a plumed cap, a doublet slashed with gold and a lute on the back; the Rose Minstrel, the Harlequin, the Skald and the Phantom Virtuoso at 200 gold and the 16 by 16 Grand Maestro at 800, each with something quiet of its own round it. Dyes work on all of them, and the lutes have new icons.

### Summoner
- **Two Summoner skins at the Armoire:** the **Ashen Acolyte**, free for everyone (ash-grey robes, ember eyes, ash drifting up off it), and the 16 by 16 **Pactbinder** at 800 gold, horned and hooded in violet and gold with chains locked by a glowing sigil, a summoning circle turning under him and two bound wisps circling him. Dyes work on both.

### Marketplace
- **Auctions easier to follow:** every bid on an auction now gets a Marketplace line in chat and a post in #marketplace on Discord, saying who bid how much on what. Click an auction on the Browse tab to see who's bidding on it, how much and when, and filter the tab to show only auctions or only fixed prices.

## 2.7.0 (2026-12-02)

### Crucible
- **Crucible projectiles no longer share names with existing gear and shots:** its bubbles and Undertow now have distinct IDs.

### Classes
- **The Vaelith, a new class for everyone:** a winged sword-bearer whose wings are her ability, the **Wings of Judgement**. Fold them round you and stand your ground, taking far less from every hit; every blow they take becomes another lance, and when they fly open they strike everything round you and loose the lances where you aimed (cast again to open them at once). Nine wings from the Fledgling Wings to the Wings of the Apex drop in the realm. She's redrawn, and the Armoire sells her four skins at 200 gold (the Dawn Herald, Ravenwing, the Storm Valkyrie and the Hollow Seraph) and the 16 by 16 Apex Sovereign at 800, each its own figure, with dyes working on all of them.
- **Ascendant halos shield more, over a shorter reach:** their forcefields now reduce 50% more damage (rounded to whole percentages), but their range is 0.5 tiles shorter. The Halo of the Archangel now reduces damage by 15% (was 10%); the Ghost Bride's halo reduces it by 18% (was 12%).
- **The Monk and its skins redrawn:** the Monk itself (a shaven head with a topknot, a saffron robe and a crimson sash), the Iron Lotus, Stormfist Disciple, Ember Fist and Jade Wanderer now stand like the other classes, with clear faces, shoulders and fists. The two 800-gold skins have proper faces too: the Celestial Grandmaster is a small old master in a violet robe of stars, and the Thousand-Palm Avatar is bare-chested and four-armed under a crimson shawl.
- **The Druid's and Mechanic's skins redrawn:** the Druid itself, the Deepwater Oracle, Autumn Warden, Moonbloom Druid and Mosshide Hermit, and the Mechanic's Steamwright, Scrapper, Arcwright and Clockwork Mechanic now stand like the other classes, with clear faces, shoulders and their weapons held at their side.

### Items
- **The Unforgotten Scepter, a white bag from the Elder Forgotten King:** a scepter for the King whose every decree calls **Tom and Jerry**, the two great statues that stood before the Forgotten King's throne, to fight at your side. They stay as long as you keep decreeing and go for the Condemned first: Tom marches on them with rings of stone and bursts of fire and leaps onto every seal you bring down, smashing the ground and breaking armor, while little Jerry circles you, firing at them.
- New sprites drawn by players in the Sprite Editor: Soul Mask (by Alas).

### Marketplace
- **See how much tax the Marketplace has removed:** the Browse tab shows the total fame and gold taken in sales tax since tracking began.
- **Offers, auctions and buy orders:** offer less than the asking price and let the seller accept or turn it down (sellers can choose not to take offers), put an item up for auction where the highest bid wins when it ends (with an optional buy-now price), or post a buy order on the new Wanted tab for what you want and let sellers come to you. Offers and bids are held until answered and come back if they don't win.
- **Know what to charge:** the Sell tab's price check shows what an item last sold for, which listings didn't sell, its average price and the cheapest on sale now, with one click to use the average or undercut. Browse shows each item's average too, and #marketplace on Discord announces auctions, buy orders and auction wins.

### Game
- **Admins can open the staff dashboard from the client:** only admin accounts see the button, and the dashboard still asks them to sign in.
- **The Herald tracks a livelier week:** see unique players, characters created and reaching level 20, fame earned and spent, pet growth and feeding, the most-cleared dungeons and the most-hunted monsters.
- **Staff can have custom titles:** chat names can show a title in brackets, and admin ranks always show the green staff star.
- **Guild ranks at a glance:** a player's card shows the guild-rank icon beside their guild name.
- **Time spent in the Nexus no longer counts as time played.**
- **Hall of Champions names in new colours:** the Achievements board's top 10 now show their name in chat in fuchsia (#1), amethyst (#2-3) or rose (#4-10) instead of gold, silver and bronze, which looked just like the Adventurer, Veteran and Champion ranks' colours. The Adventurer, Legend and Mythic rank colours moved too (a deeper bronze, a royal blue and a flame red), so no two name colours in chat look alike any more.
- **Ability, ring and passive cooldowns show over their item:** a live countdown and progress ring show when each equipped item's effect is ready again.
- **Adjusted Dungeon keys fame cost:** every key sold for fame in the Bazaar and `/shop keys` now costs weere adjusted. The Hash and Doomed Cellar incantations keep their prices.

### Dungeons
- **Oryx 1 is armoured, never invulnerable:** in his Chamber his shields and the warnings before his attacks now only double his defense, as Oryx 4's do, so you can always hurt him once the fight begins.
- **The Black Between opens more often:** the Mysterious One's Rift now opens half the time when Oryx the Ascended God falls in his Elysium (was a quarter).
- **The Frozen Court's floors, slower and easier to see:** the moving floors that hurt (Avalanche, Aurora Veil, Frost Fissures, Blizzard, Calving Glacier, Wolf Moon, Permafrost and the Shattered Lake's drifting floe) move about 30% slower. The Avalanche is now violet, the Blizzard deep blue and the Permafrost dark teal, so they no longer fade into the pale marble.
- **The Frozen Court's bosses, now larger:** Kaldrun's crown and shield, Ysolde's aurora ribbons, and Hrimgar's twin axes are more imposing at 30% larger; the keepers and tomb creatures are bigger too, and dungeon enemy shots are 30% larger.

### Pets
- **A pet used from a vault chest keeps its level:** using a pet's generator straight from a vault chest or a bag brought the pet out at level 1, leaving its food behind. It now comes out at the level it was, as it does from your inventory. And a new pet no longer sends your fed one to the Gift Chest at level 1 when your inventory is full: make room for its generator first.

## 2.6.11 (2026-11-28)

### Realm
- **A new realm event, the Rime Herald:** the Frozen Court's herald, come to open the way to the Ice Tomb. It throws ice lances and slowing hail, raises frozen sarcophagi that keep it Armored until you break them (each lets out one of its dead), and below 30% calls a whiteout and runs you down. It always leaves the Ice Tomb's portal, and drops the tomb's Frozen Wand, Arctic Bow and Tome of Frigid Protection. In the realm it comes on a patch of snow and graves; in Realm 2 it brings a land of its own, the **Frozen Barrow**, with barrow mummies, rime wraiths, frostfang wolves and two quests that can open the Ice Cave.

### Dungeons
- **The Elder Ice Cave:** Esben now leaves its portal half the time (or use an Elder Ice Cave Key, 30 gold in the Bazaar): the Ice Cave and the Inner Sanctum in their Elder versions, and an Elder Esben who throws icicles down on you while his crosses stand, fights back with fans and rings of ice while he can be hurt, and at a tenth of his health lets the cornus tear free for a last, armoured stand at the heart of the sanctum. He drops a Potion of Max Mana and the Elder key, and his remains can be raised with a Necromantic Relic: the Empowered Esben has no crosses left to hold him, freezing crosses and a whiteout of his own, and drops the Elder fight's loot again.
- **Scroll of the Unwilling, a white bag for the Summoner:** dropped by the Elder Esben (rarely) and the Empowered one. It calls Esben's shade to fight beside you, throwing fans of icicles and a boomerang, and every enemy that dies near your summons rises as a frozen thrall that fights for you for 8 seconds, then shatters into slowing ice (three at a time).
- **Snow Bats fixed:** they left carpets of spinning sonar that never moved and lasted five seconds; they now send out a turning ring of spinners every second and a half and one at you, which fly off and slow whoever they hit.
- **The Frozen Court fights like the Tomb of the Ancients' gods, harder:** on top of its moving floors, the three now circle the Heart of Winter as Bes, Nut and Geb circle their tomb, each turns as its health falls behind a blue shield, sends out relics of ice that circle it firing (at 40% and 25%), and rages red below 6%, chasing you down. Kaldrun rings the hall with snowflakes and is armored while his relics are out, Ysolde weaves a cross of quieting ribbons, and Hrimgar calls his hounds and lobs hailstones; Hrimgar's Frenzy, which he nearly always skipped, now comes every time at half his health.
- **The Ice Tomb's new look:** every creature in it, the Seal Keepers, the Frozen Court (and their pets) and all their shots are redrawn in bold, bright pixel art like the rest of the game's monsters, each with a shape of its own: no more pale blue blurs on the ice.
- **The Void, the Elder Void and the Empowered Void Entity, softer in a group:** the Void Entity now has 250,000 health (was 300,000) and the Elder Void Entity 400,000 (was 500,000), and each extra player adds less: 10% of its health on the Void Entity (was 20%), 5% on the Elder one (was 7.5%). The Empowered Void Entity follows them down, to 550,000 (was about 667,000), and its shots hit 10% softer.
- **Bosses that teleport show where they'll appear:** a ring in the boss's colour marks the spot, closing in until it arrives, so you can get clear first. Vesper's Starfall Waltz in the Black Between, Chronarch's blinks in the Crucible, the Ghost of Skuld's hops round his crypt, Daichi's jumps between the Mountain Temple's corners and the Gilded Thief's vanishing trick all wait on it (about a second, so their timing shifts a little).

### Arena
- **The Ivory Wyvern can be beaten again:** in the Arena it could get stuck throwing its four soul flames over and over, never taking damage. It now carries on with the fight whatever lands.

### Replays
- **Deaths saved, replayed:** when an amulet that resurrects (or a ring's Guardian Angel) carries you off from a killing blow, those last seconds are kept as a replay, as a death's are. The Legends have a new **Deaths Saved** tab listing the latest, lit in gold, with what would have killed them, where, the amulet that saved them and the blow they lived through; click one to watch it end in a burst of holy light.
- **Comment on replays:** every replay now has a Comments tab beside its hits, where signed-in players can say what they thought of a death or a close call.
- **Replays in the Scrying Glass:** the glass's new **Replays** tab lists the 20 latest deaths and deaths saved on the server, with how many have commented; click one to watch it right there in the Nexus, comment, and go back to the glass.

### Game
- **Health and Magic Potions pick themselves up:** walk over a loot bag and its Health and Magic Potions go straight onto your HP and MP stacks, until they're full; whatever doesn't fit stays in the bag.

## 2.6.10 (2026-11-27)

### Gold Store
- **Sales show in the Nexus:** while the Gold Store has a sale on, entering the Nexus shows a banner saying how much gold is off and for how long (at most once every 10 minutes). Click it to open the Gold Store.

### Items
- **The Platinum Sword is now Rimebrand:** reworked as the Ice Tomb's own sword, a rare drop from the Frozen Court (Oryx no longer drops it). It has a new look to match, platinum with a frost-teal guard, and each swing is a platinum slash that cleaves through every enemy in its path, flanked by two frost shards that slow what they hit. It still reaches far (7 tiles, the shards 6), trading some damage for it, and hits hardest when all three land up close.
- **Two white bags from the Frozen Court:** the **Edict of the Frozen Court**, a scepter for the King whose decree spreads: every Condemned enemy that falls condemns and slows the enemies round it, and they pass it on; and **Rimejaw**, an oceanic spell for the Sharklord whose shark breaks up through the ice, slowing everything it bites and freezing the Bloodied solid (a Megalodon freezes them all).

### Dungeons
- **The Ice Tomb, harder, busier and clearer:** its walls stand twice as tall, frosted brows over dark blocks of ice, and turn see-through when you're behind them; they no longer pop in late, leaving the floor hanging over the sky. The passages between rooms are wider, and every room has a second band of the tomb's dead wandering it. The arrow now leads you from keeper to seal, then back to the Sealed Door, where a gate of rime rises once all three seals are broken, and on to the Court. Each Seal Keeper has a last phase (the Colossus calves golems out of the glacier, the Matron hides in the dark of her wisps, the Alpha leads a Blood Moon hunt), and the Frozen Court has three new phases with their own banners: **Calving Glacier**, **Frozen Hours** and **Wolf Moon**, with shorter calms between.

## 2.6.9 (2026-11-27)

### Gold Store
- **Black Friday: all gold half price for 24 hours:** from this update, every pack in the Gold Store costs half as much for one day, with the same gold and bonus (1,100 gold for €5, 12,500 for €50). The store shows how long is left.
- **Gold is sold in euros:** the Gold Store's prices are now in euros, the same numbers as before: €1 for 100 gold up to €100 for 12,500.

### Realm 2
- **Realm 2 is an island:** the starry void between its lands is gone. Realm 2 is now one smaller island in the sea, from the beaches where you arrive to the Godlands at the far end, with mountain lakes, rivers you can wade, snowy peaks, and small islands off the coast joined by bridges. Event lands rise across the Godlands and spill out over the coast.

### Pets
- **Tuning asks before it spends:** each tuning step at the Pen Keeper now takes two clicks, the first showing its price, so trying the buttons out no longer spends fame.

### Nexus
- **The shared vault chests are for registered players:** guests can still put items into the Nexus's shared vault chests, but need to register their account to take any out.

### Quests
- **This month's gift is more room:** until 27 December, every account can claim a free character slot and vault chest on the quest log's Daily Rewards tab (from 5 stars). They come as a Char Slot Unlocker and a Vault Chest Unlocker in your vault's gift chest: use them in your vault.

### Dungeons
- **The Ice Tomb, remade:** a new tomb every run, its rooms turned about and joined by rough-hewn passages that wind from one to the next, hanging in a polar night with the aurora rippling across the sky round it, with slippery lake ice that cracks under you, chasms that drop away into the sky below and whose bridges freeze across, sarcophagi that break open and three seals guarded by keepers. Break all three and the Sealed Door opens onto a bridge of ice and a great hall where the **Frozen Court** wakes: three bosses fought at once, with the Crucible's banners, sweeping floors, caches and last stands, each with its own pet.
- **Teleport in every dungeon:** you can now teleport to a friend in every dungeon, Oryx's Castle, the Shatters, the Nest, Lair of Draconis and the caverns included, and in the Gauntlet, the Underground Mine and Zombies.
- **The Hive, remade:** the Queen Bee's hive is now laid out anew every run, round rooms of honeycomb with honey puddles that slow you. Its bees fight as their maker meant: Fat Bees come back angry, Mini Hives keep sending out Small Bees until they burst, eggs crack at the first hit and their larvae grow into bees, and the Queen darts about stinging and dazing, resting between attacks while she throws honey bombs and eggs.

### King
- **The King's Royal Decree:** the King now holds a scepter and calls down the royal seal where you aim. It strikes the enemies under it and **Condemns** them: a crown hangs over each, and they take 5% more damage from everyone. Every Condemned enemy that falls pays **Tribute** to everyone who helped bring it down: a stack of **+10 damage on every shot**, straight through defense, up to 10 stacks, fading 10 seconds after your last; the first three of each decree also give the King back mana. A King's tome moves to the inventory; new Kings start with a Tin Scepter.
- **A new look and five skins:** the King is redrawn, crown, white beard, ermine and crimson, and the Armoire sells him the Sun Pharaoh, the Frost Sovereign, the Usurper and the Hollow King at 200 gold and the broad Eclipse King, black steel with a black sun on his chest, at 800, each with something quiet round it. Dyes work on the King and every skin.

### Monk
- **The Monk flows:** every third punch that lands builds a **Chi**, a golden orb circling you, up to five. The Monk's fountains are now the **Flowing Strike**: you flow to where you aim, striking every enemy on the way, and a fountain bursts where you land, hitting the enemies round you and healing you and your allies. It spends all your Chi, each making the burst and the heal a fifth stronger; spend all five for a **Flow**, which breaks the enemies' armor and sends you Berserk. Nothing can touch you while you flow, and every enemy you pass gives back a Chi (up to two), so a strike through a crowd leaves you halfway to the next. Your fists throw palms of chi, each tier its own colour, and every fountain has a new icon.
- **A new look and five skins:** the Monk is redrawn, a shaven head with a topknot, a saffron robe and prayer beads, and the Armoire sells it five skins, each with something round it: the Iron Lotus (a lotus underfoot, drifting petals), the Stormfist Disciple (lightning between the fists), the Ember Fist (burning fists) and the Jade Wanderer (mist and bamboo leaves) at 200 gold, and two tall ones at 800: the Celestial Grandmaster (golden beads circling its head, lotuses blooming in its steps) and the four-armed Thousand-Palm Avatar (a wheel of golden palms turning behind it, its third eye glowing). Dyes work on the Monk and every skin.

### Sharklord
- **Blood in the water:** to a Sharklord, every enemy under half its health is **Bloodied**: a drop of blood hangs over it, and your shots do 20% more to it. Bloodied hits, kills and bites work you into a **Frenzy**, fins circling your feet, up to five, each +4 Speed and Dexterity, calming 5 seconds after the last. The oceanic spells are now the **Maw of the Deep**: a fin cuts through the ground to where you aim, striking everything in its way, and a shark bursts up out of a whirlpool and bites everything there, twice as hard on the Bloodied, feeding you for each one bitten. Cast it at full Frenzy and you spend it all on a **Megalodon**: half again as big, twice the feeding, and everything it bites bleeds and is slowed. The spells have new names and icons, from the Reef Tooth to the Megalodon Tooth (Tidal Wave is now the Jaws of the Abyss).
- **A new look and five skins:** the Sharklord is redrawn, a shark's head with its fin and its grin over a sea-green robe and a staff crowned with a great tooth, and the Armoire sells the Hammerhead (rings of its sense pulsing over the ground), the Tiger Shark (bubbles), the Lanternshark (glowing spots and drifting light) and the Whale Shark (little pilot fish circling it) at 200 gold, and the huge Megalodon at 800, a crown of teeth over open jaws and a bone trident, a great fin's shadow circling it through dark water. Dyes work on the Sharklord and every skin.

### The Crucible
- **The Crucible Leaderboard lists its top ten:** its window always shows places #1 to #10, solo and group, with a dash where no climb holds a place yet. Its trophy now stands west of the samurai statue, so its sign no longer covers the Arena Leaderboard's.

### Items
- **Super elixirs last:** the Super Elixir of Magic no longer vanishes after one drink: each drink takes a dose off (9999 of them), and the slot and tooltip show how many are left. A new **Super Elixir of Health** (250 HP a drink) joins it in the arena goal's rewards and loot.
- **Superior shows its buff:** the staff's tooltip and the damage numbers on your screen now match what it has dealt since 2.5.8: 60-95 a shot, and each hit stripping 1% of the enemy's defense for 5 seconds, up to 10 times.

### Death replays
- **Hits land where they hit:** in a replay, the shot that hurt the character now meets them on screen, its damage showing as it strikes, and the shots that missed fly past them as they did. The character no longer trails a step behind where they really were, and walks smoothly. Replays saved before play this way too.

### Wiki
- **Oryx's drops are on the wiki:** searching or filtering for the Lil' Oryx pets, Oryx's shards and anything else from Oryx 1, Oryx 2 and Oryx the Infernal Mad God (and the Task Master) now finds them, with his drops on the Pets, gear and dungeon pages. The wiki had missed his loot altogether.
- **The wiki is quicker to find your way around:** every long page opens as a list of its sections, each saying in a line what it covers and how much it holds ("153 entries", "61 rows"); open just the one you want, or all of them, and the wiki remembers what you opened. Tables under their own headings (each weapon kind on Gear statistics, each goal's loot) open one at a time, long tables show their first rows with a filter and columns you can click to sort, and links and searches open the part they point to. The page's parts are listed under it in the menu, tables and cards use the whole width of your screen (three or more cards to a row), and screenshots sit beside the text on wide screens.

## 2.6.8 (2026-11-25)

### The Void
- **The Void is worth the trip:** the Void Entity has less health (300,000, the Elder one 500,000 instead of 800,000, and less added for each extra player), drops the Bow of the Void, the Quiver of the Shadows, the Armor of Nil and the Sourcestone half as often again, and the Elder one its Potion of Max Life twice as often. The platform now floats among the stars, and you can see all of it from anywhere on it.
- **The Omnipotence Ring:** the Void Entity's rarest drop, the strongest ring in the game. Every 10 seconds its **Judgement** strikes the three enemies nearest you with light out of the sky, straight through their defense, and makes you Damaging and Berserk for 3 seconds; once every 2 minutes it keeps you **Undying**, leaving you at 1 health and untouchable for 2 seconds when a hit would kill you, then giving back a third of your health. The Elder Void Entity drops it twice as often, and raised again with a Necromantic Relic more often still.
- **The raised Void Entity widens the Void:** it tears a black hole open as it rises and drives the sea of Pure Evil back, the platform surfacing ring by ring out to half as wide again, with its projections on four new marks further out.

### Elder Tomb
- **The Hall of Judgement:** a god of the Elder Tomb raised with a Necromantic Relic no longer fights in the tomb. It tears the boss room's wall open, a walled causeway lined with braziers builds itself across the dark, and a great round hall rises at its end, with six pillars, twelve braziers and a sun blazing on its floor. The god walks there, untouchable until it arrives, so you can still fight the other gods in the tomb in peace; every god you raise follows it, and in the hall they circle the sun together, so all three can be fought at once.

### Druid
- **The Druid calls the tide:** pearls are now thrown where you aim. Where one lands it splashes the enemies round it, then lies in a tide pool that hurts the enemies in it every half second, straight through their defense, slows them and mends your allies. When its time is up the pearl rushes back to you, striking every enemy on its way, and heals you more for each one it hit. Throw another while your pearls are out (up to two from T3, three from T6) and the oldest comes home at once. A lane on the ground shows where it will come back: stand so your enemies are in it. Every pearl has a new look, and Nerissa's Tidepearl is a pearl too, its tide rolling out where it lands.
- **A new look and five skins:** the Druid is redrawn, an antlered hood and a pearl wand, and the Armoire sells it five skins, each with its own look and something round it: the Deepwater Oracle (rising bubbles), the Autumn Warden (falling leaves), the Moonbloom Druid (moonlight), the Mosshide Hermit (fireflies) at 200 gold, and the tall Archdruid behind a stag's skull (circling leaves, grass springing up in its steps) at 800. Dyes work on the Druid and every skin.

### Death replays
- **See how a character died:** open a death from your Graveyard, the Legends' Recent Deaths or the death screen itself and press **Watch replay** to see its last 20 seconds or so, as they saw it: every monster, shot and effect. Pause, slow it down, step through it or drag along the timeline; each hit they took is marked on it and listed beside the picture with what dealt it, its damage before and after defense, and the health left, the killing blow outlined. **Download** saves it as a file, which plays again dropped on the game's window. Replays are kept for 30 days, and for good when the character makes the all-time Legends.

### Pets
- **Your pet on your character card:** a new **Pet** tab beside Stats and Records shows your pet out anywhere in the game: its size and level, the food to its next level, and the damage and healing it does now.

### Crucible
- **Admins can bring you back into a climb:** if you drop out of a climb mid-fight, an admin's `/summon` now brings you back in beside the others, even once the climb has begun, the lobby is full or your climbs for the day are used up, and it costs you no climb.

### Arena
- **+2 from wave 30:** you can combine two waves into one fight from wave 30 on (and from wave 28), instead of facing them one at a time. When both have an Oryx, the second stands a few tiles to the side of the middle.

### Website
- **The wiki is remade to be easier to use:** its home page starts with a big search box and "Where do you want to start?" tiles, every guide opens with a short "In short" summary and most with an in-game screenshot (click it to see it full size), the sidebar is in five clear sections that fold away, and search understands questions like "how do I get stat potions". The search boxes on the Pets, Dungeons, gear, class and Necromantic Relic pages work again: they hid nothing before.

## 2.6.7 (2026-11-24)

### Pets
- **Grown pets catch up:** a pet you grow now gets stronger as you feed it through each new size, towards what pets of that size do: any pet grown all the way to Huge does about 1,190 damage a second at level 30 (Lil' Thessal about 1,310, up from 594; Bes, Nut and Geb about 1,430), and heals more too. The Lil' Oryxes and boss pets stay a step ahead: every one now does at least about 1,510 a second at level 30, so the weaker ones (Lil' Oryx, Ferrogrim, Nerissa, Pyrrhax, Chronarch) hit harder.
- **Tune a Huge pet:** once a Huge pet reaches level 30, the Pen Keeper can tune it: click the stat to make stronger (damage, HP or MP healing), then the one to take it from, 5% a step for 1,000 fame, up to 25% either way.

### Mechanic
- **Turrets have health:** instead of a timer, each turret has health (shown in a bar under it and round its plate) that wears down over time, and it blows up when the health runs out. Allies can heal and buff it like a player: heals, Healing, Damaging, Berserk, Armored and seals all work on it, so a turret your priest keeps healed keeps firing. Monsters still go for players first, but one with no player to fight goes after your turrets: its shots and bombs hurt them. Turrets also reach about 2 tiles further, but their shots hit in full only up close and fall off to half damage at the end of their reach.

## 2.6.6 (2026-11-23)

### The Crucible
- **New shots for every champion:** each throws shots that look like its own (hot iron, the sea, the melt, clockwork, gold and flame), the ones aimed at you trailing sparks, and some new ones that don't fly straight: Ferrogrim's hammers and Chronarch's blades spin out and come back, Nerissa's tide crests wash back, Pyrrhax's meteor fragments weave and Vaelith's halo shards loop round him. The quieter phases (Lockdown, the Tidal Lanes, Rising Tide, Meteor Storm, the Crucible Pours, Midnight, the Crucible Breaks and more) now throw more at you, and every champion bursts out two rings of shots as it rises into a new phase.
- **The tower's caches:** in every champion's fight the Crucible now drops caches beside you out of the sky: Powder Kegs, Stormglass Jars, Frost Casks, Rending Crates, Hex Urns and the rare Gilded Reliquary. Break one (any weapon, blade or ability) and its charge launches at the champion, homing on it: a big chunk of its health and, by kind, a stun, a freeze, broken armor, a hex or all of them at once, straight through its immunities. The small ones break in a few blows, so melee classes can grab them too.

### Gold Store
- PayPal receipts for gold now name the account the gold went to ("1,000 Gold for <your name>").

### Scrying Glass
- **See the boss fight:** the big view shows the boss the player you watch is after, as their own corner does: its health, and who has done how much damage to it.

### Realm Pass
- **60 tiers, a reward at every one:** the pass now goes to tier 60, each tier taking 2,000 XP (was 1,000), and the free track pays something at every tier: pet food, fame, potions, another pet, another white bag and, at tier 50, a pet effect. The Gilded track adds more pets, a second Potion of Maxy, Royal Pet Feasts, Growth Tonics, a Backpack and, at tier 60, the season's grand pet effect and the **Burning Amulet**. Nobody drops a tier: the XP you've earned this season is doubled to match, so you stay on the tier you reached.
- **Pet effects:** frosty paw prints, a crown of ice shards, a flickering flame, wings of fire, a trail of stars, little moons circling your pet, and the rare Prismatic from the Wayfarer's Cache. Put one on from the pass's new **Pets** tab; everyone sees it on whichever pet you have out.

### Pets
- **Pet food from the Realm Pass:** Pet Biscuits, Hearty Pet Stews and Royal Pet Feasts feed your pet at the Pen Keeper without costing any fame. A **Growth Tonic** grows a Tiny, Small or Medium pet at its last level to the next size for free.

### Website
- **dodmg.com is redesigned:** a new layout in the site's own pixel type, violet, ember and gold, with Oryx the Ascended God's fight playing at the top of the home page in 3D, built from the game's own sprites: his Wardens, his Host and his Ichor Sprites walking about, a party of six classes dodging and fighting him, and his whole fight from the Radiant Cross to his Apotheosis, the Last Judgement and his fall, with his taunts as he says them. The screenshots, the six Oryx stages, the features and the downloads are laid out anew, and the wiki, gold store and changelog share the new look.

## 2.6.5 (2026-11-23)

### The Crucible
- **Calmer floors, as hard as before:** a floor that changes shape now cracks everywhere it will fall at once, and the floors that keep turning move in a step every few seconds and hold still in between, instead of crumbling at the edges all the time. The blades, tides, lava veins and clock hands move slower but are wider, so they're easier to follow.
- **Hits from the tide now count:** walking through Nerissa's tide (or a clock hand) sometimes showed a damage number without taking any health. It now always takes it.
- **Every champion has a last stand:** at the end of its health (12%, Vaelith at 8%) each changes its floor one last time and fights a new phase, harder than any before: Ferrogrim's **Last Bastion** (the keep's walls close in on him; slip out through their gates), Nerissa's **Tsunami** (great waves over a lagoon, one dry lane through each), Pyrrhax's **Molten Sea** (the crucible floods but for a drifting island), Chronarch's **Zero Hour** (the hours burn in thirds while the hands sweep over them) and Vaelith's **Final Aria** (three arms of flame, gold falling on you and a crown of stars).
- **Vaelith no longer gets stuck in the sky** when the Apex changes shape under him: he's put back on the floor, and in his last phase he comes after you round the halo.
- **Climbs are for up to four**, and only from the start: once a climb begins nobody can join it, by the portal, `/crucible`, `/visit`, `/summon`, `/help` or the Scrying Glass. When a lobby is full, the next player starts a new one.
- **The Crucible Leaderboard** stands beside the Arena Leaderboard in the Arena court: the best solo and group climbs, by floors cleared and then time. Only players who were there when the climb's last floor fell, and never fell themselves, are on it, and climbs with an admin in them don't count. It starts fresh with this update. The Hall of Champions has **Crucible Solo** and **Crucible Group** boards too, whose top ten get up to +10% loot in the Crucible.

### Mechanic
- **Turrets hit twice as hard and every shot pierces:** the shots and the blast at the end of every turret do double, and the shots of the lower tiers now go through enemies like the higher ones' do.

### Game
- **Armored protection:** players get half their defense added instead of having it doubled; mobs and bosses are unchanged.

### Pets
- **Grow your pet:** once your pet reaches its last level, the Pen Keeper can grow it to the next size, for fame or gold (Tiny to Small 1,000 fame or 100 gold, up to Large to Huge for 25,000 or 1,000). It keeps its level, looks bigger and can be fed on to its new size's last level. The biggest size, once called Oryx, is now **Huge**.
- **Only Huge pets go past 100%:** every other pet now tops out at 100% damage (and 140% healing) at its last level; Huge pets still reach 120% (160%) at level 30. A grown pet never gets weaker: it stays at 100% until it's Huge, then climbs on to 120%.

### Website
- **dodmg.com is redone in 3D:** fly through the castle town, past the gate and down through Oryx's six stages as you scroll the home page (each portal holding that stage's boss as the game draws it), under a night sky that follows you onto the wiki, the gold store and the changelog. Press **Ctrl+K** (or **/**) on any page to search the wiki, and on phones the menu button opens every link.
- **The wiki is easier to get around:** every page is listed under four sections, shows where it sits, and leads on to the next in order; long pages keep "On this page" beside them on wide screens and have a button back to the top, the wiki home has a card for every page, and pages load faster.

## 2.6.4 (2026-11-22)

### The Crucible
- **The Crucible** is open: a tower of bosses above the Arena. Climb five floors (up to six of you together) and beat a champion on each: Ferrogrim, Nerissa, Pyrrhax, Chronarch and Vaelith. Get in through the portal in the Nexus's shrine, or type `/crucible`. It opens at round 50 in the Arena or with a Gilded Realm Pass: one climb a day, two with the Pass. It has its own music, sky and leaderboard (`/crucible status`), and your pet and summons climb with you.
- **The fights:** each champion fights in phases, and the floor changes shape with every phase, turning slowly as you fight. Ground that is about to fall cracks first. If you're caught on it you're put back on the floor with a light hit. Dodge the shots: the aimed ones hit hard and afflict you (bleeding, slowed, armor broken and more), every champion has a heavy signature shot and walls of shots to get out of the way of, and quick minions run at you now and then. Some floors burn or cut where marked, such as Chronarch's clock hands, and in Time Fracture his Hour Echoes blink onto the hours they light, giving you time to get clear.
- **Climbing:** after each champion falls, a path builds itself up to the next floor. Loot that drops over the sky gets a platform of its own. There's no fame for a climb: the loot is the reward. It's made for groups: each extra player adds only about a sixth to a champion's health.
- **Loot:** each champion has a 1% white bag: Ferrogrim's Bastion Turret (Mechanic), Nerissa's Tidepearl (Druid), Pyrrhax's Meteor Mortar (Pirate), Chronarch's Coat of Stolen Hours (Blademaster) and Vaelith's Final Aria (Bard). Each also has a 1% chance to drop a little copy of itself as a pet, as strong as a Lil' Oryx, that fights with its champion's shots and helps you its own way.
- **Twin Ascent**, until the end of 5 December (UTC): climb the Crucible twice as often (two climbs a day, or four with a Gilded Realm Pass), and every champion's white bag drops twice as often.
- An earthquake anywhere now shakes the screen more gently and briefly.

### The Black Between
- **Vesper, Aurel and the Mysterious One** each have a 1% chance to drop a little copy of themselves as a pet, among the strongest in the game (about 2,400, 2,800 and 3,200 damage a second at their last level): Lil' Vesper's weaving dusk volleys, turning rings and dusk mines, Lil' Aurel's crescents, thrown sword, divine lightning and Sunwheel, and the Lil' Mysterious One's two eyes at once and his black hole.

### Pets
- **Pets grow:** every pet starts at level 1 and levels up as the Pen Keeper feeds it, up to level 10 for a Tiny pet and 30 for the Lil' Oryxes and boss pets, hitting up to twice as hard and healing 60% more on the way, and growing a little bigger. Feed it gear (untiered gear by how rare it is, up to 2,000 food for a white bag item and 3,000 for Ascended gear), potions, Superburgers, Ambrosia, Shards of the Mad God and other pets' generators. Feeding costs fame, more as your pet gets stronger. His pen feeds Tiny pets at first: grow it with fame or gold to feed Small, Medium, Large and then Oryx-sized pets. His window is all new: your pet's level and food bar, what it does now and at its last level, and what everything you carry is worth to it. A pet keeps its level in its generator, and pets from before keep about the strength they had (raised ones are at their last level).
- **Every pet heals its own way** now, by its size, how hard it hits and what it is (healers heal more), and restores about half as much MP as it heals HP: less MP than before.
- **Pets are a little weaker:** every pet does 90% of the damage, bleeding and healing it did, at every level. The tooltips, the Pen Keeper's window and the wiki show the new numbers.

### Mechanic
- **The Mechanic is reworked.** A turret blueprint throws a crate where you aim, up to 8 tiles away, and it unfolds into a turret whose head turns to its target and leads it, its shots leaving the barrel. Up to three stand at once (a fourth blows up the oldest). Within 7 tiles of you a turret is overclocked, linked to you by a cable of light, and fires half again as often. When its time runs out it blows up, hurting every enemy round it. Every tier is rebalanced and redrawn with its own shots: the higher tiers fire pairs and some pierce.
- Ferrogrim's Bastion Turret, the Crucible's white bag for the Mechanic, works the same way now: thrown where you aim, counted with your other turrets, overclocked beside you and blowing up at the end, still firing three iron shards and slamming the ground. It has new art, a black iron keep with a forge in its gate and a turning head of three barrels.
- The Armoire sells new Mechanic skins: the Steamwright, the Scrapper, the Arcwright and the Clockwork Mechanic for 200 gold, and the big Titan Artificer, in a walking exo-frame, for 800.

### Realm Pass
- A Gilded pass can **rally** a community goal, once each: press Rally on its card and from then until it ends everyone's help with it counts double, in the total and in each helper's share. The realm is told, the goal burns gold in the window with "rallied by" the rallier's name, and you share its top prize whatever your place once it ends (with your own minimum share).
- In a dungeon, a Gilded pass shows the way: a trail of small gold arrows runs the shortest walk to the boss, doors included, with a chip at the foot of the view counting the tiles left. It goes once you're within 30 tiles of the boss or its fight has begun. Options, Gameplay switches it off.

### Dungeons
- Raising the Marble Colossus in the Elder Lost Halls now breaks his hall open: the walls crack apart, the floor builds itself outwards half as wide again with the new walls rising along it, and he hurls the braziers' fire out to the new rim, all in a few seconds of lightning and marble dust. The Forgotten King's floor in the Elder Shatters now appears as it spreads instead of only once you move.

### Chat
- The chat's emoji are up to date: every emoji is redrawn in a fresh, clearer style and all those added since (the salute, the melting and shaking faces, the pink and light-blue hearts and hundreds more, flags included) are there, over 1,900 in all. Type them as before, `:smile:`, `:heart:`, and now `:saluting_face:` (or `:salute:`); every code that worked still does.

### Vault
- Your vault has 42 gift chests, up from 26. Gifts that don't fit wait their turn: an emptied gift chest fills straight up with the next ones, and the vault window shows them all, the waiting ones under **Waiting gifts**.

### Game
- A **Gold Store** button opens the gold store on the website: the little gold **+** beside your gold (in the game and on the character screen), and **Gold Store** on the main menu and the Escape menu.

## 2.6.3 (2026-11-21)

### Skins
- The Armoire in the Nexus sells skins now: it shows every skin of your class with its price, and buying one puts it straight on. Skins that need a level or the Realm Pass show what they need.

### Scrying Glass
- The big view shows the gear of the player you're watching (hover an item to see it), and its new **Ask to join** button asks them to let you in where they are, realms too: they answer Yes or No as with `/visit`.

### Arena
- The Arena's ring is bigger, 8 tiles wider and taller. Bosses and their monsters can no longer leave the ring or go over its walls, and what a boss leaves behind (such as the Grave Caretaker's blue flames) or a monster that stays invulnerable with no boss left no longer holds up the next wave.

### Items
- The Cloak of the Planewalker's cooldown shows what it really is, 6 seconds (it said 1.5), and the Prism of the Bloody Surprise's 3.5 seconds: the time you're invisible plus the half second you must be seen before using them again. The cooldown bar now waits that long too.

### Dungeons
- The Grave Caretaker's blue flames come after you once he falls, instead of waiting where he left them, and the Cnidarian Reef's jellyfish can be hit once the Royal Cnidarian is gone (in the Arena they stayed invulnerable for good).

### Realm Pass
- The Gilded pass's [Gilded] chat title can be hidden and shown again: the Hide and Show button on its card in the Gilded perks tab, or `/pass title off` and `/pass title on`. The pass's skins are no longer twice as big as they should be in the party list, the character pictures and the champions' statues, where they ran into the next row.

### Game
- `/discord` shows the invite to the Do Damage Discord with a button that opens it, and the Discord links in the game and on the website point to its new invite.

## 2.6.2 (2026-11-20)

### Skins
- Skins were all free by mistake: each now costs 200 gold, bought on a class's page when you make a new character. A skin one of your living characters is wearing stays yours. The Realm Pass's skins come only from its Gilded track.

### Realm Pass
- A Gilded pass gives you a gold [Gilded] title in chat, with a glint that runs across it now and then, and the pass has a new Gilded perks tab listing everything a Gilded pass does besides its rewards: twice the /visit and /summon trips, a second chance in the Arena, luckier community goal loot and the chat title.
- Every season now has 40 tiers instead of 30, with more loot along the way. The free track adds a small and a medium pet and two dungeon white bags; the Gilded track adds two boss pets, a Lil' Oryx, two Necromantic items and a Potion of Maxy. Seasons already running get the new tiers too.

### Arena
- The players who came first in Arena Season 1, solo or in a group, can glow hot pink: pick Arena under Glow in the Customize window.

### Game
- The Nexus no longer freezes for everyone when a Marketplace stall shows an item priced in gold. And if the Nexus (or any world) ever freezes again, the server notices within a minute and moves everyone to a fresh one by itself.

## 2.6.1 (2026-11-20)

### Arena
- Arena Season 2, Rise of the Fallen: every wave is a round from one of nearly 80 dungeons and corners of the realm, from Realm 2's bosses and the Snake Pit up to the Shatters, the Lost Halls, the Cult, the Void, Oryx and the Elder dungeons, dealt so none comes back before the rest have. Rounds can be a Horde, a Clash of two dungeons, a Boss Rush, a Legendary Throwback or a Showdown every tenth wave, and from wave 6 they may bring a twist (Elite, Swarm, Ironclad, Frenzy, Bounty, Blessing or Golden). From wave 12 an Empowered Elder boss may rise in the middle of a fight, worth 200 fame each and counted on the leaderboard.
- A banner shows each wave's round as it begins, the box under the wave counter keeps its name, and the vote panel shows what the next fight will be.
- The Arena Leaderboard has a tab for each season: Season 1's runs are kept as they ended, and Season 2 starts afresh, with the Empowered bosses each run slew and where it fell. `/leaderboard 1` lists Season 1. The Hall of Champions' Arena boards follow the current season.

### Classes
- The sword classes (Warrior, Knight, Paladin and Pirate) are tougher up close. They take 5% less damage from every hit, and their sword heals them 1.5% of the damage it deals, up to 40 health a second. The Paladin's healing also reaches allies within 4 tiles, and one shot in ten misses the Pirate entirely ("Lucky!"). Tiered swords now pierce, hitting everything in a line, and swords whose shots waved, looped or came back now fly straight, over the same range.
- Each sword class's ability does more. Warrior helms make you Armored for 1 to 2 seconds, Knight shields make you Armored for 1.5 to 2.5 seconds and their shots also leave enemies Exposed (−20 defense) even when they can't be stunned, and Paladin seals heal everyone in range at once (60 at T0 up to 180 at T8). Being Armored now doubles your defense and holds against armor-piercing shots, as it always did on the server; damage numbers now show this. Stat caps: Knight Attack 60 (was 50), Paladin Vitality 60 (was 40), Pirate Life 770 (was 700) and Defense 30 (was 25).

- Ascendant forcefields and Father wards now stack: standing in two forcefields, or getting a second ward while one is up, adds the weaker one at half strength, a third at a quarter, and so on (forcefields up to 90% less damage).

### Dungeons
- The Necromantic items (the untiered drop of each Empowered Elder boss) drop at: 3%
- Empowered Malus heals much less from his blood moon ritual: each cultist soul left standing gives him back 1% of his health instead of 2.5%, so he can be beaten on your own.
- Bosses in the Elder dungeons and the Black Between grow less with a group: each extra player adds half as much health as before, Empowered bosses there included.

### Items
- The Vial of Cascading Dusk hits twice as hard (400 where it lands and 3,000 over 6 seconds, the cascade's splashes in step) and has a new look: the vial tumbles through the air trailing dusk and stars, shatters in a flash of violet light, and its dusk runs out along the floor to each next splash, every splash leaving a pool of twilight under a ring of stars. It and the Trinity Trap now show their damage in their tooltips: each splash or stage, its radius and its damage over time.
- The Cloak of the Planewalker and the Prism of the Bloody Surprise can no longer be used again while you're still invisible from the last use: you have to be visible for half a second first. Their tooltips say so.
- The Necklace of Light drops half as often from Elder Limon the Sprite God.
- Adjusted the Potions of Max drop rates, and a Potion of Max used on a maxed stat now puts 10 potions in your potion storage instead of 6.

### Game
- The daily login reward and gifts (such as this month's free Lil' Oryx) need 5 stars on your account, so fresh accounts can't be made just to collect them. Quests and achievements need none.
- Each community goal is sized by how the realm did on that goal alone. A bonus goal is no longer made bigger because the goal it replaced was finished quickly, and a goal the realm fell short of is never harder the next time it comes up. Bonus goals already running drop back to their own size.

### Gold Store
- Gold can now be bought on the website's new Gold Store (dodmg.com/gold.html), with PayPal or a card: sign in with your game account, pick a pack ($1 buys 100 gold, and bigger packs add bonus gold: +5% at $5 up to +25% at $100) and it lands on your account the moment the payment clears, even mid-dungeon, with a message in chat. Spend it in the gold shops (`/shop elderkeys` and the others).
- Every Elder dungeon's key is now sold only for gold, and cheaply: 10 gold for the Elder Pirate Cave and Spider Den keys up to 100 for the Elder Lost Halls, at the Nexus Bazaar's Elder key stalls or with `/shop elderkeys` (`/shop donorkeys` still works). They're no longer sold for fame, and still drop in their dungeons. The Doomed keys and incantations moved to the dungeon key stalls.
- Character slots and vault chests can be bought with gold too, always 500 gold a slot and 250 a chest. With fame they still start at 1,000 and 500, but the fame price now doubles after every 5 you buy with fame; buying with gold doesn't raise it.
- Items can be sold on the Marketplace for gold as well as fame: pick Fame or Gold beside the price on the Sell tab, or `/sell <slot> <price> gold`. The Market Broker keeps 10% of a sale for gold (5% for fame), and listings show which they're priced in.
- The vault garden is twice as big, with room for 120 vault chests.
- `/shop dyes` has every colour now: all 141 clothing and accessory dyes for 20 fame each (it had 17), and every patterned cloth, from stripes and rainbows to the Oryx cloths, for 20 gold each. They take turns at its stalls, so `/shop dyes <colour>` shows only the ones you're after, such as `/shop dyes dark blue` or `/shop dyes rainbow`.

### Realm Pass
- The Realm Pass: a new season every month, 30 tiers earned by playing as you already do (quests, the daily reward, dungeons, bosses, realms and fame), with no chores and no tier slower than the one before. Open it with Y, the new Pass button beside Quests, or the Wayfarer just north of the Nexus spawn; `/pass` tells your tier in the chat.
- The free track rewards everyone: fame, Potions of Max, Loot Drop Potions, an Elder key, an XP booster and the season's aura at tier 30. Gild it for 1,000 gold a season for a reward at every tier: three hand-drawn skins with their own effects (the Wizard's Frostcrown Archmage, the Warrior's Winterguard and the Archer's Aurora Ranger), 300 gold back, Elder keys, Potions of Max, clovers, a character slot, a name colour and the season's grand aura. Gilding counts for the tiers you've already reached.
- Auras are new: snow, embers or stars round your character and in your footsteps, seen by everyone. Wear them and the name colours from the pass's Looks tab.
- Behind the season's pace, Momentum makes pass XP come 50% faster until you catch up. Past tier 30, every 1,500 XP fills a Wayfarer's Cache, and anything you reached but didn't claim is paid when the season ends.
- While your pass is Gilded, the community goals' loot is rolled one Overdrive level luckier, and once more. A Gilded pass also lets you `/visit` and `/summon` into the same dungeon twice instead of once, and saves you once from a defeat in the Arena.

### Servers
- Fixed a rare crash when a player disconnected that took Europe 2 down on 18 November, and if the server ever stops unexpectedly it now comes back by itself within seconds instead of staying down until someone restarts it.

## 2.6.0 (2026-11-18)

### Game
- When you die you rise as a ghost from your grave instead of leaving at once: for up to 10 minutes you can drift through walls, follow the players still in sight, watch, chat and ping, until you press Continue for your fame summary. Everyone sees your ghost, pale and see-through; nothing can hurt it, and it can't fight, loot or trade. Options, Gameplay can turn it off.

### Classes
- The Father swings censers instead of tomes, Tin Censer at T0 up to the Censer of the Last Rite at T8: each lays a grey ward over him and his allies that takes the damage of every hit before their health does, until it breaks or its time is up. The ward shows in grey over the HP bar and as a shell of steel plates round each player, losing a plate for every blow it soaks, with smoke, a turning sigil and plates locking into place as it's raised, sparks as it's struck and a shatter when it breaks. The Censer of the Last Rite's ward bursts into shards that hit every enemy nearby when it breaks. A Father's old tome moves into his inventory.
- The Ascendant's halos raise a forcefield instead of healing: you and every ally standing in it take less damage from each hit while it lasts, 2% with the Worn Halo up to 10% with the Halo of the Archangel. The field is 1.5 tiles smaller than the old healing circle, and it looks the part: the halo falls from the sky in a column of light, a shimmering dome of hexagons opens out with a ring of hex cells turning at its heart, it flares round anyone it shields from a blow, and it shatters as it fades. Every halo has a new look, and its forcefield takes its colours: a worn iron field that stutters, rust that flakes away, bronze with verdigris, silver, gold, jade with drifting petals, God's Blessing's turning shafts of light, the Seraphim's ring of flame and the Archangel's violet dome with stars wheeling round it.

### Dungeons
- The Elder Cemetery: half the time the Ghost of Skuld opens the Haunted Cemetery's Elder version, four worlds of Elder monsters with a key of its own. The Ghost Bride dances a Last Waltz, the Grave Caretaker holds a Last Burial and Skuld sings a Requiem instead of dying at a tenth of his health. Each drops a Potion of Max (Speed, Wisdom, Vitality), and each can be raised with a Necromantic Relic for two new attack phases and an item for a class that had none: the Ascendant's Halo of the Ghost Bride (its forcefield saves an ally from a killing blow, once every 45 seconds each), the Father's Gravekeeper's Censer (three blue grave-flames that fly at nearby enemies and burst) and the Assassin's Pestilence of Skuld, the strongest poison yet, whose plague spreads to the enemies around one that dies of it.

### Nexus
- The Scrying Glass's chat no longer repeats old lines when you open it again, the player being watched now sees what the watchers say (marked Scrying Glass in their chat), and tabs over the chat switch between the watchers' chat and All, Local, Guild and Party, so you can read and talk in them while you watch.

### Website
- The wiki no longer labels classes, items and pets as coming from another server, and the Party Balloons' description now welcomes you to Do Damage.

## 2.5.12 (2026-11-16)

### Nexus
- Vault chests now cost 500 fame and character slots cost 1,000 fame; the Nexus Bazaar no longer sells their unlockers.

### Marketplace
- Every purchase is announced too, like a new listing: a Marketplace line in chat and a post in the Discord server's #marketplace channel say who bought what from whom, and for how much.

### Items
- Assassin poisons are stronger: they can be thrown twice as far (28 tiles), their cloud is 25% wider and they do 50% more damage (impact and poison).
- Health and magic potion stacks hold up to 10 instead of 6.

### Dungeons
- The Empowered Forgotten King can always be hurt: nothing he does (hiding, his crystals, his phases' shields) makes him untouchable once he has risen. His Last Court phase hits half as hard.
- Raising the Forgotten King opens up his arena: the floor spreads out from him to both sides, turning the magma and broken walls round his island into cobblestone, and his lava traps are gone, so the fight keeps all its room instead of shrinking.

## 2.5.11 (2026-11-15)

### Marketplace
- Every new listing is announced: a Marketplace line in chat tells everyone in the game who
  listed what and for how much, and the Discord server's new #marketplace channel posts the same.

### Dungeons
- Empowered bosses can no longer be held back by going invisible (the Rogue's cloak): their phases
  go on, and the checks that move each fight along (the Forgotten King punishing whoever stands
  close in his last stand, among them) still find you. Their aimed shots still lose you while
  you're cloaked. Every soul shot an Empowered boss fires (its Soul Nova and its phases' bolts,
  orbs and shards) now leaves you Quiet for a second.

## 2.5.10 (2026-11-15)

### Nexus
- The Scrying Glass follows the player it shows smoothly: the picture no longer jumps about while
  they move, so you can follow what's happening.

### Fixes
- Taking a portal from near the Scrying Glass, into a dungeon or your vault, no longer
  disconnects you (in the browser, "code 1005"), nor does chatting or searching the market
  while you change worlds.

## 2.5.9 (2026-11-14)

### Items
- New sprites drawn by players in the Sprite Editor: Archdemon's Soulfire Staff (by Joseph).

### Dungeons
- Oryx 4 is never invulnerable once he wakes, in his Inferno or an arena: where he used to shield
  himself he is armoured instead (his defense doubled), and for much less of the fight, about half
  instead of four fifths. His warning before each attack is 2.5 seconds (was 4), his shields stay
  down longer and up half as long, and he no longer stays shielded through whole parts of his
  attacks (the Minion Toss, the end of the Artifact Dance, the grenade and bullet turns). Oryx 1
  is unchanged.
- Oryx 4 has minions of his own in his Inferno, burnt red: Infernal Minions and Infernal Assassins
  in place of Oryx 1's, with nearly twice the health, more defense, shots about 40% stronger and
  a quarter faster.
- Oryx 4 fights a fight of his own now, not just a harder Oryx 1. Three new attacks take the place
  of the Bullet Dance and the Orbitals: the Hellfire Spiral (four arms of fire turning round his
  throne, then turning back, with slowing rings), the Meteor Storm (meteors rain all over the Pyre,
  the biggest on you) and the Soul Hunt (he names one of you and chases them down, leaving burning
  ground behind him). At half health he ignites: a burst of fire, he grows, and a sweep of
  hellfire turns round him for the rest of the fight.

### Game
- Right click can be bound in Options, Controls, like any key: bind it to Use ability to cast at
  the cursor with the right mouse button. Right clicks on the HUD (player cards, breaking items
  down) work as before.
- Updates and restarts are smoother: while players move over to the updated server, /visit and
  /summon still reach a friend on the other one, /swho lists everyone on both, and the
  confusing "a new server has come online" and "is no longer online" messages are gone.

### Nexus
- The Scrying Glass stands just north of the spawn: it shows a player out adventuring, live, and
  picks someone new every 45 seconds. Press Watch to open it big, with arrows through everyone
  out there, a button to stay on one player, and a chat for everyone watching. Type `/glass off`
  if you'd rather not be shown in it.

## 2.5.8 (2026-11-14)

### Items
- Superior (the staff from Oryx the Celestial Mad God) hits harder, 60-95 damage a shot (was 45-75), and each hit strips 1% of the enemy's defense for 5 seconds, stacking up to 10 times: keep hitting to keep it on. It drops 1% of the time (was 0.4%).
- The Chaotic Scripture's Chaos Beam looks the part: a column of violet light slams down out of the
  sky onto your cursor, a shockwave races out to the blast's edge, and a rift stays torn open for a
  moment, the eight arrows of chaos turning round it as it crackles.

### Dungeons
- The Marble Colossus (and its Elder version) in the Lost Halls now stays inside its boss room: it
  no longer follows players out through the doors.
- Some monsters fight as they did in the original game again (Elder versions too): the Snake Pit's
  hidden dart throwers fire bleeding darts across the room while you fight the Snakepit Guard;
  answer the wounded Thessal wrongly (or not at all) and she rages for six seconds of tridents,
  walls and coral bombs before she leaves; the Ghost of Roger follows you, and below 40% health
  charges with Skull Bolts and calls Violent Spirits; the Undead Lair's vampires bite with their
  heavy green bolt up close.
- Oryx's Castle, Oryx 1 and Oryx 2 fight as they did in the original game. The Stone Guardians
  wake together, join in formations round their room, and the last one standing heals and throws
  its sword (knock the sword to half to send it back). Oryx 1 picks from nine attacks at random,
  never one of his last three, with a short pause and his shield dropping between them, and makes
  a last stand with his Assassins below 6%. Oryx 2 throws each of his stars at its own reach; his
  Henchmen's minions come back after they die (the Bile's puddles sicken and slow you), and at 30%
  he sends the Henchmen away and floods the cellar with silencing and weakening spinners. The
  castle's living floors, suits of armour and insect swarms fight as they did too.
- Oryx 4 in his Inferno now fights Oryx 1's new fight, burning: the same nine attacks with less
  warning between them, hellfire bolts throughout, his Infernal Officer and Brimstone Major back
  with every wave of minions, red Infernal Elements in his Artifact Dance, and his last stand from
  10% health with his Assassins and his court. In an arena he fights as before.

### Realm
- Realm monsters fixed to fight as they did in the original game: the Weretiger fires three claws,
  the enraged Desert Werewolf a stronger, faster fireball, the Werelion's ring its heavier black
  missiles, a hurt Drake Baby shoots back while it calls its mother, the Giant Crab aims where you
  are going, and the Warrior Wasp leads its shots ahead of you only now and then, not every time.

## 2.5.7 (2026-11-13)

### Events
- Necromantic Harvest, until the end of 30 November (UTC): every Elder boss drops a Necromantic
  Relic twice as often (10% instead of 5%). `/boosts` shows it while it runs.

### Chat
- Chat channels: buttons above the chat box pick where your lines go (All, Local, Guild, Party), and `/all`, `/local`, `/guild` or `/party` in front of a line sends just that line there. `/all` reaches players on every world; `/local` is the world you are in, as plain chat always was.

### Items
- The Coral Medallion drop rate went from 1% to 0.75%

### Dungeons
- Empowered Malus (raised in the Elder Cultist Hideout) hits softer and fires less: his shots
  are 15% harder than the Elder Malus' instead of 30% (25% instead of 45% enraged) and his own
  attacks come a tenth faster instead of a quarter. His ritual souls have less health, so a small
  group can break the chant, and his ritual fires fewer bolts. Every Empowered boss is fairer:
  no telegraphed mark can kill a full-health player in one hit, the Last Breath's rings of marks
  have gaps to slip through, and the Soul Nova waits until a phase attack is over.

## 2.5.6 (2026-11-13)

### Community goals
- The bonus goals that follow a goal finished early are easier to complete: a quick finish now
  makes the next one at most twice its usual size, and a run of them tops out at two and a half
  times rather than four. The bonus goals running now shrink to match, and a goal finished early
  comes back at most twice as hard.

### Fixes
- The screen shake from an earthquake (Empowered bosses, the Lost Halls) settles after a couple
  of seconds instead of shaking until you leave.

## 2.5.5 (2026-11-13)

### Items
- New sprites drawn by players in the Sprite Editor: Crown (by Godes), Elder Shatters Key (by Godes), Cabernet (by Godes).

### Game
- `/shop keys` sells every dungeon's key at the Bazaar's prices: the regular keys, the Doomed
  Realms keys and all the Elder keys, the Elder Ivory Wyvern (400 fame), Elder Shatters (600) and
  Elder Lost Halls (750) keys for the first time, and the Inferno and Elysium incantations. There
  are more keys than stalls, so the stalls take turns every few minutes.
- Options, Visuals is tidier, in three parts (World, Other players, Chat), and other players'
  shots have a slider instead of a switch: fade them from 100% down to Hidden. It takes their
  spells, their pets' shots and their Necromantic items' powers with it (the black holes,
  pentagrams, auras and the rest), while yours stay as they are. Their damage numbers moved there
  from Gameplay.

### Realm
- Three new realm events, in both realms, each coming at random with the others: the **Gilded
  Thief**, who runs from you, blinks away leaving decoys and drops coffers of loot as you hit it
  (some of them bite), and escapes with the rest if you don't catch it in three minutes; the
  **Starborn Colossus**, a fallen star that wakes in a rain of meteors, hides behind orbiting moons
  and goes supernova; and the **Blight Mother**, who spreads spore pods that heal her and burst
  into sporelings unless you weed them. Each drops rare weapons that dropped nowhere before. In
  Realm 2 each brings a land of its own (the Thieves' Bazaar, the Starfall Crater and the
  Blightwood) with new monsters and quests, and a Realm 2 now needs eleven of its fourteen lands
  to close, so each one shows a different mix.

### Dungeons
- Empowered bosses fight in phases now: as their health falls they enter new ones, named over
  them, with a Soul Harvest that marks every player (80%), the Soul Storm (60%), a Death Spiral
  (30%) and a Last Breath (10%) where they shield themselves and unleash everything at once. The
  bosses of the Elder Shatters, Lost Halls, Cultist Hideout, Void, Tomb, Draconis lair, the Ivory
  Wyvern and Thessal each have two phases of their own on top, such as the Sentinel's collapsing
  bridge, Malus' blood moon ritual (kill his cultist souls before the chant ends), the Void
  Entity's event horizon, Pyyr's meteor shower and Thessal's riptides. The wiki lists them all.
- Five unfinished dungeons are finished. **Magic Woods:** come near the big fountain and three
  waves of fairies pour out of the small ones before the Fountain Spirit rises. **Candyland:** its
  five bosses taunt you and drop their loot (they dropped nothing before), and once all five have
  fallen the Cupcake wakes. **Fungal Cavern:** break 20 Cavern Crystals to power the dwarves'
  drill, hold off their war bands while it bores through the wall, then fight the Crystal Worm
  Mother, a worm of crystal you hit through its weak points, in seven phases with her Father and
  Children, while Crystallised Water floods her chamber from the edges. **The Nest:** the Killer
  Bee Nest now opens it beside the Hive, and The Nest Key opens it anywhere: honeycomb rooms in
  wax walls with pools and rivers of Killer Honey edged with broken tiles, five rooms to the
  Killer Bee Queen in her dark chamber over a lake of honey; and
  behind breakable blocks at the end of one dead end hides the Beekeeper's laboratory, where he
  fights in four phases with his flames, his Killer Bees and his Experimental Soldier Bees.
  **Cnidarian Reef:** the Royal Cnidarian fights in six phases, shielded while its Gold Cnidarians
  circle the reef.
- A new dungeon, the **Crystal Cavern**: the Crystal Worm Mother now leaves its portal. Break 20
  crystals among its bats, slimes and Crystallised beasts to drill through to the Crystal Entity,
  who fights in six phases on a platform in the water, sending its guardians (the Lizard or the
  Cyclops, the Scorpion or the Fish, then the Monstrosity) and its Pulse Locks.
- The Fungal Cavern, the Crystal Cavern, The Nest and Candyland are laid out anew every time you
  go in: the same rooms, joined in a different order and number each visit.
- Underwater dungeons (the Ocean Trench, its Elder version and the Cnidarian Reef) now use your
  breath: a blue bar under your health empties while you swim and refills at an Ocean Vent, and when
  it runs out you start to drown. Also fixed: the Magic Woods' Radph healed nobody, and the
  Deadwater Docks' breakable walls were missing.
- Bosses drop their loot themselves where they fall: no more loot balloons or chests to break
  after the Lair of Draconis' dragons, the Ivory Wyvern, the Shatters' three bosses, the Puppet
  Master, Esben, Shaitan, Lord Ruthven (his Coffin is gone) and the Ice Tomb's three (each drops a
  third of the old chest's chances). The Elder Lair of Draconis' dragons now drop the Necromantic
  Relic, which they never did, and raised Empowered dragons and Wyverns drop their full loot.

## 2.5.4 (2026-11-12)

### Game
- The menus (sign-in, character select and the other screens outside the game) draw at most 30
  frames a second, so the game uses less of your computer while you're not playing.

### Items
- New sprites drawn by players in the Sprite Editor: two new looks for the Coral Medallion (by Trenchant).
- Every Necromantic item's power now shows when it works, in a look of its own: the cutlass's
  cannonball bursting in fire and spray, venom splashing, souls flying to the Phylactery, a
  burning brand under cursed enemies, whirlpools, lightning from the sky, the Crown of Geb's
  cracks, the Skull's pentagram drawn in fire, the Bow's black hole and more. The weapons, the
  Quiver, the Bulwark of Bes and the Twilight Cataclysm fire shots of their own, each leaving a
  trail of its colour, and every other shot with a trail now shows it too.

### Fixes
- Fewer lag spikes while anyone explores The Shatters, Oryx's Castle or the Mad Lab: the server
  no longer makes a map's worth of memory to clean up with every step taken there.
- Realm 2 no longer freezes for good for everyone in it: monsters coming back to a patch of the
  starting lands that was all in someone's sight could stop the realm.
- The Void's portal (opened with a Vial of Pure Darkness where the Marble Colossus fell, in the
  Lost Halls and the Elder Lost Halls) no longer sits under the Colossus's Realm Portal, so you
  can enter it.

## 2.5.3 (2026-11-12)

### Game
- Out of combat speed: +20 Speed while you haven't hit an enemy or been hit by one for 10 seconds.
- `/realm` takes you into Realm 2, and the whole game sees in the chat when a realm event is killed
  (and in which realm) and when a realm closes.

### Sprite Editor
- A new Sprite Editor on the main menu: draw a new look for any item, or the art for a new one, at
  8×8 or 16×16, and send it in. My sprites shows what became of each. Sprites the admins approve
  come with the next update, and the item's tooltip credits whoever drew it.

### Items
- each single-stat Potion of Max now have their own sprites.

## 2.5.2 (2026-11-12)

### The Elder Shatters
- A new Elder dungeon: the Shatters by brazier light, every monster in its Elder version. The
  Forgotten King leaves its portal half the time, and its three bosses drop the Elder Shatters
  Key. Each boss has a phase the regular Shatters doesn't: the Bridge Sentinel's Judgement, the
  Twilight Archmage's Eclipse, and the Forgotten King's last stand, where he no longer dies at a
  tenth of his health.
- Its bosses drop a Potion of Max (Defense, Mana, Life) and three new rings with powers of their
  own: Bracer of the Elder Guardian, The Eclipsed Gemstone and The Remembered Crown.
- In the Shatters and the Elder Shatters the quest arrow now leads to each boss in turn, with its
  health at the top of the screen, and the way out opens where the Forgotten King falls. The Elder
  Shatters and the Tomb of the Ancients, in both its regular and Elder versions, count towards the
  Raid Night community goal.
- All three can be raised with a Necromantic Relic. Empowered, they drop a trap that throws a
  Blobomb, a spell that alternates fire and ice, and a cloak that makes your shots hit harder.

### The Elder Lost Halls
- A new Elder dungeon, with two more beyond it: the Elder Lost Halls, the Elder Cultist Hideout
  its Colossus room sometimes opens, and the Elder Void, opened with a Vial of Pure Darkness where
  the Elder Colossus fell. The Marble Colossus, Malus and the Void Entity leave its portal half
  the time, and their Elder versions drop the Elder Lost Halls Key.
- Each Elder boss has a phase of its own: the Marble Colossus' Reckoning, Malus' Pentagram and
  the Void Entity's Singularity. They drop a Potion of Max (Defense, Attack, Life), better gear
  and three new rings: Lodestone of the Halls, Ring of the Blood Pact and The Hollow Sourcestone.
- All three can be raised with a Necromantic Relic. Empowered, they drop a seal that raises marble
  pillars, a skull that draws a pentagram and a bow whose hits open a singularity.

### Dungeons
- Candyland rooms now spawn six creatures at a time; clear them and leave to bring out a boss.
  The next wave waits until that boss is defeated.
- Empowered bosses raised with a Necromantic Relic no longer gain far more health with every
  player who joins (five players on the Ivory Wyvern faced over 20 million; now 420,000). The
  bigger the boss, the less its Empowered form adds: 2.5 times the health for the small ones, 1.5
  times at 200,000, and big, heavily armoured bosses gain less defense. The Elder Thessal gains
  less health for each extra player (15% of hers instead of 20%).
- In every dungeon the quest arrow and the boss's health at the top of the screen now lead to its
  boss however far away it is; the Lost Halls' bosses, Davy Jones and others often went missing.
  In the Cultist Hideout they follow Malus himself, and beating him counts as clearing it.

### Items
- The Potion of Maxy now has its new sprite.

### Pets
- Each pet size looks clearly bigger than the one below it: Tiny pets are half your height, Large
  ones nearly half again as tall as you. A pet raised at the Pen Keeper grows to its new size, and
  its stone's tooltip shows the raised pet's size, damage and healing.

### Game
- `/wiki` sends you a link to the Do Damage wiki.
- Swapping an item's looks at the Divine Forge (a Doom Bow into Sun's Judgement, the Staff of
  Extreme Prejudice into the Staff of Iceblast and back) no longer counts for quests, the Master
  Smith achievement or the forge community goal.
- The wiki's Necromantic Relic page has a gallery of every Necromantic item: its icon, power and
  base, and the Empowered boss and dungeon it drops from, with buttons to show one kind of gear.

## 2.5.1 (2026-11-11)

### Oryx 4 and Oryx 5
- Oryx's Inferno has a gate before the Pyre that opens only once his whole Infernal Court is dead:
  no more running past them to Oryx 4. Infernal shards drop twice as often.
- The Oryx 4 and Oryx 5 event (their 20% softer hits) is over.

### Items
- The Infernal Brimstone Poison no longer puts enemies in stasis: it strips their defense as the orbs
  do, half as much as a tier 8 orb. The Orb of the Drowned Tide lowers defense like the other orbs
  instead of breaking armour.
- The Spider Den's Sword Shield: half the damage, 7 Defense (was 17) and a 3.5 second cooldown, half
  a second shorter than its stun.
- Corrupted gear's edge is black.
- The ninja stars work again: hold the ability key for their effect (Midnight Star's Speedy), let
  go to throw the star. The Soul Mask no longer makes you invisible, and the Tome of Purification
  no longer takes Speedy away.

### Pets
- Ambrosia raises a Medium pet to Large at the Pen Keeper (it was 25 Shards of the Mad God); he
  trades 25 of the shards he keeps for an Ambrosia. In the Warcaller's Oryx rolls the Lil' Oryxes
  are as rare as they are strong: Lil' Oryx the most common, Lil' Ascended Oryx the rarest.

### Loot
- The Tomb of the Ancients' three bosses each drop a Potion of Mana, the Elder Tomb's more.
- A white bag rings with a bright chime and lights up the edges of the screen for a moment.
- The pD Armor no longer drops in the Nightmare Colony: it's a staff item.

### Hall of Champions
- A new board, **Account Fame**: all your living characters' fame together, for up to +3% loot.

### Realm
- The Garnet and Jade Statues count as done only once both have fallen, whichever goes first.

### Game
- Arriving by /visit, /summon or a /help call makes you invulnerable for 3 seconds, so nothing
  kills you as you land. A teleport that's refused (to an invisible player, say) no longer starts
  its cooldown.
- Imprinting gear keeps its corruption. The Cosmic Anvil works wherever it stands.
- Drinking from loot bags drinks Potions of Oryx too, and never touches your vault's gift chest.
- Options: other players' damage numbers are hidden unless you turn them on (Gameplay), so you can
  see your own; "Other players' shots" hides their spells too; Speech balloons is a list where you
  pick whose show (players, guild, party, whispers, monsters, townsfolk).
- Viewing a Legend or a gravestone goes straight to its summary, without its death spin.
- The quest arrow no longer leaves a stray picture (a building, a wall) at the edge of the screen
  after you change worlds.
- Searches in the vault, the Divine Forge and the Marketplace empty when you change worlds, and the
  character list's when you come back from playing.
- Forging tiered gear under tier 10 no longer counts for quests, the Master Smith or the forge's
  community goal.

## 2.5.0 (2026-11-11)

### Discord
- Link your account to your Discord: the main menu's Link Discord gives a code for `/link` in the
  Do Damage Discord. The first link puts a Potion of Maxy in your vault's gift chest, you become
  Verified there under your game name, and `/resetpassword` gets you back in if you lose your
  password. Linking is never required.

### The Black Between
- A new endgame dungeon, harder than Oryx 5: the Mysterious One, the voice of Realm 2, and his
  children Vesper, the Dusk Star, and Aurel, the Dawn Blade, on a platform floating in the void.
  When Oryx the Ascended God falls, his Rift opens a quarter of the time, and every time during
  The Voice in the Void (10 November to 1 December). It has music of its own. Every shot there
  goes on through whoever it hits, so nobody can take the hits for the group: everyone has to
  dodge. Once the fight starts the bridge falls away into the void, all but the landing where you
  arrive: whoever comes late waits there safely but can't cross until it's over.
- The Mysterious One drops life and mana potions, every Max potion, six new abilities (one for the
  Archer, Huntress, Warrior, Trickster, Rogue and Assassin, each with its own power) and Unstable
  Essence: at least two for everyone who finishes the fight, and sometimes a third.
- Corruption: the Cosmic Anvil he leaves behind spends an Unstable Essence to change a piece of
  Enthroned gear, for better or worse. What it does is for you to find out; corrupted gear has a
  purple edge.

### Oryx 3 and Oryx 5
- The gates that shut behind you in Oryx's Sanctuary and Oryx's Elysium now show as they close:
  before, they blocked the way without being seen.

### Dungeons
- Candyland rooms spawn waves of ten creatures. Clear the wave and leave the room for the next
  boss; defeated bosses no longer leave a realm portal behind.

### Game
- A boss made tougher for a bigger group gets weaker again when players leave the dungeon, keeping
  how far down you've already taken it: whoever stays never faces health scaled for players
  long gone. This goes for the Oryx chain's bosses and the Black Between's.
- Imprinted gear's border is thinner: its colour sits at the slot's edge with a fine gold line
  inside, leaving more room for the item.
- Darkness now darkens your view, leaving only a little light round you, as it should: before, it
  only showed its icon.

### Vault
- The Collection groups the 19 unique items from Empowered Elder bosses under
  “Drops from Necromantic Boss”.

## 2.4.10 (2026-11-10)

### Elder dungeons
- Necromantic Relics drop more often: a 5% chance for each player who dealt at least 2% of an
  Elder boss's damage, up from 3%. Each Elder dungeon also drops its own key at the regular
  dungeon's chance; where no regular key chance is configured, the Elder key drops at 1%.

### Items
- New art for the Enthroned gear: the Sword, Dagger, Bow, Wand, Katana, Dual Blades and Staff, the
  Hide, Plate and Robe, and the Boots. Those weapons also fire a shot of their own, taking turns
  with Oryx's violet Rift as before.
- New art for the Monk's fists, every tier from the Cloth Hand Wraps to the Fists of the Ascended;
  the Enthroned Fists take the new look too, with their purple sparkles.

### Game
- Use Up and Down in chat to revisit messages and commands you've sent, then return to your draft.
- Ask everyone online for help with `/help` once a minute, or limit the call to your party with
  `/phelp` or your guild with `/ghelp`; the chat message names the dungeon that needs help, and
  its link lets you ask to join.
- Timed portals and loot bags flash during their last five seconds; status effects, including
  temporary stat boosts, flash during their last two seconds.

## 2.4.9 (2026-11-09)

### Community goals
- The goals are sized for how much the realm really plays: they had been finishing within a day or
  two, and now take the whole week (Oryx 250 times, 45,000 gods, 1,200 dungeons and so on), with a
  bigger share needed to claim the rewards. Ten new goals can come up, 25 in all: Stronger Together
  (dungeons cleared in a party), Spoils of the Realm (white bag items), Many Hands (quests claimed),
  Roll Call (daily rewards collected), Raid Night (the Lost Halls, the Shatters, the dragons' lairs
  and the other great raids), four themed dungeon goals (Under the Waves, Lay Them to Rest, Into
  the Wilds and Strange Places, each with its own keys and Lil' pet) and Sharp and Swift (Attack,
  Dexterity and Speed potions).

### Combat
- Shots that monsters fire exactly on top of each other look like one shot, and now hurt like one:
  no more dying to what looked like a single hit (Mini Yetis in the Ice Cave, the Rock Dragon's
  bats and body segments). A stack deals its strongest shot's damage, once.

## 2.4.8 (2026-11-09)

### Community goals
- The Warcaller rolls your loot on a reel, as the death spin does: each loot roll a claim gives
  scrolls past the goal's loot and stops on what you won, one after another, with what you've won
  lined up below. Skip all lands them at once. The chat and the window only say what you got once
  the last roll has landed.

### Items
- The Dagger of Divine Wrath and the Wand of Absolution show their own new sprites and shots (they
  had each other's).

### Death
- Health and magic potions no longer come back to you when a character dies.

### Classes
- A Priest's tome no longer gives Speedy but Swift, with half Speedy's speed boost, for as long,
  to the Priest and the players around them.

## 2.4.7 (2026-11-08)

### Items
- New art for the dual blades (every tier, each with a shot of its own), the T15 Sword,
  Dagger, Bow, Wand, Staff, Katana and Dual Blades and their shots, the T16 armors and the Enthroned Rings of Wrath and Grace.

### Classes
- Party buffs reach much further: Warrior helms, Bard lutes and Blademaster jackets go from 4 tiles
  to between 6 (T0) and 8 (T8), Paladin seals and Priest tomes to between 5 and 7 before wisdom,
  and the low-tier Monk fountains and Ascendant halos to at least 6. The Snake Charmer Pungi now
  shares its Speedy and dexterity with the party, as the other lutes do, and Inspired's faster
  shots now count fully on the server.

## 2.4.6 (2026-11-08)

### Elder dungeons
- Elder bosses can rise again. Each one leaves its remains when it falls, circled by its souls,
  who call out by name anyone nearby carrying a Necromantic Relic (a rare Ethereal drop of the
  Elder bosses). Use the relic beside the remains and the boss returns Empowered: bigger, tougher
  and faster, with soul novas, Wailing Souls and soul storms of its own, and much better loot,
  including 19 new untiered items, one per Empowered boss, each with a power of its own (a
  cannonball every sixth hit, bursting venom, stored souls, a shell that eats a shot, a ring that
  saves you once a minute, group buffs and more). The wiki has a page on it under Dungeons:
  how raising works, and each boss's health, item and drops.

### Pets
- Every pet drops half as often as before, from every monster, dungeon and event. The wiki
  shows the new chances.

### Browser
- Playing in the browser at play.dodmg.com picks up the settings and saved sign-in you had at
  dodmg.com/play before the move, so there's nothing to set again.
- The browser game loads faster and downloads less: a fifth less on a first visit, and after an
  update only the parts that changed (not the whole game again); sounds and music are kept
  instead of downloaded on every visit, and returning visits start much sooner.

### Game
- Sound stays steady in big fights: hits on many monsters at once no longer pile up into a
  distorted wall of sound that swings between too loud and too quiet.

## 2.4.4 (2026-11-07)

### Game
- Dying is a moment of its own now: the world freezes and greys as you fall in a burst of red, a
  big "You died" names what killed you, and it fades into the death screen (click or press a key
  to skip). The fame summary is ready at once instead of after "Counting your fame…", fits its
  panel, and lists your bonuses one by one as the total counts up.

### Servers
- The game moved to a faster machine, Europe 2, at play.dodmg.com: steadier ping, no more lag
  spikes from the old host. Same accounts, characters and vaults; the client switches by itself,
  and browser play is now at play.dodmg.com (sign in there once). The old server stays as Testing,
  for admins.

## 2.4.3 (2026-11-07)

### Pets
- Pets from realm and godland monsters drop a quarter as often as before. Realm events and
  dungeons drop theirs as before.

### Imprints
- Wisp Caller's wisps come back 3 seconds after they go (was 8): each can circle you 5 seconds in
  every 8.

### Website
- The website and wiki are easier to find on Google and other search engines, and links to them
  show a preview picture when shared. The website's screenshots show the island Nexus and today's
  character screen.
- The home page is freshened up: the game in numbers under the Play buttons, its features as they
  are today (pets, imprints and the Collection, the Divine Forge, community goals, languages), the
  newest patch notes folded to a "Show all", more keys and more questions answered.

## 2.4.2 (2026-11-07)

### Nexus
- The shared vault chests are back in the Nexus, with everything that was left in them: wade
  north across the spawn's pond to the vault yard in front of the storehouse.

### Community goals
- Strength in Numbers now also counts the stat potions you drink from your potion storage, not
  only the ones drunk from your inventory.

### Dungeons
- The Sprite World (and its Elder version) is laid out anew for every run, from its islands:
  small, medium or large. When Limon dies, a still platform appears where he fell, so his loot
  and portals are never out of reach over the void or on the moving floor.
- Elder dungeons: you can teleport to other players in every one of them now. Every Elder boss
  can drop its dungeon's Potion of Max, at 5%: Max Attack from the Elder Pirate Cave, Max
  Defense from the Elder Spider Den, Max Speed from the Elder Beach Zone, Max Dexterity from the
  Elder Jungle and Max Wisdom from Elder Davy Jones are new. The Elder Snake Pit, Undead Lair and
  Sprite World bosses gave theirs nearly every kill; they're 5% now too.
- New: the Elder Ivory Wyvern. The Elder Lair of Draconis's altar now opens it, the Ivory Wyvern
  leads to it half the time, and an Elder Ivory Wyvern Key (from the Elder Lair's dragons and the
  Elder community goal) opens it too. Twice the health, harder hits and faster attacks; it can drop
  a Potion of Max Life or Mana, the Elder dragons' armours and bow, and better gear.

### Oryx
- A Rogue's or Trickster's teleport (or a Samurai's dash) in the Oryx dungeons can no longer jump
  a gate that's still shut, so Oryx 3 and Oryx 5 can't be woken early or joined once their gates
  close: there, you can only teleport where you could walk.

### Options
- A new Gameplay tab, with "Drink stat potions from loot bags": while it's on, the stat potions
  in a bag you stand on are drunk by themselves (a maxed stat's go to your potion storage).
  Potions of Max and of Oryx are left for you to keep. Off unless you turn it on.

## 2.4.1 (2026-11-06)

### Classes
- A Priest's tome now gives all its buffs to the players around them, not only its heal: Armored,
  Speedy, Invisible and stat boosts reach everyone within the tome's heal range, as the tome's
  tooltip now shows. Drawbacks, such as the Tome of Forbidden Knowledge's Curse, stay on the
  Priest.

### Characters
- The character list has a search: type a class (or skin) name to show only those characters,
  and Enter plays the first one. Show all of them, only those with all 8 stats maxed or those
  without, and sort them by recently played (now the first order), fame, stats maxed, class or
  newest. Each character shows how many of its 8 stats are maxed, in gold at 8/8.

### Controls and chat
- Mouse buttons 4 and 5 can be bound to any action in Options, Controls, as keys can.
- Options, Visuals has a Chat background slider, to make the dark box behind the chat lighter or
  take it away.
- A trade always closes when you change worlds, even when both of you take the same portal.

### Oryx
- Oryx 3, 4 and 5 can no longer be stunned, paralysed, petrified, put in stasis, dazed or slowed.
  Curse and Armor Broken still work on them.

### Lost Halls
- When the Marble Colossus dies, its rocks, pillars and marble cores go with it, rather than
  staying behind and filling the room with spirals.

### Items and imprints
- Imprints show as a border round the item instead of small squares: one imprint's colour goes all
  the way round, two share it half and half, three take the top halves and the bottom, four a
  corner each, every one edged in gold. The Enchanter shows each imprint's price as a number and
  the shard it's paid in, inside its row.
- The Enthroned Boots give +50 Speed (was +18) and are forged from any ring and two Ascended
  Accessory Shards (was a tier 8 ring and one shard).

### Pets
- No pet weakens enemies any more (the Kythal pets, the Nightmare, the Abyssal Krakenling and the
  Kitsune Spirit). The Nightmare makes you Armored for 2 seconds every 5 instead.

### Nexus and vault
- The XP ducks on the Nexus pond drop Health and Magic Potions now and then.
- The Daily Quest Portal is gone from the vault (the quest log, J, has the quests).

## 2.4.0 (2026-11-05)

### Pings
- Click the middle mouse button to ping: your party and guild in the world, and the players near
  you, see a marker with a ring, a pin and a sound, at the screen's edge when it's out of view and
  on the minimap. It pings what's under the mouse (Danger on an enemy, which it follows, Loot on a
  bag, Go here on a portal or the minimap, Help on yourself, Look here anywhere else); hold the
  button for the ping wheel to pick one. Options choose whose pings you see and whether they make a
  sound.

### Crosshair
- The crosshair comes in nine styles (Classic, Cross, Dot, Circle, Circle and dot, Plus,
  Diagonal, Chevron, and your own), eight strong colours edged in solid black so they stand out
  on any ground, and sizes from 50% to 200%, on the new
  Crosshair tab in Options. Draw your own there on a 15 by 15 grid in as many of ten
  colours as you like: pick a colour under the grid, then click or drag to fill squares.
  Share one with a code: Copy code puts it on the clipboard (`DD0064` is the usual crosshair),
  and Paste code there takes a friend's.

### Arena
- Pets drop half as often in the Arena and the Admin Arena as they did there.

### Abilities
- Summoner: summons fire three times as fast (the Bunny, Snake, Wasp, Wolf, Wisp, Dragon and
  Oryx every second, was every 3 seconds; the Drake every 1.2 seconds, was 3.6).

### Nexus
- The Nexus's paths and bridges are half as quick again to walk, and the minimap shows its places
  before you've been there, each with its picture (the Divine Forge's fire, the Warcaller, the
  portals...), ringed gold for those you talk to and violet for portals: hover one for its name.
- A pet pen east of the Herald and the Warcaller, down a path curving off the main path, where
  pets of every kind come and go. Its Pen
  Keeper takes your pet back, puts in another from its stone, and raises a Small pet to Medium for a
  Superburger, or a Medium one to Large for 25 Shards of the Mad God: it keeps its look and its
  shots, and hits and heals as the bigger size (its stone says so, as "Grey Wolf (Large)"). He
  keeps the shards you give him, or use anywhere, for your whole account.
- On the Sky Bar and the other upper floors, teleporting to a player brings you onto their floor
  instead of under it, and your pet, summons, traps, allies and the bags you drop stay on your floor
  too.

### Vault
- The Collection, a golden trophy by the vault's spawn: every piece of gear there is, in colour once
  your account has had it, all of it by kind or the untiered gear by the dungeon it drops in.
- The side bar's Inventory and Backpack tabs work while the vault window is open (Ctrl+B too), so
  your backpack's items go in and out of the vault.

### Items
- Mystery Keys open a random dungeon: Bronze an easy one, Silver a middling one, Gold one of the
  hardest or, now and then, Oryx's Castle. Mystery Pet Stones give a random pet: Bronze a Tiny or
  Small one, Silver a Medium one, Gold a Large one.
- The Trap of the Vile Spirit raises three ghost ships for 4 seconds that fire slowing bolts at
  nearby enemies (6 second cooldown). The Cave Dweller Trap's Crystal Sentry and Lightning in a
  Bottle's bolt now attack, and go, as their tooltips say.
- The Blademaster's jackets have no cooldown of their own, and pets heal you from any distance.
- The Warcaller's rewards give Lucky Clovers and Golden Lucky Clovers instead of XP Boosters.
- Bows and daggers do 10% more damage, every tier and every untiered one. The Reforged Doom Bow
  hits for 400-500 a shot.
- The Elysian Staff fires a third, light blue bolt straight between its two weaving ones, for the
  same damage, fires 45% faster, and all its shots ignore defense.
- Halos have a 4 second cooldown.
- The Potion of Max Level takes your character to level 20, as it says (it did nothing).

### Enthroned gear and imprints
- Anyone can imprint their Enthroned gear at the Enchanter now. Imprints cost 1 shard for Offensive
  and Defensive, 3 for Misc. A fourth colour, Apotheosis, is open: one for weapons (more of the
  Attack and Dexterity your gear gives), one for armour (Defense and Vitality) and one for rings
  (more of a stat you pick, less of two others), for 5 shards each.
- Rings have imprints of their own: half again of the ring's own attack stats or defense stats, a
  wellspring of 300 magic when you run low, abilities that now and then cost no magic, a blessing
  with each ability, and Guardian Angel, which sends you to the Nexus instead of dying, at the cost
  of the ring (20 shards). Vigor and Bulwark no longer go on rings.
- Imprints rebalanced: Blood Pact is gone; Close Quarters +10% damage and -25% range; Vigor +25
  health; Bulwark +5 defense; Wounds burst for 6,000; Wisp Caller 2% a shot, back after 8 seconds;
  Gathered Shot 95% rate of fire; Battle Mage range 5, its bolts at 60% of the rate of fire and +20
  defense; Spearform 30% less damage; Sunder range 4 and 10% faster.
- Every Enthroned weapon fires the same two shots of Oryx's, his gold Radiance with the weapon's
  own numbers and effects (an Enthroned Katana still pierces), then his violet Rift, which pierces
  and ignores defense. Shots that bend, like a staff's, point the way they're flying.
- The Enthroned Spear is the Enthroned Staff, forged from a tier 15 staff like the other weapons.
  The Enthroned Ring of Grace comes from both of Oryx's Ascended gems and three Ascended Accessory
  Shards, and gives +200 health and magic and +10 to every other stat. The forge no longer makes the
  Enthroned Helm (for now) or the Enthroned Ring of Wrath. Every Enthroned item gives a 10% fame
  bonus.

### Stats
- A stat the Infernal potions have taken as far as they go shows in deep red, and the cards of the
  players near you (bottom right) now show which of their stats are maxed, past their maximum or
  at the Infernal potions' end.

### Oryx 5
- A smaller party faces a smaller Host: one of them for a player alone, two for two or three
  players, all four from four players on.
- His Last Judgement's lava starts a tile further in, his volleys turn a little each time so no gap
  between them stays safe, and once you've survived it the temple's floor comes back. The lava only
  ever floods his own temple. Everyone in it is silenced until he concedes.

### Realms and dungeons
- Realm 2 always puts you on its shore; its waystones are a teleport away in the events list.
- Walls broken by any attack (shots, traps, area attacks, allies) and gates that open leave floor
  behind them instead of a black hole, and the Shatters' gates after its first boss open for
  everyone.
- Honey and other ground you sink into never slow you below the pace of a 20 Speed character.

## 2.3.9 (2026-11-05)

### Nexus
- The Nexus is now a cluster of floating islands in a sunset sky, with clouds drifting by and the
  odd shooting star, joined by bridges and at two heights. The spawn sits in a koi pond you wade
  across, and heals you as you arrive; the market island lies west over an arched bridge like the
  old Nexus's (the shops, the Marketplace, the guild's teahouse, the quest house and the Divine
  Forge's smithy); the realm portals are in the shrine on the island below, down the walled stone
  bridge south; and east, over another arched bridge, is the Arena island, whose tower you climb
  by its spiral stair to the Hall of Champions (its champions seen from all round the tower), a
  lookout and the Sky Bar, where Barman Kenji throws a drink at his guests every 20 seconds. The
  Warcaller and the Herald stand on the Arena island's court. Everything works as before, but the
  Nexus's shared vault chests are gone.

### Abilities
- Poisons, traps and other thrown items now show the item itself arcing through the air, as the
  old client did.

### Pets
- Pets now come in four sizes, Tiny, Small, Medium and Large, each hitting about twice as hard as
  the one below: Tiny pets do about 50 damage a second, Small 125, Medium 250 and Large 500 (the
  Tomb's Bes, Nut and Geb 600). No pet got weaker: Medium and Large pets hit harder than before, and
  the rarer critters (wolves, lions, the Karate Penguins, the Leprechaun and others) are now Small,
  over twice as strong, and heal a little more.
- Every pet drops now, the critters too: the cats from the were-cats, the foxes from the wargs, the
  penguins in the Ice Cave, the Karate Penguins from Kage Kami, the Bee from the Queen Bee and so
  on. Only the Tiny pets are sold, at the Nexus Bazaar and in `/shop pets`. Pets dropped in the
  realm, by its monsters, gods, heroes and events (Realm 2's too), drop half as often as before;
  dungeons' pets drop as they did.
- 18 new pets, each shooting what the monster it looks like shoots: Large ones from the Puppet
  Master, Davy Jones, the Crystal Prisoner, the Forgotten King, Esben, the Murderous Megamoth,
  and Realm 2's Abyssal Kraken and Wyrm Matriarch; Medium ones from Medusa, the Ent God, the Flying
  Brain, the Ghost Ship, the Werewolf, and Realm 2's Kitsune Spirit, Jade Golem, Ember Wyrm, Oni
  Warlord and Lantern Wisp. Each drops from that monster, and the death spin can give them too.
- Pets that fired a pair of shots either side of their target now hit with both. Pets that shared a
  name have their own now (the four Karate Penguins, Robobuddy, the Skeletal Guardian, the Lunar
  and Twilight Phoenixes), and the tooltip shows a pet's size in your language.

### Community goals
- A goal the realm takes through its last Overdrive level before the week is out now finishes
  early: its rewards wait as an ended goal's do (the top 3 claim their prize at once), and a bonus
  goal of another kind takes its place until the Monday reset. The faster a goal is finished, the
  bigger the next one and the harder that goal comes back, so quick finishes in a row get harder
  each time. The weekly reset comes as always.
- `/warcaller` takes you to the Warcaller from anywhere, to check the goals and claim your
  rewards.

### Customize
- A new Customize window, in the Escape menu, holds your chat name colour and your glow, the
  coloured outline around your character. Pick your name colour from your achievement ranks or
  the Hall of Champions' Achievements board, and your glow from the Hall of Champions' Stars
  board, the Legends' red, your own `/glow` or none at all. A source you lose (a place in the top
  10) falls back to the usual order and comes back with it. The name colours are no longer on the
  quest log's Achievements tab.

### Wiki
- Pets have a section of their own, no longer under Characters. The Pets page lists only the pets
  you can get, each with where it drops, and no longer the pet yard's, which isn't open here.

## 2.3.8 (2026-11-04)

### Languages
- The game now speaks 11 languages: English, German, Spanish, French, Italian, Dutch, Polish,
  Brazilian Portuguese, Russian, Turkish and Ukrainian. Pick yours in Options, Language: every
  menu, window, tooltip and message switches at once, written the way players of that language
  say it, numbers and times included. The first time, the game starts in your computer's or
  browser's language. Item and monster names, and what the server writes (chat, quests' and
  goals' descriptions), stay in English.

### Community goals
- Every week the whole server gets 3 goals to reach together, such as defeating Oryx 15 times,
  clearing 40 dungeons or earning 6,000 fame between you. Each has four tiers, Spark to Inferno,
  and everyone who helped claims every tier the realm reaches (fame, potions, keys and more), even
  while offline; the top 3 contributors claim a prize more when it ends. A claim names what you
  got, in the window and in the chat (as quest rewards now do too), so there's no need to look
  through the gift chest.
- Goals don't stop at 100%: every 25% past it is an Overdrive level, up to 300%, each a bonus
  reward for everyone who helped. Each goal gives its own rewards and rolls its own loot table
  (Oryx's incantations and Lil' Oryx pets, the dungeons' keys, the forge's shards and more), and
  Overdrive rolls luckier. Goals resize themselves each time they come back: harder after a week
  the realm sailed past, easier after one it fell short of.
- Meet the Warcaller, the bannered knight at the north end of the Nexus spawn: he opens the
  Community Goals window, with live progress bars, your part and the top contributors. Banners
  and chat lines tell everyone when a tier is reached, and `/goals` shows it all in the chat.

### Death spin
- Dying spins a loot reel on the death screen. The more base fame the character had, the better
  its tier (Bronze from 20 fame up to Mythic at 10,000) and its odds: stat potions, pets and gear
  at the bottom, Potions of Max, boss pets and Infernal potions higher up, and, rarely, white-bag
  items, the very best gear, Lil' Oryxes and Potions of Maxy.
- Some of what you died with comes back too: a 25% chance of one item under 400 base fame, 50%
  from 400, one for sure from 800 and more the more fame, each extra item at half the chance of
  the one before.
  The prize and the items go to your Gift Chest (imprints on them are lost).

### Friends
- `/summon <name>` now works for everyone too: it asks a friend to come to your dungeon, the Arena
  or another instance from a portal, with the same Yes / No box in their corner (or `/yes` and
  `/no`) and the same rules as `/visit`: never into an instance they've already been in.

### Graphics
- Everything is sharp again with the glow on: names, damage numbers and health bars no longer
  glow, the art keeps its crisp edges, and the halo round shots and sparks is tighter.

### Abilities
- A poison (or any other throw) aimed further than 14 tiles away now lands 14 tiles away towards
  your mouse instead of using your mana and doing nothing. A Samurai cut that would land you in a
  wall no longer uses your mana.

### Marketplace
- Buy more listing slots for fame on the Marketplace's Sell tab: the first extra slot costs 500
  fame and each one after costs 500 more, up to 10 extra (20 listings at once). The My listings
  tab now pages through them when they don't all fit.

### Pets
- Pet generators are used up when you use them, but you never lose a pet: using another one, or
  `/removepet`, gives you back your current pet's generator.
- Only the Small pets (the critters) are sold now, at the Nexus Bazaar and in `/shop pets`. Every
  other pet drops from the boss or monster it belongs with, more often than before, in a white bag
  of your own: Bes, Nut and Geb in the Tomb, Lil' Stheno in the Snake Pit, the Sharkman and Sea
  Mare from Thessal, the pumpkin pets and Grim Reaper in the Haunted Cemetery and so on, twice as
  often in Elder dungeons. The wiki's Pets page lists where each one drops.
- Every pet fights its own way: claws, bones, eggs, feathers, coins, stink clouds, stomps, zaps,
  ninja stars, scythes and more, some slowing, bleeding or weakening what they hit. Pets are
  balanced by size: Small ones do about 50 damage a second, Medium about 200 and Large 400 to 550.

## 2.3.7 (2026-11-02)

### Friends
- `/visit <name>` now works for everyone: it asks a friend to let you join them in their dungeon,
  Oryx's chain, the Arena or another instance from a portal. They get a small Yes / No box in the
  top right corner that doesn't stop them moving or shooting (or they type `/yes` or `/no`), and
  it counts as No after 30 seconds. You can visit each instance once, and never back into one
  you've already been in (so no dying and visiting straight back). Realms, the Nexus, vaults and
  guild halls can't be visited.

### Website
- The game's source code is open under the AGPL licence: the website links to it at the bottom of
  each page.

### Graphics
- The world looks richer: lava, fire, lanterns and spells cast a soft glow, colours are a little
  livelier and the screen's corners a touch darker. On a Windows PC with HDR turned on, the game
  draws in HDR, so that glow shines brighter than white. Each can be turned off in Options,
  Graphics ("Glow on bright light", "Vivid colours", "HDR").

## 2.3.6 (2026-10-31)

### Nexus
- A new Nexus: a Japanese garden village on an island, with cherry trees in bloom, lanterns, a
  koi pond crossed by railed bridges, and houses, a pagoda and torii gates standing in 3D. You
  arrive on a pink wooden deck in the middle of the pond. The realm portals are sunk into the
  floor of a shrine to the north-west: a great swirling vortex for Realm 2, a dark cavern for
  each realm and a sand pit for the Arena. Walk onto one to enter. The shops line the village's
  street to the east, with the Guild Hall (make a guild at the Guild Register beside it), the
  shared vault chests, and a market of stalls, carts and tea benches where the Market Broker, the
  Tinkerer and the Chronicler stroll about. The smithy's great
  furnace is the Divine Forge and its crystal altar the Enchanter, and Amatsumara the smith god
  hammers away at his anvil before it. The bridges arch over the pond, and you climb them. The
  Hall of Champions and a dojo yard are to the west, a giant old cherry tree north of the spawn
  that sheds blossom all around it, and a forest to the south where blossom falls around you.
  Villagers, the twins Hana and Sora, and the Name and Character Changers stroll about, bees drift
  over the flowers, and the XP gifts are now ducks swimming on the pond.
- Guild halls are gardens too, on islands in the same style: a torii over the path to the
  guild's shrine and teahouse, the vault and the training yard behind bamboo fences, a koi pond,
  and in the greatest hall the guild's own smithy with the Divine Forge and the Enchanter.
- The portal a dungeon leaves to take you home looks like the Nexus button's icon.
- Your vault is a garden too: the chests in rows on raked gravel beyond a torii, the gift chests in
  two fenced yards, and the Potion Storage, the Armoire and the portals in a stone court by the
  spawn. Cherry blossom falls all over the vault and the guild halls.
- Standing still in the Nexus for 20 minutes now saves your character and sends you back to the
  character screen, with a message saying why, so idlers don't take up a place. Walking resets
  the clock; realms, dungeons and your vault aren't affected.

### Forge
- The forge no longer makes the Elder Draconis Key from the Lair of Draconis's four dragon relics
  (the Bazaar sells the key). The relics are keepsakes now.

### Game
- When the server ends your game itself, the character screen now shows its reason rather than
  "the server closed the connection".
- Hovering over the Quests button or the inventory and backpack tabs shows a small one-line hint
  with its key ("Quest log [J]").
- The Name Changer's button shows just the price ("50,000 fame") beside its key.

## 2.3.5 (2026-10-31)

### Loot
- Healing and buffing now earn you loot. Heal players who are fighting a monster (when they've
  lost health), or buff them with Berserk, Damaging, a seal and the like, and you share
  in the loot from what they hit, soulbound bags included, even if you never shoot it yourself.
  Debuffing a monster counts too. Help counts for up to a fifth of a monster's damage, never more
  than its top damage dealer, and damage dealers get exactly the loot they did before. The boss
  panel at the top left and your recent bosses show it in green beside each player's damage, so
  healers show up there too.
- The white bags of mid-level dungeons drop far more often (most to 2% a run, up to four times
  what they were): the Undead Lair's Doom Bow, the Abyss's Demon Blade, the Snake Pit, Sprite
  World, Puppet Master, Toxic Sewers, Haunted Cemetery, Davy Jones, Mad Lab, Cursed Library, Ocean
  Trench, Ice Cave, Deadwater Docks, Woodland Labyrinth, Beehemoth and Secluded Thicket whites.
- Quest, daily reward and achievement items go straight to the gift chest in your vault.
- The Graveyard's gravestones show what each character carried: its equipment, inventory and
  backpack, with each item's tooltip.

### Infernal potions
- Oryx 4's Infernal shards have a use: at the Divine Forge, a shard and 100 of a stat's potions
  from your potion storage make an Infernal potion, which takes that stat past your class's
  maximum, up to 5 potions over (5 Defense, or 25 Life). The Weapon shard makes Attack and
  Dexterity, the Ability shard Mana and Wisdom, the Armor shard Defense and Vitality, the Accessory
  shard Life and Speed. A stat past its maximum shows in orange.

### Forge
- Forging costs half as much, and the low tiers next to nothing: two tier 8 staffs make a tier 9
  for 60 fame. Every tier upgrade now follows one price scale.
- The starter gear `/gear` hands out can't be forged up: two of it don't make the next tier.

### Oryx
- Oryx's Castle: everyone starts on the two inner lanes, not four. Janus's door opens as soon as
  both Stone Guardians are dead, and the Suits of Armor only guard and heal themselves once.
- The Oryx chain leads on, not out: no Oryx leaves a Realm Portal any more (Oryx 1's appeared on
  its own), and Oryx 5 leaves no portal, as the way out is home to the Nexus.
- Oryx 4's Infernal Officers no longer confuse you (the Burning Path's still do).
- Oryx 5's Last Judgement: his temple floods with lava from its white rim inwards, a step every
  5 seconds, until it has come 7 tiles in. No more safe corners.
- Oryx 5's Radiant Cross turns a little further with every volley, so the gaps between its lines
  don't stay safe.
- Oryx 5's temple walls are redrawn: a marble colonnade under a gold cornice, with his golden eyes
  set in its niches where the Pillars of Heaven fire from.

### Fame
- Kills at level 20 give 10% more fame, and bosses (the Oryx chain, realm events, dungeon bosses)
  give far more: their whole experience twice over, no longer held to a tenth of a level. Oryx 2
  gives about 15 fame where he gave 1.
- Realm 2's smaller monsters, the ones bigger ones bring along, give experience too.

### Abilities
- Mystic orbs no longer put enemies in stasis: they take 2% (T0) to 8% (T8) off the defense of
  enemies where you aim, for 5 to 12 seconds. Every orb has a cooldown of at least 2 seconds.

### Nexus
- The Herald, by the spawn: everyone's week together, with the dungeons cleared, Oryx chains
  completed and failed, heroes fallen, monsters slain, realm events defeated, realms conquered,
  potions drunk, items forged and the monsters slain most.

### Game
- Hold Left Shift to see what's in the loot bags around you, over each bag (Options to change it).
- `/gear` uses its XP Booster and Loot Drop Potion for you at once, rather than handing them over.
- The interact button shows its key on a keycap beside the label ("Choose [V]").
- Your character keeps facing the way you shot, rather than snapping back to the way you walked.
- The minimap marks your quest in a red box, draws players bigger and above everything else, and
  remembers the map of a realm you left (Realm 2 too) when you come back to it.
- Leaving a dungeon by its Realm Portal or Portal of Cowardice takes you back to the realm you
  came from, Realm 2 included, rather than a random realm or the Nexus.
- The Quests button is a scroll and the Nexus button the Nexus's keep.
- Records: Potions counts every potion you drink, stat potions and potion storage too; Quests and
  Dungeons count again (every dungeon you clear). Numbers too long for their row are shortened,
  and the mouse over them shows them in full.

## 2.3.4 (2026-10-30)

### Events
- Halloween Sweet Treats, until the end of 6 November (UTC): stat potions (Life, Mana, Attack,
  Defense, Speed, Dexterity, Vitality and Wisdom, Greater ones too) drop twice as often, and two at
  a time. Your loot boosts still count on top. The Nexus and `/boosts` tell you while it runs.

### Realm 2
- `/realm2` works for everyone: it takes you into the Nexus's Realm 2 from anywhere.

### Realms
- Realms now carry on through server updates and restarts: they keep their names, the events
  you've defeated toward closing them and the events still up, and Realm 2 keeps its map, every
  land it has grown and its waystones. A realm someone closes stays closed.
- `/uptime` shows how long the game has been up, not just the current server. Updates and the
  regular server refresh don't take the game down, so they no longer start it again from zero.

## 2.3.3 (2026-10-29)

### Marketplace
- The Marketplace: sell items to other players for fame, from your inventory or straight from your
  vault, at the Market Broker in the Nexus's new market square, who greets you as you come by (`/market` takes you there). Browse
  everything for sale with search, filters by kind and tier and sorting, and buy with a click; the
  square's stalls show the listings too, and you can buy from them as at a shop. Sales pay you
  even while you're offline, less a 5% fee, and tell you when they happen. Up to 10 listings for
  1 to 7 days; what doesn't sell, and what you buy or take back with a full inventory, waits in
  your Marketplace box, imprints and all. `/sell <slot> <price> [days]` lists from your inventory.

### Nexus
- A new layout: the Divine Forge and the Arena now stand either side of the road just north of the
  spawn, the market square fills the courtyard to the south, and a crystal court the east ward. The shops
  take less room: their stalls take turns through the items, as the pet generators did.

### Guilds
- Guild event: making a guild at the Guild Register is free until the end of 30 November (UTC),
  in place of 1,000 fame. The Nexus reminds you when you arrive.

## 2.3.2 (2026-10-29)

### Hall of Champions
- A leaderboard for the living, in the Nexus's east market ward: nine boards (Fame, Stars,
  Achievements, Arena Solo, Arena Group, Weekly Fame, Weekly Dungeons, Guild Living and Guild Dead),
  ranked every few minutes. Each board's #1
  stands as their character on a plinth round the Champions Monument, which opens the boards: a
  podium of the top three, the rest of the top 10 and your own place, however far down. `/champions`
  lists them in the chat. On Arena Group each place is a whole group, standing together on the
  plinth, and everyone in it holds the reward. On the two guild boards each place is a guild, and
  every member holds its reward. Staff aren't ranked.
- Each board's top 10 hold its reward while they stay there: more loot (Fame), a gold, silver or
  bronze glow (Stars) or name in chat (Achievements), more fame from Arena waves (both Arena boards, and
  they add up), more
  experience and fame (Weekly Fame), more loot in dungeons (Weekly Dungeons) and more loot for a
  whole guild (Guild Living and Guild Dead). The weekly boards start afresh every Monday and Guild
  Dead every 1 January, and `/boosts` lists what you hold.

### Guilds
- Being in a guild gives every member +1% loot, and each bigger hall gives every member more,
  wherever they are: Hall 2 +1.5% loot, +5% experience and +20 health and mana, Hall 3 +2% loot, +10% experience, +40
  health and mana and +2 vitality and wisdom, and Hall 4 +3% loot, +15% experience, +60 health and
  mana and +4 vitality and wisdom. `/boosts` lists them.
- Each guild has a shared vault in its hall: any member can put items in, members and up take them
  out, and `/gvault` shows who put in or took out what. It keeps its items through restarts and
  upgrades.
- The four guild halls are rebuilt, each in its own shape: an octagonal lodge (2 vault chests), a
  cross-shaped hall with a training yard (4), a star-fort keep with the Armoire, Potion Storage and a
  fountain garden (6) and a citadel with a throne room holding the Divine Workbench (8). A leader
  buys the next hall with guild fame (10,000, 30,000 and 75,000) and everyone inside moves into it
  at once. The upgrade could never be bought before.
- Two guild boards in the Hall of Champions: Guild Living (the living fame of members who played in
  the last two weeks) and Guild Dead (the fame of every character that died in the guild this year).
- `/ghall` now takes you to your guild hall from anywhere, `/ginfo` shows the guild at a glance, and
  the Guild Chronicle shows the hall and its buffs, the guild's places on the boards, its guild fame,
  the vault and each member's living fame.

### Arena
- The Arena Leaderboard keeps solo runs and group runs apart: the window has a tab for each, and
  `/leaderboard` lists both.

### Nexus
- The market wards are tidier: the empty Enchanted Keys pavilion is gone, the four dye and cloth
  shops are two (Clothing and Accessories), the pet generators moved to the west ward and the
  consumables north of the street, making room for the Hall of Champions.

## 2.3.1 (2026-10-28)

### Lost Halls
- The Lost Halls are finished, close to the original: a maze of marble rooms laid out anew every
  run, held by the Crusade, Oryx's army, the Grotto's bats, rats and slimes, the golems, the ghosts
  over the bridges, the Agonized Titan and the trap halls, with a room of treasure
  pots (some hold an evil spirit). At the end four Marble Defenders guard the Marble Colossus, which
  now fights to its death instead of getting stuck invulnerable; one run in four the way to the
  Cultist Hideout opens there instead.
- The Marble Colossus drops like Oryx 3: sure stat potions, tier 13-15 gear, and its sword,
  breastplate, seal and lodestone more often. The rooms' leaders drop gear too, and the Tormented
  Golem now and then a piece of the Lost Golem set.

### Cultist Hideout and the Void
- The Cultist Hideout is finished: Malus' followers and demons hold its halls, and in his ritual
  hall Malus wakes his four cultists one at a time, summons Molek and three-headed Balaam, then
  takes his cultists' powers for himself. He drops the cult's gear and the Vial of Pure Darkness.
- The Void is open: use a Vial of Pure Darkness where the Marble Colossus fell in the Lost Halls to
  face the Void Entity, for the Void's bow, quiver, armour and ring.
- Quiver of the Shadows fires 3 arrows instead of 5, and the Staff of Unholy Sacrifice hits a
  quarter less hard, in line with the best tiered gear.

### Realm 2
- The Nexus's Realm 2 stays open while nobody is in it, instead of vanishing and leaving a portal
  that led nowhere; when it closes, its portal goes and a new Realm 2 opens.
- Entering Realm 2 beside a waystone makes you invulnerable for a few seconds, as teleporting to one
  does.

### Arena
- Between waves, a panel under the wave box replaces typing GO: press Next wave to start the next
  wave, which starts once at least half of you have pressed it (GO in chat still counts). Pick +1,
  +2 or +5 to fight several waves at once and get through the early ones faster: it needs more
  than half of you, and the panel shows who voted for what. Combined waves pay the same fame as
  playing them one by one, and from wave 30 waves come one at a time.
- Two Arena Chests stand just south of the middle: leave items there for the others to take. They
  stay while the Arena is open, but anything left when everyone has left is lost. Soulbound items
  can't go in.

### Game
- Options, Visuals has a Chat size: make the chat smaller (or bigger), its text, width and height
  together.

### Fixes
- The Shatters' Bridge Sentinel can be beaten again: the bridge's Titanums no longer stay
  invulnerable for good when a hidden object that switches them was shot down during the fight.
- Chatting no longer disconnects you when someone nearby is leaving the world at that moment.
- Objects that run on a timer keep their proper pace when players are near, instead of running
  twice as fast: Battalion Banners, Wisps, the Elysian Halo, the Dark Enchantment Orb and the Eye
  of Marble last their full time, Shaitan's lava pools stay 5 seconds, Oryx 5's Pillars of Heaven
  fire half as often, and the Void's portal stays open its full 5 minutes.

## 2.3.0 (2026-10-28)

### Realm 2
- The Nexus always has a Realm 2 open, its portal beside Realm 1's with its name and player count;
  its events come quicker. Every couple of events a glowing waystone rises in a cleared land: new
  arrivals come there instead of the shore, the Realm Events list shows the one nearest your quest,
  and any waystone on the map can be clicked to teleport there.
- Most lands' monsters and quest bosses are redrawn in finer detail (the Forgotten Kingdom's mages
  and knights after the Shatters', a pharaoh in the Sunken Tombs, cheerful cube-men in the Cubic
  Expanse, blossoming bosses in the Jade Garden, a new kraken, ghost quartermaster, sentry captain,
  warlord and bone fiend, and more). The Ashen Caldera is now the Dragon's Roost, with whelps,
  wyverns, kobolds and a hoard mimic among nests, eggs and gold, and the Eye of the Dragon's shrine
  in its colours. Ghost sloops sail the Wreck Coast's water, and the Skull Shrine has its flaming
  skulls again.
- The Lost Lands keep the Lost Sentry at its shrine, a side quest (light blue on the map) that opens
  the Lost Halls. The Godlands keep a Mysterious Crystal (the Deadwater Docks) and now and then a
  Kage Kami (the Manor of the Immortals) or a Red Demon, and Phoenix Lords come to the midlands'
  sand. Quest monsters open an easier dungeon that fits their land more often (the Ancient Ruins in
  the Sunken Tombs, the Pirate Cave on the Wreck Coast...), leaving the harder one to the land's
  event, and the Jade Garden's Oni Warlord can open the Forbidden Jungle.
- Bridges have fences, the Sphinx's court is the size of the other arenas with sinking sand round
  it, the Hermit God's island and the Skull Shrine take their lands' colours, the Forgotten Kingdom
  is built from the Avatar's own stone, and the Jade Garden has paths and old ruins. A new portal,
  more eyes for the Pentaract, and the little monsters have a thing or two to say. Monsters out
  over the void are gone, and a mysterious voice has something to say near the end.

### Realms and events
- Every event counts toward closing its realm, whichever one your quest arrow points at, and the
  realm's news (events spawned and beaten, how many are left) goes to that realm's players only, so
  counts from other realms no longer mix in. The Realm Events list at the top left shows how many
  are beaten of how many close the realm and every event running, nearest first: click one for your
  quest arrow to follow it. Near your quest the list folds to its count, under the boss's health
  and who hit it (click it to see the list anyway). The map marks every event.
- The Killer Bee Nest's Hive portal always comes when its third guardian bee dies.

### Imprints and the Divine Workbench
- The forge and the Enchanter open one window, the Divine Workbench, with the Forge, Shards, Sell
  and Imprints tabs together (the Enchanter opens it at Imprints).
- Imprints show in the trade window, on other players' gear in their card and on the character
  list. Picking a piece of gear lists only the imprints that fit it; click it again (or Show all
  imprints) to look over every imprint, and the list scrolls and sits centred, clear of the
  Enchanter. Imprint marks fill their gold frames. Wounds no longer counts out loud: its burst
  shows its damage in purple.

### Oryx
- Oryx 3 gives his Inferno Incantation to one player half the time (everyone else has a 1% chance),
  and Oryx 4 his Elysium Incantation the same way; Oryx 2 no longer drops one.
- Oryx 5: his Halo Orbs rise at 40% and circle the arena until his Last Judgement, where the
  Pillars of Heaven are now golden eyes in the arena's walls, so no corner is safe. He tells you
  to destroy his Trees of Doom to open his gates, and how many still stand.

### Game
- `/forge` takes you to the Divine Forge from anywhere, in front of it and ready to forge or sell.
- In your vault, the vault window (the chest button beside Quests, or K) shows every vault chest
  and gift chest at once: drag items between chests and your inventory, or click one to send it
  across (gifts only come out), without walking from chest to chest. Search it by name, or sort
  everything by type, tier or name to find an item and which chest holds it.
- Being in the Legends (a character in the top 20 of the week, the month or all time) gives a 1%
  loot boost, along with the red glow, from the next time you enter a world. `/boosts` shows it.
- Borderless fullscreen is in Options, Graphics (desktop), and the game remembers it: it opens
  the way you left it. F11 or Alt+Enter still switches, and back in a window it's the size and
  place it was.
- Clicking anywhere closes the chat box; the chat keeps more of its history (across characters
  too), scrolls with the mouse wheel and shows a scroll bar on its left, and the box spans the
  width while you type or scroll. The fame bar is full once a character's stars are all earned,
  without the "/ 0".

### Fixes
- Bosses that left a portal twice leave it once: the Ghost Ship's Davy Jones' Locker portal (now
  only the one on its island), the Royal Cnidarian's Realm Portal, and the Puppet Master's loot
  chest and Encore portal when he runs out of time.

## 2.2.5 (2026-10-28)

### Fixes
- Players were sometimes disconnected ("An error occurred while processing data from your client")
  when a kill gave them a level or fame just as another player in the fight left the game.
- Signing in no longer hangs for minutes when many players sign in at once, as everyone does
  after a server restart.

## 2.2.4 (2026-10-28)

### Items
- Every Oryx has a Lil' Oryx of his own: each drops his generator in a white bag (1%), and his
  Lil' Oryx (and its generator's icon) looks like him and shoots his shots. They grow stronger
  along the chain, from Lil' Oryx (Oryx in his Chamber, about 1,000 damage a second) through the
  Wine Cellar, Celestial and Infernal ones to Lil' Ascended Oryx (about 3,000). All heal 60 HP and MP every 1.5 seconds. Lil'
  Oryx is no longer sold and can be traded. A generator is used up when used, and using one whose
  Lil' Oryx is already your pet does nothing and keeps it.

### Quests
- Gifts in the quest log: until 27 November, every account can claim one free Lil' Oryx
  Generator on the Daily Rewards tab.

### Imprints
- The Enchanter, beside the Divine Forge, puts imprints on Enthroned gear, carried or in your
  vault: each piece has an Offensive (red), a Defensive (green) and a Misc (purple) slot. Imprints
  add damage, health and defense, or an effect of their own for each kind of weapon (wisps for
  staves, a charged arrow for bows, Battle Mage bolts for wands, a spear's reach for swords,
  bursting wounds for daggers, and more), and a ring can heal you when you're close to death. Each
  costs one Ascended shard. An item shows its imprints as small gold-edged squares, and its tooltip
  shows the imprinted numbers and what changed. Imprints are being tested: for now only admins
  can imprint gear, but anyone can look.

### The Divine Forge
- The forge stands in a new forge hall in the Nexus's south yard, redrawn in the Enchanter's stone,
  with the Enchanter beside it and doors on three sides; the old class memorial is gone. The forge
  window's locked Enchant tab is gone too.
- The tier 16 armours can be forged: the tier 15 armour of each kind, an Ascended Armor Shard and
  2,000 fame.
- The Enthroned gear is finished: each piece has the numbers of the item it's forged from, and the
  weapons fire Oryx 5's own shots, their volleys taking turns between a gold and a silver one (the
  Enthroned Spear: a gold bolt as strong as a tier 15 staff's, then a purple and blue one that
  pierces).
  Dropped, Enthroned gear goes in a purple bag only you can see.

### Realm 2
- Realm 2, a new realm made afresh every time it opens: the shore and lowlands, the midlands and
  a great winding Godlands. Each of the eleven big realm events brings a land of its own when it
  comes, with its own monsters and quests (66 new ones in all), well apart from the others and
  never over the stretches of Godlands kept as they are. An event is never far off. Beat all its
  events and Oryx closes it and calls you to his Castle, as in the realm.

### Wiki
- A new Imprints page; the Divine Forge page covers the Enthroned weapons' shots and the tier 16
  recipes, which are no longer called Doomed Realms items.

### Fixes
- Closed several ways to cheat items and fame through the market, breaking items down and dropping
  items. Breaking an item down now works only on your own items or a bag beside you, and a quick
  second click no longer disconnects you. New accounts are limited to a few an hour from one
  address.

## 2.2.3 (2026-10-26)

### Oryx
- Oryx 2 and Oryx 3 are always open: Oryx 1 (and the Giant Oryx Chicken) leave an open portal to
  the Wine Cellar, and Oryx 2 an open portal to Oryx's Sanctuary, so no incantation is needed. The
  Wine Cellar and Sanctuary Incantations are no longer sold or dropped; any you have are harmless
  (keep, trade or sell them). The locked Wine Cellar portal in the Nexus is gone.
- The Chicken Chamber and Oryx's Christmas Chamber only open during special events. Their keys
  aren't sold or dropped meanwhile, and using one does nothing (it isn't used up), so keep any you
  have for the next event.

### Arena
- The Arena and the Admin Arena give less fame: half the fame after each wave, and at level 20
  three quarters of the experience (so of the fame) for each kill. Levelling there is as fast as
  before, and the Arena quests pay the same.

## 2.2.2 (2026-10-26)

### Fixes
- Entering a world puts you in the middle of a free spot where you arrive, instead of on the edge
  of it, where in Oryx's Chamber you could land half inside a wall and be stuck. You no longer
  arrive on top of a tree or other blocking thing either, and the Cnidarian Reef, which had no
  arrival spot, now lets you in on its floor instead of in the void.

### Website
- The home page shows the players online, the most there were in the last 24 hours and how much of
  each of the last 7 days the realm was up.

### Discord
- Do Damage has a Discord server: https://discord.gg/YTYWTFDRCD. Every update is posted in
  #updates as soon as it's out (type `/updates` there to get pinged), #server-status shows who's
  online, and `/status`, `/online`, `/wiki` and `/play` answer in any channel. The website and the wiki link to it at the
  top of every page.

## 2.2.1 (2026-10-26)

### Classes
- Summoner: summons are much smaller, the top tiers most of all (the Dragon and Oryx were three
  times a player's size, now a little over one), and so are their shots, so six of them no longer
  hide the boss.

### Divine Forge
- An ingredient taken from your vault shows a little vault chest in its corner instead of the word
  "vault", and its tooltip says how many your vault holds.

### Fixes
- Janus leaves the Oryx's Chamber portal beside his loot bags instead of under them, where it
  was hidden and couldn't be entered, and no Realm Portal beside it.
- The chat name colour you pick in the quest log now stays with you in every world and after
  you log out, instead of going back to the usual colour when you change world.
- In the browser, opening the Graveyard (and the market's time left on offers) no longer freezes
  the game until you refresh the page.

### Wiki
- A new Loot Simulation page: pick Oryx 3, 4 or 5, set your share of the damage and your loot
  boosts, and see every drop's chance, the bags a kill gives, and roll as many kills as you like.

## 2.2.0 (2026-10-25)

### Quests and achievements
- Quests: every day you get three daily quests, every week three weekly ones and every month three
  monthly ones (slay monsters or gods, clear dungeons, defeat realm events or Oryx, beat Arena
  waves, earn fame and more), each worth fame and some potions or keys, plus a bonus for finishing
  them all. Don't like one? Swap it, once a period. They reset at midnight UTC.
- A daily reward for logging in: a 28-day track with bigger rewards every seventh day. Missing a
  day never loses your place.
- Achievements: 22 of them, each with Bronze, Silver, Gold and Ember tiers, for everything from
  kills and dungeons to trades and white bags. Each tier gives fame and points; points raise your
  rank, and ranks unlock chat name colours. Your kills, fame and levels from before count.
- Press J, or the new Quests button beside the Nexus button, to open the quest log; the button
  shows how many rewards are waiting, and a popup tells you when you finish something. The
  Tinkerer and the Chronicler by the Nexus spawn keep your quests and your deeds. /quests lists it
  all in the chat.

### Lair of Draconis
- The Lair of Draconis is open. The Rock Dragon drops its portal (and the Lair of Shaitan's half
  the time), and the Draconis Key opens it: it's in the Nexus Bazaar's key stalls for 300 fame. Step onto a dragon's soul by the altar to face Nikao,
  Pyyr, Limoz or Feargus in its lair; pop the loot balloon it leaves and the way back opens. Slay
  all four and the altar opens the Ivory Wyvern, and half the time the Elder Lair too.
- The Elder Lair of Draconis is the same lair, darker, with Elder dragons: twice the health, harder
  hits and faster attacks, and better loot, including a potion that maxes the dragon's stat and its
  Elder armour or bow. Before, it was Doomed Realms' unfinished map.
- Each dragon drops its stat potions, top-tier gear and a relic; the four relics forge into an Elder
  Draconis Key at the Divine Forge.

### Manor of the Immortals
- The Manor is a whole house now: you arrive in the Foyer and fight through its gallery, library,
  kennels, crypt, chapel and dining hall (a different set and order each visit) to Lord Ruthven's
  hall, instead of starting next to him. The Elder Manor is built the same way.
- Lord Ruthven has a full fight: he wakes when you come near, stalks you with daggers, rises to fire
  rings of shots, and turns into a swarm of bats that sends swarmers after you, faster and with more
  daggers at 60% and 25% health. He leaves his Coffin, which lets out bats and Nosferatu as you break
  it and holds the loot: the Manor's special items, Attack and Dexterity potions and tiered gear.
  The Elder Manor's Coffin can also drop a Potion of Max Attack.
- The Manor's bats only bite up close, and its Nosferatu and Rock Bombs fire properly.

### Lair of Shaitan and the Avatar
- The Lair of Shaitan has a new arena: a rocky island in a sea of lava, made by Aurusenth. The fight
  can be won now: Shaitan's hands could never be hurt before. His loot balloon drops its loot (it
  dropped nothing) and the way out, and the Skull of Endless Torment drops 1 time in 100, not every
  time.
- The Avatar of the Forgotten King always fights in its own arena, wherever it appears: four Killer
  Pillars round it (there were eight, half of them out of place) and the blobomb makers its "Blobs,
  attack!" phase sets off. The Tablet of the King's Avatar drops 1 time in 200, was 1 in 20.

### Items
- The Doomed Realms classes' tier 6 abilities (Pearl of Wasted Blood, Halo of God's Blessing, Light
  Turret, Dragon Scroll, Nature Cannon, Jacket of Sorrows) drop in the same bag as other tier 6
  abilities again, not a white one.
- A pass over items that were far stronger than the best tiered gear. Each is now a little better
  than the top tier of its kind, with its own mix of stats: the Elder armours (Raw Hope, Angel's
  Hope, Wings of Natural Bloodlust, Scaled Robe and the three Elder Draconis ones, which had 100 to
  200 Defense), the America Armor, the Coral Medallion, Oceans Gift, Ring of the Abyss and Reforged
  Forgotten Crown, the Lightning Bow, Sword of the Abyss, Sword of the Colossus and the Battle for
  the Nexus weapons (Robobow, KoalaPOW, Doctor Swordsworth), the Scepter of Zeus (650 damage to 6
  enemies, was 4,000 to 20), the pD Scepter, the Seal of the Fallen Angel (6-second auras, were
  15), the Helm of the Pumpkin and the red and blue bee quivers. Items you already have change too.
- The Chancellor's Cranium and Diplomatic Robe (and the Turncoat Cape and Crystallised Mist) go off on
  any shot that hits for over their threshold before your defense: in good armour they hardly ever
  went off before.

### Oryx 5
- The Holy Gates shut behind you when Oryx the Ascended God wakes and stay shut until he dies;
  anyone standing in them is moved inside. In his Last Judgement the corridor below the arena fills
  with gates (anyone hiding there is moved out) and lances sweep across its mouth, so there's no
  safe corner left.
- When he picks his patterns at random, he never picks the same one three times in a row.
- Only Oryx 5 drops Ascended shards: the Void Entity no longer does.

### Oryx 3 and 4
- From 80% health the four pillars in Oryx 3's Sanctum fire his shots too: armour-piercing pairs in
  at the middle, and now and then a spear at the nearest player, softer than his own and stronger
  below half health.
- Oryx 3's Sanctum gate shuts behind you when he wakes and opens when he dies; anyone standing in it
  is moved inside.
- Oryx 4's red butterflies (the Infernal Elements) hit for 20, through armour.
- Janus the Doorwarden's door opens only once both Stone Guardians are dead and a quarter of the
  Castle's haunted Suits of Armor are broken; Janus tells you when the armour is all that holds it.

### Divine Forge
- The Enthroned Robe is forged from the Robe of Absolution (with an Ascended Armor Shard), not from
  any tier 16 armour.
  
### Fixes
- Summoner scrolls show their summon's damage (a shot, how often, and a second), and that up to 6
  can be out at once; Mechanic turrets show how often they fire and their damage a second. The
  wiki's scroll and turret pages show the same.
- Every item's tooltip says which classes can use it ("Usable by Wizard, Adept"), or "Usable by
  every class" for rings.
- A monster that another monster moves on to its next phase drops the shields of the phase before.
  Some stayed unhittable for good (Shaitan's hands among them).

## 2.1.1 (2026-10-25)

### Classes
- A balance pass over the Doomed Realms classes. Stronger: Blademaster (highest Attack 45, was 35;
  Defense 25, was 15), Adept (Attack 60, was 50; Defense 25, was 20), Snowman (Defense 25, was 20;
  Dexterity 70, was 65), Mechanic (health 700, was 650) and Ascendant (Attack 70, was 60). Weaker:
  King (highest Attack 75 and Dexterity 70, were 85 and 85) and Sharklord (Defense 25, was 30;
  health 750, was 800). Maxed Kings and Sharklords keep what is still under their new highest.
- Their abilities too: from T6 up, every Doomed Realms class's ability gives +20/+40/+60 health and
  mana, as every other class's does. Druid pearls cost what a tome of their tier costs (up to 95
  mana, was 160), the Pirate's T5-T8 cannons hit twice as hard (one ball against the quiver's three
  arrows), and the Dragon and Oryx scrolls and Tidal Wave give Vitality and Wisdom like the rest.
  The Fountain Torrent heals
  335 (was 320, the same as the tier below), and the Obsidian Blades fire at 1.3 times the normal
  rate (was twice, more than the next two tiers of blades).
- Summoners can keep up to 6 summons out (a seventh sends the oldest away). Each summon now fires
  a third as often, but every shot of a volley counts: the Dragon's and Oryx's five-shot volleys
  only ever hurt for one shot before. The T0-T5 summons hit much harder (the Bunny 70 a shot, was
  20; the Wisp 100, was 65), so a full set of six adds about a quarter to a half to your damage
  at every tier. Other helpers that fire several shots at once land all of them now too.

### Fixes
- Drinking or taking potions from a loot bag on top of a portal no longer sends you through the
  portal: a click meant for the bag can't press the portal's Enter button when the bag empties,
  and the interact key only enters a portal when its Enter button is the one showing.

## 2.1.0 (2026-10-25)

### Arena
- The Arena is fought in the Admin Arena's walled ring. You arrive in the forest outside and walk
  in through one of its four open gateways during the countdown; when the game starts, the gates
  shut, and anyone still outside or in a gateway is moved just inside.
- Loot is halved in the Arena and the Admin Arena: bosses still drop loot as often but half as many
  items (rounded up), and other monsters drop each item half as often. Oryx 3, 4 and 5 get both, so
  about a quarter of their usual loot.

### Items
- A Potion of Max drunk on a stat that's already maxed now puts 6 of that stat's potions into your
  potion storage, as many as fit, instead of 100 or more past its limit. With that storage full,
  the potion stays with you.

### Divine Forge
- The forge now uses what's in your vault: ingredients you don't carry are taken from your vault
  chests (not the shared Nexus chests), and the forge window marks each one that comes from your
  vault with how many it holds. With every ingredient from your vault and a full inventory, the
  forged item goes into your vault.

### Game
- The server does about half the work in busy realms, uses a third of the memory, and stops for
  memory clean-up far less, so ping is lower and steadier and big fights, the Arena above all, lag less. In the realm,
  monsters more than about 16 tiles from everyone now wait until someone comes closer. Fixed a
  server crash when several players dropped at the same moment.

## 2.0.2 (2026-10-24)

### Game
- In the browser, the chat and sign-in boxes now copy, cut and paste with Ctrl+C, X and V (Cmd on
  a Mac), as on the desktop, and the browser keeps its own reload, tab and zoom keys.
- Legends glow red again, as they did in the old client, for you and everyone around you, and
  rare, epic and legendary monsters glow green, purple and pink, with their rank by their name
  on the quest bar.
- In dungeons and vaults, what you do reaches the server up to a tenth of a second sooner when
  nobody is in the Nexus or realm they were opened from, and the ping shown there is no longer
  about 100 ms too high. Effects from the Ghostly Prism, Chaotic Scripture and other ally items
  no longer linger in the world after they go off.
- The Nexus Bazaar no longer sells the Christmas Key. A Christmas Key you already have still opens
  Christmas Oryx's Chamber.

## 2.0.1 (2026-10-24)

### Oryx 5: Oryx the Ascended God
- Oryx's Elysium is open: use an Oryx's Elysium Incantation by the locked portal Oryx 4 drops, and
  the Nexus Bazaar sells it again. The Void Entity on the Pyramid now fights back and drops loot,
  and the Ascended Wardens round Oryx 5 shoot.

## 2.0.0 (2026-10-24)
- Do Damage 2.0: the whole Oryx chain is rebuilt, with Oryx's Inferno for Oryx 4 and Oryx's
  Elysium for Oryx 5, one tougher Arena, the Divine Forge in the Nexus, and every weapon, armour,
  ability and pet reworked.

### Oryx 5: Oryx the Ascended God
- Oryx 5 has ascended: he is now Oryx the Ascended God, in white and gold with a spear, and his
  fight is all new: his Radiant Cross, the Firmament, the Divine Hunt, his Host at 80%, his
  Transcendence at 60%, his Apotheosis at 20% and the Last Judgement at 10%. When he concedes he
  falls back through every Oryx he was and leaves a Nexus Portal.
- A new dungeon: the Doomed Cellar is now Oryx's Elysium, a holy island of gold, marble and
  turquoise sea. His Ascended Host guards the roads, a guardian waits at the Oasis and at the
  Pyramid (now fallen to the Void, with the Void Entity), and twelve Trees of Doom hold the Holy
  Gates to his temple shut. It stays sealed while his guardians and loot are finished.
- New items from him: a T15 of every weapon, three T16 armours (Hide of the Firmament, Armor of
  Ascension, Robe of Absolution, which replace the Sphinx Leather Armor, Armor of the Pyramid and
  Robe of the Nile you have), the Elysian Staff, the reworked Sword of Dark Enchantment, two
  Ascended Gems and the Ascended forge shards.
- The first Ascended items: the Enthroned set, forged from his top tier and an Ascended shard.
  They're placeholders with no numbers yet.

### Oryx 3 and Oryx 4
- New names: Oryx the Celestial Mad God (Oryx 3) and Oryx the Infernal Mad God (Oryx 4). Their
  taunts go to the chat only, so no speech bubble hides their attacks.
- Oryx 3 moves more: he chases, backs away and dashes back to the middle of his Sanctum.
- The Hash Cellar is now Oryx's Inferno, rebuilt in fire: a Burning Path through four chambers,
  guarded by the new Infernal Court, and a round arena with lava pools. Oryx 4 burns, calls his
  Infernal Court and fires hellfire.
- New gateways and incantation seals for Oryx's Sanctuary, Inferno and Elysium. Incantations you
  have still work.
- Oryx 4's items are Infernal now (the Brimstone Poison, the Cloak of Bloodshed, the Bloodletter,
  which makes enemies bleed, and the Gems), and he drops the Infernal forge shards.
- The Oryx 4 and Oryx 5 event: while it's on, they and everything they bring hit 20% softer.

### Arena
- One Arena: the Battle Arena is now just the Arena, and the Free Battle Arena and the public
  arena are gone. Its portal stands in the Nexus's south yard, and `/arena` takes you into the
  same game from anywhere. It pays fame after every wave as before, and older runs on the
  leaderboard count as the Arena's.
- Tougher waves: Oryx 2 to 5 fight in it (with less health and only their first phase), and from
  wave 40 Oryx's Court comes with them.
- Fairer starts: everyone is invulnerable for the first 2.5 seconds of each wave, and bosses no
  longer wall monsters in.
- The wave and time box at the top works.
- Oryx 3, 4 and 5 drop everything at half their usual chances here.

### Items
- Weapons rebalanced: the top tiers give stats and reach further, and wands and katanas hit harder.
  The Blademaster gets T13 and T14 Dual Blades, and the Monk gets tiered fists (T0 to T14) with
  their own pictures.
- Armour rebalanced: leather adds Speed, robes add mana and health, and the top heavy armours add
  health and Vitality.
- Abilities: every class has one ability at each tier from T0 to T8, and all of them drop. Most
  kinds are stronger or do more: quivers, tomes, helms, seals, prisms, lutes, skulls, scepters
  and poisons. Shurikens throw their star, and the Pirate's cannons drop.
- Untiered items have new drops, mostly from Oryx 3, 4 and 5, the Ice Tomb, Esben, Belladonna and
  the Elder bosses. Many have new numbers, and the abilities that did nothing (Oryx's Escutcheon,
  Genesis, Chaotic Scripture, Battalion Banner, Hivemaster Helm, Marble Seal) work. Legendary,
  Ascended and Ethereal items are plain untiered items until they're reworked.
- Gone: set (ST) items, Enchanted Keys in the Bazaar, the old forge materials, the Forge and
  Burning Amulets, the Ring of Oryx and the T20 armours stop dropping, and several overpowered,
  donor and seasonal items are staff rewards only now. Ones you have still work.
- More drops: T9 weapons and T10 armour from the Godlands gods.
- Potions: the Potion of Max Life is much rarer and stores 30 health when you're maxed, and a
  Potion of Oryx is no longer drunk halfway.
- Conditions do what they say: poisons put on their conditions, Silenced stops your ability, and
  bleeding enemies show the bleed icon.

### Divine Forge
- The Divine Forge stands in the Nexus's south yard, west of the Arena portal: browse and search
  its recipes, forge, and sell items for fame. `/forge`, `/forgelist` and `/sellfame` point to it.
- Every tiered item forges from two of the tier below, for at most 2,000 fame, and no untiered
  recipe costs more than 3,000. Look swaps cost 100 fame, and one-item recipes work.
- Forge shards go into a forge storage your whole account shares (its Shards tab). There are
  new UT and Highest tier filters, and an Enchant tab comes later.
- It no longer makes overpowered, seasonal or never-dropped items.

### Classes and pets
- Class changes: the Sharklord's highest Attack is 70 and the Knight's highest Defense 35. Dual
  Blades ignore defense (hits that do show their damage in purple, and tooltips say so), the
  Blademaster's jackets give Attack, and new Monks start with their
  gear.
- Pets come in three sizes, Small, Medium and Large, drawn to scale. Every pet heals your health
  and mana, many help in new ways, and boss pets shoot their boss's attacks.
- A Training Dummy in your vault tells you your damage a second.

### Game
- Character sprites keep animating at high dexterity and speed.
- Right-click a player in the Nearby players list to keep their card open and see their items.
- Item tooltips show what an item does. NPC buttons and the inventory tab show their keys. Status
  icons are tidier, with no names written over characters.
- Legends show characters' Doomed Realms gear again.
- A Portal of Cowardice takes you back the way you came.
- The game's window and taskbar icon is the Do Damage crown.

### Wiki
- New pages for the Divine Forge and Gear statistics (every class's damage on the Training Dummy).
  The Pets page shows sizes and healing, and the guides are up to date.
- A wider layout on big screens, a shorter page list, and more complete drop lists.

## 1.3.3 (2026-10-21)
- Changing your name at the Name Changer now costs 50,000 fame instead of 100 gold. Choosing
  your first name is still free.
- The portal's Enter button shows the key you set for Interact in the options, not always 0.
- The arena trophy in the Nexus now shows the record over it as you walk by: the best run's
  wave, how long it took and who took part, on a card that floats above the trophy (it doesn't
  go in the chat). Stand on the trophy for the full top ten, as before.
- The camera now centres you in the part of the screen you can see, left of the bar down the
  right, instead of the middle of the whole window, which put you a little to the right.
- Joining an arena game that has already started now tells you so ("That game has already
  started") instead of disconnecting you. Staff who /summon a player into an arena, or /visit
  one, now get them (or themselves) in even after the game has started.
- The wiki has a Gear section: every weapon, ability, armor and ring in the game, with its
  picture, its numbers, what it does and where it comes from (bosses, tier drops and shops).
  Each kind of item has its own page, with tabs for the others, sorted into tiered, UT, ST,
  Legendary, Ascended, Ethereal and admin items. Each class has its own page too, with a tab
  each for the weapons, abilities, armor and rings it can use (for example
  dodmg.com/wiki/classes/wizard.html).
- The wiki's Pets page now has every pet, with pictures: all the pet generators with their
  damage, healing and where to get them (which Bazaar and /shop shops sell them and who drops
  them), the items that summon a helper for a while (drake eggs, Santa's reindeer and more),
  and the classic pet yard's pets by family and rarity.

## 1.3.2 (2026-10-20)
- Arena waves mix in monsters from earlier stages: a couple of each wave's monsters come from
  the stage before, and Godlands monsters keep turning up in every stage after the Godlands.
  From wave 30, an Elder dungeon boss joins the wave's Oryx-stage boss. Chat now says which
  wave has begun, and its stage (for example "Wave 12 has begun (Dungeons).").
- Nearby players (bottom right): each row's name, star and character now line up in the
  row's middle, the rows are further apart so characters no longer touch, and the list sits in
  the middle of its box. It shows up to four players, to make that room (it was five).
- A golden trophy between the arena portals in the Nexus shows the Arena Leaderboard: the best
  run with its wave, how long it took and everyone who took part, then the next nine. Runs in
  the public arena (/arena) count too now, and /leaderboard shows each run's time.
- Rank stars have nine colours instead of five, spread evenly from no stars to every class
  done: light blue, blue, violet, red, red-orange, orange, gold, pale yellow and, at the very
  top, white.
- Almost every item can now be traded, sold on the market and dropped for other players,
  Soulbound ones included. Only admin items and a few overpowered or test items can't; their
  tooltips say "Untradeable".
- Arenas: the wait between waves grows as you go, from 5 seconds to 15 at wave 10 and 20 from
  wave 20 on. Type GO in chat to start the next wave (or the game) in 3 seconds instead, once
  per countdown.
- Arenas have far more kinds of monsters, getting harder as the waves go on: realm monsters
  first, then the Godlands gods, dungeon bosses, Elder dungeon bosses and finally Oryx. The
  Battle Arena and the public arena now use the same waves.
- Blademaster, Druid, Mechanic, Ascendant, Summoner, Monk and Sharklord gear now drops like
  everyone else's: wherever a monster can drop, say, a tier 3 ability, it can now be a
  Mechanic's tier 3 turret. Before, these classes' gear never dropped at all.

## 1.3.1 (2026-10-20)
- The status effect icons above a character no longer jump to the side while it shoots.
- Item tooltips are easier to read: each stat's name and its value are in different colours.
  What an ability does now comes right under the description, its damage first (for a poison,
  the impact and the poison damage on their own lines), then the item's stats with its damage
  first.
- Comparing an item with the one you wear: green and red now say better or worse than what
  you're wearing in that slot, with the difference beside it, and bonuses you'd lose are listed.
  Hovering the item you already wear (or a copy of it, or one your class can't use) shows its
  numbers without green or red.
- Your abilities' damage now shows over what they hit: poison (its first hit and every tick),
  traps, lightning, tomes and the rest. Only other players could see those numbers before.
- A poison with no first-hit damage no longer sends a hit of 0.
- Trading now includes your backpack: its items show in two more rows of the trade window,
  you can offer them, and items you get can go into your backpack when your inventory is full.
- Fixed: a traded item could lose its extra details (what makes that copy of it special).
- Nearby players: each player's rank star now shows in their rank colour, as in chat, lined up
  with their name, with their character and class beside it.

## 1.3.0 (2026-10-19)
- A new look for the screen: the world fills the whole window, with one bar down the right.
  At its top, the minimap square in the corner, then your experience, HP and MP; at its foot,
  the Nexus button (the Nexus portal and its key), your equipment, your inventory with two
  small buttons to switch to your backpack, your potions, and a space for bags you stand on,
  portals, shops and invitations. Your gold, fame and frame rate sit beside the minimap.
- Under your HP and MP, your character card: your name, class and level, and two tabs, your
  stats or your records (kills, god and Oryx kills, quests, dungeons, accuracy, potions drunk
  and time played, as they stand), filling the bar down to the Nexus button.
- The boss you're after shows at the top left: its picture, name and health, with the five
  players who did the most damage just under it: their class, exact damage and share.
- With no boss around, a small menu button at the top left opens your last 3 bosses. Click one
  to see everyone who hit it, with their class, damage and share.
- Potions in the potion bar can come back out: drag one onto an empty inventory slot.

## 1.2.9 (2026-10-19)
- The Support Bot in the Nexus has a new tip about Elder dungeons and their better loot.
- Every Oryx is worth killing now, and each stage pays more than the last. Every Oryx always
  drops a Potion of Attack and Defense (Oryx 5 Speed and Dexterity too), with more stat potions
  on top: about 4 from Oryx 1 up to about 8 from Oryx 5. Oryx 2 always drops Life, Oryx 3 and
  later Life and Mana, and Oryx 5 two of each.
- Better gear down the chain: a tier higher at each stage, and tier 7 abilities and rings from
  Oryx 3, 4 and 5. Oryx 5 is the only place to find tier 8 ones.
- Rarer prizes are easier to find: Potion of Oryx is nearly twice as likely from Oryx 3, 4 and 5,
  Oryx 3 can now drop the Oryx set and drops Oryx's Escutcheon more often, and Oryx 4 and 5 drop
  the Oryx set about twice as often. Oryx 2 can drop the Doom Bow.
- Everyone who does a fair share of the damage gets the full loot: 5% of the damage is enough for
  gear and the Oryx set (it was 10%), and 3% for the extra stat potions.
- The Stone Guardians, Janus, the Giant Oryx Chicken and Oryx's court in the Sanctuary drop more
  stat potions too.
- Your rank and its star moved to the top right, above your gold and fame. Each number there
  now lines up with the middle of its icon.
- Options: the sliders now come first on each tab, above the switches.
- A new Master volume slider on the Sound tab turns all sound and music up or down together.
- Resetting the camera (Z) now always turns it back to north at the top.

## 1.2.8 (2026-10-19)
- Realms are much easier to close with a few people. A realm closes after 8 events for 1 to 3
  players, one more for each extra player, up to the classic 25 for 20 or more. The count in
  chat shows how many your realm needs ("[3/8]").
- Event bosses (Cube God, Pentaract, the Sphinx, the Hermit God, Ghost Ship and the rest) have
  60% of their health when 1 or 2 players fight them, and 20% more for each extra player who
  comes near, up to three times their health for big groups. A boss never loses health it has
  already gained, and one with less health gives less experience.
- Events come quicker: the next one appears 15 seconds after the last is defeated, out of sight
  but near a player instead of anywhere in the realm. Busy realms get two events at once from 6
  players and three from 12.
- An event nobody fights for 10 minutes no longer holds up the realm: another one comes along.
  The Shatters' Defense System only appears once a realm has had 5 or more players.
- The Killer Bee Nest counts as one event, not three.
- Realms run lighter: monsters far out of sight now rest until someone comes near.
- Losing in an arena no longer kills your character. In the Battle Arena, the Free Battle Arena,
  the /arena arena and the Admin Arena, a hit that would kill you sends you back to the Nexus at
  full health instead, with your gear and fame. There's no grave, and it doesn't count as a death.
- The treasure chest at the end of the Puppet Master's Theatre opens faster: it has half the
  health it had and much less armour, so it takes less than half as long to break open. It
  drops the same loot.
- Pets' shots are drawn smaller and see-through, so a boss pet's bullets no longer cover the
  screen, and other players' pets' shots are fainter than your own. They hit just as hard as
  before. Options, Visuals, "Pets' shots" switches between Normal (as before), Subtle (the new
  default) and Hidden.

## 1.2.7 (2026-10-18)
- The website has a wiki (dodmg.com/wiki): how to get started, how to get stronger, the Oryx
  chain and its incantations, every dungeon with where its portal or key comes from, how hard it
  is and what it drops, items, pets, every class with what /gear gives it, all the commands, and
  answers to common questions. Search it from the box at the top of the sidebar.
- /gear also gives you an XP Booster (50% more experience until level 20 or death) and a Loot Drop
  Potion (more loot for 30 minutes), into your backpack.
- The Support Bot's dungeon portal closes once its dungeon has been cleared, and the bot says
  so. If nobody clears it, it's still replaced by a new dungeon after ten minutes. Players
  already inside a dungeon are never sent out when its portal closes.
- The Legends screen has a Recent Deaths tab: the last 20 characters to die on the server,
  newest first, with their level, fame, what killed them, where and how long ago. Click one to
  see how its fame was counted.
- Every class can be played from the start: you no longer need to level another class first.

## 1.2.6 (2026-10-18)
- The Support Bot in the Nexus now says how many XP gifts are left and when the next ones come,
  between its tips. Every ten minutes, five minutes after the XP gifts, it also opens a portal
  to a random dungeon next to the spawn, open until the next one. It also tells you where to
  find the game's code on GitHub.
- The Legends screen shows the top 20 characters now. When they don't all fit, scroll the list
  with the mouse wheel or drag its scrollbar; a line under it says how many more there are.
- Everyone can type /gear now for a set of starter gear for their class (a tier 7 weapon, tier 8
  armor, a tier 4 ability and ring). It works once per character, in the Nexus, below level 20,
  and only upgrades: better items you're wearing stay, and the ones it replaces go to your
  backpack, so keep a few slots free.
- A Support Bot stands by the Nexus spawn with tips for new players: /gear, /godlands, the
  realm, your vault, the shops and more. Every ten minutes it puts out 100 XP gifts around the
  spawn to shoot for experience; a new batch only comes once every gift of the last one is gone.
- /godlands works from anywhere now: outside a realm it takes you to a realm and drops you
  straight into its Godlands.
- New dungeon: the Chicken Chamber. A giant chicken has taken over Oryx's Chamber: fight
  through a coop of chickens and eggs (break the eggs before they hatch), then pluck the Giant
  Oryx Chicken for potions, gear and a chance at the Chicken Leg of Doom, Anatis Staff or
  Apocalypse Feather. It opens the way to Oryx's Wine Cellar, like Oryx's own Chamber. The key
  drops from Janus and is sold in the Nexus Bazaar.
- The website has screenshots from the game: a realm fight in the Godlands, two dungeons, the
  Nexus, the character list and Oryx in the Wine Cellar. Click one to see it full size.

## 1.2.5 (2026-10-18)
- The damage numbers over monsters are right again. After using an ability while firing (a
  quiver or shield), every number the game showed was off for the rest of your stay in that
  world, and you could see monsters "die" that weren't dead. Ability shots fired while you're
  shooting, and the shots right after them, now also do their damage; they were sometimes
  ignored.
- Fixed monsters that were sometimes left alive after your shot looked like it killed them:
  your shots went straight through them, they stopped shooting, and only abilities could finish
  them off. They can now be shot again a moment later.
- Item tooltips and class descriptions break their lines and paragraphs properly, instead of
  showing stray "\n" marks in the text (a crate's list of rewards is one item per line again).

## 1.2.4 (2026-10-17)
- Enchanted Keys now give the Mystery ST Crate they promise when you open their dungeon, and
  the crate gives you one of the items it lists. Mystery Dyes from the Nexus shop now give a
  dye, and the Mystery ST Chest an ST item. Items the game can't use yet now stay in your
  inventory instead of disappearing.
- Server updates no longer disconnect anyone, in the browser or the desktop game: you move to
  the updated server the next time you change worlds.
- If your connection drops while you play, the game now takes you back to the Nexus by itself
  instead of sending you to the character list (it keeps trying for about two minutes).
- The monsters that got their behaviour in 1.2.3 now drop loot to match: the heroes (Red Demon,
  Phoenix, Oasis Giant, Ghost King, Deathmage) tiered weapons, armor, rings, abilities and
  potions, and their minions potions and the odd low-tier item.

## 1.2.3 (2026-10-17)
- Monsters that never had any behaviour now move, attack and taunt: the Red Demon, the Phoenix
  Lord (which turns into an egg when it dies), the Lich, the Ent Ancient, the Ghost King and the
  Oasis Giant with their minions, the golems, skeletons, mummies and ghosts, the Abyss lava bomb,
  Bonegrind the Butcher and the Beer God, among about 80 others.
- You can now see the Beer God in the high forest: it was invisible, with only its health bar
  showing.
- Smoother walking: your character no longer flickers to standing or shakes by a pixel while
  you walk (most noticeable with the frame rate unlocked), sliding along a wall no longer shakes
  the view, monsters and other players keep walking instead of flickering to standing between
  server updates, and legs move at a pace that matches how fast each character walks, as in
  the original game.
- The mouse pointer no longer stays hidden on the menus after you die or get disconnected while
  the crosshair is showing.
- Randomly built dungeons are shorter: each run now comes out small (3 in 10 runs), medium (6 in
  10) or large (1 in 10, about the size they were before), with shorter corridors in the small
  and medium ones.
- Every dungeon boss now leaves a Realm Portal behind when it dies, and portals that bosses drop
  in a dungeon (the Realm Portal, an Elder dungeon) stay open instead of closing after a while.

## 1.2.2 (2026-10-17)
- Fixed being disconnected from the game with "Overlapped I/O operation is in progress (os
  error 997)" on some Windows PCs.
- The Nexus is rebuilt as the courtyard of a castle, much smaller than before: you arrive by the
  fountains, the realm portals are in the keep's great hall just north, and the shops are in two
  market wards either side behind colonnades. The Vault and guild portals are beside the spawn;
  the arena portals, the Wine Cellar, the class memorial and the shared chests are in the south
  yard.
- Your Vault is now a cellar under the castle, with your chests in its great hall and your gifts
  in the gallery below.
- Halloween has come to the castle: jack-o'-lanterns, green candles, fallen leaves, dead trees
  and a witch's cauldron in the Nexus and your Vault, until the end of the season.
- The server is called Europe in the server list instead of Localhost.
- You no longer sometimes enter the realm right beside the Avatar of the Forgotten King's arena.
- Bosses fought alone have their normal health: the extra health for a group now starts with
  the second player, not the first.
- Dr Terrible (25,000 health, was 55,000) and the Horrific Creation (35,000, was 60,000) in the
  Mad Lab, and the Ghost of Skuld at the end of the Haunted Cemetery (50,000, was 130,000), are
  much quicker to kill. Dr Terrible's and the Creation's armour is a little lower too.
- A crosshair marks where you aim over the world (the pointer hides while it shows). Options,
  Visuals, "Crosshair" turns it off.
- Options has a new Visuals tab for what you see in the world: particles, shadows, health bars,
  speech balloons, shots, damage numbers and the crosshair. Graphics keeps the camera, zoom and
  frame rate.
- New Visuals options: hide other players' pets' shots, hide other players' pets' effects, and
  sliders to make other players and other players' pets see-through (or hide them at 0%).
- The sliders in Options can be dragged: hold the button and slide, instead of clicking where
  you want them.
- Moving looks steadier: the ground and characters stay on whole pixels, so their pixel art no
  longer shimmers or wobbles as the view follows you.

## 1.2.1 (2026-10-16)
- The desktop game now signs in and plays over an encrypted connection (https), like the
  browser version, so your password and what you do in game can't be read on the way to the
  server. Your game switches over by itself when it updates.
- The Native White Demons in the Abyss of Demons now chase you and shoot back instead of standing still.
- Passwords are stored more safely on the server. Your password doesn't change, and nothing
  needs doing.
- After 10 wrong passwords for one account, signing in to it is blocked for 15 minutes, so
  nobody can keep guessing.

## 1.2.0 (2026-10-16)
- Signing in with an email that has no account, or with the wrong password, now stops at the
  sign-in screen with a message. It used to show an empty character list that couldn't play.
- Clearer messages when signing in or creating an account fails: wrong password, unknown
  email, name or email already taken, an email that isn't valid, a password that's too short
  (6 characters at least), or no connection to the server. Long messages now wrap instead of
  running off the screen.
- The sign-in, register and account boxes work like normal text boxes: Ctrl+A, copy, cut and
  paste, undo, the arrow keys, Home and End, Shift to select, Shift+Tab to go back a box, and a
  click puts the cursor where you click. Passwords can't be copied out.
- The game opens on a main menu: Play, Sign in, Register, Options, Changelog and Quit. If you
  stay signed in, it says who you are and Play takes you straight to your characters. Options
  can be changed before you play, and Escape or "Main menu" brings you back to it.
- Play without an account: Play on the main menu starts you as a guest with a name of your own.
  Your characters stay on this computer or browser; Register ("Save progress") at any time
  turns them into a full account, characters, items and fame included. Guests can't buy from
  the Nexus merchants.
- Monsters and other players move smoothly: they no longer stop and start, slide past where
  they are and back, or jump when the server's updates arrive a little late or bunched up.
- Effects that flash "forever" (some monsters' glows) no longer stop at once.
- Less stutter on the server: opening a dungeon no longer freezes the realm (and every dungeon
  opened from it) for up to a second, the server's memory clean-ups no longer pause the whole
  game, and moves and shots in dungeons and vaults are handled at once instead of up to a tenth
  of a second later.
- Pets that look like a boss now fight like it: Bes, Nut, Geb, the Cube God, Limon, Malphas,
  Septavius, Stheno, Thessal, the Grand Sphinx, Horrific Creation and the other boss pets shoot
  that boss's projectiles in its patterns (without its stuns and other effects). Their item
  tooltips show the new damage.
- Less lag around Assassins and thrown items: every poison vial and every thrown object left an
  invisible marker on the map for 25 minutes, and they piled up for everyone nearby. They now
  vanish once the throw lands. Huntress traps land when the throw does.
- Ability tooltips show what the ability does and its numbers for every class: the
  Necromancer's skull, the Huntress's trap, the Mystic's orb, the Sorcerer's scepter, auras,
  boosts, decoys, teleports and the rest, instead of just a code name like "VampireBlast".
- With the frame rate on (L), the ping to the server shows beside it.
- Playing in the browser: a loading screen with a progress bar shows how much of the game is
  left to download. The download is about a third of the size, the game's files load all at
  once, and your browser keeps them, so the next visit starts much faster.

## 1.1.7.1 (2026-10-16)
- The game has moved to its own server at dodmg.com, so it's up even when the old host's PC is
  off. Your client switches over by itself, and your account, characters and vault came along.
- The game has a website, dodmg.com: play straight from your browser, download the desktop
  client, see how many players are online, look up the controls and read every change.

## 1.1.7 (2026-10-16)
- The game is now called Do Damage: the window and the downloads say so. Your settings and
  saved login carry over.
- A new look to match the website: the sign-in and character screens open on a pixel night sky
  over a castle, with the game's name in pixel letters, and every window, button and tooltip,
  in the menus and in the game, is now dark violet with ember-orange buttons.

## 1.1.6 (2026-10-16)
- Server updates and the 2-hourly restart no longer kick anyone. When an update is waiting, a
  chat message says so: you keep playing where you are (dungeons included) and switch to the
  new version the next time you go to the Nexus, or after an hour at the latest.
- The Wine Cellar Key no longer opens the Wine Cellar from anywhere: like a Wine Cellar
  Incantation, it unlocks the portal Oryx 1 leaves behind. The Nexus Bazaar now sells the Wine
  Cellar Incantation (125 fame) instead of the key.
- Using an item where it can't be used (an incantation away from its locked portal, anything
  without enough mana or while trading) no longer makes it vanish from your inventory: it stays
  where it was, and a potion goes back on its stack.

## 1.1.5 (2026-10-16)
- Cloth and dye items (and a few dungeon objects) show their real names instead of codes like "{textiles.Small_Vine_Cloth}".
- The fight against Oryx now goes all the way: when a realm closes you can follow him from his
  Castle through his Chamber (Oryx 1), his Wine Cellar (Oryx 2), the new Oryx's Sanctuary
  (Oryx 3), the Hash Cellar (Oryx 4) and finally the Doomed Cellar (Oryx 5). Each Oryx opens
  the way to the next, and each kill is announced to the whole server.
- Oryx's Sanctuary is a new dungeon: fight through his nobles and his court until the Sanctum's
  gate opens, then face Oryx 3. Get far away when he shouts "KNEEL!", and kill his three
  Protectors at half health.
- Every stage is harder than the one before, with more health, defense and damage, and better
  loot: Oryx 4 and 5 can drop the Oryx set (Ring of Oryx, the Oryx armours, Oryx Tooth Sword
  and more).
- Oryx 1 no longer gets stuck in his second dance, Oryx 2 calls his guards at half health, and
  Oryx 4 and 5 have new fights. Oryx 5 can't be hurt until his Trees of Doom are cut down.
- The Stone Guardians in Oryx's Castle now use their ring attacks (they never fired before), but
  have less health and defense.
- In Oryx's dungeons the quest arrow points at Oryx, and the portals he drops sit beside his loot
  instead of under it. The Realm Portal after each Oryx stays open for two minutes.
- Oryx's loot was rebalanced to rise with each stage: more stat potions, Life and Mana and
  higher-tier gear the further you go. Potion of Oryx and the Oryx set are now real rarities
  (Oryx 3 to 5), and Oryx 3 can drop Oryx's Escutcheon.
- The Oryx set, Doom Poison and Sword of Dark Enchantment now drop in white bags and are announced
  to everyone; Potion of Oryx and Potion of Power drop in the special bag.
- Each Oryx now leaves a locked portal behind. To follow him, someone has to use the right
  incantation beside it: a Wine Cellar Incantation after Oryx 1, an Oryx's Sanctuary Incantation
  after Oryx 2, a Hash Cellar Incantation after Oryx 3 and a Doomed Cellar Incantation after
  Oryx 4. Incantations drop from the stage before (and the Wine Cellar one from several dungeon
  bosses), and the Nexus Bazaar sells the last three. The Hash and Doomed Cellar Incantations no
  longer open their dungeons from anywhere.
- The 30% weekend loot boost only applies on weekends now. It was quietly applied every day,
  so drops on weekdays are a little lower than before.

## 1.1.4 (2026-10-15)
- Assassin poisons work properly: they ignore the monster's defense, deal their full damage over
  the time they list, and can finish a monster off. Before, a poisoned monster could be left
  alive on 0 health. Other abilities that deal damage can now finish monsters off too.
- Poison tooltips show how much damage the poison does, over how long, how wide it spreads and
  what it deals on impact.
- Pets that fired projectiles in Doomed Realms (Kythal, Cookiee, Bess, Nutt, Sphinx, Twilight
  Sparkle and others) shoot their real projectiles again, with their own spreads and rings,
  instead of a thin red line. Their hits count as yours for loot, experience and quests.
- Pet generator tooltips show what the pet does: its damage per second on one enemy and how
  much HP and MP it restores and how often.
- The shared vault chests in the nexus keep what's in them when the server restarts.

## 1.1.3.1 (2026-10-15)
- In the game, your gold and fame show at the top right of the screen again, with the frame
  rate under them.

## 1.1.3 (2026-10-15)
- Walking onto a square you can't stand on (it happened in the Sprite World) no longer
  disconnects you: the server puts you back where you were.
- A Servers screen again: the Servers button on the character screen (or the "Server:" pill under
  your characters) lists the world servers and how full each is. Click one to play on it.

## 1.1.2 (2026-10-15)
- The character list is more compact, fitting up to four characters a row, and scrolls with the
  mouse wheel when you have more than fit on the screen.
- Your fame and gold are back in the top right corner of the character screen.

## 1.1.1 (2026-10-15)
- Rank stars are back. The character screen shows your rank (hover over it to see which colour
  each range of stars earns) and, on each character, its progress toward the next class quest.
- Choosing a class shows its five class quests and how many you have left in total; a class's
  page shows your best level and fame with it and the fame for its next quest.
- In the Nexus and other safe maps your rank shows at the top left, chat messages show the
  speaker's star, and hovering over a nearby player shows their rank.

## 1.1.0 (2026-10-15)
- The game now keeps itself up to date: new versions download in the background while you play and
  switch over the next time you take a portal. No more zips to download.
- A Changelog window (on the character screen, in the Escape menu, or click the version number)
  shows what's new.
- Item tooltips compare with what you're wearing: better numbers in green, worse in red.
- The chat box edits like a normal text box: arrow keys, Home and End, Shift to select, Ctrl+A,
  Ctrl+C, Ctrl+X, Ctrl+V, and Ctrl+Z to undo.
- Under a quest's health bar: the top 3 damage dealers and your own share.
- Status effects show on players and enemies, with sharper icons and their names rising when
  you gain one; drunk, blind, paused and others change the view as they should.
- Other players' names, coloured for your party and guild, with a star for their rank.
- Hover over a nearby player for their details.
- Potions stack up to 6 in the HP and MP slots; drop or double-click a potion to add it.
- The Nexus fountains heal you when you stand by them.
- The realm's name and player count show over the minimap; the mouse wheel zooms the minimap.
- World zoom between 90% and 130%, a frame rate limit and an unlocked frame rate, and a much
  faster game (often over 1000 frames a second).
- Return home goes back to the main menu; settings and your login are kept between versions.
- The delete button on character cards shows its X again.

## 1.0.0 (2026-10-15)
- The first version of the new client for Windows: the whole game, from signing in to trading,
  guilds, the marketplace, sound and options.
