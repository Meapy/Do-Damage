using System;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // A warning, then the hit along the same line: the monster fires `warnProjectile` (a harmless,
    // usually long thin shot) at the nearest player within `range`, and `delayMs` later
    // `hurtProjectile` from the same spot at the same angle, wherever the player has gone. With
    // `offsets` (degrees) each fires once per offset, as a fan of lines. With no cooldown it fires
    // once each time the state is entered.
    // Ported from Exalted Sanctum (AGPL-3.0), where its Sanctuary and Interregnum bosses use it.
    internal class AimedLaser : Behavior
    {
        private readonly float range;
        private readonly int warnProjectile, hurtProjectile, delayMs, coolDownOffset;
        private readonly Cooldown coolDown;
        private readonly double[] offsets;

        private sealed class LaserState
        {
            public int Cool;
            public int Hurt = -1;
            public float Angle;
            public Position From;
        }

        public AimedLaser(double range, int warnProjectile, int hurtProjectile, int delayMs, Cooldown coolDown = new Cooldown(), int coolDownOffset = 0, params double[] offsets)
        {
            this.range = (float)range;
            this.warnProjectile = warnProjectile;
            this.hurtProjectile = hurtProjectile;
            this.delayMs = delayMs;
            this.coolDown = coolDown;
            this.coolDownOffset = coolDownOffset;
            this.offsets = offsets.Length == 0 ? new[] { 0.0 } : offsets;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new LaserState { Cool = coolDownOffset };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not LaserState s)
                state = s = new LaserState { Cool = coolDownOffset };

            if (s.Hurt >= 0)
            {
                s.Hurt -= time.ElapsedMsDelta;
                if (s.Hurt <= 0)
                {
                    s.Hurt = -1;
                    Fire(host, hurtProjectile, s.From, s.Angle);
                }
            }

            if (s.Cool == int.MaxValue)
                return;
            s.Cool -= time.ElapsedMsDelta;
            if (s.Cool > 0)
                return;

            var player = host.AttackTarget ?? host.GetAttackTarget(range);
            if (player == null || host.HasConditionEffect(ConditionEffectIndex.Stunned))
            {
                s.Cool = 200;
                return;
            }

            s.From = new Position(host.X, host.Y);
            s.Angle = (float)Math.Atan2(player.Y - host.Y, player.X - host.X);
            Fire(host, warnProjectile, s.From, s.Angle);
            s.Hurt = delayMs;
            s.Cool = coolDown.CoolDown > 0 ? coolDown.Next(Random) : int.MaxValue;
        }

        private void Fire(Entity host, int projectile, Position from, float angle)
        {
            if (!host.ObjectDesc.Projectiles.TryGetValue(projectile, out var desc))
                return;
            var dmg = EnemyShot.Damage(host, desc, Random);
            foreach (var off in offsets)
                EnemyShot.Fire(host, desc, dmg, from, angle + (float)(off * Math.PI / 180));
        }
    }
}
