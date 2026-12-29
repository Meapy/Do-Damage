# Elder Mad Lab: the plan

Written 2026-12-27 against `release/2.7.10` (9b71ea2c0), and built the same day; docs/changes/2026-12.md says
how it ended up. The source game
(RaymondsRealm) has no Elder lab to port, so what's new here is ours.

## In short

The Mad Lab after the accident: the same rooms, laid out anew each visit, in tarnished steel under caged
work lamps. Every monster has twice the health and hits harder. Dr Terrible and the Horrific Creation are
the characters players know, drawn at twice the detail, and each gets one new phase. Both can be raised with
a Necromantic Relic, for an item each: a Mechanic's turret and a Monk's fists, two classes no raised boss
has an item for.

World server, account server, client and website redeploy; nobody is disconnected. No Redis migration.

## 1. How the other Elder dungeons change their sprites

Measured from the sheets and `tools/elder/`; the Elder Mad Lab follows the same rules.

| What | Regular | Elder | Raised by a relic |
|---|---|---|---|
| Bosses | 16x16 | The same pose at 32x32 in a 48x48 cell: lit eyes, a little fire, frost or motes, and a small flash at the hand, mouth or weapon as they strike. About 12% taller | The same picture gone grey-brown and cracked, its lights turned to teal soul-fire |
| Monsters | 8x8 or 16x16 | Twice the detail, lit eyes, a few motes, a small strike flash. Single stills are given a walk | None |
| Shots | Shared stock shots | A shot of the dungeon's own for each: three frames, a faint glow, a short wake. Same path and size, and a colour that tells a pattern apart is kept | The dead version: soul-green and grave-violet |
| Floors | One 8x8 tile repeated | A picture several tiles wide (slabs, cracks, small emblems), low contrast, plus six brighter versions round a lamp | None |
| Walls | 8x8 | 16x16 with one motif (moss, embers, a gilt band), dark tops, few of them moving | None |

Three rules learned the hard way:

- **Keep the character.** All-new boss designs were turned down.
- **One modest step.** Full-strength shots, floors and walls were "a bit too much".
- **Never paint the attack.** The picture only faces left or right and shows after the shot, so only a
  small flash goes on it.

Some older Elders (Dreadstump, Malphas, Thessal) look like different characters because Doomed Realms had
its own art for them. The lab has none, so it goes the way of Skuld, Esben and the Colossus: the regular
sprite, lifted.

## 2. The Mad Lab's sprites, one by one

