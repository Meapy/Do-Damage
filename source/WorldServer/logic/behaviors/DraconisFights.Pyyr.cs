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
    // Pyyr the Crimson Dragon's moves the fight engine lacks: the Crimson
    // Soul Shards' orbits and the fifth phase's walk between the four spots.

    /// <summary>Pyyr's and Limoz's look at the wake: SetAlt1 (the statue picture) while dormant, SetAlt2 from the
    /// wake, plain plainMs later (Pyyr 1.30-1.41 s, with his opening line and a white Flashing of 0.2 s fifteen times; Limoz 1.41-1.43 s,
    /// no flash).</summary>
    internal class LodWakeLook : Behavior
    {
        private readonly int plainMs;
        private readonly float period;
        private readonly int times;
        private readonly uint argb;

        public LodWakeLook(int plainMs, float period = 0, int times = 0, uint argb = 0)
        {
            this.plainMs = plainMs;
            this.period = period;
            this.times = times;
            this.argb = argb;
        }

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
                    host.Look(phase == "dying" ? "" : "SetAlt2");
                    look.Woke = 0;
                }
                look.Phase = phase;
            }
            if (look.Woke < 0) return;
            look.Woke += time.ElapsedMsDelta;
            if (look.Woke < plainMs) return;
            look.Woke = -1;
            host.Look("");
            if (times > 0) LodShot.Flash(host, period, times, argb);
        }
    }

    /// <summary>A Crimson Soul Shard at 4.0 tiles a second round Pyyr (radius 5.0, 45 degrees a second clockwise) or round
    /// the nearest player (about 4 tiles, 25-55 degrees a second either way), about half each.</summary>
    internal class PyyrShard : Behavior
    {
        private sealed class Orbit
        {
            public bool OnPlayer;
            public double Angle = double.NaN, DegPerSec;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null || host.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return;
            var o = state as Orbit;
            if (o == null)
            {
                o = new Orbit { OnPlayer = Random.Next(2) == 0 };
                o.DegPerSec = o.OnPlayer ? (25 + Random.NextDouble() * 30) * (Random.Next(2) == 0 ? 1 : -1) : 45;
                state = o;
            }
            Entity centre = o.OnPlayer ? host.GetNearestEntity(LodFight.RoomReach, null) as Player : w.CurrentDragon;
            if (centre == null || centre.World != w) return;
            double radius = o.OnPlayer ? 4 : 5;
            if (double.IsNaN(o.Angle)) o.Angle = Math.Atan2(host.Y - centre.Y, host.X - centre.X);
            o.Angle += o.DegPerSec * Math.PI / 180 * time.ElapsedMsDelta / 1000.0;
            LodFight.Toward(host, centre.X + (float)(Math.Cos(o.Angle) * radius), centre.Y + (float)(Math.Sin(o.Angle) * radius),
                4.0 * time.ElapsedMsDelta / 1000.0);
        }
    }

    /// <summary>Pyyr's fifth phase while DraconisWorld.PyyrDiamondOn: from the middle 9 tiles to a spot, then always to a
    /// neighbour of the four (E 90.5,127.5 / S / W / N, radius 9; diagonal legs), Armored at 2.7 tiles a second while moving
    /// (2.6-2.8), still and unarmored for 8.0 s at a spot, or until the damage taken there passes 15% of its HP.</summary>
    internal class PyyrDiamond : Behavior
    {
        private static readonly float[] SpotX = { 9, 0, -9, 0 }, SpotY = { 0, 9, 0, -9 };
        private const double Speed = 2.7;
        private const int StopMs = 8000;
        private const double LeaveShare = 0.15;

        private readonly LodVolley[] moving, stopped;

        public PyyrDiamond(LodVolley[] moving, LodVolley[] stopped)
        {
            this.moving = moving;
            this.stopped = stopped;
        }

        private sealed class Walk
        {
            public int Spot = -1, To;
            public bool Stopped;
            public double Clock;
            public int HpAtStop;
            public readonly LodFight.Run Run = new LodFight.Run();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.World as DraconisWorld;
            if (e == null || w == null) return;
            if (!w.PyyrDiamondOn)
            {
                state = null;
                return;
            }
            var s = state as Walk;
            if (s == null)
            {
                s = new Walk { To = Random.Next(2) == 0 ? 0 : 2 };
                state = s;
                Leg(e, s);
            }
            s.Clock += time.ElapsedMsDelta;
            var room = DraconisWorld.DragonOf(LodDragon.Pyyr);
            if (!s.Stopped)
            {
                float tx = room.RoomX + SpotX[s.To], ty = room.RoomY + SpotY[s.To];
                double dx = tx - e.X, dy = ty - e.Y, len = Math.Sqrt(dx * dx + dy * dy);
                double step = Speed * time.ElapsedMsDelta / 1000.0;
                // straight over the rocks of a Limoz-first room
                if (len <= step) e.Move(tx, ty);
                else e.Move(e.X + (float)(dx / len * step), e.Y + (float)(dy / len * step));
                foreach (var v in moving) LodFight.Volley(e, w, s.Run, v, s.Clock, time);
                if (len <= step)
                {
                    s.Spot = s.To;
                    s.Stopped = true;
                    s.Clock = 0;
                    s.HpAtStop = e.Health;
                    s.Run.Slots.Clear();
                    e.SetCondition(ConditionEffectIndex.Armored, false);
                }
                return;
            }
            foreach (var v in stopped) LodFight.Volley(e, w, s.Run, v, s.Clock, time);
            if (s.Clock >= StopMs || s.HpAtStop - e.Health >= e.MaxHealth * LeaveShare)
            {
                s.To = (s.Spot + (Random.Next(2) == 0 ? 1 : 3)) % 4;
                Leg(e, s);
            }
        }

        private static void Leg(Enemy e, Walk s)
        {
            s.Stopped = false;
            s.Clock = 0;
            s.Run.Slots.Clear();
            e.SetCondition(ConditionEffectIndex.Armored, true);
        }
    }
}
