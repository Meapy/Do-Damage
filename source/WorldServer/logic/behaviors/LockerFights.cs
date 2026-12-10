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
    // Davy Jones' Locker (BehaviorDb.DavyJones.cs), after Exalted Sanctum's (AGPL-3.0): Davy and
    // his lanterns, the Ghost Pirate Srs he calls, and the ghosts that come back.

    // shared by the Locker's and the Manor's fights: shots by a monster's own projectile, aimed
    // or in rings, without a Shoot behaviour's cooldown
    internal static class FightShots
    {
        // `count` shots of projectile `index`, centred on `angle` (degrees), `gap` degrees apart
        public static void Fire(Entity host, int index, double angle, int count = 1, double gap = 0, Random rng = null)
        {
            if (host?.World == null || host.HasConditionEffect(ConditionEffectIndex.Stunned))
                return;
            if (!host.ObjectDesc.Projectiles.TryGetValue(index, out var desc))
                return;
            count = EnemyShot.Shots(host, count);
            var first = angle - gap * (count - 1) / 2;
            EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, rng ?? new Random()), new Position(host.X, host.Y),
                (float)(first * Math.PI / 180), (float)(gap * Math.PI / 180), count);
        }

        // at the nearest player within range, if there is one
        public static bool AtNearest(Entity host, int index, double range, int count = 1, double gap = 0, Random rng = null)
        {
            var p = host.GetNearestEntity(range, null);
            if (p == null)
                return false;
            Fire(host, index, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, count, gap, rng);
            return true;
        }

        // a step of `tilesPerSecond` towards the nearest player within range, stopping a tile short
        public static void StepToNearest(Entity host, double tilesPerSecond, int dtMs, double range = 30)
        {
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var p = host.GetNearestEntity(range, null);
            if (p == null)
                return;
            double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 1)
                return;
            var step = Math.Min(d - 1, tilesPerSecond * dtMs / 1000.0);
            host.ValidateAndMove(host.X + (float)(dx / d * step), host.Y + (float)(dy / d * step));
        }

        public static void Flash(Entity e, uint color, float period = 0.4f, int cycles = 3) =>
            e.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Flashing,
                TargetObjectId = e.Id,
                Pos1 = new Position(period, cycles),
                Color = new ARGB(color),
            }, e);

        public static void Say(Entity host, string text) =>
            host.World?.Broadcast(new Text
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.IdName),
                ObjectId = host.Id,
                NumStars = -1,
                BubbleTime = 3,
                Recipient = "",
                Txt = text
            });

        public static void Invincible(Entity host, bool on)
        {
            if (on) host.ApplyConditionEffect(ConditionEffectIndex.Invincible, -1);
            else host.RemoveCondition(ConditionEffectIndex.Invincible);
        }

        public static void Invulnerable(Entity host, bool on)
        {
            if (on) host.ApplyConditionEffect(ConditionEffectIndex.Invulnerable, -1);
            else host.RemoveCondition(ConditionEffectIndex.Invulnerable);
        }

        // left its world, or on the way out (LeaveWorld only marks it Dead)
        public static bool Gone(Entity e) => e == null || e.Dead || e.World == null;

        public static Entity Add(Entity host, string id, double x, double y)
        {
            var e = Entity.Resolve(host.GameServer, id);
            e.Move((float)x, (float)y);
            host.World.EnterWorld(e);
            return e;
        }

        // the world's monsters called `id` within `range` of host
        public static List<Enemy> Near(Entity host, string id, double range)
        {
            var list = new List<Enemy>();
            if (host.World == null)
                return list;
            foreach (var e in host.World.Enemies.Values)
                if (!Gone(e) && e.ObjectDesc.IdName == id && e.DistTo(host) <= range)
                    list.Add(e);
            return list;
        }
    }

    // Davy Jones. Hidden until a player comes within 7 tiles, then he rises and chases the nearest
    // player with slashes. Once a lantern is lit he walks and calls Ghost Pirate Srs (four at a
    // time); with every lantern by him lit his pirates go, he breathes for two seconds and then can
    // be hurt, for a quarter of his health or ten seconds, before he puts the lanterns out and
    // chases again. Below 75% and 50% his walking attacks grow.
    internal class DavyFight : Behavior
    {
        private const double WakeRange = 7, ChaseSpeed = 6.0, WalkSpeed = 2.75, Reach = 30;
        private const int RiseMs = 1200, BreathStartMs = 400, BreathMs = 2000, BreathStepMs = 400, ResetMs = 400, ChaseAgainMs = 1600;
        private const int VulnerableCapMs = 10000, Squad = 4;
        private const int Slash = 0, Spinner = 1;
        private static readonly string[] Lines = { "On your knees ye slimy sea slurp!", "Be gone with ye!", "Avast, ye filthy mongrel!" };

        private readonly string lit, dark, pirate;
        private readonly double pace;

        // lit and dark are the lanterns' two forms, pirate what he calls; pace scales his cooldowns
        public DavyFight(string lit, string dark, string pirate, double pace = 1)
        {
            this.lit = lit;
            this.dark = dark;
            this.pirate = pirate;
            this.pace = pace;
        }

        private enum Phase { Hidden, Rising, Chase, Walk, AllLit, Vulnerable, Reset }

        private sealed class Fight
        {
            public Phase Phase = Phase.Hidden;
            public int Ms, ShotA, ShotB, SecondVolley = -1, PirateWait;
            public double Line;
            public bool Taunted;
            public float HomeX, HomeY;
            public readonly List<Entity> Pirates = new List<Entity>();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Fight { HomeX = host.X, HomeY = host.Y };
            host.Size = 0;
            FightShots.Invincible(host, true);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host is not Enemy e || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            f.Ms += dt;
            f.Pirates.RemoveAll(FightShots.Gone);
            int litCount = FightShots.Near(host, lit, Reach).Count, darkCount = FightShots.Near(host, dark, Reach).Count;
            switch (f.Phase)
            {
                case Phase.Hidden:
                    if (host.GetNearestEntity(WakeRange, null) == null)
                        return;
                    Go(f, Phase.Rising);
                    host.AltTextureIndex = 4;
                    host.Size = 60;
                    FightShots.Invincible(host, false);
                    FightShots.Invulnerable(host, true);
                    return;
                case Phase.Rising:
                    if (f.Ms >= 200 && host.Size != 120)
                        host.Size = 120;
                    if (f.Ms >= RiseMs)
                        Chase(host, f);
                    return;
                case Phase.Chase:
                    if (litCount > 0)
                    {
                        Go(f, Phase.Walk);
                        host.AltTextureIndex = 2;
                        f.ShotA = f.ShotB = 0;
                        return;
                    }
                    FightShots.StepToNearest(host, ChaseSpeed, dt);
                    if ((f.ShotA -= dt) <= 0)
                    {
                        var high = e.Health > e.MaxHealth * 0.75;
                        FightShots.AtNearest(host, Slash, 16, high ? 3 : 7, high ? 15 : 20, Random);
                        f.ShotA = Cd(high ? 2000 : 2300);
                    }
                    return;
                case Phase.Walk:
                    if (darkCount == 0 && litCount > 0)
                    {
                        AllLit(host, f);
                        return;
                    }
                    if (litCount == 0)
                    {
                        Chase(host, f);
                        return;
                    }
                    FightShots.StepToNearest(host, WalkSpeed, dt);
                    WalkShots(host, e, f, dt);
                    KeepSquad(host, f, dt);
                    return;
                case Phase.AllLit:
                    if (f.Ms >= BreathStartMs)
                        Breathe(host, f);
                    if (f.Ms >= BreathStartMs + BreathMs)
                    {
                        Go(f, Phase.Vulnerable);
                        FightShots.Invulnerable(host, false);
                        var q = e.MaxHealth / 4.0;
                        f.Line = Math.Floor((e.Health - 1) / q) * q;
                        FightShots.Flash(host, 0xFFFFFFFF);
                    }
                    return;
                case Phase.Vulnerable:
                    Breathe(host, f);
                    if (f.Line > 0 && f.Line <= e.MaxHealth * 0.25 + 1 && !f.Taunted && e.Health < f.Line + e.MaxHealth * 0.05)
                    {
                        f.Taunted = true;
                        FightShots.Say(host, Lines[Random.Next(Lines.Length)]);
                    }
                    if (f.Line > 0 && e.Health <= f.Line || f.Ms >= VulnerableCapMs)
                    {
                        Go(f, Phase.Reset);
                        FightShots.Invulnerable(host, true);
                        host.AltTextureIndex = 4;
                    }
                    return;
                case Phase.Reset:
                    if (f.Ms - dt < ResetMs && f.Ms >= ResetMs)
                        PutOut(host);
                    if (f.Ms >= ChaseAgainMs)
                        Chase(host, f);
                    return;
            }
        }

        private int Cd(int ms) => (int)(ms * pace);

        private static void Go(Fight f, Phase p)
        {
            f.Phase = p;
            f.Ms = 0;
        }

        private void Chase(Entity host, Fight f)
        {
            Go(f, Phase.Chase);
            host.AltTextureIndex = 3;
            f.ShotA = 1000;
        }

        private void AllLit(Entity host, Fight f)
        {
            Go(f, Phase.AllLit);
            foreach (var p in FightShots.Near(host, pirate, Reach))
            {
                FightShots.Flash(p, 0xFF000000);
                host.World.LeaveWorld(p);
            }
            f.Pirates.Clear();
        }

        private static void Breathe(Entity host, Fight f)
        {
            var since = f.Phase == Phase.AllLit ? f.Ms - BreathStartMs : f.Ms + BreathMs;
            host.AltTextureIndex = since / BreathStepMs % 2 == 0 ? 5 : 6;
        }

        // every lit lantern by him goes out with a ring of blasts
        private void PutOut(Entity host)
        {
            foreach (var l in FightShots.Near(host, lit, Reach))
            {
                FightShots.Fire(l, 0, 0, 6, 60, Random);
                FightShots.Add(host, dark, l.X, l.Y);
                host.World.LeaveWorld(l);
            }
        }

        private void WalkShots(Entity host, Enemy e, Fight f, int dt)
        {
            var hp = e.Health / (double)e.MaxHealth;
            f.ShotA -= dt;
            f.ShotB -= dt;
            if (hp > 0.75)
            {
                if (f.ShotA <= 0)
                {
                    FightShots.AtNearest(host, Slash, 16, rng: Random);
                    f.ShotA = Cd(400);
                }
                return;
            }
            if (f.ShotB <= 0)
            {
                FightShots.AtNearest(host, Spinner, 16, rng: Random);
                f.ShotB = Cd(hp > 0.5 ? 1200 : 600);
            }
            if (hp > 0.5)
            {
                if (f.ShotA <= 0)
                {
                    FightShots.AtNearest(host, Slash, 16, 3, 9, Random);
                    f.ShotA = Cd(1500);
                }
                return;
            }
            if (f.ShotA <= 0)
            {
                FightShots.AtNearest(host, Slash, 16, 5, 11, Random);
                f.ShotA = Cd(2000);
                f.SecondVolley = 600;
            }
            if (f.SecondVolley >= 0 && (f.SecondVolley -= dt) < 0)
                FightShots.AtNearest(host, Slash, 16, 5, 11, Random);
        }

        // a pirate every two seconds while he has fewer than four, rising somewhere in his cabin
        private void KeepSquad(Entity host, Fight f, int dt)
        {
            if ((f.PirateWait -= dt) > 0 || f.Pirates.Count >= Squad)
                return;
            float x = host.X, y = host.Y;
            for (var tries = 0; tries < 12; tries++)
            {
                float tx = f.HomeX + Random.Next(-9, 10), ty = f.HomeY + Random.Next(-6, 7);
                if (host.World.IsPassable(tx, ty, true))
                {
                    x = (int)tx + 0.5f;
                    y = (int)ty + 0.5f;
                    break;
                }
            }
            var p = FightShots.Add(host, pirate, x, y);
            p.Size = 0;
            f.Pirates.Add(p);
            f.PirateWait = 2000;
        }
    }

    // a dark lantern mends 80 health every 0.4 s; brought below a tenth, it lights
    internal class LanternMend : Behavior
    {
        private readonly string lit;
        private readonly int heal;

        public LanternMend(string lit, int heal = 80)
        {
            this.lit = lit;
            this.heal = heal;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host is not Enemy e || e.World == null || e.Dead)
                return;
            var since = (state as int? ?? 0) + time.ElapsedMsDelta;
            if (e.Health > 0 && e.Health < e.MaxHealth * 0.1)
            {
                FightShots.Flash(e, 0xFF5CE0FF);
                FightShots.Add(e, lit, e.X, e.Y);
                e.World.LeaveWorld(e);
                state = null;
                return;
            }
            if (since >= 400)
            {
                since -= 400;
                if (e.Health < e.MaxHealth)
                    e.Health = Math.Min(e.MaxHealth, e.Health + heal);
            }
            state = since;
        }
    }

    // a Ghost Pirate Sr called by Davy: unseen for 4.5 to 8.5 s, then it rises out of the deck
    internal class PirateRise : Behavior
    {
        private sealed class Rise { public int Ms, Wait; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Rise { Wait = 4500 + Random.Next(4001) };
            FightShots.Invincible(host, true);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Rise r)
                return;
            var before = r.Ms - r.Wait;
            r.Ms += time.ElapsedMsDelta;
            var t = r.Ms - r.Wait;
            if (before < 0 && t >= 0)
            {
                host.AltTextureIndex = 1;
                host.Size = 60;
            }
            if (before < 200 && t >= 200)
                host.Size = 90;
            if (before < 400 && t >= 400)
                host.Size = 100;
            if (before < 1200 && t >= 1200)
            {
                host.AltTextureIndex = 0;
                FightShots.Invincible(host, false);
            }
        }
    }

    internal class RisenTransition : Transition
    {
        public RisenTransition(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, TickTime time, ref object state) =>
            host.Size > 0 && !host.HasConditionEffect(ConditionEffectIndex.Invincible);
    }

    // The Locker's ghosts come back: killed, one leaves a copy of itself unseen where it fell,
    // which wakes again later (DormantWake, SleeperWake). A copy doesn't leave another.
    internal class ComesBack : Behavior
    {
        internal static readonly ConditionalWeakTable<Entity, object> Copies = new ConditionalWeakTable<Entity, object>();

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World == null || Copies.TryGetValue(host, out _) || host.Spawned)
                return;
            var copy = Entity.Resolve(host.GameServer, host.ObjectType);
            double a = Random.NextDouble() * 2 * Math.PI, r = Random.NextDouble();
            copy.Move(host.X + (float)(Math.Cos(a) * r), host.Y + (float)(Math.Sin(a) * r));
            copy.Size = 0;
            Copies.Add(copy, null);
            host.World.EnterWorld(copy);
        }

        internal static bool IsCopy(Entity e) => Copies.TryGetValue(e, out _);
    }

    // a copy goes to sleep; anything else stands at its size
    internal class DormantTransition : Transition
    {
        private readonly int size;

        public DormantTransition(int size, string targetState) : base(targetState) => this.size = size;

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            if (ComesBack.IsCopy(host))
                return true;
            if (host.Size != size)
                host.Size = size;
            return false;
        }
    }

    // a sleeping copy wakes once no player has been within `range` for `quietMs`
    internal class DormantWake : Transition
    {
        private readonly double range;
        private readonly int quietMs, size;

        public DormantWake(int size, string targetState, double range = 16, int quietMs = 5000) : base(targetState)
        {
            this.size = size;
            this.range = range;
            this.quietMs = quietMs;
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            var quiet = host.GetNearestEntity(range, null, true) != null ? 0 : (state as int? ?? 0) + time.ElapsedMsDelta;
            state = quiet;
            if (quiet < quietMs)
                return false;
            host.Size = size;
            return true;
        }
    }

    // a hidden ghost wakes at random while a player is within 6 tiles (about one in twenty a second)
    internal class SleeperWake : Transition
    {
        private const double Range = 6, PerSecond = 68 / 1434.0;

        public SleeperWake(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.Size != 0)
                host.Size = 0;
            if (host.GetNearestEntity(Range, null) == null)
                return false;
            return Random.NextDouble() < 1 - Math.Pow(1 - PerSecond, time.ElapsedMsDelta / 1000.0);
        }
    }

    // a ghost rising in a puff of mist: its first alt texture at 60% size, then its own size
    internal class SmokeRise : Behavior
    {
        private readonly int size;

        public SmokeRise(int size) => this.size = size;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            host.AltTextureIndex = 1;
            host.Size = 60;
            state = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var ms = (state as int? ?? 0) + time.ElapsedMsDelta;
            state = ms;
            if (ms >= 200 && host.Size != size)
                host.Size = size;
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            host.Size = size;
            host.AltTextureIndex = 0;
        }
    }

    // only some of the map's spots keep theirs: on its first tick the monster stays with this
    // chance, else it goes quietly (no loot)
    internal class AppearsByChance : Behavior
    {
        private readonly double chance;

        public AppearsByChance(double chance) => this.chance = chance;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state != null)
                return;
            state = true;
            if (Random.NextDouble() >= chance)
                host.World?.LeaveWorld(host);
        }
    }

    // below `share` of the health of the nearest of `ids` within 80 tiles
    internal class OtherHpLessTransition : Transition
    {
        private readonly string[] ids;
        private readonly double share;

        public OtherHpLessTransition(double share, string targetState, params string[] ids) : base(targetState)
        {
            this.ids = ids;
            this.share = share;
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            foreach (var id in ids)
                if (host.GetNearestEntityByName(80, id) is Enemy e && e.MaxHealth > 0)
                    return (double)e.Health / e.MaxHealth < share;
            return false;
        }
    }
}