| Thing | What it becomes |
|---|---|
| **Dr Terrible** | Same red hair, shades and coat. Green light in the shades, scorched and stained hem, a flask that glows and flashes as he throws. Still unseen while in his bubble |
| **Horrific Creation** | Same maroon hulk and horns. Its green eye lit, green seeping from two or three stitches, a flash at the claws. Its six pet forms are made finer and otherwise left alone |
| Mini Bot | Magenta dome lit from inside, a spark at the gun |
| Rampage Cyborg | Visor lit; it reddens as it enrages (the fight's own flash stays) |
| Escaped Experiment | Amber eye lit, green drips |
| Enforcer Bot 3000 | Lime lights brighter, small arcs between the shoulders |
| Crusher Abomination | Eye lit, dust at its feet; it still shrinks and grows by the fight's sizes |
| Gas spawners, Green Potion, turret | Finer, with a lit vent, liquid and lens |
| Cage and bubble | Finer; the cage's eyes and the bubble's blink frames stay readable |
| Tesla Coil | A 3D model: it needs its own darker texture, not a sprite |
| Lab, Broken and Grate Floor | Tarnished blue-steel plates, rivets, a drain here and there |
| Power floor | The same plates with dim cable runs |
| Vats | Still plainly green and plainly blue, since they hex and cure. Slow surface, no lamp light on them |
| Lab, Equipment, Window, Glow and Emergency walls | 16x16 panels: pipes, gauges, dark glass, worn hazard stripes. Only the glow walls pulse |
| Breakable and secret walls | Cracked, and different enough from the rest to spot |
| Catwalks, hazard lines, cables | Elder copies too: some 1,800 squares of the sample lab hold one, and at 8x8 they'd clash with the new floor |
| Lamps | A caged amber work lamp in place of the brazier, so the usual warm lit floors fit |
| Portal and key | The lab's own, darker, with the Elder vortex |

**Shots:** a `lab` theme for the 16 stock shots its monsters fire: red gas, green gas, the turret's
fireball, purple and yellow energy, the cyborg's burst, the experiment's spit, two lightnings, the
shockwave, the turrets' star and the Creation's five. Each also gets its raised version.

## 3. The fights

Shared rules, as for every Elder dungeon: health x2, defense +10, damage x1.3, attacks at 3/4 of the
cooldown, double experience, and half the usual extra health per extra player.

| | Regular | Elder |
|---|---|---|
| Dr Terrible | 25,000 / 20 def | 50,000 / 30 def |
| Horrific Creation | 35,000 / 25 def | 70,000 / 35 def |
| Tesla Coil | 600 | **600, kept.** A sample layout has 91 of them, and all must break |

- **Dr Terrible, below 30%: Meltdown.** The alarm goes and he stays out of his bubble. Every few seconds
  three of the four gas spawners flood their quarter of the room, marked on the floor first; the quiet one
  shows the safe quarter, and it moves on each time. It uses only what's in his room.
- **Horrific Creation, below 30%: Overcharged.** It tears down a coil and wears the current. The green vats
  no longer work on it: now you lure its leap into a **blue** vat, which shorts it out and leaves it open.
  All three versions of its room have green vats on one side and blue on the other, so the fight crosses over.
- **Raised:** each gets two signature phases on top of the common ones. The raised Creation can be hurt all
  along except as it charges, as in the Arena, or its phases would stall while nobody can touch it.

## 4. Way in and rewards

- **Portal:** Dr Terrible leaves it half the time, as other dungeons' bosses do. Empowered monsters that open
  the Mad Lab in a realm open the Elder one by themselves once it's in `ElderPortals`.
- **Key:** Elder Lab Key, 30 gold (as the Elder Abyss and Ice Cave), and 1% from both bosses.
- **Drops:** the regular loot, its four untiered items half again as often, a Potion of Max Wisdom from each boss
  at the usual Elder rate, T13 weapons and T14 armor at 10% (as the Elder Ice Cave), Necromantic Relics.
- **Raised drops, 1.5%:** a Mechanic turret from Dr Terrible and Monk fists from the Creation. I'd settle
  what they do with you before drawing them.
- **Elder Conqueror** would ask for this dungeon too, so a living character who has every other one needs it.

## 5. Build order

1. **Sprites to look at first.** Dr Terrible, the Creation, two monsters, one floor, one wall and three shots,
   shown beside the regular ones. Nothing else starts until you like them.
2. **The dungeon.** Elder tiles, monsters and map from `make_elder.py`; world, portal and key; the shared
   behaviours; `MadLabWorld` for both labs. Playable end to end, without the new phases.
3. **The rest of the art.** Every monster, wall, prop and shot.
4. **The two new phases**, loot, key shop, fame, Collection, community pools.
5. **Raising them:** the two bosses, four signature phases, two items.
6. **Finish:** wiki, translations, changelog, SETUP-LOCAL.md, PR-BODY.md, one run on an isolated stack, then into
   whichever release branch is open.

Steps 1 to 4 make a complete dungeon that can ship alone; step 5 can follow in a later version.

## 6. Traps in the code

- **`make_elder.py` rewrites every Elder dungeon.** Run it unchanged first and compare. If that alone changes
  files, find out why before adding the lab. `ManorVault.xml` names some sprites by hand: check it after.
- **`build_resurrection.py` still rewrites hand-tuned items:** take only the new entries from its run.
- **Vats are matched by exact name** (`VatHex.InVat`, `OnGround("Lab Bad Vat")`). They need the Elder names, and
  no lamp may light one ("... Lit 3" would stop it hexing or curing) or stand in one. `PlaceBraziers` allows both
  today, and its brazier is a constant.
- **The cages' cap of ten** counts names starting "Dr Terrible ". "Elder Dr Terrible ..." wouldn't count, and
  the room would fill without end.
- **Names written into the code:** the gas spawners, cage, bubble, potion, turret and released monsters in
  `LabFights.cs`; coil and Creation in `MadLabWorld.cs`. One helper for the Elder name, as `BeachzoneWorld` has.
- **`BehaviorDb.Lab.cs`** becomes one builder for both labs, with `.Init(E("..."))`: `make_elder.py` looks for
  that form to copy the cages and the vats' Hexxer and DeHexxer.
- **Generated layout:** `MadLabWorld` calls `MadLabLayout` itself, so it must call `RoomLayouts.ToElder` between
  generating and `ToTiles`. `ROOM_SOURCES` needs the lab's two files, or tiles missing from the sample map get
  no Elder copy.
- **The Tesla Coil** must stay out of `monsters.py`, which would put a 48x48 sprite on a 3D model.
- **The Horrific Creation is no quest, and must stay none until raised.** A dungeon counts as cleared once no
  quest boss is left (`World.BossDied`). As a quest it would hold back the clear until every coil is broken, so
  mark only its raised form, not the Elder one through `ELDER_QUESTS`.
- **Dr Terrible has no group scaling** (`ScaleHP2`). The Elder one needs it.
- **`FameStats.Tracked`:** only ever add at the end.

## 7. Files

- **Tools:** `make_elder.py`; `tools/elder/` (`originals.json`, `originals_small.json`, `dungeons.json`,
  `looks.py`, `monsters.py`, `drawn/bosses.py`, `small.py`, `shots.py`, `floors.py`, `walls.py`);
  `build_resurrection.py`, `build_collection.py`, `build_wiki.py`, `wiki_data.py`, `gen_rs_manifest.py`.
- **Server:** `BehaviorDb.Lab.cs`, `LabFights.cs`, `MadLabWorld.cs`, `WorldManager.cs`, `RoomLayouts.cs`,
  `ElderPortals.cs`, `FameStats.cs`, `MerchantLists.cs`, `EmpoweredSignatures.cs`, `Player.RelicPowers.cs`.
- **Data, both copies of each XML:** `CustomObjects.xml`, `DoomedRealmsWorlds.xml`, `ElderGrounds.xml`,
  `ElderObjects.xml`, `ElderShots.xml`, `Resurrection.xml`; `community.json`, `collection.json`,
  `resurrection.json`; `worlds/Doomed/Elder Mad Lab.jm`.
- **Client:** the sheets and manifest, any new effects, ten `lang/*.json`.

## 8. How it's checked

- `MadLabTests.LayoutsAreWhole` for the Elder lab too: 40 layouts, everything reachable, every monster its
  Elder copy, no vat lit, no lamp in a vat.
- `ElderDungeonsTests`: portal, key, Potion of Max, each boss's new phase in the Elder only, raised drops.
- The cages' cap holds in the Elder room (new test).
- `PortalSourcesTests`, `BehaviorStatesTests`, `GroupScalingTests`, the client's tests, the wiki build.
- In game, one run on an isolated stack, only for what tests can't show: how it looks, whether Meltdown's safe
  quarter reads in time, and the blue vat catching the leap.
