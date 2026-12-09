using System;
using System.Collections.Generic;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // Rings of bombs: each volley throws `count` bombs evenly round the monster, one at each of
    // `ranges` tiles out along every direction, and each bursts `delayMs` later for `damage` within
    // `radius` (applying `effect` for `effectMs`). A filling circle marks every landing spot until it
    // bursts. The first direction is `startAngle` degrees and turns `turn` degrees after each volley,
    // so successive rings fall between the last ones. With `aimed`, the ring's first direction
    // points at the nearest player and every bomb lands at that player's distance.
    // It waits for a player within `maxRange`.
    // Ported from Exalted Sanctum (AGPL-3.0), where its realm and Abyss bosses use it.
    internal class BombPattern : Behavior
    {
        private readonly int count, damage, delayMs, effectMs, coolDownOffset;
        private readonly double[] ranges;
        private readonly double startAngle, turn, maxRange;
        private readonly float radius;
        private readonly uint color;
        private readonly ConditionEffectIndex effect;
        private readonly Cooldown coolDown;
        private readonly bool aimed;

        private sealed class PatternState
        {
            public int Cool;
            public double Angle;
        }

        public BombPattern(int count, double[] ranges, double radius, int damage, uint color = 0xffff0000, Cooldown coolDown = new Cooldown(),
            double startAngle = 0, double turn = 0, int delayMs = 1500, ConditionEffectIndex effect = ConditionEffectIndex.Nothing,
            int effectMs = 0, int coolDownOffset = 0, double maxRange = 20, bool aimed = false)
        {
            this.count = Math.Max(1, count);
            this.ranges = ranges;
            this.radius = (float)radius;
            this.damage = damage;
            this.color = color | 0xff000000;
            this.coolDown = coolDown.Normalize();
            this.startAngle = startAngle * Math.PI / 180;
            this.turn = turn * Math.PI / 180;
            this.delayMs = Math.Max(100, delayMs);
            this.effect = effect;
            this.effectMs = effectMs;
            this.coolDownOffset = coolDownOffset;
            this.maxRange = maxRange;
            this.aimed = aimed;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new PatternState { Cool = coolDownOffset, Angle = startAngle };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not PatternState s)
                state = s = new PatternState { Cool = coolDownOffset, Angle = startAngle };

            if (s.Cool > 0)
            {
                s.Cool -= time.ElapsedMsDelta;
                return;
            }

            var player = host.AttackTarget ?? host.GetAttackTarget(maxRange);
            if (player == null || host.HasConditionEffect(ConditionEffectIndex.Stunned))
            {
                s.Cool = 200;
                return;
            }

            var angle = s.Angle;
            var reach = ranges;
            if (aimed)
            {
                angle += Math.Atan2(player.Y - host.Y, player.X - host.X);
                reach = new[] { Math.Sqrt((player.X - host.X) * (player.X - host.X) + (player.Y - host.Y) * (player.Y - host.Y)) };
            }

            var spots = new List<Position>();
            for (var i = 0; i < count; i++)
            {
                var a = angle + i * 2 * Math.PI / count;
                foreach (var r in reach)
                    spots.Add(new Position(host.X + (float)(r * Math.Cos(a)), host.Y + (float)(r * Math.Sin(a))));
            }
            Throw(host, spots);

            s.Angle += turn;
            s.Cool = coolDown.Next(Random);
        }

        private void Throw(Entity host, List<Position> spots)
        {
            var world = host.World;
            var argb = new ARGB(color);
            var from = new Position(host.X, host.Y);
            // the client's arc lasts 1.5 s or a whole number of seconds: drawn only when it lands
            // with the burst, the filling circle alone otherwise
            var arc = delayMs == 1500 || delayMs % 1000 == 0;
            foreach (var at in spots)
            {
                if (arc)
                    world.BroadcastIfVisible(new ShowEffect
                    {
                        EffectType = EffectType.Throw,
                        Color = argb,
                        TargetObjectId = host.Id,
                        Pos1 = at,
                        Pos2 = from,
                        Duration = delayMs == 1500 ? 0 : delayMs / 1000,
                    }, host);
                var spot = at;
                world.BroadcastIfVisible(new ShowEffect
                {
                    EffectType = EffectType.GroundMark,
                    Color = argb,
                    TargetObjectId = host.Id,
                    Pos1 = at,
                    Pos2 = new Position(radius, 0),
                    Duration = delayMs,
                }, ref spot);
            }

            var by = host;
            world.StartNewTimer(delayMs, (w, t) =>
            {
                foreach (var at in spots)
                {
                    var spot = at;
                    w.BroadcastIfVisible(new AoeMessage(at, radius, damage, 0, 0, by.ObjectType, argb), ref spot);
                    w.AOE(at, radius, true, p =>
                    {
                        (p as IPlayer).Damage(damage, by);
                        if (effect != ConditionEffectIndex.Nothing && effectMs > 0
                            && !p.HasConditionEffect(ConditionEffectIndex.Invincible) && !p.HasConditionEffect(ConditionEffectIndex.Stasis))
                            p.ApplyConditionEffect(new ConditionEffect(effect, effectMs));
                    });
                    Turret.HurtAround(w, at.X, at.Y, radius, damage, by, effect, effectMs);
                }
            });
        }
    }
}
