using System;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // A spiral or a sweep that belongs to each monster: every volley of `count` shots (`shootAngle`
    // degrees apart, evenly round the circle by default) is centred on an angle that starts at
    // `startAngle` when the state is entered and turns `turn` degrees after each volley. Unlike
    // Shoot's rotateAngle, two monsters of a kind keep spirals of their own, and a new phase starts
    // the spiral again.
    // - randomEach: each volley at a random angle instead (a rotating burst with no pattern).
    // - scatter: each shot at a random angle; with aimCone (degrees) within that much either side
    //   of the nearest player (a shotgun spray).
    // - aimed: the volley centred on the nearest player, plus the turn so far (a sweep that follows).
    // - unseen: fires with nobody in range (a room's hazard); otherwise it waits for a player.
    // Formations side by side are ShootFormation's.
    // Ported from Exalted Sanctum (AGPL-3.0).
    internal class ShootTurning : CycleBehavior
    {
        private readonly float radius;
        private readonly int count;
        private readonly double shootAngle, startAngle, turn, aimCone;
        private readonly int projectileIndex, coolDownOffset;
        private readonly Cooldown coolDown;
        private readonly bool scatter, randomEach, aimed, unseen;

        private sealed class TurnState
        {
            public int Cool;
            public double Angle;
        }

        public ShootTurning(double radius, int count = 1, double? shootAngle = null, int projectileIndex = 0, double startAngle = 0,
            double turn = 0, Cooldown coolDown = new Cooldown(), int coolDownOffset = 0, bool scatter = false, double aimCone = 0,
            bool randomEach = false, bool aimed = false, bool unseen = false)
        {
            this.radius = (float)radius;
            this.count = Math.Max(1, count);
            this.shootAngle = count == 1 ? 0 : (shootAngle ?? 360.0 / count) * Math.PI / 180;
            this.projectileIndex = projectileIndex;
            this.startAngle = startAngle * Math.PI / 180;
            this.turn = turn * Math.PI / 180;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            this.scatter = scatter;
            this.aimCone = aimCone * Math.PI / 180;
            this.randomEach = randomEach;
            this.aimed = aimed;
            this.unseen = unseen;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new TurnState { Cool = coolDownOffset, Angle = startAngle };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not TurnState s)
                state = s = new TurnState { Cool = coolDownOffset, Angle = startAngle };

            Status = CycleStatus.InProgress;
            if (s.Cool > 0)
            {
                s.Cool -= time.ElapsedMsDelta;
                return;
            }

            var target = host.AttackTarget ?? host.GetAttackTarget(radius);
            if (host.HasConditionEffect(ConditionEffectIndex.Stunned) || target == null && !unseen)
            {
                s.Cool = 200;
                return;
            }
            if (!host.ObjectDesc.Projectiles.TryGetValue(projectileIndex, out var desc))
            {
                s.Cool = coolDown.Next(Random);
                return;
            }

            var dmg = EnemyShot.Damage(host, desc, Random);
            var from = new Position(host.X, host.Y);
            var shots = EnemyShot.Shots(host, count);

            if (scatter)
            {
                var aim = target != null ? Math.Atan2(target.Y - host.Y, target.X - host.X) : 0;
                for (var i = 0; i < shots; i++)
                {
                    var a = aimCone > 0 && target != null
                        ? aim + (Random.NextDouble() * 2 - 1) * aimCone
                        : Random.NextDouble() * 2 * Math.PI;
                    EnemyShot.Fire(host, desc, dmg, from, (float)a);
                }
            }
            else
            {
                if (randomEach)
                    s.Angle = Random.NextDouble() * 2 * Math.PI;
                var centre = s.Angle + (aimed && target != null ? Math.Atan2(target.Y - host.Y, target.X - host.X) : 0);
                var first = centre - shootAngle * (shots - 1) / 2;
                EnemyShot.Fire(host, desc, dmg, from, (float)first, (float)shootAngle, shots);
                s.Angle += turn;
            }

            s.Cool = coolDown.Next(Random);
            Status = CycleStatus.Completed;
        }
    }
}
