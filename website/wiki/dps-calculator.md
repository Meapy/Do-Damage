---
title: DPS calculator
nav: 21
section: Equipment
icon: Dirk of Cronus
summary: RotMG DPS calculator: pick a class, weapon, gear, stats and target defense to see your damage a second, and how every other weapon compares.
head: RotMG DPS calculator: damage by class and weapon
shot: characters
blurb: Your damage a second, with any class, weapon and target.
---
Pick your **class**, your **weapon** and what you're **fighting**. That's all you need: it takes your
stats as maxed until you change them.

{{gen:dps-calculator}}

## Which weapon does the most damage?

Your class's weapons, best first, with the rest of your setup as it is above. **Click one to use it.**

{{gen:dps-weapons}}

## The best weapon for each class

Each class at its highest **Attack** and **Dexterity**, wearing only the weapon, against a monster
with **50 defense** standing 3 tiles away: its highest tiered weapon, and the one that does the most
damage of all.

{{gen:dps-best}}

## How DPS is worked out

1. **Attack** multiplies each shot's damage by 0.5 + 1.5 × Attack ÷ 75. That's ×2 at 75 Attack.
2. **Defense** is taken off every shot, not every volley. A shot always does at least a tenth of its
   damage, and one that ignores defense does all of it.
3. **Dexterity** gives you 1.5 + 6.5 × Dexterity ÷ 75 volleys a second, times the weapon's rate of
   fire. That's 8 a second at 75 Dexterity.
4. **Distance** decides how many shots of a volley hit. A shot hits if it passes within half a tile of
   the monster's middle, however big it looks, so shots that spread out miss from further away.
5. **DPS** is the average damage of a shot × shots that hit × volleys a second.

{{gen:dps-example}}

**Damaging** makes every shot do 25% more before defense, and **Berserk** makes you fire 25% faster.
On the monster, **Armor Broken** takes its defense to 0, **Exposed** takes 20 more off it, even below
0, and **Cursed** makes it take 25% more damage.

## Attack or Dexterity?

**Dexterity** raises your DPS by the same share whatever you shoot at. **Attack** counts for more the more
defense the monster has, because defense is taken off after it, and it matters most for weapons with
many weak shots. The calculator shows what one more point of each would give you.

## What isn't counted

- Shots you miss: you're taken to aim as well as you can at one monster that stands still. Shots that
  weave count as if they flew straight, and extra enemies hit by shots that pierce aren't added.
- Your ability, your pet, and weapons' own powers, such as bleeding or a burst on a kill.
- Imprints, Shiny rolls, corruption and the Realmforge.
- A boss's extra health when more players fight it. The time to beat one is for you alone, hitting it
  the whole fight.

## Does it work for the official game?

The Attack and Dexterity formulas are the same as in Realm of the Mad God itself, so choose **One that
isn't listed** as your weapon and type in its own damage, shots and rate
of fire. The weapons, gear and bosses on the lists
are Do Damage's, a [RotMG private server](../) you can play free in your browser, and theirs can have
other numbers.

> To test it in the game, shoot the **Training Dummy** in your [vault](vault.html): it tells you your
> damage a second.
