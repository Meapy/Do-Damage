using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // The Ivory Wyvern's helpers the fight table cannot hold: the throws, the
    // guard statues, the support statue's cycle, the Mirror Wyverns and Limoz's parallel lines. They follow the Wyvern by its HP share,
    // which stops on every 10 % mark (BehaviorDb.LairOfDraconisWyvern.cs).
    internal static class LodWyvern
    {
        // the death line's share
        internal const double DeathBelow = 0.035;

        /// <summary>The Wyvern's HP share, or -1 when it is not in the world.</summary>
        internal static double Share(DraconisWorld w)
        {
            var e = w.TheWyvern as Enemy;
            if (e == null || e.World != w || e.MaxHealth <= 0) return -1;
            return (double)e.Health / e.MaxHealth;
        }

        internal static void Throw(DraconisWorld w, Entity by, string name, float fromX, float fromY, float toX, float toY, EffectType effect)
        {
            w.Thrown(by, effect == EffectType.Throw ? null : name, 0xFFFFFF, fromX, fromY, toX, toY, 1600);
            if (name != null) w.Later(1600, () => w.Add(name, toX, toY));
        }

        /// <summary>The picture of a throw only (the barrier's souls: the world adds them, DraconisWorld.RaiseBarrier).</summary>
        internal static void ThrowPicture(DraconisWorld w, Entity by, string name, float toX, float toY) =>
            w.Thrown(by, name, 0xFFFFFF, by.X, by.Y, toX, toY, 1600);
    }

    /// <summary>A barrier's Ivory Soul round its guard statue: from the statue's middle out
    /// to radius 1.0 at 2.5 tiles a second (0.5 at +0.2 s, 1.0 at +0.4 s), turning from east anticlockwise on screen at 2.5 tiles a
    /// second (142-143 degrees a second measured, one turn in 2.4-2.5 s) until it goes.</summary>
    internal class LodIvoryOrbit : Behavior
    {
        private const double Radius = 1.0, Speed = 2.5;

        private sealed class S { public float X, Y; public double Ms; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S;
            if (s == null) state = s = new S { X = host.X, Y = host.Y };
            s.Ms += time.ElapsedMsDelta;
            double t = s.Ms / 1000.0, r = Math.Min(Radius, Speed * t), a = -Speed / Radius * t;
            host.Move(s.X + (float)(Math.Cos(a) * r), s.Y + (float)(Math.Sin(a) * r));
        }
    }

    /// <summary>The Wyvern's looks by its Presentation styles: born, SetAlt1 to SetAlt4 0.2 s apart and no style
    /// at +0.8 s; its death line, then SetAlt5 to SetAlt8 0.2 s apart from +5.5 s, the gold statue
    /// (SetAlt8, lairOfDraconisObjects16x16 0x63) kept to its end.</summary>
    internal class LodWyvernLook : Behavior
    {
        private const int GoldFromMs = 5500;

        private sealed class S { public double Born; public double Dying = -1; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S ?? new S();
            state = s;
            int dt = time.ElapsedMsDelta;
            if (s.Born < 1000)
            {
                s.Born += dt;
                int step = (int)(s.Born / 200);
                host.Look(step < 4 ? "SetAlt" + (step + 1) : "");
            }
            object o;
            if (s.Dying < 0 && host.StateStorage.TryGetValue(LodFight.PhaseKey, out o) && "dying".Equals(o)) s.Dying = 0;
            if (s.Dying < 0) return;
            s.Dying += dt;
            if (s.Dying >= GoldFromMs) host.Look("SetAlt" + (5 + Math.Min(3, (int)((s.Dying - GoldFromMs) / 200))));
        }
    }

    /// <summary>A guard Ivory Statue: while hittable (a barrier) its five of b0 25 apart at the player every 1.4 s; under 40
    /// % it is done (DraconisWorld.GuardDown: Invincible again, its soul gone).</summary>
    internal class LodIvoryGuard : Behavior
    {
        private static readonly LodVolley Shot = new LodVolley { Id = 0, Count = 5, Gap = 25, PeriodMs = 1400 };

        private sealed class S { public double Clock; public LodFight.Run Run = new LodFight.Run(); }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.World as DraconisWorld;
            if (e == null || w == null) return;
            var s = state as S;
            if (s == null)
            {
                state = s = new S();
                e.HpFloor = 1;
            }
            if (e.HasConditionEffect(ConditionEffectIndex.Invincible))
            {
                s.Clock = 0;
                s.Run = new LodFight.Run();
                return;
            }
            if (e.Health < e.MaxHealth * 0.4)
            {
                w.GuardDown(e);
                return;
            }
            s.Clock += time.ElapsedMsDelta;
            LodFight.Volley(host, w, s.Run, Shot, s.Clock, time);
        }
    }

    /// <summary>The support statue (the fourth-killed's): from 6.0 s after its birth (7.0 s after the Wyvern's) a 24 s cycle
    /// of three 8 s parts, to the Wyvern's death line.</summary>
    internal class LodIvorySupport : Behavior
    {
        private readonly LodVolley[] volleys;

        public LodIvorySupport(params LodVolley[] volleys)
        {
            this.volleys = volleys;
        }

        private sealed class S { public double Ms; public LodFight.Run Run = new LodFight.Run(); }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null) return;
            var s = state as S ?? new S();
            state = s;
            s.Ms += time.ElapsedMsDelta;
            if (s.Ms < 6000) return;
            double share = LodWyvern.Share(w);
            if (share <= LodWyvern.DeathBelow) return;
            foreach (var v in volleys) LodFight.Volley(host, w, s.Run, v, s.Ms - 6000, time);
        }
    }

    /// <summary>A Mirror Wyvern: Invulnerable from birth to removal. 70-60 % on its corner, its White Shot at the player
    /// every 0.6 s; 60-50 % from 3 s after the mark round the altar at radius 5 (46 degrees a second, the souls' way), its
    /// White Blast every 0.2 s in its corner's fixed direction (SE 90, SW 180, NW 270, NE 0); 50-40 % wandering 4-16 tiles
    /// from the altar, three White Shots 20 apart every 2.0 s, and its line 1.0 s in. The Wyvern removes it at 40
    /// %.</summary>
    internal class LodMirrorWyvern : Behavior
    {
        private const string Line = "Run little hero, as fast as you can!";
        private static readonly LodVolley Stand = new LodVolley { Id = 0, PeriodMs = 600 };   // every 0.4-0.8 s, mostly aimed
        private static readonly LodVolley Wander = new LodVolley { Id = 0, Count = 3, Gap = 20, PeriodMs = 2000 };

        private sealed class S
        {
            public int Band = -1;
            public double Clock, Angle = double.NaN;
            public LodFight.Run Run = new LodFight.Run();
            public LodVolley Blast;
            public float ToX, ToY;
            public bool Said;
        }

        private static Random random => Random; // Behavior's thread-static one: worlds tick in parallel

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null) return;
            var s = state as S;
            if (s == null)
            {
                state = s = new S();
                host.SetCondition(ConditionEffectIndex.Invulnerable, true);
                int sx = Math.Sign(host.X - DraconisWorld.AltarX), sy = Math.Sign(host.Y - DraconisWorld.AltarY);
                double dir = sx > 0 ? (sy > 0 ? 90 : 0) : (sy > 0 ? 180 : 270);
                s.Blast = new LodVolley { Id = 1, PeriodMs = 200, Aim = LodAim.Fixed, Angle = dir };
            }
            double share = LodWyvern.Share(w);
            int band = share > 0.6 ? 4 : share > 0.5 ? 5 : share > 0.4 ? 6 : 0;
            if (band != s.Band)
            {
                s.Band = band;
                s.Clock = 0;
                s.Run = new LodFight.Run();
                s.Angle = double.NaN;
                Pick(s);
            }
            int dt = time.ElapsedMsDelta;
            s.Clock += dt;
            switch (band)
            {
                case 4:
                    LodFight.Volley(host, w, s.Run, Stand, s.Clock, time);
                    break;
                case 5:
                    // before the circle: as on its corner
                    if (s.Clock < 3000)
                    {
                        LodFight.Volley(host, w, s.Run, Stand, s.Clock, time);
                        break;
                    }
                    if (double.IsNaN(s.Angle)) s.Angle = Math.Atan2(host.Y - DraconisWorld.AltarY, host.X - DraconisWorld.AltarX);
                    s.Angle += 46 * Math.PI / 180 * dt / 1000.0;
                    // in to the circle at 8 tiles a second
                    LodFight.Toward(host, DraconisWorld.AltarX + (float)(Math.Cos(s.Angle) * 5), DraconisWorld.AltarY + (float)(Math.Sin(s.Angle) * 5),
                        8.0 * dt / 1000.0);
                    LodFight.Volley(host, w, s.Run, s.Blast, s.Clock, time);
                    break;
                case 6:
                    if (!s.Said && s.Clock >= 1000)
                    {
                        s.Said = true;
                        w.Say(host, DraconisWorld.NameOf(host), Line);
                    }
                    // 3 tiles a second to a new spot 4-16 tiles from the altar
                    double dx = s.ToX - host.X, dy = s.ToY - host.Y;
                    if (dx * dx + dy * dy < 0.25) Pick(s);
                    LodFight.Toward(host, s.ToX, s.ToY, 3.0 * dt / 1000.0);
                    LodFight.Volley(host, w, s.Run, Wander, s.Clock, time);
                    break;
            }
        }

        private static void Pick(S s)
        {
            double a = random.NextDouble() * 2 * Math.PI, r = 4 + random.NextDouble() * 12;
            s.ToX = DraconisWorld.AltarX + (float)(Math.Cos(a) * r);
            s.ToY = DraconisWorld.AltarY + (float)(Math.Sin(a) * r);
        }
    }

    /// <summary>Limoz killed second, 90-80 %: 0.2 s after each star (every 0.8 s) three parallel Green Spines (b11) 1.8 tiles
    /// apart at the player and the other way, and three of b11 15 apart both ways. The three-wide lines are beyond a fight
    /// table's volley. The fans' direction was never aimed and is not decoded.</summary>
    internal class LodWyvernParallel : Behavior
    {
        private sealed class S { public double Clock = -1, Next; }

        private static Random random => Random; // Behavior's thread-static one: worlds tick in parallel

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.World as DraconisWorld;
            if (e == null || w == null) return;
            var s = state as S ?? new S();
            state = s;
            double share = e.MaxHealth > 0 ? (double)e.Health / e.MaxHealth : 0;
            if (w.Second != LodDragon.Limoz || share <= 0.8 || share > 0.9)
            {
                s.Clock = -1;
                return;
            }
            if (s.Clock < 0)
            {
                s.Clock = 0;
                s.Next = 200;
            }
            s.Clock += time.ElapsedMsDelta;
            if (s.Clock < s.Next) return;
            s.Next += 800;
            var p = host.GetNearestEntity(15, null) as Player;
            if (p == null) return;
            double a = Math.Atan2(p.Y - host.Y, p.X - host.X);
            float ox = (float)(-Math.Sin(a) * 1.8), oy = (float)(Math.Cos(a) * 1.8);
            foreach (double dir in new[] { a, a + Math.PI })
                for (int k = -1; k <= 1; k++)
                    LodShot.Fire(host, 11, host.X + ox * k, host.Y + oy * k, dir * 180 / Math.PI);
            double fan = random.Next(360);
            LodShot.Fire(host, 11, host.X, host.Y, fan, 3, 15);
            LodShot.Fire(host, 11, host.X, host.Y, fan + 180, 3, 15);
        }
    }
}
