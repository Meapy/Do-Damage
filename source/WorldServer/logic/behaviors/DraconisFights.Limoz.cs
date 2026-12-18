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
    // Limoz the Veridian Dragon's minions and what his table cannot say: the Abundant Shields he throws and moves (orbits,
    // the fourth wave's excursions, leaving by self-chase or by his throw), the Shield Projectiles, the Shot Spawner and the
    // Soul Shards. His phase comes from the table's OnEntry (DraconisWorld.LimozEnter). Times in ms, angles in degrees (east
    // 0, south 90).

    internal static class LimozFx
    {
        internal const string Shield = "LOD Abundant Shield", Shield2 = "LOD Abundant Shield 2", Shot = "LOD Abundant Shield Projectile",
            Shard = "LOD Veridian Soul Shard", Spawner = "LOD Limoz Shot Spawner";

        /// <summary>Every Veridian Soul Shard alive flashes white twice with the dragon's P3 and P5 cues.</summary>
        internal static void FlashShards(DraconisWorld w)
        {
            ushort type = w.Type(Shard);
            foreach (var s in w.Enemies.Values.Where(x => x.ObjectType == type).ToList()) LodShot.Flash(s, 0.5f, 2, 0xFFFFFFFF);
        }

        /// <summary>The thrown object's picture flying from one spot to the other for so many seconds.</summary>
        internal static void Throw(Entity from, float toX, float toY, float fromX, float fromY, float seconds, string picture) =>
            (from.World as DraconisWorld)?.Thrown(from, picture, 0xFFFFFF, fromX, fromY, toX, toY, (int)(seconds * 1000));

        /// <summary>A Shield Projectile thrown at the player's spot; it
        /// appears where the throw lands 1.0 s later.</summary>
        internal static void ThrowShot(Entity dragon, DraconisWorld w, float fromX, float fromY, float spread)
        {
            var p = dragon.GetNearestEntity(LodFight.RoomReach, null) as Player;
            if (p == null) return;
            var rnd = Random.Shared;
            float x = p.X + (float) ((rnd.NextDouble() * 2 - 1) * spread), y = p.Y + (float) ((rnd.NextDouble() * 2 - 1) * spread);
            Throw(dragon, x, y, fromX, fromY, 1.0f, Shot);
            w.Later(1000, () => { if (w.LimozPhase != 9) w.Add(Shot, x, y); });
        }

        internal static Player Nearest(Entity host) { return host.GetNearestEntity(LodFight.RoomReach, null) as Player; }

        internal static double AngleTo(Entity from, Entity to)
        {
            return Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI;
        }

        internal static void Step(Entity e, float x, float y, double step)
        {
            double dx = x - e.X, dy = y - e.Y, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01) return;
            double k = Math.Min(1, step / len);
            e.Move(e.X + (float) (dx * k), e.Y + (float) (dy * k));
        }
    }

    /// <summary>On Limoz beside his LodFight: the shields of each phase, the end of the first phase, the chase, the third phase's shards
    /// and the fourth phase's excursions with the volleys that go with them.</summary>
    internal class LimozControl : Behavior
    {
        // the room's middle: the dragon stands there in every phase but the chase
        private static readonly float Cx = DraconisWorld.DragonOf(LodDragon.Limoz).RoomX, Cy = DraconisWorld.DragonOf(LodDragon.Limoz).RoomY;

        // a shield leaves (P1, P4) once every LeaveMs while some are out: the rest were thrown.
        private const int LeaveMs = 2400;
        private const double SelfShare = 9.0 / 29;
        // P1 ends 2.4 s after its fourth shield is gone
        private const int CueAfterFourthMs = 2400;

        // P4: the dragon's ring while the shields are in, the arrows and boulder clusters while they are out
        private static readonly LodVolley Ring = new LodVolley { Id = 1, Count = 10, Gap = 36, PeriodMs = 1210, Aim = LodAim.Turn, Angle = 282, Turn = 12, Range = LodFight.RoomReach };
        private static readonly LodVolley Arrows = new LodVolley
        {
            Id = 13, Count = 2, Gap = 26, PeriodMs = 1210, Aim = LodAim.Turn, Angle = 358, Turn = 24, Also = new double[] { 72, 144, 216, 288 }, Range = LodFight.RoomReach
        };

        private sealed class Shield
        {
            public Enemy E;
            public int Kind;                  // the phase that threw it (1, 3, 4, 5)
            public double Born;               // world clock
            public double Angle, Radius, Goal, Spin, Radial; // degrees round the dragon, tiles, tiles, degrees/s, tiles/s
            public bool Out;                  // a P4 excursion
            public double ChaseAt = -1;       // flying at the player since then
            public double NextShot, ShotAngle, ShotTurn;
            public float LastX, LastY;
            public bool Retired;
        }

        private sealed class Run
        {
            public int Phase;
            public double At;
            public readonly List<Shield> Shields = new List<Shield>();
            public int P1Gone;
            public double CueAt = -1, NextLeave = double.MaxValue;
            public int Throws;
            public int LastShards = -1;
            public bool ShardsDone;
            public double NextThrow = double.MaxValue;
            public bool Exc, Landed;
            public double ExcAt = double.MaxValue, ExcEnd, ExcLen = 4030, SegAt, AllGoneAt = -1;
            public LodFight.Run Seg = new LodFight.Run();
            public int Clusters;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.World as DraconisWorld;
            if (e == null || w == null) return;
            var r = state as Run;
            if (r == null) state = r = new Run { Phase = w.LimozPhase };
            if (r.Phase != w.LimozPhase)
            {
                r.Phase = w.LimozPhase;
                r.At = w.Clock;
                Enter(e, w, r, time);
            }
            double t = w.Clock - r.At;
            Shields(e, w, r, time);
            switch (r.Phase)
            {
                case 1: P1(e, w, r); break;
                case 2: P2(e, w, r, t, time); break;
                case 3: P3(e, w, r, t); break;
                case 4: P4(e, w, r, t, time); break;
            }
        }

        private void Enter(Enemy e, DraconisWorld w, Run r, TickTime time)
        {
            int phase = r.Phase;
            switch (phase)
            {
                case 1:
                    // 1.0 s after the line: 8 shields one every 0.2 s to radius 10 from the east round, all landing 2.0 s
                    // after the first; they close to radius 3 and turn at -94.5 degrees/s
                    for (int i = 0; i < 8; i++)
                    {
                        int k = i;
                        w.Later(3420 + 200 * k, () => ThrowShield(e, w, r, phase, LimozFx.Shield, 1, 45 * k, 10, 2.0f - 0.2f * k));
                    }
                    r.NextLeave = w.Clock + 5420 + LeaveMs;
                    break;
                case 2:
                    // the cue and the growth 180 -> 200 in 10 steps of 0.2 s; a white double flash as it ends
                    LodShot.Flash(e, 0.5f, 4, 0x0000FF00);
                    for (int k = 1; k <= 10; k++)
                    {
                        int size = 180 + 2 * k;
                        w.Later(200 * k, () => { e.Size = size; });
                    }
                    w.Later(2000, () => { if (w.LimozPhase == 2 && e.World == w) LodShot.Flash(e, 1.0f, 2, 0xFFFFFFFF); });
                    r.Throws = 0;
                    break;
                case 3:
                    // the P1 shields still out go; Invulnerable until 1.2 s after the last shard dies; 8 shields to radius 12 one every
                    // 0.2 s from 2.0 s, turning at -35.5 degrees/s, Invulnerable
                    RetireAll(w, r, 1150);
                    LodShot.Flash(e, 0.5f, 4, 0x00497024);
                    LimozFx.FlashShards(w);
                    e.SetCondition(ConditionEffectIndex.Invulnerable, true);
                    for (int i = 0; i < 8; i++)
                    {
                        int k = i;
                        w.Later(2000 + 200 * k, () => ThrowShield(e, w, r, phase, LimozFx.Shield, 3, 45 * k, 12, 2.0f - 0.2f * k));
                    }
                    r.LastShards = -1;
                    r.ShardsDone = false;
                    r.NextThrow = double.MaxValue;
                    break;
                case 4:
                    // the cue, then 2.0 s later a white cue and 8 shields at once to radius 3 (1.0 s flight); the first excursion 5.0 s
                    // after they land
                    LodShot.Flash(e, 0.5f, 4, 0x00497024);
                    r.NextThrow = double.MaxValue;
                    w.Later(2000, () =>
                    {
                        if (w.LimozPhase != 4) return;
                        LodShot.Flash(e, 1.0f, 4, 0xFFFFFFFF);
                        for (int k = 0; k < 8; k++) ThrowShield(e, w, r, phase, LimozFx.Shield, 4, 45 * k, 3, 1.0f);
                    });
                    r.SegAt = w.Clock + 3000;
                    r.Seg = new LodFight.Run();
                    r.ExcAt = w.Clock + 8000;
                    r.ExcLen = 4030;
                    r.NextLeave = w.Clock + 3000 + LeaveMs;
                    break;
                case 5:
                    // the P4 shields go with the Shot Spawner; shards 1.0 s later; the cue with the Invulnerable;
                    // 2.0 s in, 4 Shield + 4 Shield 2 at once to radius 3, out to 13.6 and still
                    RetireAll(w, r, 1150);
                    w.LimozExcursion = false;
                    LodShot.Flash(e, 0.5f, 6, 0x00497024);
                    LimozFx.FlashShards(w);
                    w.Later(1000, () => w.RemoveAll(LimozFx.Shard));
                    w.Later(2000, () =>
                    {
                        if (w.LimozPhase != 5) return;
                        for (int k = 0; k < 8; k++) ThrowShield(e, w, r, phase, k % 2 == 0 ? LimozFx.Shield : LimozFx.Shield2, 5, 45 * k, 3, 1.0f);
                    });
                    break;
                case 9:
                    // the death line: the shields Invincible, their ring and gone 1.2 s later; the size 200 -> 180 in 7 steps over 1.2 s
                    RetireAll(w, r, 1200);
                    w.LimozExcursion = false;
                    for (int k = 1; k <= 7; k++)
                    {
                        int size = 200 - (int) Math.Round(20.0 * k / 7);
                        w.Later(1200 * k / 7, () => { e.Size = size; });
                    }
                    break;
            }
        }

        private static void ThrowShield(Enemy e, DraconisWorld w, Run r, int phase, string name, int kind, double angle, double radius, float seconds)
        {
            if (e.World != w || w.LimozPhase != phase) return;
            float x = Cx + (float) (Math.Cos(angle * Math.PI / 180) * radius), y = Cy + (float) (Math.Sin(angle * Math.PI / 180) * radius);
            LimozFx.Throw(e, x, y, e.X, e.Y, seconds, name);
            w.Later((int) Math.Round(seconds * 1000), () =>
            {
                if (e.World != w || w.LimozPhase != phase) return;
                var s = new Shield { E = w.Add(name, x, y) as Enemy, Kind = kind, Born = w.Clock, Angle = angle, Radius = radius, Goal = radius };
                if (s.E == null) return;
                s.LastX = x;
                s.LastY = y;
                switch (kind)
                {
                    case 1: s.Goal = 3; s.Radial = 4.7; s.Spin = -94.5; break;
                    case 3: s.Spin = -35.5; break;
                    case 4: s.Goal = 3; s.Radial = 8.75; s.Spin = -133.5; break; // -124 to -143
                    case 5:
                        // out to 13.6; from 2.26 s two Green Spines 180 apart every 0.2 s, turning +15 (Shield) or -15
                        // (Shield 2) a volley from its own bearing
                        s.Goal = 13.6;
                        s.Radial = 8.75;
                        s.NextShot = w.Clock + 2260;
                        s.ShotAngle = angle;
                        s.ShotTurn = name == LimozFx.Shield ? 15 : -15;
                        break;
                }
                if (kind == 3 || kind == 5) s.E.SetCondition(ConditionEffectIndex.Invulnerable, true);
                if (kind == 4)
                {
                    r.Landed = true;
                    r.AllGoneAt = -1;
                }
                r.Shields.Add(s);
            });
        }

        private static void Retire(DraconisWorld w, Shield s, int ms)
        {
            // Invincible with its HP back, then its ring of six Green Balls and gone
            if (s.Retired) return;
            s.Retired = true;
            s.E.SetCondition(ConditionEffectIndex.Invulnerable, false);
            s.E.SetCondition(ConditionEffectIndex.Invincible, true);
            s.E.Health = s.E.MaxHealth;
            w.Later(ms, () =>
            {
                if (s.E.World != w) return;
                LodShot.Fire(s.E, 1, s.E.X, s.E.Y, 0, 6, 60);
                w.Remove(s.E);
            });
        }

        private static void RetireAll(DraconisWorld w, Run r, int ms)
        {
            foreach (var s in r.Shields) Retire(w, s, ms);
        }

        private void Shields(Enemy e, DraconisWorld w, Run r, TickTime time)
        {
            double dt = time.ElapsedMsDelta / 1000.0;
            for (int i = r.Shields.Count - 1; i >= 0; i--)
            {
                var s = r.Shields[i];
                if (s.E.World != w)
                {
                    r.Shields.RemoveAt(i);
                    if (s.Kind == 1) r.P1Gone++;
                    continue;
                }
                if (s.Retired) continue;
                if (s.ChaseAt >= 0)
                {
                    Chase(w, s, time);
                    continue;
                }
                double step = s.Radial * dt;
                s.Radius += Math.Max(-step, Math.Min(step, s.Goal - s.Radius));
                s.Angle += s.Spin * dt;
                // round the dragon
                s.LastX = s.E.X;
                s.LastY = s.E.Y;
                s.E.Move(e.X + (float) (Math.Cos(s.Angle * Math.PI / 180) * s.Radius), e.Y + (float) (Math.Sin(s.Angle * Math.PI / 180) * s.Radius));
                if (s.Out && w.Clock >= s.NextShot)
                {
                    // the excursion's trail: two Green Spines every 0.2 s, backwards along the orbit
                    s.NextShot += 200;
                    double a = s.Angle + 90;
                    LodShot.Fire(s.E, 0, s.E.X, s.E.Y, a);
                    LodShot.Fire(s.E, 0, s.LastX, s.LastY, a);
                }
                if (s.Kind == 5 && w.Clock >= s.NextShot && r.Phase == 5)
                {
                    s.NextShot += 200;
                    LodShot.Fire(s.E, 4, s.E.X, s.E.Y, s.ShotAngle, 2, 180);
                    s.ShotAngle += s.ShotTurn;
                }
            }
        }

        private static void Chase(DraconisWorld w, Shield s, TickTime time)
        {
            // self-chase: at the player 1.65 s (1.57-1.73), 3.7 tiles/s; then Invincible, its ring, a Soul
            // Shard on the spot and gone 0.2 s later
            var p = LimozFx.Nearest(s.E);
            if (w.Clock - s.ChaseAt < 1650)
            {
                if (p != null) LimozFx.Step(s.E, p.X, p.Y, 3.7 * time.ElapsedMsDelta / 1000.0);
                return;
            }
            s.Retired = true;
            s.E.SetCondition(ConditionEffectIndex.Invulnerable, false);
            s.E.SetCondition(ConditionEffectIndex.Invincible, true);
            LodShot.Fire(s.E, 1, s.E.X, s.E.Y, 0, 6, 60);
            w.Add(LimozFx.Shard, s.E.X, s.E.Y);
            var gone = s.E;
            w.Later(200, () => w.Remove(gone));
        }

        private void Leave(Enemy e, DraconisWorld w, Run r, int kind)
        {
            var free = r.Shields.Where(s => s.Kind == kind && !s.Retired && s.ChaseAt < 0 && !s.Out).ToList();
            if (free.Count == 0) return;
            var pick = free[Random.Next(free.Count)];
            if (Random.NextDouble() < SelfShare)
            {
                // Invulnerable with its HP back, then the chase
                pick.ChaseAt = w.Clock;
                pick.E.SetCondition(ConditionEffectIndex.Invulnerable, true);
                pick.E.Health = pick.E.MaxHealth;
                return;
            }
            // thrown by the dragon at the player (1.0 s flight)
            LimozFx.ThrowShot(e, w, pick.E.X, pick.E.Y, 1);
            w.Remove(pick.E);
        }

        private void P1(Enemy e, DraconisWorld w, Run r)
        {
            if (w.Clock >= r.NextLeave)
            {
                r.NextLeave += LeaveMs;
                Leave(e, w, r, 1);
            }
            if (r.P1Gone >= 4 && r.CueAt < 0) r.CueAt = w.Clock + CueAfterFourthMs;
            if (r.CueAt >= 0 && w.Clock >= r.CueAt && e.Health >= e.MaxHealth)
            {
                // the table's P2 starts one point under full HP (LimozFight: the engine has no start by count)
                e.Health = e.MaxHealth - 1;
            }
        }

        private void P2(Enemy e, DraconisWorld w, Run r, double t, TickTime time)
        {
            // the P1 shields still out keep leaving
            if (w.Clock >= r.NextLeave)
            {
                r.NextLeave += LeaveMs;
                Leave(e, w, r, 1);
            }
            if (t < 2000) return;
            // the chase from 2.0 s after the cue: 3.97 tiles/s, kept 4.8 tiles off her
            var p = LimozFx.Nearest(e);
            if (p != null && Math.Sqrt((p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y)) > 4.8)
                LodFight.Toward(e, p.X, p.Y, 3.97 * time.ElapsedMsDelta / 1000.0);
            // three throws of three Shield Projectiles 1.0 s apart, 5.5 s after the attacks begin, each with a cue; again
            // every 10 s; the three land 3 tiles round her spot, 120 apart
            double at = 7500 + 1000 * (r.Throws % 3) + 10000 * (r.Throws / 3);
            if (t < at || p == null) return;
            r.Throws++;
            LodShot.Flash(e, 1.0f, 1, 0x0000FF00);
            for (int k = 0; k < 3; k++)
            {
                float x = p.X + (float) (Math.Cos(k * 2 * Math.PI / 3) * 3), y = p.Y + (float) (Math.Sin(k * 2 * Math.PI / 3) * 3);
                LimozFx.Throw(e, x, y, e.X, e.Y, 1.0f, LimozFx.Shot);
                w.Later(1000, () => { if (w.LimozPhase != 9) w.Add(LimozFx.Shot, x, y); });
            }
        }

        private void P3(Enemy e, DraconisWorld w, Run r, double t)
        {
            if (r.ShardsDone)
            {
                // vulnerable: a Shield Projectile every 2.6 s
                if (w.Clock >= r.NextThrow)
                {
                    r.NextThrow += 2600;
                    LimozFx.ThrowShot(e, w, e.X, e.Y, 1);
                }
                return;
            }
            if (t < 4900) return; // the P2 shards are gone at 1.0 s, the first new pair comes at 5.0 s
            int n = w.Count(LimozFx.Shard);
            if (n == 0 && t >= 6800)
            {
                // the last shard dead: a white flash, every
                // shield left is thrown at once, the Shot Spawner goes, Invulnerable ends 1.2 s later
                r.ShardsDone = true;
                LodShot.Flash(e, 1.0f, 1, 0xFFFFFFFF);
                foreach (var s in r.Shields.Where(s => s.Kind == 3 && !s.Retired).ToList())
                {
                    LimozFx.ThrowShot(e, w, s.E.X, s.E.Y, 2);
                    w.Remove(s.E);
                }
                w.RemoveAll(LimozFx.Spawner);
                w.Later(1200, () => { if (w.LimozPhase == 3) e.SetCondition(ConditionEffectIndex.Invulnerable, false); });
                r.NextThrow = w.Clock + 2600;
            }
            else if (r.LastShards > n)
            {
                // each shard's death throws one orbiting shield 0.3 s later (0.2-0.4)
                for (int k = 0; k < r.LastShards - n; k++)
                    w.Later(300, () =>
                    {
                        if (w.LimozPhase != 3 || r.ShardsDone) return;
                        var left = r.Shields.Where(s => s.Kind == 3 && !s.Retired && s.E.World == w).ToList();
                        if (left.Count == 0) return;
                        var s0 = left[Random.Next(left.Count)];
                        LimozFx.ThrowShot(e, w, s0.E.X, s0.E.Y, 1);
                        w.Remove(s0.E);
                    });
            }
            r.LastShards = n;
        }

        private void P4(Enemy e, DraconisWorld w, Run r, double t, TickTime time)
        {
            if (t < 3000) return;
            var mine = r.Shields.Where(s => s.Kind == 4 && !s.Retired && s.ChaseAt < 0).ToList();
            if (!r.Exc && w.Clock >= r.ExcAt && mine.Count > 0)
            {
                // the excursion: all Invulnerable, out to radius 10 turning at -43 degrees/s (their trail's turn), the
                // dragon's ring stops.
                r.Exc = true;
                w.LimozExcursion = true;
                r.ExcEnd = w.Clock + r.ExcLen;
                r.SegAt = w.Clock;
                r.Seg = new LodFight.Run();
                r.Clusters = 0;
                foreach (var s in mine)
                {
                    s.Out = true;
                    s.Goal = 10;
                    s.Spin = -43;
                    s.NextShot = w.Clock + 800; // the trail from radius 10
                    s.E.SetCondition(ConditionEffectIndex.Invulnerable, true);
                }
            }
            else if (r.Exc && w.Clock >= r.ExcEnd)
            {
                // back to radius 3; the next excursion 5.0 s later
                r.Exc = false;
                w.LimozExcursion = false;
                r.ExcAt = w.Clock + 5000;
                r.ExcLen = 4030;
                r.SegAt = w.Clock;
                r.Seg = new LodFight.Run();
                r.NextLeave = w.Clock + LeaveMs;
                foreach (var s in r.Shields.Where(s => s.Kind == 4 && s.Out))
                {
                    s.Out = false;
                    s.Goal = 3;
                    s.Spin = -133.5;
                    if (!s.Retired) s.E.SetCondition(ConditionEffectIndex.Invulnerable, false);
                }
            }
            double seg = w.Clock - r.SegAt;
            if (r.Exc)
            {
                LodFight.Volley(e, w, r.Seg, Arrows, seg, time);
                // 0.5 s after each arrow volley: three boulder clusters, one at her, the others +-90
                if (seg >= 500 + 1210 * r.Clusters)
                {
                    r.Clusters++;
                    Clusters(e, time);
                }
            }
            else
            {
                LodFight.Volley(e, w, r.Seg, Ring, seg, time);
                if (w.Clock >= r.NextLeave)
                {
                    r.NextLeave += LeaveMs;
                    Leave(e, w, r, 4);
                }
            }
            if (r.Landed && !r.Shields.Any(s => s.Kind == 4) && r.AllGoneAt < 0)
            {
                // all eight gone: 1.23 s later Invulnerable 3.0 s with a cue and a new ring of 8 one per 0.2 s to radius 10,
                // out as on an excursion that ends 4.06 s after they land
                r.AllGoneAt = w.Clock;
                if (r.Exc)
                {
                    r.Exc = false;
                    w.LimozExcursion = false;
                }
                w.Later(1230, () =>
                {
                    if (w.LimozPhase != 4 || e.World != w) return;
                    e.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 3000));
                    LodShot.Flash(e, 0.5f, 2, 0x00FF00FF);
                    for (int i = 0; i < 8; i++)
                    {
                        int k = i;
                        w.Later(1000 + 200 * k, () => ThrowShield(e, w, r, 4, LimozFx.Shield, 4, 45 * k, 10, 2.0f - 0.2f * k));
                    }
                    r.ExcAt = w.Clock + 3000;
                    r.ExcLen = 4060;
                });
            }
        }

        // three clusters of Green Balls the same way: b3 on the middle and a tile out on the cross, b12 0.8 out on the diagonals
        private static readonly float[] Cross = { 0, 0, 1, 0, -1, 0, 0, 1, 0, -1 };
        private static readonly float[] Diagonals = { 0.8f, 0.8f, -0.8f, 0.8f, 0.8f, -0.8f, -0.8f, -0.8f };

        private static void Clusters(Enemy e, TickTime time)
        {
            var p = LimozFx.Nearest(e);
            if (p == null) return;
            double a = LimozFx.AngleTo(e, p);
            foreach (double d in new[] { a, a + 90, a - 90 })
            {
                for (int i = 0; i < Cross.Length; i += 2) LodShot.Fire(e, 3, e.X + Cross[i], e.Y + Cross[i + 1], d);
                for (int i = 0; i < Diagonals.Length; i += 2) LodShot.Fire(e, 12, e.X + Diagonals[i], e.Y + Diagonals[i + 1], d);
            }
        }
    }

    /// <summary>An Abundant Shield Projectile: it flashes, homes on the player 1.0 s at 5.0 tiles/s,
    /// then throws six Green Balls 60 apart and is gone.</summary>
    internal class LimozShieldShot : Behavior
    {
        private sealed class Clock { public double Ms; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null) return;
            var c = state as Clock;
            if (c == null)
            {
                state = c = new Clock();
                LodShot.Flash(host, 0.2f, 5, 0x00FF00FF);
            }
            c.Ms += time.ElapsedMsDelta;
            if (c.Ms < 1000)
            {
                var p = LimozFx.Nearest(host);
                if (p != null) LimozFx.Step(host, p.X, p.Y, 5.0 * time.ElapsedMsDelta / 1000.0);
                return;
            }
            LodShot.Fire(host, 0, host.X, host.Y, 0, 6, 60);
            w.Remove(host);
        }
    }

    /// <summary>The Limoz Shot Spawner at the room's middle: silent as base; the second-killed dragon's shots while the third phase's
    /// shards live and through the fourth phase's excursions.</summary>
    internal class LimozSpawner : Behavior
    {
        // Pyyr: four Red Big Fireballs 90 apart every 1.01 s, + then x
        private static readonly LodVolley Pyyr = new LodVolley { Id = 7, Count = 4, Gap = 90, PeriodMs = 1010, Aim = LodAim.Turn, Turn = 45, Range = LodFight.RoomReach };
        private static readonly LodVolley Nikao = new LodVolley { Id = 6, Count = 10, Gap = 36, PeriodMs = 1010, Aim = LodAim.Turn, Turn = 12, Range = LodFight.RoomReach };
        private static readonly LodVolley NikaoSpread = new LodVolley { Id = 4, Count = 4, Gap = 10, PeriodMs = 1010, Range = LodFight.RoomReach };

        private sealed class Clock { public double Ms, Next; public LodFight.Run Run = new LodFight.Run(); }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null) return;
            var c = state as Clock;
            if (c == null) state = c = new Clock();
            if (!(w.LimozPhase == 3 || w.LimozPhase == 4 && w.LimozExcursion)) return;
            c.Ms += time.ElapsedMsDelta;
            switch (w.Second)
            {
                case LodDragon.Pyyr: LodFight.Volley(host, w, c.Run, Pyyr, c.Ms, time); break;
                case LodDragon.Nikao:
                    LodFight.Volley(host, w, c.Run, Nikao, c.Ms, time);
                    if (w.LimozPhase == 4) LodFight.Volley(host, w, c.Run, NikaoSpread, c.Ms, time);
                    break;
                case LodDragon.Feargus:
                    if (c.Ms < c.Next) break;
                    c.Next += 1000;
                    Converging(host, time);
                    break;
            }
        }

        private static void Converging(Entity host, TickTime time)
        {
            // Feargus: 8 Black Bullets from 8 spots a tile round the middle, 4 pairs 10 apart closing in, 90 apart, one at
            // her
            var p = host.GetNearestEntity(LodFight.RoomReach, null) as Player;
            if (p == null) return;
            double a = LimozFx.AngleTo(host, p);
            for (int k = 0; k < 4; k++)
            {
                double d = a + 90 * k;
                for (int side = -1; side <= 1; side += 2)
                {
                    double o = (d + 45 * side) * Math.PI / 180;
                    LodShot.Fire(host, 5, host.X + Math.Cos(o), host.Y + Math.Sin(o), d - 5 * side);
                }
            }
        }
    }

    /// <summary>A Veridian Soul Shard's first 0.96 s Invulnerable.</summary>
    internal class LimozShard : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state != null) return;
            state = true;
            host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 960));
            LodShot.Flash(host, 0.5f, 2, 0xFFFFFFFF); // at its birth
        }
    }
}
