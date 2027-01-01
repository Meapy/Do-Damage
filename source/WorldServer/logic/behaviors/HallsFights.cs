using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.utils;

// The Lost Halls' room monsters, pots, traps and the Agonized Titan, from Exalted Sanctum's
// LostHalls.cs (AGPL-3.0, as this repository); BehaviorDb.LostHallsRooms.cs puts them together.
// Angles are degrees, 0 east and 90 south. The Elder versions attack a third more often.
namespace WorldServer.logic.behaviors
{
    /// <summary>Tells the Lost Halls when the host dies.</summary>
    internal sealed class HallsOnDeath : Behavior
    {
        private readonly Action<LostHallsWorld, Entity> _act;

        public HallsOnDeath(Action<LostHallsWorld, Entity> act) => _act = act;

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World is LostHallsWorld halls)
                _act(halls, host);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    /// <summary>A phase begins at its mark exactly, whatever the last hit did past it.</summary>
    internal sealed class SetHpShare : Behavior
    {
        private readonly double _share;

        public SetHpShare(double share) => _share = share;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => Interregnum.SetShare(host, _share);

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    /// <summary>A pillar of the spawn: Invulnerable while nobody stands within 7 tiles.</summary>
    internal sealed class SpawnPillarGuard : Behavior
    {
        private const double Near = 7;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            FightShots.Invulnerable(host, true);
            state = true;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var guarded = host.GetNearestEntity(Near, null) == null;
            if (state is bool was && was == guarded)
                return;
            FightShots.Invulnerable(host, guarded);
            state = guarded;
        }
    }

