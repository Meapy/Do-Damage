using System;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // On entering its state the monster dashes in a straight line through its spawn point to
    // `beyond` tiles past it, taking `durationMs`, and every `everyMs` on the way fires
    // `projectile` out of both its sides, leaving a wall of shots behind it. Once across it stands
    // until the state is entered again. Ported from Exalted Sanctum's Malphas (AGPL-3.0).
    internal class DashAcross : CycleBehavior
    {
        private readonly float beyond;
        private readonly int durationMs, everyMs, projectile;

        private sealed class DashState
        {
            public float FromX, FromY, ToX, ToY;
            public double Angle;
            public int Ms, Shots;
        }

        public DashAcross(double beyond, int durationMs, int projectile, int everyMs = 200)
        {
            this.beyond = (float)beyond;
            this.durationMs = Math.Max(100, durationMs);
            this.projectile = projectile;
            this.everyMs = Math.Max(100, everyMs);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var home = host.SpawnPoint ?? new Position(host.X, host.Y);
            double dx = home.X - host.X, dy = home.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            var a = d < 0.5 ? Random.NextDouble() * 2 * Math.PI : Math.Atan2(dy, dx);
            state = new DashState
            {
                FromX = host.X,
                FromY = host.Y,
                ToX = home.X + (float)(Math.Cos(a) * beyond),
                ToY = home.Y + (float)(Math.Sin(a) * beyond),
                Angle = a,
            };
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not DashState s || s.Ms >= durationMs)
            {
                Status = CycleStatus.Completed;
                return;
            }
            Status = CycleStatus.InProgress;
            s.Ms = Math.Min(durationMs, s.Ms + time.ElapsedMsDelta);
            var t = (float)s.Ms / durationMs;
            host.ValidateAndMove(s.FromX + (s.ToX - s.FromX) * t, s.FromY + (s.ToY - s.FromY) * t);

            if (!host.ObjectDesc.Projectiles.TryGetValue(projectile, out var desc))
                return;
            while (s.Shots * everyMs <= s.Ms)
            {
                s.Shots++;
                var dmg = EnemyShot.Damage(host, desc, Random);
                // both sides at once: two shots half a turn apart
                EnemyShot.Fire(host, desc, dmg, new Position(host.X, host.Y), (float)(s.Angle + Math.PI / 2), (float)Math.PI, 2);
            }
        }
    }
}
