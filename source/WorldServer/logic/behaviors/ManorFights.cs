using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // The Manor of the Immortals (BehaviorDb.Manor.cs), after Exalted Sanctum's (AGPL-3.0).

    // Lord Ruthven. Woken (9.5 tiles) he throws four coffins out round his rug and flies, unseen,
    // from corner to corner of it, a ring of shots as he leaves each and bats in his wake; landed,
    // he can be hurt and throws seven volleys of daggers. At half health he flies to the middle: the
    // coffins wake and can be hurt while he can't, and with them gone he circles the middle, open
    // to hurt again. Near death he flies to the middle and falls with a swarm of bats.
    internal class RuthvenFight : Behavior
    {
        private const double Wake = 9.5, CoffinOut = 8.5, Corner = 6, FlySpeed = 10, CircleRadius = 4.5, CircleSpeed = 2.4, DyingShare = 0.03;
        private const int ThrowAt = 3000, ThrowMs = 1500, RingAt = 4000, VolleyMs = 1600, FirstVolley = 3000, Volleys = 7, RingAfter = 400;
        private const int NormalAt = 2200, OpenAt = 3200, TauntToOpen = 3200, LandToTaunt = 1000, DeathMs = 2000;
        private const int Dagger = 0, Ring = 1;
        private static readonly int[][] Corners = { new[] { 1, 1 }, new[] { -1, 1 }, new[] { -1, -1 }, new[] { 1, -1 } };
        private static readonly int[][] Sides = { new[] { 0, -1 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 } };

        private readonly string coffin, trailBat, swarmer;
        private readonly double pace;

        // coffin: what he throws out; trailBat: the bats in his wake; swarmer: the bats he lets
        // loose landing in the middle and dying; pace scales his volleys
        public RuthvenFight(string coffin, string trailBat, string swarmer, double pace = 1)
        {
            this.coffin = coffin;
            this.trailBat = trailBat;
            this.swarmer = swarmer;
            this.pace = pace;
        }

        private enum Phase { Waiting, Opening, Corners, ToMiddle, Middle, Circling, Dying, Dead }

        private sealed class Fight
        {
            public Phase Phase;
            public float CX, CY, TX, TY;
            public long Start, RingTime, PhaseTime, LastVolley, FlightAt, NextBat, LandedAt;
            public int Volley, LastShape = -1, CornerIndex = -1;
            public bool Flying, Armed, Thrown, CoffinsOut, Landed, Normal, Open, Taunted, OpenedCoffins;
            public double CircleAngle;
            public readonly List<Entity> Coffins = new List<Entity>();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            // he stands half a tile north-east of his hall's middle (tools/build_manor.py)
            state = new Fight { CX = (float)Math.Floor(host.X), CY = (float)Math.Floor(host.Y) + 1 };
            FightShots.Invincible(host, true);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host is not Enemy enemy || host.World == null)
                return;
            var now = time.TotalElapsedMs;
            if (f.Phase == Phase.Waiting)
            {
                if (host.GetNearestEntity(Wake, null) == null)
                    return;
                f.Phase = Phase.Opening;
                f.Start = now;
                FightShots.Say(host, "Come, my minions. It seems that Lord Oryx has brought us supper!");
                FightShots.Flash(host, 0xFFFF0000, 1f, 3);
                return;
            }
            if (f.Phase == Phase.Dead)
                return;
            if (f.Phase != Phase.Dying && enemy.Health <= enemy.MaxHealth * DyingShare)
            {
                FightShots.Invulnerable(host, true);
                StartFlight(f, now, f.CX, f.CY);
                f.Phase = Phase.Dying;
                f.PhaseTime = now;
                f.Taunted = f.Landed = false;
                return;
            }
            switch (f.Phase)
            {
                case Phase.Opening:
                    if (!f.Thrown && now - f.Start >= ThrowAt)
                    {
                        f.Thrown = true;
                        foreach (var w in Sides)
                            host.World.BroadcastIfVisible(new ShowEffect
                            {
                                EffectType = EffectType.Throw,
                                Color = new ARGB(0xFF5A2A1E),
                                TargetObjectId = host.Id,
                                Pos1 = new Position(f.CX + w[0] * (float)CoffinOut, f.CY + w[1] * (float)CoffinOut)
                            }, host);
                    }
                    if (f.Thrown && !f.CoffinsOut && now - f.Start >= ThrowAt + ThrowMs)
                        CoffinsLand(host, f);
                    if (now - f.Start >= RingAt)
                    {
                        f.Phase = Phase.Corners;
                        RingOut(host, f, now);
                    }
                    break;
                case Phase.Corners:
                    if (!f.CoffinsOut && now - f.Start >= ThrowAt + ThrowMs)
                        CoffinsLand(host, f);
                    Fly(host, f, now, time.ElapsedMsDelta);
                    CornerTick(host, f, now);
                    if (enemy.Health <= enemy.MaxHealth / 2)
                    {
                        StartFlight(f, now, f.CX, f.CY);
                        f.Phase = Phase.ToMiddle;
                        f.Landed = false;
                    }
                    break;
                case Phase.ToMiddle:
                    if (Fly(host, f, now, time.ElapsedMsDelta) && !f.Landed)
                    {
                        f.Landed = true;
                        f.PhaseTime = now;
                        FightShots.Flash(host, 0xFFFFFFFF, 0.5f, 1);
                        for (var i = 0; i < 3; i++)
                            FightShots.Add(host, swarmer, host.X, host.Y);
                    }
                    if (f.Landed && !f.Normal && now - f.PhaseTime >= 200)
                    {
                        f.Normal = true;
                        host.AltTextureIndex = 0;
                    }
                    if (f.Landed && now - f.PhaseTime >= LandToTaunt)
                    {
                        f.Phase = Phase.Middle;
                        f.PhaseTime = now;
                        f.OpenedCoffins = f.Armed = false;
                        FightShots.Say(host, "I will turn your blood into my wine!");
                        FightShots.Flash(host, 0xFFFF0000, 0.5f, 6);
                        foreach (var c in f.Coffins)
                            if (!FightShots.Gone(c))
                                FightShots.Flash(c, 0xFFFFFFFF, 0.6f, 5);
                        f.LastVolley = now - VolleyMs + FirstVolley;
                    }
                    break;
                case Phase.Middle:
                    if (!f.Armed && now - f.PhaseTime >= FirstVolley)
                    {
                        f.Armed = true;
                        foreach (var c in f.Coffins)
                            CoffinLid.Arm(c);
                    }
                    if (!f.OpenedCoffins && now - f.PhaseTime >= TauntToOpen)
                    {
                        f.OpenedCoffins = true;
                        FightShots.Invincible(host, false);
                        FightShots.Invulnerable(host, true);
                        foreach (var c in f.Coffins)
                            CoffinLid.Open(c);
                    }
                    Volley(host, f, now);
                    if (f.OpenedCoffins && f.Coffins.TrueForAll(FightShots.Gone))
                    {
                        f.Phase = Phase.Circling;
                        f.PhaseTime = now;
                        f.Open = false;
                        f.CircleAngle = Math.Atan2(host.Y - f.CY, host.X - f.CX);
                        FightShots.Say(host, "Blasphemous vagrants! The next coffin shall be yours!");
                        FightShots.Flash(host, 0xFFFFFFFF, 1f, 3);
                        f.LastVolley = now - VolleyMs + FirstVolley;
                    }
                    break;
                case Phase.Circling:
                    if (!f.Open && now - f.PhaseTime >= TauntToOpen)
                    {
                        f.Open = true;
                        FightShots.Invulnerable(host, false);
                    }
                    Circle(host, f, time.ElapsedMsDelta);
                    Volley(host, f, now);
                    break;
                case Phase.Dying:
                    var there = Fly(host, f, now, time.ElapsedMsDelta);
                    if (!f.Taunted && (there && now - f.LandedAt >= 200 || now - f.PhaseTime >= 2000))
                    {
                        f.Taunted = true;
                        f.Flying = false;
                        f.PhaseTime = now;
                        host.AltTextureIndex = 0;
                        FightShots.Say(host, "DRRRRRAAT!");
                        FightShots.Flash(host, 0xFF000000, 0.4f, 5);
                    }
                    if (f.Taunted && now - f.PhaseTime >= DeathMs)
                    {
                        for (var i = 0; i < 5; i++)
                            FightShots.Add(host, swarmer, host.X, host.Y);
                        f.Phase = Phase.Dead;
                        foreach (var c in f.Coffins)
                            if (!FightShots.Gone(c))
                                c.World.LeaveWorld(c);
                        enemy.Death(ref time);
                    }
                    break;
            }
        }

        private int Cd(int ms) => (int)(ms * pace);

        private void RingOut(Entity host, Fight f, long now)
        {
            FightShots.Fire(host, Ring, Random.NextDouble() * 360, 20, 18, Random);
            f.CornerIndex = f.CornerIndex < 0 ? Random.Next(4) : (f.CornerIndex + (Random.Next(2) == 0 ? 1 : 3)) % 4;
            StartFlight(f, now, f.CX + Corners[f.CornerIndex][0] * (float)Corner, f.CY + Corners[f.CornerIndex][1] * (float)Corner);
            f.RingTime = now;
            f.Volley = 0;
            f.Normal = f.Open = f.Landed = false;
        }

        private static void StartFlight(Fight f, long now, float x, float y)
        {
            f.TX = x;
            f.TY = y;
            f.Flying = true;
            f.FlightAt = now + 200;
            f.NextBat = now;
            f.Normal = false;
        }

        // true once he is where he was flying to
        private bool Fly(Entity host, Fight f, long now, int dt)
        {
            if (!f.Flying)
                return true;
            if (now >= f.FlightAt)
            {
                if (host.AltTextureIndex != 1)
                {
                    FightShots.Invincible(host, true);
                    host.AltTextureIndex = 1;
                }
                double dx = f.TX - host.X, dy = f.TY - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                var step = FlySpeed * dt / 1000.0;
                if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed)) { }
                else if (step >= d)
                {
                    host.Move(f.TX, f.TY);
                    f.Flying = false;
                    f.LandedAt = now;
                }
                else
                    host.Move((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            }
            if (now >= f.NextBat)
            {
                f.NextBat = now + 200;
                FightShots.Add(host, trailBat, host.X, host.Y);
            }
            return !f.Flying;
        }

        private void CornerTick(Entity host, Fight f, long now)
        {
            var t = now - f.RingTime;
            if (!f.Normal && t >= NormalAt)
            {
                f.Normal = true;
                host.AltTextureIndex = 0;
            }
            if (!f.Open && t >= OpenAt)
            {
                f.Open = true;
                FightShots.Invincible(host, false);
            }
            if (f.Volley < Volleys && t >= FirstVolley + f.Volley * Cd(VolleyMs))
            {
                f.Volley++;
                Shape(host, f);
            }
            if (f.Volley >= Volleys && t >= FirstVolley + (Volleys - 1) * Cd(VolleyMs) + RingAfter)
                RingOut(host, f, now);
        }

        private void Volley(Entity host, Fight f, long now)
        {
            if (now - f.LastVolley < Cd(VolleyMs))
                return;
            f.LastVolley = now;
            Shape(host, f);
        }

        // one of four shapes of daggers at the nearest player, never the same twice running
        private void Shape(Entity host, Fight f)
        {
            var target = host.GetNearestEntity(20, null);
            if (target == null)
                return;
            var aim = Math.Atan2(target.Y - host.Y, target.X - host.X) * 180 / Math.PI;
            int shape;
            do shape = Random.Next(4); while (shape == f.LastShape);
            f.LastShape = shape;
            switch (shape)
            {
                case 0:
                    FightShots.Fire(host, Dagger, aim, rng: Random);
                    FightShots.Fire(host, Dagger, aim - 50, 4, 15, Random);
                    FightShots.Fire(host, Dagger, aim + 50, 4, 15, Random);
                    break;
                case 1:
                    foreach (var a in new[] { -80, 0, 80 })
                        FightShots.Fire(host, Dagger, aim + a, 3, 15, Random);
                    break;
                case 2:
                    FightShots.Fire(host, Dagger, aim - 80, 2, 15, Random);
                    FightShots.Fire(host, Dagger, aim + 20, 6, 15, Random);
                    break;
                default:
                    FightShots.Fire(host, Dagger, aim + 80, 2, 15, Random);
                    FightShots.Fire(host, Dagger, aim - 20, 6, 15, Random);
                    break;
            }
        }

        private static void Circle(Entity host, Fight f, int dt)
        {
            f.CircleAngle += CircleSpeed / CircleRadius * dt / 1000.0;
            float x = f.CX + (float)(Math.Cos(f.CircleAngle) * CircleRadius), y = f.CY + (float)(Math.Sin(f.CircleAngle) * CircleRadius);
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            var step = Math.Max(CircleSpeed, FlySpeed / 2) * dt / 1000.0;
            if (step >= d)
                host.Move(x, y);
            else
                host.Move((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
        }

        private void CoffinsLand(Entity host, Fight f)
        {
            f.CoffinsOut = true;
            foreach (var w in Sides)
            {
                var c = FightShots.Add(host, coffin, f.CX + w[0] * CoffinOut, f.CY + w[1] * CoffinOut);
                FightShots.Flash(c, 0xFFFF0000, 0.6f, 5);
                CoffinLid.Close(c, w[1] < 0, pace);
                f.Coffins.Add(c);
            }
        }
    }

    // A Coffin Creature's lid: a star of five shots every two seconds. Those Lord Ruthven throws
    // out start shut and can't be hurt; armed they also shoot at the nearest player every 0.4 s,
    // and opened they can be hurt.
    internal class CoffinLid : Behavior
    {
        private const int CrossMs = 2000, FirstCross = 3000, AimMs = 400;
        private const double AimRange = 10;

        private sealed class Lid
        {
            public bool Armed, North;
            public double Pace = 1;
            public long Born, LastCross, LastAim;
            public int Crosses;
        }

        private static readonly ConditionalWeakTable<Entity, Lid> Lids = new ConditionalWeakTable<Entity, Lid>();

        internal static bool IsRuthvens(Entity coffin) => Lids.TryGetValue(coffin, out _);

        internal static void Close(Entity coffin, bool north, double pace)
        {
            Lids.AddOrUpdate(coffin, new Lid { North = north, Pace = pace });
            FightShots.Invulnerable(coffin, true);
        }

        internal static void Arm(Entity coffin)
        {
            if (!FightShots.Gone(coffin) && Lids.TryGetValue(coffin, out var lid))
                lid.Armed = true;
        }

        internal static void Open(Entity coffin)
        {
            if (FightShots.Gone(coffin))
                return;
            Arm(coffin);
            FightShots.Invulnerable(coffin, false);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (!Lids.TryGetValue(host, out var lid))
            {
                // one of the map's own coffins: its lid alone
                lid = state as Lid ?? new Lid();
                state = lid;
            }
            var now = time.TotalElapsedMs;
            if (lid.Born == 0)
                lid.Born = now;
            if (now - lid.Born >= FirstCross && now - lid.LastCross >= CrossMs * lid.Pace)
            {
                lid.LastCross = now;
                double a = (lid.Crosses + (lid.North ? 1 : 0)) % 2 == 0 ? 126 : 306;
                lid.Crosses++;
                FightShots.Fire(host, 0, a + 144 + 144, 5, 72, Random);
            }
            if (lid.Armed && now - lid.LastAim >= AimMs * lid.Pace && FightShots.AtNearest(host, 0, AimRange, rng: Random))
                lid.LastAim = now;
        }
    }

    internal class RuthvensCoffinTransition : Transition
    {
        public RuthvensCoffinTransition(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, TickTime time, ref object state) => CoffinLid.IsRuthvens(host);
    }

    // The Coffin, the Manor's hidden treasure: brought to three quarters of its health it lets out
    // Nosferatu, one a second, and six waves of three bats.
    internal class CoffinOpen : Behavior
    {
        private const double At = 0.75;
        private const int BatWaves = 6, BatsAWave = 3, WaveMs = 300, SecondMs = 1000;
        private readonly string nosferatu, bat;
        private readonly int count;

        public CoffinOpen(string nosferatu, string bat, int count)
        {
            this.nosferatu = nosferatu;
            this.bat = bat;
            this.count = count;
        }

        private sealed class Opening
        {
            public long Opened = -1;
            public int Waves, Nosferatu;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host is not Enemy enemy || host.World == null)
                return;
            var o = state as Opening ?? new Opening();
            state = o;
            if (o.Opened < 0)
            {
                if (enemy.Health > enemy.MaxHealth * At)
                    return;
                o.Opened = time.TotalElapsedMs;
                FightShots.Flash(host, 0xFFFF0000, 0.4f, 4);
            }
            var t = time.TotalElapsedMs - o.Opened;
            if (o.Nosferatu < count && t >= o.Nosferatu * SecondMs)
            {
                o.Nosferatu++;
                FightShots.Add(host, nosferatu, host.X, host.Y);
            }
            while (o.Waves < BatWaves && t >= o.Waves * WaveMs)
            {
                o.Waves++;
                for (var i = 0; i < BatsAWave; i++)
                    FightShots.Add(host, bat, host.X, host.Y);
            }
        }
    }

    // a blast round the monster itself every `coolDownMs` while a player is within sight
    internal class Pulse : Behavior
    {
        private readonly float radius;
        private readonly int damage, coolDownMs;
        private readonly double sight;
        private readonly uint color;

        public Pulse(double radius, int damage, int coolDownMs, double sight = 10, uint color = 0xFF8A8A8A)
        {
            this.radius = (float)radius;
            this.damage = damage;
            this.coolDownMs = coolDownMs;
            this.sight = sight;
            this.color = color;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? coolDownMs) - time.ElapsedMsDelta;
            if (cool <= 0 && host.World != null && !host.HasConditionEffect(ConditionEffectIndex.Stunned) && host.GetNearestEntity(sight, null) != null)
            {
                var at = new Position(host.X, host.Y);
                host.World.BroadcastIfVisible(new AoeMessage(at, radius, damage, 0, 0, host.ObjectType, new ARGB(color)), host);
                host.World.AOE(at, radius, true, p => (p as IPlayer)?.Damage(damage, host));
                cool = coolDownMs;
            }
            state = cool;
        }
    }
}
