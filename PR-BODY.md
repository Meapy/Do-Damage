Release 2.6.12: the Frozen Court's moving floors slower and easier to see. Deploys the world server, client and website; nobody is disconnected.

## For players

### Dungeons
- **The Frozen Court's floors, slower and easier to see:** every moving floor that hurts in the Ice Tomb's last fight travels about 30% slower, so there is more time to get out of its way or through its gaps. The Avalanche is now violet, the Blizzard deep blue and the Permafrost dark teal: none of them fades into the hall's pale marble or its snowflake any more.

## Details

### The Frozen Court's floors
- **What and why:** the moving floors were too fast, and the white Avalanche and Blizzard (and the pale Permafrost, beside the cyan sigil) were hard to see. Speeds down about 30%: Avalanche rings 5 to 3.5 squares/s, Aurora arms 15 to 10.5 deg/s, Blizzard 3.5 to 2.5, Calving arms 14 to 10 and rings 4.5 to 3.2, fissure growth 70 to 100 ms a square, Permafrost walls 1.4 to 1.0, the Shattered Lake's floe 1.0 to 0.7. Each pattern's `everyMs` grew to match, so rings and walls are spaced as before; the Blizzard turn lasts 16 s (14) so its first sweep still crosses the hall. Warning times, damage, and the Frozen Hours, Polar Night and Hailstorm are unchanged.
- **Files:** `source/WorldServer/logic/db/BehaviorDb.IceTomb.cs`, `tools/ice_tomb/art.py`, `tools/build_ice_tomb.py`, regenerated `IceTombGrounds.xml` (both copies, minimap colours only) and `IceTomb8x8.png` (no cell moved), the changelog, `website/wiki/dungeons.md`, `SETUP-LOCAL.md`.
- **Deploys:** world server (speeds) and client (art). Nobody is disconnected; an older client shows the old colours. Redis: nothing.
- **Not done:** not fought in game; the speeds may want tuning after a run.

## Checks

- Frozen Court floors: `dotnet test` (IceTomb, BehaviorStates, ElderDungeons, ArenaSeason2: 114 passed); the hazard tiles rendered on the hall's marble, sigil and rim before and after; `build_ice_tomb.py` rerun changes only the grounds' XML and the 8x8 sheet.
