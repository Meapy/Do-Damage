using Shared.resources;
using System;
using WorldServer.core.worlds;

namespace WorldServer.core.objects
{
    public partial class Player
    {
        private int _newbiePeriod;
        // a new player just come into the realm, still where they arrived (GuideRules.ArrivalStandMs)
        private int _standMs;
        private float _standX, _standY;

        public bool IsVisibleToEnemy(bool ignoreInvisible = false)
        {
            if (Ghost)
                return false;

            if (_newbiePeriod > 0)
                return false;

            if (HasConditionEffect(ConditionEffectIndex.Paused))
                return false;

            if (!ignoreInvisible && HasConditionEffect(ConditionEffectIndex.Invisible))
                return false;

            if (IsHidden)
                return false;
            return true;
        }

        internal void ResetNewbiePeriod() => _newbiePeriod = 3000;

        private bool CanRegenerateHealth() => !(HasConditionEffect(ConditionEffectIndex.Bleeding) || HasConditionEffect(ConditionEffectIndex.Sick));
        // none while a ninja star is held, nor while the Scroll of the Ka's clones are out (they drink
        // it, Player.DuatPowers.cs)
        private bool CanRegenerateMana() => !(HasConditionEffect(ConditionEffectIndex.Quiet) || HasConditionEffect(ConditionEffectIndex.NinjaSpeedy) || _ka.Count > 0);

        // a held ninja star drinks 10 mana a second, and stops once there's none. Mana used to go past
        // 0 here (Quiet had just emptied it, or a slow tick took 2 from the last 1), and below 0 the
        // star neither stopped nor could be let go: UseItem refused the release for want of mana
        internal void DrainHeldStar(float seconds)
        {
            if (!HasConditionEffect(ConditionEffectIndex.NinjaSpeedy))
                return;
            Mana -= (int)(10 * seconds);
            if (Mana <= 0)
                RemoveCondition(ConditionEffectIndex.NinjaSpeedy);
        }

        private void HandleEffects(ref TickTime time)
        {
            if (Client == null || Client.Account == null)
                return;
            
            // a plane walk waits until we've been seen for a moment (Player.UseItem.cs)
            if (HasConditionEffect(ConditionEffectIndex.Invisible))
                _lastInvisibleAt = Environment.TickCount64;

            if (HasConditionEffect(ConditionEffectIndex.Quiet) && Mana > 0)
                Mana = 0;

            if (HasConditionEffect(ConditionEffectIndex.Bleeding) && Health > 1)
            {
                Health -= (int)(20 * time.DeltaTime); // 20 per second
                if (Health < 1)
                    Health = 1;
            }

            DrainHeldStar(time.DeltaTime);

            // Nocthul's Brush paints where they run (Player.CruciblePowers.cs)
            BrushPaint(ref time);

            if (HasConditionEffect(ConditionEffectIndex.ManaDeplete))
            {
                var abil = Inventory[1];
                if (abil != null)
                    Mana -= (int)(abil.ManaCostPerSecond * time.DeltaTime);
                // out of mana: the held ability stops (the Crystal Shield's invulnerability lasted
                // until the key was let go)
                if (abil == null || Mana < abil.ManaCostPerSecond)
                {
                    RemoveCondition(ConditionEffectIndex.ManaDeplete);
                    if (_heldAbilityEffect is ConditionEffectIndex held)
                        RemoveCondition(held);
                    _heldAbilityEffect = null;
                }
            }

            // Inspired: shots fly a quarter faster and further, more in a Bard's Resonance
            // (Player.Ballad.cs)
            if (HasConditionEffect(ConditionEffectIndex.Inspired))
                SpeedMult = InspiredSpeed + Resonance;
            else
                SpeedMult = 100;

            // (where they stand isn't set yet as they come in: on the first tick)
            if (float.IsNaN(_standX))
                (_standX, _standY) = (X, Y);
            if (_standMs > 0)
                _standMs = Math.Abs(X - _standX) + Math.Abs(Y - _standY) < 0.5f ? _standMs - time.ElapsedMsDelta : 0;
            else if (_newbiePeriod > 0)
            {
                _newbiePeriod -= time.ElapsedMsDelta;
                if (_newbiePeriod < 0)
                    _newbiePeriod = 0;
            }

            if (_canTpCooldownTime > 0)
            {
                _canTpCooldownTime -= time.ElapsedMsDelta;
                if (_canTpCooldownTime <= 0)
                    _canTpCooldownTime = 0;
            }
        }
    }
}
