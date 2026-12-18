using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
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
    // Nikao the Azure Dragon's fight where the table (LodFight) cannot carry it: the P1 Blue Storm from six offset origins,
    // the chase that keeps its distance, the P3 dives between the pools, the P4 surfacing at the middle with the corner
    // shots and Feargus's walls, the P5 circling's converging shots, the death walk, the Blue Eggs, their shards and the
    // Shot Spawners' end. Times in ms, angles east 0 and south 90.

    internal enum NikaoMode { Dormant, Wake, P1, T12, P2, T23, P3, P4, P5, Dying }

    /// <summary>Nikao's own moves, styles and shaped volleys by the table's phase (NikaoBody.Set from the phases' OnEntry,
    /// the death line from DraconisWorld.NikaoDeathLine).</summary>
    internal class NikaoBody : Behavior
    {
        private sealed class Shared { public NikaoMode Mode; }
        private static readonly ConditionalWeakTable<Entity, Shared> modes = new ConditionalWeakTable<Entity, Shared>();

        internal static void Set(Entity e, NikaoMode mode)
        {
            if (e != null) modes.GetOrCreateValue(e).Mode = mode;
        }

        internal static NikaoMode Of(Entity e)
        {
            Shared s;
            return e != null && modes.TryGetValue(e, out s) ? s.Mode : NikaoMode.Dormant;
        }

        internal const float MidX = 128.5f, MidY = 81.5f;   // his room's middle object
        // the whole room
        internal const double Range = LodFight.RoomReach;

        // a P3 dive from its start: Invincible and styles 4, 5, 6, 3; submerged; up in a pool at size 60 then 200 with
        // styles 6, 5, 4; Armored (shooting starts); vulnerable
        private static readonly int[] DiveFrames = { 0, 200, 400, 600, 800, 1600, 1800, 2000, 2200, 2400, 3000 };
        private const int SurfaceMs = 6400;                // the next dive 3.4 s after he is vulnerable (3.34-3.46 s)
        // P4: the same dive, up at the middle 1.2 s after it began, the corner shots at 8.0 s
        private static readonly int[] P4Frames = { 0, 200, 400, 600, 800, 1200, 1400, 1600, 1800, 8000 };

        private readonly LodVolley[] p1, p3;

        /// <param name="p1">P1's aimed volleys, the clock 0.8 s after Armor Broken (the Blue Storm is this class's)</param>
        /// <param name="p3">each surfacing's volleys, the clock from its Armored tick</param>
        public NikaoBody(LodVolley[] p1, LodVolley[] p3)
        {
            this.p1 = p1;
            this.p3 = p3;
        }

        private sealed class Body
        {
            public NikaoMode Mode = NikaoMode.Dormant;
            public double Ms;
            public LodFight.Run Run = new LodFight.Run();
            public long Slot = -1;
            public int Step = -1;
            public bool Done;
            public double DiveAt;
            public float SpotX = MidX, SpotY = MidY;
            public int HpMark;
        }

        /// <summary>Whether the fight stands on this spot; the spots are the pools' middles, kept as floats.</summary>
        private static bool AtSpot(float[] s, Body b) { return Math.Abs(s[0] - b.SpotX) < 0.01f && Math.Abs(s[1] - b.SpotY) < 0.01f; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.World as DraconisWorld;
            if (e == null || w == null) return;
            var b = state as Body;
            if (b == null)
            {
                state = b = new Body();
                host.Look("SetAlt1"); // dormant
            }
            var mode = Of(host);
            if (mode != b.Mode) Begin(e, b, mode, time);
            else b.Ms += time.ElapsedMsDelta;

            switch (b.Mode)
            {
                case NikaoMode.Wake:
                    // +1.4 s: HP back to full and no style
                    if (!b.Done && b.Ms >= 1400)
                    {
                        b.Done = true;
                        e.Health = e.MaxHealth;
                        host.Look("");
                    }
                    break;
                case NikaoMode.P1: P1(e, w, b, time); break;
                case NikaoMode.P2: Chase(e, 3, time); break;
                case NikaoMode.P3: P3(e, w, b, time); break;
                case NikaoMode.P4: P4(e, w, b, time); break;
                case NikaoMode.P5: P5(e, b, time); break;
                case NikaoMode.Dying: Dying(e, b, time); break;
            }
        }

        private static void Begin(Enemy e, Body b, NikaoMode mode, TickTime time)
        {
            b.Mode = mode;
            b.Ms = 0;
            b.Run = new LodFight.Run();
            b.Slot = -1;
            b.Step = -1;
            b.Done = false;
            b.DiveAt = 0;
            switch (mode)
            {
                case NikaoMode.Wake: e.Look("SetAlt2"); break;
                case NikaoMode.P3:
                    b.SpotX = MidX;
                    b.SpotY = MidY;
                    break;
                case NikaoMode.P5:
                    e.SetCondition(ConditionEffectIndex.Armored, false);
                    e.SetCondition(ConditionEffectIndex.Invincible, false);
                    break;
                case NikaoMode.Dying:
                    e.SetCondition(ConditionEffectIndex.Armored, false);
                    e.SetCondition(ConditionEffectIndex.Invincible, false);
                    e.SetCondition(ConditionEffectIndex.Invulnerable, true);
                    break;
            }
        }

        private static Player Near(Entity host)
        {
            return host.GetNearestEntity(Range, null) as Player;
        }

        private static double AngleTo(Entity host, Entity p)
        {
            return Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
        }

        private static void Size(Entity host, int size)
        {
            if (host.Size == size) return;
            host.Size = size;
        }

        // ---- P1

        private void P1(Enemy e, DraconisWorld w, Body b, TickTime time)
        {
            double c = b.Ms - 800; // shots 0.8 s after Armor Broken, a 2.6 s cycle
            if (c < 0) return;
            long k = (long)(c / 2600);
            if (k != b.Slot)
            {
                b.Slot = k;
                var p = Near(e);
                if (p != null) Storm(e, AngleTo(e, p), time);
            }
            foreach (var v in p1) LodFight.Volley(e, w, b.Run, v, c, time);
        }

        /// <summary>P1's Blue Storm (b2): one shot from 1, 2 and 3 tiles either side of an axis at the player, each turned 5
        /// a tile toward the axis (they cross it about 11 tiles out), and the same six origins back the other way.</summary>
        private static void Storm(Entity host, double axis, TickTime time)
        {
            double side = (axis - 90) * Math.PI / 180;
            for (int k = 1; k <= 3; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    double x = host.X + s * k * Math.Cos(side), y = host.Y + s * k * Math.Sin(side), a = axis + s * 5 * k;
                    LodShot.Fire(host, 2, x, y, a);
                    LodShot.Fire(host, 2, x, y, a + 180);
                }
        }

        // ---- P2 and P5: after the player at about 4 tiles a second, stopping 3 (P2) or 3.5 (P5) off

        private static void Chase(Enemy e, double keep, TickTime time)
        {
            var p = Near(e);
            if (p == null || e.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return;
            double d = Math.Sqrt((p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y));
            if (d > keep) LodFight.Toward(e, p.X, p.Y, Math.Min(d - keep, 4.0 * time.ElapsedMsDelta / 1000.0));
        }

        // ---- P3: the dive cycle

        private void P3(Enemy e, DraconisWorld w, Body b, TickTime time)
        {
            double t = b.Ms - b.DiveAt;
            Frames(e, w, b, t, time);
            if (b.Step < 9) return;
            foreach (var v in p3) LodFight.Volley(e, w, b.Run, v, t - 2400, time);
            // dives again after the full time, or at once when this surfacing has taken 10% of his HP (early dives after 4981-6716,
            // full ones after 0-4505: the threshold between, 10% = 4875)
            if (t >= SurfaceMs || b.HpMark - e.Health >= e.MaxHealth * 0.10)
            {
                b.DiveAt = b.Ms;
                b.Step = -1;
                Frames(e, w, b, 0, time);
            }
        }

        private static void Frames(Enemy e, DraconisWorld w, Body b, double t, TickTime time)
        {
            while (b.Step + 1 < DiveFrames.Length && t >= DiveFrames[b.Step + 1])
            {
                b.Step++;
                switch (b.Step)
                {
                    case 0:
                        e.SetCondition(ConditionEffectIndex.Invincible, true);
                        e.SetCondition(ConditionEffectIndex.Armored, false);
                        e.Look("SetAlt4");
                        break;
                    case 1: e.Look("SetAlt5"); break;
                    case 2: e.Look("SetAlt6"); break;
                    case 3: e.Look("SetAlt3"); break;
                    case 4:
                        Size(e, 0);
                        e.Look("");
                        break;
                    case 5:
                        Pick(w, b);
                        e.Move(b.SpotX, b.SpotY);
                        Size(e, 60);
                        e.Look("SetAlt6");
                        w.NikaoSurface(b.SpotX, b.SpotY);
                        break;
                    case 6:
                        Size(e, 200);
                        e.Look("SetAlt5");
                        break;
                    case 7: e.Look("SetAlt4"); break;
                    case 8: e.Look(""); break;
                    case 9:
                        e.SetCondition(ConditionEffectIndex.Invincible, false);
                        e.SetCondition(ConditionEffectIndex.Armored, true);
                        b.HpMark = e.Health;
                        b.Run = new LodFight.Run(); // each surfacing's spiral starts afresh
                        break;
                    case 10: e.SetCondition(ConditionEffectIndex.Armored, false); break;
                }
            }
        }

        /// <summary>The next surfacing: one of the eight pools (the seven and the middle) at random, never the one he
        /// left.</summary>
        private static void Pick(DraconisWorld w, Body b)
        {
            var spots = w.NikaoSpots();
            int left = 0;
            foreach (var s in spots) if (!AtSpot(s, b)) left++;
            if (left == 0) return;
            int n = Random.Next(left);
            foreach (var s in spots)
            {
                if (AtSpot(s, b)) continue;
                if (n-- > 0) continue;
                b.SpotX = s[0];
                b.SpotY = s[1];
                return;
            }
        }

        // ---- P4

        private static void P4(Enemy e, DraconisWorld w, Body b, TickTime time)
        {
            while (b.Step + 1 < P4Frames.Length && b.Ms >= P4Frames[b.Step + 1])
            {
                b.Step++;
                switch (b.Step)
                {
                    case 0:
                        e.SetCondition(ConditionEffectIndex.Invincible, true); // 0.8 s with the table's Invulnerable
                        e.SetCondition(ConditionEffectIndex.Armored, false);
                        e.Look("SetAlt4");
                        break;
                    case 1: e.Look("SetAlt5"); break;
                    case 2: e.Look("SetAlt6"); break;
                    case 3: e.Look("SetAlt3"); break;
                    case 4:
                        Size(e, 0);
                        e.Look("");
                        e.SetCondition(ConditionEffectIndex.Invincible, false);
                        break;
                    case 5:
                        e.Move(MidX, MidY);
                        Size(e, 60);
                        e.Look("SetAlt6");
                        break;
                    case 6:
                        Size(e, 200);
                        e.Look("SetAlt5");
                        break;
                    case 7: e.Look("SetAlt4"); break;
                    case 8: e.Look(""); break;
                    case 9: Corners(e, time); break;
                }
            }
            // Feargus second: his b3 walls from 9.3 s, a 2.0 s cycle
            if (w.Second == LodDragon.Feargus && b.Ms >= 9300)
            {
                double c = b.Ms - 9300, local = c % 2000;
                long key = (long)(c / 2000) * 3 + (local < 400 ? 0 : local < 1000 ? 1 : 2);
                if (key != b.Slot && Near(e) != null)
                {
                    b.Slot = key;
                    switch (key % 3)
                    {
                        case 0: Wall(e, 90, time); Wall(e, 270, time); break;
                        case 1: for (int a = 45; a < 360; a += 90) Pair(e, a, time); break;
                        default: Wall(e, 0, time); Wall(e, 180, time); break;
                    }
                }
            }
        }

        /// <summary>P4's b11 (no damage, Slowed 2 s): one from each corner of the room toward the middle (20 tiles a second
        /// for 1.125 s: corner to middle).</summary>
        private static void Corners(Entity host, TickTime time)
        {
            LodShot.Fire(host, 11, 112.5, 65.5, 45);
            LodShot.Fire(host, 11, 144.5, 65.5, 135);
            LodShot.Fire(host, 11, 144.5, 97.5, 225);
            LodShot.Fire(host, 11, 112.5, 97.5, 315);
        }

        /// <summary>Feargus second, P4: a wall of four b3 heading a, from 3 tiles either side across it and 2 either side half a tile
        /// ahead.</summary>
        private static void Wall(Entity host, double a, TickTime time)
        {
            double across = (a - 90) * Math.PI / 180, ahead = a * Math.PI / 180;
            for (int s = -1; s <= 1; s += 2)
            {
                LodShot.Fire(host, 3, host.X + s * 3 * Math.Cos(across), host.Y + s * 3 * Math.Sin(across), a);
                LodShot.Fire(host, 3, host.X + s * 2 * Math.Cos(across) + 0.5 * Math.Cos(ahead),
                    host.Y + s * 2 * Math.Sin(across) + 0.5 * Math.Sin(ahead), a);
            }
        }

        /// <summary>Feargus second, P4: two b3 heading a diagonal, 2.55 tiles either side across it.</summary>
        private static void Pair(Entity host, double a, TickTime time)
        {
            double across = (a - 90) * Math.PI / 180;
            for (int s = -1; s <= 1; s += 2)
                LodShot.Fire(host, 3, host.X + s * 2.55 * Math.Cos(across), host.Y + s * 2.55 * Math.Sin(across), a);
        }

        // ---- P5

        private static void P5(Enemy e, Body b, TickTime time)
        {
            // the circling round the middle (the table's move) 6.2 to 9.4 s in, the chase either side
            if (b.Ms < 6200 || b.Ms >= 9400)
            {
                Chase(e, 3.5, time);
                return;
            }
            // circling: four b15 volleys 0.8 s apart from 6.4 s
            if (b.Ms < 6400) return;
            long k = (long)((b.Ms - 6400) / 800);
            if (k >= 4 || k == b.Slot) return;
            b.Slot = k;
            var p = Near(e);
            if (p != null) Converge(e, AngleTo(e, p), time);
        }

        /// <summary>P5's circling b15: three single shots at the player from three points a tile apart across the axis, each turned 10
        /// toward it.</summary>
        private static void Converge(Entity host, double axis, TickTime time)
        {
            double side = (axis - 90) * Math.PI / 180;
            for (int s = -1; s <= 1; s++)
                LodShot.Fire(host, 15, host.X + s * Math.Cos(side), host.Y + s * Math.Sin(side), axis + s * 10);
        }

        // ---- the death: to the middle at about 7.5 tiles a second, size 200 to 180 in 1.4 s

        private static void Dying(Enemy e, Body b, TickTime time)
        {
            LodFight.Toward(e, MidX, MidY, 7.5 * time.ElapsedMsDelta / 1000.0);
            if (e.Size > 180) Size(e, Math.Max(180, Math.Min(e.Size, 200 - 3 * (int)(b.Ms / 200))));
        }
    }

    /// <summary>A Blue Egg. The six at the start are the world's (NikaoBirth: Invincible from birth, they shrink away). P4's four: born
    /// Invulnerable with the blink style, size 140 growing 5 every 0.2 s to 180, hittable after 1.6 s; damage styles SetAlt2 then
    /// SetAlt3; at half HP it hatches: HP back to full, Invincible, SetAlt1 and two Azure Soul Shards on it. It stays until the death
    /// .</summary>
    internal class NikaoEgg : Behavior
    {
        private sealed class Egg { public double Ms; public bool Decor, Hatched; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.World as DraconisWorld;
            if (e == null || w == null) return;
            var g = state as Egg;
            if (g == null)
            {
                state = g = new Egg { Decor = host.HasConditionEffect(ConditionEffectIndex.Invincible) };
                if (g.Decor) return;
                e.HpFloor = 1;
                host.SetCondition(ConditionEffectIndex.Invulnerable, true);
                host.Look("SetAlt5");
                host.Size = 140;
                // white Flashings of 1.0 s four times and 1.6 s once at its birth
                LodShot.Flash(host, 1, 4, 0xFFFFFFFF);
                LodShot.Flash(host, 1.6f, 1, 0xFFFFFFFF);
                return;
            }
            if (g.Decor || g.Hatched) return;
            g.Ms += time.ElapsedMsDelta;
            int size = Math.Min(180, 140 + 5 * (int)(g.Ms / 200));
            if (host.Size < size)
            {
                host.Size = size;
            }
            if (g.Ms >= 1600 && host.HasConditionEffect(ConditionEffectIndex.Invulnerable))
                host.SetCondition(ConditionEffectIndex.Invulnerable, false);
            if (e.Health <= e.MaxHealth * 0.5)
            {
                // the last HP before a hatch was 4636-5405 in all 16 eggs (50% = 4500)
                g.Hatched = true;
                e.Health = e.MaxHealth;
                host.SetCondition(ConditionEffectIndex.Invincible, true);
                host.Look("SetAlt1");
                for (int i = 0; i < 2; i++)
                    w.Add("LOD Azure Soul Shard", host.X + (float)(Random.NextDouble() - 0.5), host.Y + (float)(Random.NextDouble() - 0.5));
                return;
            }
            if (e.Health <= e.MaxHealth * 0.75) host.Look("SetAlt3");
            else if (e.Health <= e.MaxHealth * 0.93) host.Look("SetAlt2");
        }
    }

    /// <summary>An Azure Soul Shard's first second: Invulnerable.</summary>
    internal class NikaoShardStart : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            double ms = state is double d ? d : -1;
            if (ms < 0)
            {
                host.SetCondition(ConditionEffectIndex.Invulnerable, true);
                LodShot.Flash(host, 0.2f, 5, 0xFFFFFFFF); // at its birth
            }
            if (ms >= 1000) return;
            ms = Math.Max(0, ms) + time.ElapsedMsDelta;
            if (ms >= 1000) host.SetCondition(ConditionEffectIndex.Invulnerable, false);
            state = ms;
        }
    }

    /// <summary>A Shot Spawner's end: removed ms after every P4 egg has hatched and every shard is dead. An egg not yet
    /// hatched is one without Invincible.</summary>
    internal class NikaoSpawnerEnd : Behavior
    {
        private readonly int ms;

        public NikaoSpawnerEnd(int ms)
        {
            this.ms = ms;
        }

        private sealed class End { public bool Armed; public double Clear; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null) return;
            var s = state as End ?? new End();
            state = s;
            ushort egg = w.Type("LOD Blue Egg"), shard = w.Type("LOD Azure Soul Shard");
            bool any = false, left = false;
            foreach (var en in w.Enemies.Values)
            {
                if (en.ObjectType == shard) { any = left = true; break; }
                if (en.ObjectType != egg) continue;
                any = true;
                if (!en.HasConditionEffect(ConditionEffectIndex.Invincible)) { left = true; break; }
            }
            if (any) s.Armed = true;
            if (left || !s.Armed)
            {
                s.Clear = 0;
                return;
            }
            s.Clear += time.ElapsedMsDelta;
            if (s.Clear >= ms) w.Remove(host);
        }
    }
    /// <summary>Nikao's Flashings outside the pools' and P4's (DraconisWorld.Nikao.cs), at the wake 1.0 s five times and
    /// once, opaque white, then once opaque blue 1.2 s later; at t12 and at t23 1.0 s twice, opaque white.</summary>
    internal class NikaoLook : Behavior
    {
        private sealed class Look { public string Phase; public double Woke = -1; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var look = state as Look ?? (Look)(state = new Look());
            object o;
            host.StateStorage.TryGetValue(LodFight.PhaseKey, out o);
            var phase = o as string;
            if (phase != look.Phase)
            {
                if (look.Phase == "dormant" && phase != "dying")
                {
                    LodShot.Flash(host, 1, 5, 0xFFFFFFFF);
                    LodShot.Flash(host, 1, 1, 0xFFFFFFFF);
                    look.Woke = 0;
                }
                else if (phase == "t12" || phase == "t23") LodShot.Flash(host, 1, 2, 0xFFFFFFFF);
                look.Phase = phase;
            }
            if (look.Woke < 0) return;
            look.Woke += time.ElapsedMsDelta;
            if (look.Woke < 1200) return;
            look.Woke = -1;
            if (phase != "dying") LodShot.Flash(host, 1, 1, 0x000000FF);
        }
    }
}
