using System.Collections.Generic;
using System.Linq;
using Shared;
using Shared.resources;
using WorldServer.core.net.stats;

namespace WorldServer.core.objects
{
    // What the Shiny items a player wears do (Shared/resources/ShinyRolls.cs): a weapon's shots
    // (WeaponImprints), an ability's power and mana (RealmEffects, RealmAbilityShot, MpCostOf), and
    // every one's stats (ImprintStats). The Rust client works out the shots and the mana the same way.
    public partial class Player
    {
        // a roll of the item in this slot, in tenths of a percent (ShinyRolls.Damage...), or 0
        private int ShinyAt(int slot, int place) =>
            slot >= 0 && slot < Inventory.Length && Inventory[slot] != null ? Inventory.Data[slot]?.ShinyOf(place) ?? 0 : 0;

        // the stats the worn Shinies add, for BoostStatManager
        private IEnumerable<(StatDataType Stat, int Amount)> ShinyStats()
        {
            for (var slot = 0; slot < 4; slot++)
            {
                if (Inventory[slot] == null || Inventory.Data[slot]?.ShinyStats is not { } stats)
                    continue;
                for (var i = 0; i + 1 < stats.Length; i += 2)
                    yield return ((StatDataType)stats[i], stats[i + 1]);
            }
        }

        // the worn ability's damage (or a percent of it) with its power in it; anything else's as it is
        private int ShinyPowered(Item item, int damage) =>
            item == Inventory[1] ? ShinyRolls.Raise(damage, ShinyAt(1, ShinyRolls.Power)) : damage;

        // the worn ability's effects with its power in them: what they do, not how long, how far or
        // how many
        private IEnumerable<ActivateEffect> ShinyEffects(Item item, int slot, IEnumerable<ActivateEffect> effects)
        {
            var power = slot == 1 && item == Inventory[1] ? ShinyAt(1, ShinyRolls.Power) : 0;
            return power == 0 ? effects : effects.Select(e => e.ScaledTenths(1000 + power)).ToList();
        }
    }
}
