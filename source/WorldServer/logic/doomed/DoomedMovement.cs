using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

// Moving about. (The engine: DoomedRuntime.cs.)
namespace WorldServer.logic.doomed
{
    internal class AngleMove : Behavior
    {
        private readonly float speed, angle, dist;
        private AngleMove(float speed, float angle, float dist) { this.speed = speed; this.angle = angle; this.dist = dist; }
        public static AngleMove Instance(float speed, float angle, float dist) => Cached(Tuple.Create(speed, angle, dist), () => new AngleMove(speed, angle, dist));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            float d;
            if (!Host.StateStorage.TryGetValue(Key, out var o))
                d = dist;
            else
            {
                d = (float)o;
                var dd = Step(speed * GetSpeedMultiplier(Host.Self), time);
                d -= dd;
                ValidateAndMove(Host.Self.X + (float)Math.Cos(angle) * dd, Host.Self.Y + (float)Math.Sin(angle) * dd);
            }
            var ret = d <= 0;
            if (ret)
                d = dist;
            Host.StateStorage[Key] = d;
            return ret;
        }
    }

    internal class ChasingGroup : Behavior
    {
        private readonly float speed, radius, targetRadius;
        private readonly string group;
        private ChasingGroup(float speed, float radius, float targetRadius, string group) { this.speed = speed; this.radius = radius; this.targetRadius = targetRadius; this.group = group; }
        public static ChasingGroup Instance(float speed, float radius, float targetRadius, string group) =>
            Cached(Tuple.Create(speed, radius, targetRadius, group), () => new ChasingGroup(speed, radius, targetRadius, group));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var entity = NearestOfGroup(radius, group, out var dist);
            if (entity == null || dist <= targetRadius)
                return false;
            MoveToward(entity.X + Rng.Next(-2, 2) / 2f, entity.Y + Rng.Next(-2, 2) / 2f, speed * GetSpeedMultiplier(Host.Self), time);
            return true;
        }
    }

    // runs from the nearest target once its health is under the threshold
    internal class Escaping : Behavior
    {
        private readonly float speed, radius;
        private readonly int threshold;
        private readonly ushort? objType;
        private Escaping(float speed, float radius, int threshold, ushort? objType) { this.speed = speed; this.radius = radius; this.threshold = threshold; this.objType = objType; }
        public static Escaping Instance(float speed, float radius, int threshold, ushort? objType) =>
            Cached(Tuple.Create(speed, radius, threshold, objType), () => new Escaping(speed, radius, threshold, objType));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var dist = radius;
            var entity = GetNearestEntity(ref dist, objType);
            if (entity == null || !(Host.Self is Character c) || c.Health >= threshold)
                return false;
            MoveToward(2 * Host.Self.X - entity.X, 2 * Host.Self.Y - entity.Y, speed * GetSpeedMultiplier(Host.Self), time);
            if (!Host.StateStorage.ContainsKey(Key))
            {
                Effect(EffectType.Flashing, Host.Self, 0xff303030, new Position(1, 1000000));
                Host.StateStorage[Key] = true;
            }
            return true;
        }
    }

    // moves away from the nearest target
    internal class Retracting : Behavior
    {
        private readonly float speed, radius;
        private readonly ushort? objType;
        private Retracting(float speed, float radius, ushort? objType) { this.speed = speed; this.radius = radius; this.objType = objType; }
        public static Retracting Instance(float speed, float radius, ushort? objType) => Cached(Tuple.Create(speed, radius, objType), () => new Retracting(speed, radius, objType));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var dist = radius;
            var entity = GetNearestEntity(ref dist, objType);
            if (entity == null || entity.X == Host.Self.X && entity.Y == Host.Self.Y)
                return false;
            MoveToward(2 * Host.Self.X - entity.X, 2 * Host.Self.Y - entity.Y, speed * GetSpeedMultiplier(Host.Self), time);
            return true;
        }
    }

    internal class StrictCirclingGroup : Behavior
    {
        private class CirclingState { public float angle; public WeakReference<Entity> target; }
        private readonly float radius, angularSpeed;
        private readonly string group;
        private StrictCirclingGroup(float radius, float speed, string group) { this.radius = radius; angularSpeed = speed / radius; this.group = group; }
        public static StrictCirclingGroup Instance(float radius, float speed, string group) => Cached(Tuple.Create(radius, speed, group), () => new StrictCirclingGroup(radius, speed, group));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            if (!Host.StateStorage.TryGetValue(Key, out var o))
            {
                var t = NearestOfGroup(radius, group, out _);
                if (t == null) return false;
                Host.StateStorage[Key] = new CirclingState { target = new WeakReference<Entity>(t), angle = (float)(2 * Math.PI * Rng.NextDouble()) };
                return true;
            }
            var state = (CirclingState)o;
            state.angle += angularSpeed * GetSpeedMultiplier(Host.Self) * (time.ElapsedMsDelta / 1000f);
            if (!state.target.TryGetTarget(out var target) || target.World == null || target.Dead)
            {
                Host.StateStorage.Remove(Key);
                return false;
            }
            ValidateAndMove(target.X + (float)Math.Cos(state.angle) * radius, target.Y + (float)Math.Sin(state.angle) * radius);
            if (state.angle >= Math.PI * 2)
                state.angle -= (float)(Math.PI * 2);
            return true;
        }
    }

    // a golem's satellites: one coloured and three gray, once, when none are near
    internal class GolemSatelliteSpawn : Behavior
    {
        public static readonly GolemSatelliteSpawn Instance = new GolemSatelliteSpawn();
        private static readonly string[] Colored = { "Red Satellite", "Green Satellite", "Blue Satellite" };

        protected override bool TickCore(TickTime time)
        {
            if (NearestOfGroup(4, "Golem Satellites", out _) != null)
                return false;
            var ids = Host.Self.GameServer.Resources.GameData.IdToObjectType;
            void Spawn(string id)
            {
                if (ids.TryGetValue(id, out var t))
                    DoomedRuntime.Spawn(Host.Self, t, Host.Self.X, Host.Self.Y);
            }
            Spawn(Colored[Rng.Next(0, Colored.Length)]);
            for (var i = 1; i <= 3; i++)
                Spawn("Gray Satellite " + i);
            return true;
        }
    }

    // keeps a satellite with its golem, and removes it 30 s after the golem is gone. Doomed Realms
    // looked for the group "Golem", which no monster has, so its satellites always left after 30 s.
    internal class GolemSatellites : Behavior
    {
        public static readonly GolemSatellites Instance = new GolemSatellites();

        protected override bool TickCore(TickTime time)
        {
            var golem = NearestOfGroup(8, "Golems", out var dist);
            if (golem == null)
            {
                var remaining = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : 30 * 1000;
                remaining -= time.ElapsedMsDelta;
                if (remaining <= 0)
                    Host.Self.World.LeaveWorld(Host.Self);
                Host.StateStorage[Key] = remaining;
                return false;
            }
            if (dist > 4)
                ValidateAndMove(golem.X, golem.Y);
            Host.StateStorage[Key] = 30 * 1000;
            return true;
        }
    }

    internal class Chasing : Behavior
    {
        private readonly float speed, radius, targetRadius;
        private readonly ushort? objType;
        private Chasing(float speed, float radius, float targetRadius, ushort? objType) { this.speed = speed; this.radius = radius; this.targetRadius = targetRadius; this.objType = objType; }
        public static Chasing Instance(float speed, float radius, float targetRadius, ushort? objType) =>
            Cached(Tuple.Create(speed, radius, targetRadius, objType), () => new Chasing(speed, radius, targetRadius, objType));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var s = speed * GetSpeedMultiplier(Host.Self);
            var dist = radius;
            var entity = GetNearestEntity(ref dist, objType);
            if (entity == null || dist <= targetRadius)
                return false;
            MoveToward(entity.X + Rng.Next(-2, 2) / 2f, entity.Y + Rng.Next(-2, 2) / 2f, s, time);
            return true;
        }
    }

    internal class SimpleWandering : Behavior
    {
        private class WanderingState { public float remainingDist; public int x, y; }
        private readonly float speed, dist;
        private SimpleWandering(float speed, float dist) { this.speed = speed; this.dist = dist; }
        public static SimpleWandering Instance(float speed, float dist = 1f) => Cached(Tuple.Create(speed, dist), () => new SimpleWandering(speed, dist));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var s = speed * GetSpeedMultiplier(Host.Self);
            if (!Host.StateStorage.TryGetValue(Key, out var o))
                Host.StateStorage[Key] = o = new WanderingState();
            var state = (WanderingState)o;
            if (state.remainingDist > 0)
            {
                var d = Step(s, time);
                state.remainingDist -= d;
                ValidateAndMove(Host.Self.X + state.x * d, Host.Self.Y + state.y * d);
            }
            if (state.remainingDist > 0)
                return false;
            state.x = Rng.Next(-1, 2);
            state.y = Rng.Next(-1, 2);
            state.remainingDist = dist + dist * (float)(Rng.NextDouble() * 0.1 - 0.05);
            return true;
        }
    }

    internal class SmoothWandering : Behavior
    {
        private class WanderingState { public float angle; public Position beginPos; public float remainingDist; }
        private readonly float radius, speed;
        private SmoothWandering(float radius, float speed) { this.radius = radius; this.speed = speed; }
        public static SmoothWandering Instance(float radius, float speed) => Cached(Tuple.Create(radius, speed), () => new SmoothWandering(radius, speed));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var s = speed * GetSpeedMultiplier(Host.Self);
            if (!Host.StateStorage.TryGetValue(Key, out var o))
                Host.StateStorage[Key] = o = new WanderingState { beginPos = new Position(Host.Self.X, Host.Self.Y) };
            var state = (WanderingState)o;
            if (state.remainingDist > 0)
            {
                var d = Step(s, time);
                state.remainingDist -= d;
                ValidateAndMove(Host.Self.X + (float)Math.Cos(state.angle) * d, Host.Self.Y + (float)Math.Sin(state.angle) * d);
            }
            if (state.remainingDist > 0)
                return false;
            var randAngle = Math.PI * 2 * Rng.NextDouble();
            var randRadius = radius * Rng.NextDouble();
            var dx = (float)(Math.Cos(randAngle) * randRadius) + state.beginPos.X - Host.Self.X;
            var dy = (float)(Math.Sin(randAngle) * randRadius) + state.beginPos.Y - Host.Self.Y;
            state.angle = (float)Math.Atan2(dy, dx);
            state.remainingDist = (float)Math.Sqrt(dx * dx + dy * dy);
            return true;
        }
    }

    internal class Circling : Behavior
    {
        private class CirclingState { public float angle; public WeakReference<Entity> target; }
        private readonly float radius, sight, speed, angularSpeed;
        private readonly ushort? objType;
        private Circling(float radius, float sight, float speed, ushort? objType) { this.radius = radius; this.sight = sight; this.speed = speed; angularSpeed = speed / radius; this.objType = objType; }
        public static Circling Instance(float radius, float sight, float speed, ushort? objType) =>
            Cached(Tuple.Create(radius, sight, speed, objType), () => new Circling(radius, sight, speed, objType));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var s = speed * GetSpeedMultiplier(Host.Self);
            CirclingState state;
            if (!Host.StateStorage.TryGetValue(Key, out var o))
            {
                var dist = sight;
                var t = GetNearestEntity(ref dist, objType);
                if (t == null) return false;
                Host.StateStorage[Key] = state = new CirclingState { target = new WeakReference<Entity>(t), angle = (float)(2 * Math.PI * Rng.NextDouble()) };
            }
            else
                state = (CirclingState)o;
            state.angle += angularSpeed * (time.ElapsedMsDelta / 1000f);
            if (!state.target.TryGetTarget(out var target) || target.World == null || target.Dead)
            {
                Host.StateStorage.Remove(Key);
                return false;
            }
            MoveToward(target.X + (float)Math.Cos(state.angle) * radius, target.Y + (float)Math.Sin(state.angle) * radius, s, time);
            if (state.angle >= Math.PI * 2)
                state.angle -= (float)(Math.PI * 2);
            return true;
        }
    }

    internal class StrictCircling : Behavior
    {
        private class CirclingState { public float angle; public WeakReference<Entity> target; }
        private readonly float radius, speed, angularSpeed;
        private readonly ushort? objType;
        private StrictCircling(float radius, float speed, ushort? objType) { this.radius = radius; this.speed = speed; angularSpeed = speed / radius; this.objType = objType; }
        public static StrictCircling Instance(float radius, float speed, ushort? objType) => Cached(Tuple.Create(radius, speed, objType), () => new StrictCircling(radius, speed, objType));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            if (!Host.StateStorage.TryGetValue(Key, out var o))
            {
                var dist = radius + 1;
                var t = GetNearestEntity(ref dist, objType);
                if (t == null) return false;
                Host.StateStorage[Key] = new CirclingState { target = new WeakReference<Entity>(t), angle = (float)(2 * Math.PI * Rng.NextDouble()) };
                return true;
            }
            var state = (CirclingState)o;
            state.angle += angularSpeed * GetSpeedMultiplier(Host.Self) * (time.ElapsedMsDelta / 1000f);
            if (!state.target.TryGetTarget(out var target) || target.World == null || target.Dead)
            {
                Host.StateStorage.Remove(Key);
                return false;
            }
            ValidateAndMove(target.X + (float)Math.Cos(state.angle) * radius, target.Y + (float)Math.Sin(state.angle) * radius);
            if (state.angle >= Math.PI * 2)
                state.angle -= (float)(Math.PI * 2);
            return true;
        }
    }

    internal class MaintainDist : Behavior
    {
        private readonly float speed, radius, targetRadius;
        private readonly ushort? objType;
        private MaintainDist(float speed, float radius, float targetRadius, ushort? objType) { this.speed = speed; this.radius = radius; this.targetRadius = targetRadius; this.objType = objType; }
        public static MaintainDist Instance(float speed, float radius, float targetRadius, ushort? objType) =>
            Cached(Tuple.Create(speed, radius, targetRadius, objType), () => new MaintainDist(speed, radius, targetRadius, objType));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var s = speed * GetSpeedMultiplier(Host.Self);
            var dist = radius;
            var entity = GetNearestEntity(ref dist, objType);
            if (entity == null || dist == targetRadius)
                return false;
            var tx = entity.X + Rng.Next(-2, 2) / 2f;
            var ty = entity.Y + Rng.Next(-2, 2) / 2f;
            if (dist > targetRadius)
                MoveToward(tx, ty, s, time);
            else
                MoveToward(2 * Host.Self.X - tx, 2 * Host.Self.Y - ty, s, time); // away from it
            return true;
        }
    }

    internal class Charge : Behavior
    {
        private readonly float speed, radius;
        private readonly ushort? objType;
        private Charge(float speed, float radius, ushort? objType) { this.speed = speed; this.radius = radius; this.objType = objType; }
        public static Charge Instance(float speed, float radius, ushort? objType) => Cached(Tuple.Create(speed, radius, objType), () => new Charge(speed, radius, objType));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var s = speed * GetSpeedMultiplier(Host.Self);
            Position target;
            if (!Host.StateStorage.TryGetValue(Key, out var o))
            {
                var dist = radius;
                var entity = GetNearestEntity(ref dist, objType);
                if (entity == null) return true;
                Host.StateStorage[Key] = target = new Position(entity.X, entity.Y);
            }
            else
                target = (Position)o;
            MoveToward(target.X, target.Y, s, time);
            if (Dist(Host.Self.X, Host.Self.Y, target.X, target.Y) < 1)
            {
                Host.StateStorage.Remove(Key);
                return true;
            }
            return false;
        }
    }

    internal class ReturnSpawn : Behavior
    {
        private readonly float speed;
        private ReturnSpawn(float speed) => this.speed = speed;
        public static ReturnSpawn Instance(float speed) => Cached(speed, () => new ReturnSpawn(speed));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return true;
            var sp = Host.Self.SpawnPoint ?? new Position(Host.Self.X, Host.Self.Y);
            if (Math.Abs(sp.X - Host.Self.X) <= 1 && Math.Abs(sp.Y - Host.Self.Y) <= 1)
                return false;
            MoveToward(sp.X, sp.Y, speed * GetSpeedMultiplier(Host.Self), time);
            return true;
        }
    }
}
