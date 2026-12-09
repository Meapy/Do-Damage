using System;

namespace WorldServer.core.objects
{
    // Wisdom in ability damage. Every class's damaging ability hits harder for its Wisdom, measured
    // against the class's own Wisdom maximum, so a maxed Mechanic (40) gains what a maxed Palemaster
    // (85) does: +30% at the maximum, rising to +37.5% for Wisdom past it from gear and overcap
    // (125% of the maximum, where it stops). Ability shots the attack multiplier already scales
    // (Activate Shoot: quivers, shields, stars, helms; Player.PlayerShoot) take half of it, as the
    // Rust client works it out for the damage it shows (combat.rs, ability_wis_mult).
    //
    // Taken when the ability is used, so a poison, a trap, a summon or a turret keeps what its
    // caster's Wisdom was then. Abilities that only buff, heal or ward keep their own Wisdom
    // scaling (useWisMod, UseWisMod), which this doesn't touch.
    public partial class Player
    {
        public const double WisAbilityDamage = 0.30;
        public const double WisAbilityPastMax = 1.25;

        // the multiplier for `wis` Wisdom on a class whose maximum is `maxWis`; `half` for shots the
        // attack multiplier also scales
        public static double WisAbilityMult(int wis, int maxWis, bool half = false)
        {
            if (wis <= 0 || maxWis <= 0)
                return 1.0;
            var share = Math.Min(wis / (double)maxWis, WisAbilityPastMax);
            return 1.0 + share * (half ? WisAbilityDamage / 2 : WisAbilityDamage);
        }

        private int WisMax =>
            GameServer.Resources.GameData.Classes.TryGetValue(ObjectType, out var c) ? c.Stats[7].MaxValue : 0;

        // this player's multiplier now: Wisdom with its boosts (StatsManager's this[7])
        public double AbilityWisMult(bool half = false) => WisAbilityMult(Stats[7], WisMax, half);

        // an ability's damage with this player's Wisdom in it
        public int AbilityDamage(int damage) => damage <= 0 ? damage : (int)(damage * AbilityWisMult());

        // a summon's or turret's damage percent (Entity.AllyDamagePercent) with Wisdom in it
        private int WisAllyPercent(int percent) => (int)Math.Round(percent * AbilityWisMult());
    }
}
