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
    // Feargus's room: the moves the fight engine lacks, for his Rams, Shades,
    // Soul Shards and winds and his walk home after the death line. Angles: east 0, south 90; speeds in tiles a second.

    /// <summary>A Shade of Feargus Ram (P1, one every 2.0 s from Feargus's spot): orbits him 4.4-5.2 s at 1.2-3.0 tiles with
    /// the angle falling, then charges in a straight line at the player at 4 tiles a second for 2.2-2.6 s and goes. Its
    /// shots: a Black Bullet (id 2) at the player every 0.4 s; with Pyyr killed third none, but a Red Firewave burst (id 0,
    /// six 60 apart) close to the player, gone 0.2 s later; with Limoz third Green Spin Balls through the charge, the nearest
    /// covered (the base's 0.4 s). Nikao third.</summary>
    internal class LodFeargusRam : Behavior
    {
        private const double OrbitDegreesPerSecond = 180;
        private const double ChargeSpeed = 4;
        private const double BurstRange = 2.6;

        private static readonly LodVolley Black = new LodVolley { Id = 2, PeriodMs = 400, If = w => w.Third == null };
        private static readonly LodVolley Sick = new LodVolley { Id = 1, PeriodMs = 400, If = w => w.Third == LodDragon.Limoz };

        private sealed class Ram
        {
            public double Ms, Angle = double.NaN, Radius, OrbitMs, ChargeMs, Dx, Dy, BurstAt = -1;
            public bool Charging;
            public readonly LodFight.Run Run = new LodFight.Run();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null) return;
            var r = state as Ram;
            if (r == null)
            {
                r = new Ram
                {
                    Radius = 1.2 + Random.NextDouble() * 1.8,
                    OrbitMs = 4400 + Random.NextDouble() * 800,
                    ChargeMs = 2200 + Random.NextDouble() * 400
                };
                state = r;
            }
            int dt = time.ElapsedMsDelta;
            r.Ms += dt;
            LodFight.Volley(host, w, r.Run, Black, r.Ms, time);
            if (!r.Charging)
            {
                var f = w.CurrentDragon;
                float cx = f != null ? f.X : host.X, cy = f != null ? f.Y : host.Y;
                if (double.IsNaN(r.Angle)) r.Angle = Random.NextDouble() * 2 * Math.PI;   // it comes on his spot
                r.Angle -= OrbitDegreesPerSecond * Math.PI / 180 * dt / 1000.0;
                LodFight.Toward(host, cx + (float)(Math.Cos(r.Angle) * r.Radius), cy + (float)(Math.Sin(r.Angle) * r.Radius), 8.0 * dt / 1000);
                if (r.Ms < r.OrbitMs) return;
                r.Charging = true;
                var p = host.GetNearestEntity(LodFight.RoomReach, null) as Player;
                double a = p != null ? Math.Atan2(p.Y - host.Y, p.X - host.X) : r.Angle;
                r.Dx = Math.Cos(a);
                r.Dy = Math.Sin(a);
            }
            double step = ChargeSpeed * dt / 1000;
            host.ValidateAndMove(host.X + (float)(r.Dx * step), host.Y + (float)(r.Dy * step));
            LodFight.Volley(host, w, r.Run, Sick, r.Ms, time);
            if (w.Third == LodDragon.Nikao) w.FeargusFrost(host.X, host.Y);
            if (r.BurstAt < 0 && w.Third == LodDragon.Pyyr)
            {
                var p = host.GetNearestEntity(BurstRange, null) as Player;
                if (p != null)
                {
                    r.BurstAt = r.Ms;
                    LodShot.Fire(host, 0, host.X, host.Y, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, 6, 60);
                }
            }
            if (r.BurstAt >= 0 && r.Ms >= r.BurstAt + 200 || r.Ms >= r.OrbitMs + r.ChargeMs) w.Remove(host);
        }
    }

    /// <summary>A Shade of Feargus N/E/S/W (T12 and P2): from the room's middle straight out its way at 2.5 tiles a second to 5 tiles,
    /// then round the middle at 5 tiles, 45 degrees a second with the angle rising. Its stream is a LodShots.</summary>
    internal class LodFeargusShade : Behavior
    {
        private readonly double way;

        public LodFeargusShade(double way)
        {
            this.way = way;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            double ms = (state is double ? (double)state : 0) + time.ElapsedMsDelta;
            state = ms;
            var room = DraconisWorld.DragonOf(LodDragon.Feargus);
            double radius = Math.Min(5, 2.5 * ms / 1000);
            double angle = (way + (ms > 2000 ? 45 * (ms - 2000) / 1000 : 0)) * Math.PI / 180;
            host.Move(room.RoomX + (float)(Math.Cos(angle) * radius), room.RoomY + (float)(Math.Sin(angle) * radius));
        }
    }

    /// <summary>An Obsidian Soul Shard: still on its egg while Invincible (the world wakes the eight through P3), then flying
    /// at 5.65 tiles a second and firing its table.</summary>
    internal class LodFeargusShard : Behavior
    {
        private const double Speed = 5.65;
        private readonly LodVolley[] volleys;

        public LodFeargusShard(LodVolley[] volleys)
        {
            this.volleys = volleys;
        }

        private sealed class Shard
        {
            public double Ms, Angle = double.NaN;
            public int Leg = -1;
            public readonly LodFight.Run Run = new LodFight.Run();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null || host.HasConditionEffect(ConditionEffectIndex.Invincible)) return;
            var s = state as Shard ?? new Shard();
            state = s;
            int dt = time.ElapsedMsDelta;
            s.Ms += dt;
            foreach (var v in volleys) LodFight.Volley(host, w, s.Run, v, s.Ms, time);
            double local = s.Ms % 11000;
            int leg = local < 4000 ? 0 : local < 7000 ? 1 : 2;
            if (leg != s.Leg)
            {
                s.Leg = leg;
                s.Angle = double.NaN;
            }
            double step = Speed * dt / 1000;
            var room = DraconisWorld.DragonOf(LodDragon.Feargus);
            var p = host.GetNearestEntity(LodFight.RoomReach, null) as Player;
            float cx = room.RoomX, cy = room.RoomY;
            double radius = 8.75;
            if (leg == 1)
            {
                if (p != null) LodFight.Toward(host, p.X, p.Y, step);
                return;
            }
            if (leg == 2)
            {
                if (p == null) return;
                cx = p.X;
                cy = p.Y;
                radius = 4;
            }
            if (double.IsNaN(s.Angle)) s.Angle = Math.Atan2(host.Y - cy, host.X - cx);
            s.Angle += step / radius;
            LodFight.Toward(host, cx + (float)(Math.Cos(s.Angle) * radius), cy + (float)(Math.Sin(s.Angle) * radius), Math.Max(step * 2, 0.5));
        }
    }

    /// <summary>A Feargus Wind (on the middle of each wall from the start): in P4 only the first-killed dragon's fires (W Pyyr, N none,
    /// S Nikao, E Limoz), its second projectile straight into the room every 0.4 s from a random one of the 23 tiles along its wall
    /// (-11 to +11 from it), until the world removes it after Feargus.</summary>
    internal class LodFeargusWind : Behavior
    {
        private readonly LodDragon? first;
        private readonly double angle;
        private readonly bool alongX;

        public LodFeargusWind(LodDragon? first, double angle, bool alongX)
        {
            this.first = first;
            this.angle = angle;
            this.alongX = alongX;
        }

        private sealed class Gust { public double Ms; public long Slot = -1; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null || !w.FeargusWindOn || w.First != first)
            {
                state = null;
                return;
            }
            var g = state as Gust ?? new Gust();
            state = g;
            long slot = (long)(g.Ms / 400);
            g.Ms += time.ElapsedMsDelta;
            if (slot == g.Slot) return;
            g.Slot = slot;
            int off = Random.Next(23) - 11;
            LodShot.Fire(host, 1, host.X + (alongX ? off : 0), host.Y + (alongX ? 0 : off), angle);
        }
    }

    /// <summary>Feargus's look outside P3's smoke (the table's style steps), SetAlt1 (his statue picture) while dormant; at
    /// the wake SetAlt8 and a white Flashing of 0.5 s six times, plain with his opening line 1.41 s later; a white Flashing
    /// of 1.0 s at T12 (three times) and at T34 (five times) in the first killed dragon's colour, as each Invulnerable
    /// starts.</summary>
    internal class LodFeargusLook : Behavior
    {
        private sealed class Look { public string Phase; public double Woke = -1; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var look = state as Look;
            if (look == null)
            {
                state = look = new Look();
                host.Look("SetAlt1");
            }
            object o;
            host.StateStorage.TryGetValue(LodFight.PhaseKey, out o);
            var phase = o as string;
            if (phase != look.Phase)
            {
                if (look.Phase == "dormant")
                {
                    host.Look(phase == "dying" ? "" : "SetAlt8");
                    LodShot.Flash(host, 0.5f, 6);
                    look.Woke = 0;
                }
                else if (phase == "t12") LodShot.Flash(host, 1, 3);
                else if (phase == "t34")
                {
                    var first = (host.World as DraconisWorld)?.First;
                    LodShot.Flash(host, 1, 5, first == LodDragon.Pyyr ? 0xFF0000u : first == LodDragon.Nikao ? 0x0000FFu : first == LodDragon.Limoz ? 0x00FF00u : 0xFFFFFFu);
                }
                look.Phase = phase;
            }
            if (look.Woke < 0) return;
            look.Woke += time.ElapsedMsDelta;
            if (look.Woke < 1410) return;
            look.Woke = -1;
            if (phase != "p3") host.Look("");
        }

    }

    /// <summary>Feargus after his death line: walks to the room's middle until he goes.</summary>
    internal class LodFeargusDeathWalk : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null || !w.FeargusDying) return;
            var room = DraconisWorld.DragonOf(LodDragon.Feargus);
            LodFight.Toward(host, room.RoomX, room.RoomY, 6.3 * time.ElapsedMsDelta / 1000);
        }
    }
}