    /// <summary>A flame at the Titan: out from him to its own circle, then round it at 2 tiles a second until he takes it.</summary>
    internal sealed class FlameCircle : Behavior
    {
        private const double Speed = 2;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World is not LostHallsWorld { Layout: not null } halls)
                return;
            var (x, y) = halls.TitanAt;
            var r = halls.FlameOrbit(host);
            Marble.Orbit(host, x, y, r, Speed / r * 180 / Math.PI, Speed, time.ElapsedMsDelta);
        }
    }

    /// <summary>
    /// The Agonized Titan. Invulnerable until the three flames are his: he fires two seconds before he can be hurt. Standing still, a
    /// ring of eight Colossal Bullets every 0.4 s turning through nine angles, and on each fifth a ring of twelve harmless shots that
    /// curse, one of seven kinds. Under two fifths of his health, once, three Evil Spirits come out of him and nothing hurts him for
    /// 2.4 s.
    /// </summary>
    internal sealed class TitanFight : Behavior
    {
        private const int FireAt = 48000, RingMs = 400, Steps = 9, StatusAt = 4, GuardMs = 2400, AfterSpiritsMs = 1000;
        private const double SpiritsBelow = 0.40;

        private sealed class Fight
        {
            public int Since, NextRing, Guard, Volley;
            public bool Open, Spirits;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            FightShots.Invulnerable(host, true);
            state = new Fight();
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f)
                return;
            var ms = time.ElapsedMsDelta;
            // (outside the halls he needs no flames)
            if (host.World is LostHallsWorld { Layout: not null } halls)
                f.Since = halls.SinceThirdFlame;
            else
                f.Since = f.Since == 0 ? FireAt : f.Since + ms;
            if (f.Since < FireAt)
                return;
            if (!f.Open && f.Since >= LostHallsWorld.AbsorbMs)
            {
                f.Open = true;
                FightShots.Invulnerable(host, false);
            }
            if (f.Guard > 0 && (f.Guard -= ms) <= 0)
                FightShots.Invulnerable(host, false);
            f.NextRing -= ms;
            if (f.Open && !f.Spirits && Interregnum.HpShare(host) < SpiritsBelow)
            {
                f.Spirits = true;
                for (var i = 0; i < 3; i++)
                    FightShots.Add(host, Marble.Id(host, "LH Evil Spirit 1"), host.X, host.Y);
                FightShots.Invulnerable(host, true);
                f.Guard = GuardMs;
                f.Volley = 0;
                f.NextRing = AfterSpiritsMs;
            }
            if (f.NextRing > 0)
                return;
            Interregnum.Volley(host, time, 0, 8, 45, 180 + 5 * (f.Volley % Steps));
            if (f.Volley % Steps == StatusAt)
                Interregnum.Volley(host, time, 1 + Random.Next(7), 12, 30, 180);
            f.Volley++;
            f.NextRing += Marble.Cd(host, RingMs);
            if (f.NextRing <= 0)
                f.NextRing = Marble.Cd(host, RingMs);
        }
    }

    /// <summary>
    /// The Spectral Sentry, in place of a room's monsters now and then. Nothing hurts it: it grows out of nothing when someone comes
    /// near, chases them and fires three rings by turns, and after 16.7 s shrinks away to grow again beside another player. Its fourth
    /// body dies after two rounds. (The one the realm's Lost Sentry leaves does nothing.)
    /// </summary>
    internal sealed class SpectralSentry : Behavior
    {
        private const int Bodies = 4, StayMs = 16660, FirstShotMs = 1600, VolleyMs = 800, StepMs = 200, ShrinkBy = 21, Full = 140, DyingVolleys = 6;
        private const double Speed = 5.4, Reach = 20, Stop = 1, NextOff = 3.85, WakeRange = 9;
        private static readonly int[] Grow = { 0, 60, 80, 100, 120, 140 };
        private static readonly (int id, int count, double gap, double first)[] Volleys = { (0, 9, 40, 290), (1, 12, 30, 270), (2, 18, 20, 270) };

        private sealed class Body
        {
            public int Ms = -1, NextShot, Shrink = -1, Volley, Number = 1;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Body();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Body b || host.World is not LostHallsWorld)
                return;
            if (b.Ms < 0)
            {
                if (host.GetNearestEntity(WakeRange, null) == null)
                    return;
                (b.Ms, b.NextShot) = (0, FirstShotMs);
            }
            b.Ms += time.ElapsedMsDelta;
            if (b.Shrink >= 0)
            {
                b.Shrink += time.ElapsedMsDelta;
                host.Size = Math.Max(0, Full - ShrinkBy * (1 + b.Shrink / StepMs));
                if (host.Size == 0)
                    Next(host, b);
                return;
            }
            var size = Grow[Math.Min(Grow.Length - 1, b.Ms / StepMs)];
            if (host.Size != size)
                host.Size = size;
            var dying = b.Number == Bodies;
            if (!dying && b.Ms >= StayMs)
            {
                b.Shrink = 0;
                return;
            }
            if (host.GetNearestEntity(Reach, null) is { } p)
            {
                double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > Stop)
                {
                    var step = Math.Min(d - Stop, Interregnum.Speed(host, Speed) * time.ElapsedMsDelta / 1000);
                    host.ValidateAndMove((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
                }
            }
            if (b.Ms < b.NextShot)
                return;
            var (id, count, gap, first) = Volleys[b.Volley++ % Volleys.Length];
            Interregnum.Volley(host, time, id, count, gap, first);
            b.NextShot += Marble.Cd(host, VolleyMs);
            if (dying && b.Volley >= DyingVolleys)
                host.World.LeaveWorld(host);
        }

        // gone here, its next body grows beside the nearest player
        private static void Next(Entity host, Body b)
        {
            if (host.GetNearestEntity(60, null) is { } p)
            {
                var a = Random.NextDouble() * Math.PI * 2;
                float x = (float)(p.X + Math.Cos(a) * NextOff), y = (float)(p.Y + Math.Sin(a) * NextOff);
                if (host.World.IsPassable(x, y))
                    host.Move(x, y);
                else
                    host.Move(p.X, p.Y);
            }
            (b.Number, b.Ms, b.NextShot, b.Shrink, b.Volley) = (b.Number + 1, 0, FirstShotMs, -1, 0);
        }
    }

    /// <summary>An enraged Oryx Armorbearer's bursts: four waves at its target and four behind it, then three, then two, 0.4 s apart,
    /// every 1.6 s.</summary>
    internal sealed class ArmorbearerBursts : Behavior
    {
        private static readonly int[] Counts = { 4, 3, 2 };
        private const int StepMs = 400, RestMs = 800;
        private const double Reach = 10;

        private sealed class Burst
        {
            public int Wait, Step;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Burst();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Burst b || (b.Wait -= time.ElapsedMsDelta) > 0 || host.GetNearestEntity(Reach, null) is not { } target)
                return;
            var angle = Interregnum.AngleTo(host, target);
            FightShots.Fire(host, 0, angle, Counts[b.Step], 10, Random);
            FightShots.Fire(host, 0, angle + 180, Counts[b.Step], 10, Random);
            b.Step = (b.Step + 1) % Counts.Length;
            b.Wait = b.Step == 0 ? Marble.Cd(host, RestMs) : StepMs;
        }
    }

    /// <summary>A condition on the host itself for a while, every so often (a Tormented Golem's armor breaks one second in seven).</summary>
    internal sealed class SelfCondition : Behavior
    {
        private readonly ConditionEffectIndex _effect;
        private readonly int _forMs, _everyMs;

        public SelfCondition(ConditionEffectIndex effect, int forMs, int everyMs)
        {
            _effect = effect;
            _forMs = forMs;
            _everyMs = everyMs;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var left = (state as int? ?? _everyMs) - time.ElapsedMsDelta;
            if (left <= 0)
            {
                host.ApplyConditionEffect(_effect, _forMs);
                left += _everyMs;
            }
            state = left;
        }
    }

    /// <summary>A Marble Eye in a room: its colour's condition on every player within 4.5 tiles, a harm from the red-ringed ones, a help
    /// from the green-ringed. The black one does nothing.</summary>
    internal sealed class MarbleEyeAura : Behavior
    {
        private const double Reach = 4.5;
        private const int EveryMs = 500, ForMs = 1000;
        private static readonly Dictionary<int, ConditionEffectIndex> Harms = new Dictionary<int, ConditionEffectIndex>
        {
            [-1] = ConditionEffectIndex.Slowed, [1] = ConditionEffectIndex.Weak, [2] = ConditionEffectIndex.Dazed,
            [4] = ConditionEffectIndex.Curse, [5] = ConditionEffectIndex.Bleeding
        };
        private static readonly Dictionary<int, ConditionEffectIndex> Helps = new Dictionary<int, ConditionEffectIndex>
        {
            [-1] = ConditionEffectIndex.Speedy, [1] = ConditionEffectIndex.Damaging, [2] = ConditionEffectIndex.Berserk, [3] = ConditionEffectIndex.Healing
        };
        private readonly Dictionary<int, ConditionEffectIndex> _effects;

        public MarbleEyeAura(bool friendly) => _effects = friendly ? Helps : Harms;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var left = (state as int? ?? 0) - time.ElapsedMsDelta;
            state = left > 0 ? left : EveryMs;
            if (left > 0 || !_effects.TryGetValue(host.AltTextureIndex, out var effect))
                return;
            foreach (var p in host.World.Players.Values)
                if (p.DistTo(host) <= Reach)
                    p.ApplyConditionEffect(effect, ForMs);
        }
    }

    /// <summary>A Colossus pillar in a room, which nothing harms: a shot of its colour at the nearest player within 7 tiles every
    /// 0.4 s.</summary>
    internal sealed class HallsPillar : Behavior
    {
        private const double Reach = 7;
        private const int EveryMs = 400;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var left = Math.Max(0, (state as int? ?? 0) - time.ElapsedMsDelta);
            if (left == 0 && host.GetNearestEntity(Reach, null) is { } target)
            {
                FightShots.Fire(host, Math.Max(0, host.AltTextureIndex), Interregnum.AngleTo(host, target), rng: Random);
                left = Marble.Cd(host, EveryMs);
            }
            state = left;
        }
    }

    /// <summary>A Crusade minion is Armored for good from half of its health on.</summary>
    internal sealed class ArmoredAtHalf : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state != null || Interregnum.HpShare(host) > 0.5)
                return;
            state = true;
            host.SetCondition(ConditionEffectIndex.Armored, true);
        }
    }

    /// <summary>A leader brings its minions as the state starts, each within two tiles of it.</summary>
    internal sealed class HallsBring : Behavior
    {
        private readonly (string name, int count)[] _minions;

        public HallsBring(params (string name, int count)[] minions) => _minions = minions;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            foreach (var (name, count) in _minions)
                for (var i = 0; i < count; i++)
                {
                    double a = Random.NextDouble() * Math.PI * 2, r = Random.NextDouble() * 2, x = host.X + Math.Cos(a) * r, y = host.Y + Math.Sin(a) * r;
                    if (!host.World.IsPassable(x, y))
                        (x, y) = (host.X, host.Y);
                    FightShots.Add(host, Marble.Id(host, name), x, y);
                }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    /// <summary>A Crusade minion keeps its own place 3 to 6 tiles round its Commander. With a player within 12 tiles it closes in along
    /// its own line and stops short of them, so the group fans out, never more than 12 tiles from him.</summary>
    internal sealed class CrusadeFormation : Behavior
    {
        private const double Room = 14, Chase = 12, Leash = 12, SlotMin = 3, SlotMax = 6, StopSpread = 1.5;
        private readonly double _speed, _stop;
        private readonly ushort _leader;

        /// <param name="speed">tiles a second</param>
        /// <param name="stop">how far short of the player it stops, up to a tile and a half more</param>
        public CrusadeFormation(string leader, double speed, double stop)
        {
            _leader = BehaviorDb.InitGameData.IdToObjectType[leader];
            _speed = speed;
            _stop = stop;
        }

        private sealed class Place
        {
            public double Angle, Radius, Stand;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Place p)
                state = p = new Place
                {
                    Angle = Random.NextDouble() * Math.PI * 2, Radius = SlotMin + Random.NextDouble() * (SlotMax - SlotMin),
                    Stand = _stop + Random.NextDouble() * StopSpread
                };
            if (host.GetNearestEntity(Room, _leader) is not { } leader)
                return;
            double tx = leader.X + Math.Cos(p.Angle) * p.Radius, ty = leader.Y + Math.Sin(p.Angle) * p.Radius;
            if (host.GetNearestEntity(Chase, null) is { } player)
            {
                double dx = host.X - player.X, dy = host.Y - player.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 0.01)
                    (dx, dy, d) = (Math.Cos(p.Angle), Math.Sin(p.Angle), 1);
                tx = player.X + dx / d * p.Stand;
                ty = player.Y + dy / d * p.Stand;
            }
            double lx = tx - leader.X, ly = ty - leader.Y, ld = Math.Sqrt(lx * lx + ly * ly);
            if (ld > Leash)
            {
                tx = leader.X + lx / ld * Leash;
                ty = leader.Y + ly / ld * Leash;
            }
            double mx = tx - host.X, my = ty - host.Y, md = Math.Sqrt(mx * mx + my * my);
            if (md < 0.3)
                return;
            var step = Math.Min(md, Interregnum.Speed(host, _speed) * time.ElapsedMsDelta / 1000);
            host.ValidateAndMove((float)(host.X + mx / md * step), (float)(host.Y + my / md * step));
        }
    }
}
