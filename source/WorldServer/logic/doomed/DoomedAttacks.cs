using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

// Shots, throws and heals. (The engine: DoomedRuntime.cs.)
namespace WorldServer.logic.doomed
{
    internal abstract class AttackBase : Behavior
    {
        protected static double Predict(Entity self, Entity target, ProjectileDesc desc)
        {
            // Doomed Realms read 100 ms of position history; betterSkillys keeps the previous position.
            var originalAngle = Math.Atan2(target.PrevY - self.Y, target.PrevX - self.X);
            var newAngle = Math.Atan2(target.Y - self.Y, target.X - self.X);
            var angularVelo = (newAngle - originalAngle) / 0.2;
            return angularVelo * (desc.Speed / 100f);
        }

        protected bool Stunned => Host.Self.HasConditionEffect(ConditionEffectIndex.Stunned);
        protected bool Dazed => Host.Self.HasConditionEffect(ConditionEffectIndex.Dazed);
        protected ProjectileDesc Desc(int index) => Host.Self.ObjectDesc.Projectiles.TryGetValue(index, out var d) ? d : null;
    }

    internal class SimpleAttack : AttackBase
    {
        private readonly float radius;
        private readonly int projectileIndex;
        private SimpleAttack(float radius, int projectileIndex) { this.radius = radius; this.projectileIndex = projectileIndex; }
        public static SimpleAttack Instance(float radius, int projectileIndex = 0) => Cached(Tuple.Create(radius, projectileIndex), () => new SimpleAttack(radius, projectileIndex));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            var dist = radius;
            var player = GetNearestEntity(ref dist, null);
            if (player == null) return false;
            DoomedRuntime.Fire(Host.Self, projectileIndex, Math.Atan2(player.Y - Host.Self.Y, player.X - Host.Self.X), 0, 1);
            return true;
        }
    }

    internal class MultiAttack : AttackBase
    {
        private readonly float radius, angle, offset;
        private readonly int numShot, projectileIndex;
        private MultiAttack(float radius, float angle, int numShot, float offset, int projectileIndex) { this.radius = radius; this.angle = angle; this.numShot = numShot; this.offset = offset; this.projectileIndex = projectileIndex; }
        public static MultiAttack Instance(float radius, float angle, int numShot, float offset = 0, int projectileIndex = 0) =>
            Cached(Tuple.Create(radius, angle, numShot, offset, projectileIndex), () => new MultiAttack(radius, angle, numShot, offset, projectileIndex));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            var n = Dazed ? Math.Max(1, numShot / 2) : numShot;
            var dist = radius;
            var player = GetNearestEntity(ref dist, null);
            if (player == null) return false;
            var start = Math.Atan2(player.Y - Host.Self.Y, player.X - Host.Self.X) - angle * (n - 1) / 2 + offset;
            DoomedRuntime.Fire(Host.Self, projectileIndex, start, angle, n);
            return true;
        }
    }

    internal class RingAttack : AttackBase
    {
        private readonly int count, projectileIndex;
        private readonly float radius, offset;
        private RingAttack(int count, float radius, float offset, int projectileIndex) { this.count = count; this.radius = radius; this.offset = offset; this.projectileIndex = projectileIndex; }
        public static RingAttack Instance(int count, float radius = 0, float offset = 0, int projectileIndex = 0) =>
            Cached(Tuple.Create(count, radius, offset, projectileIndex), () => new RingAttack(count, radius, offset, projectileIndex));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            var dist = radius;
            var entity = radius == 0 ? null : GetNearestEntity(ref dist, null);
            if (entity == null && radius != 0) return false;
            var angle = entity == null ? offset : Math.Atan2(entity.Y - Host.Self.Y, entity.X - Host.Self.X) + offset;
            var n = Dazed ? Math.Max(1, count / 2) : count;
            DoomedRuntime.Fire(Host.Self, projectileIndex, angle, 2 * Math.PI / count, n);
            return true;
        }
    }

    internal class AngleAttack : AttackBase
    {
        private readonly float angle;
        private readonly int projectileIndex;
        private AngleAttack(float angle, int projectileIndex) { this.angle = angle; this.projectileIndex = projectileIndex; }
        public static AngleAttack Instance(float angle, int projectileIndex = 0) => Cached(Tuple.Create(angle, projectileIndex), () => new AngleAttack(angle, projectileIndex));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            DoomedRuntime.Fire(Host.Self, projectileIndex, angle, 0, 1);
            return true;
        }
    }

    internal class AngleMultiAttack : AttackBase
    {
        private readonly float angle, projAngle;
        private readonly int numShot, projectileIndex;
        private AngleMultiAttack(float angle, float projAngle, int numShot, int projectileIndex) { this.angle = angle; this.projAngle = projAngle; this.numShot = numShot; this.projectileIndex = projectileIndex; }
        public static AngleMultiAttack Instance(float angle, float projAngle, int numShot, int projectileIndex = 0) =>
            Cached(Tuple.Create(angle, projAngle, numShot, projectileIndex), () => new AngleMultiAttack(angle, projAngle, numShot, projectileIndex));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            DoomedRuntime.Fire(Host.Self, projectileIndex, angle - projAngle * (numShot - 1) / 2, projAngle, numShot);
            return true;
        }
    }

    internal class PredictiveAttack : AttackBase
    {
        private readonly float radius, predictFactor;
        private readonly int projectileIndex;
        private PredictiveAttack(float radius, float predictFactor, int projectileIndex) { this.radius = radius; this.predictFactor = predictFactor; this.projectileIndex = projectileIndex; }
        public static PredictiveAttack Instance(float radius, float predictFactor, int projectileIndex = 0) =>
            Cached(Tuple.Create(radius, predictFactor, projectileIndex), () => new PredictiveAttack(radius, predictFactor, projectileIndex));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            var dist = radius;
            var entity = GetNearestEntity(ref dist, null);
            var desc = Desc(projectileIndex);
            if (entity == null || desc == null) return false;
            DoomedRuntime.Fire(Host.Self, projectileIndex, Math.Atan2(entity.Y - Host.Self.Y, entity.X - Host.Self.X) + Predict(Host.Self, entity, desc), 0, 1);
            return true;
        }
    }

    internal class PredictiveMultiAttack : AttackBase
    {
        private readonly float radius, angle, predictFactor;
        private readonly int numShot, projectileIndex;
        private PredictiveMultiAttack(float radius, float angle, int numShot, float predictFactor, int projectileIndex) { this.radius = radius; this.angle = angle; this.numShot = numShot; this.predictFactor = predictFactor; this.projectileIndex = projectileIndex; }
        public static PredictiveMultiAttack Instance(float radius, float angle, int numShot, float predictFactor, int projectileIndex = 0) =>
            Cached(Tuple.Create(radius, angle, numShot, predictFactor, projectileIndex), () => new PredictiveMultiAttack(radius, angle, numShot, predictFactor, projectileIndex));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            var n = Dazed ? Math.Max(1, numShot / 2) : numShot;
            var dist = radius;
            var entity = GetNearestEntity(ref dist, null);
            var desc = Desc(projectileIndex);
            if (entity == null || desc == null) return false;
            var start = Math.Atan2(entity.Y - Host.Self.Y, entity.X - Host.Self.X) + Predict(Host.Self, entity, desc) - angle * (n - 1) / 2;
            DoomedRuntime.Fire(Host.Self, projectileIndex, start, angle, n);
            return true;
        }
    }

    internal class PredictiveRingAttack : AttackBase
    {
        private readonly int count, projectileIndex;
        private readonly float predictFactor, radius;
        private PredictiveRingAttack(int count, float predictFactor, float radius, int projectileIndex) { this.count = count; this.predictFactor = predictFactor; this.radius = radius; this.projectileIndex = projectileIndex; }
        public static PredictiveRingAttack Instance(int count, float predictFactor, float radius = 0, int projectileIndex = 0) =>
            Cached(Tuple.Create(count, predictFactor, radius, projectileIndex), () => new PredictiveRingAttack(count, predictFactor, radius, projectileIndex));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            var dist = radius;
            var entity = radius == 0 ? null : GetNearestEntity(ref dist, null);
            var desc = Desc(projectileIndex);
            if ((entity == null && radius != 0) || desc == null) return false;
            var angle = entity == null ? 0 : Math.Atan2(entity.Y - Host.Self.Y, entity.X - Host.Self.X) + Predict(Host.Self, entity, desc);
            var n = Dazed ? Math.Max(1, count / 2) : count;
            DoomedRuntime.Fire(Host.Self, projectileIndex, angle, 2 * Math.PI / count, n);
            return true;
        }
    }

    internal class ThrowAttack : AttackBase
    {
        private readonly float bombRadius, sightRadius, offsetAngle;
        private readonly int damage;
        private ThrowAttack(float bombRadius, float sightRadius, int damage, float offsetAngle) { this.bombRadius = bombRadius; this.sightRadius = sightRadius; this.damage = damage; this.offsetAngle = offsetAngle; }
        public static ThrowAttack Instance(float bombRadius, float sightRadius, int damage, float offsetAngle = 0) =>
            Cached(Tuple.Create(bombRadius, sightRadius, damage, offsetAngle), () => new ThrowAttack(bombRadius, sightRadius, damage, offsetAngle));

        protected override bool TickCore(TickTime time)
        {
            if (Stunned) return false;
            var dist = sightRadius;
            var player = GetNearestEntity(ref dist, null);
            if (player == null) return false;
            var self = Host.Self;
            var distance = Dist(self, player);
            var angle = Math.Atan2(player.Y - self.Y, player.X - self.X) + offsetAngle;
            var target = new Position(self.X + (float)Math.Cos(angle) * distance, self.Y + (float)Math.Sin(angle) * distance);
            Effect(EffectType.Throw, self, 0xffff0000, target);
            self.World.StartNewTimer(1500, (world, t) =>
            {
                world.BroadcastIfVisible(new AoeMessage(target, bombRadius, damage, 0, 0, self.ObjectType, new ARGB(0xffff0000)), self);
                AOE(world, target, bombRadius, true, p => (p as IPlayer)?.Damage(damage, self));
                Turret.HurtAround(world, target.X, target.Y, bombRadius, damage, self);
            });
            return true;
        }
    }

    internal class TossEnemy : AttackBase
    {
        private readonly float angle, range;
        private readonly ushort? objType;
        private TossEnemy(float angle, float range, ushort? objType) { this.angle = angle; this.range = range; this.objType = objType; }
        public static TossEnemy Instance(float angle, float range, ushort? objType) => Cached(Tuple.Create(angle, range, objType), () => new TossEnemy(angle, range, objType));

        protected override bool TickCore(TickTime time)
        {
            var self = Host.Self;
            var target = new Position(self.X + (float)Math.Cos(angle) * range, self.Y + (float)Math.Sin(angle) * range);
            Effect(EffectType.Throw, self, 0xffffbf00, target);
            self.World.StartNewTimer(1500, (world, t) => DoomedRuntime.Spawn(self, objType, target.X, target.Y));
            return true;
        }
    }

    internal class TossEnemyAtPlayer : AttackBase
    {
        private readonly float range;
        private readonly ushort? objType;
        private TossEnemyAtPlayer(float range, ushort? objType) { this.range = range; this.objType = objType; }
        public static TossEnemyAtPlayer Instance(float range, ushort? objType) => Cached(Tuple.Create(range, objType), () => new TossEnemyAtPlayer(range, objType));

        protected override bool TickCore(TickTime time)
        {
            var dist = range;
            var player = GetNearestEntity(ref dist, null);
            if (player != null)
            {
                var self = Host.Self;
                var target = new Position(player.X, player.Y);
                Effect(EffectType.Throw, self, 0xffffbf00, target);
                self.World.StartNewTimer(1500, (world, t) => DoomedRuntime.Spawn(self, objType, target.X, target.Y));
            }
            return true;
        }
    }

    internal class Heal : Behavior
    {
        private readonly float radius;
        private readonly int amount;
        private readonly ushort? objType;
        private Heal(float radius, int amount, ushort? objType) { this.radius = radius; this.amount = amount; this.objType = objType; }
        public static Heal Instance(float radius, int amount, ushort? objType) => Cached(Tuple.Create(radius, amount, objType), () => new Heal(radius, amount, objType));

        private bool HealOne(Character c, bool trail)
        {
            var hp = Math.Min(c.Health + amount, c.MaxHealth);
            if (hp == c.Health)
                return false;
            var n = hp - c.Health;
            c.Health = hp;
            Effect(EffectType.Potion, c, 0xffffffff);
            if (trail)
                Effect(EffectType.Trail, Host.Self, 0xffffffff, new Position(c.X, c.Y));
            c.World.BroadcastIfVisible(new Notification() { ObjectId = c.Id, Message = "+" + n, Color = new ARGB(0xff00ff00) }, c);
            return true;
        }

        protected override bool TickCore(TickTime time)
        {
            if (objType == null)
                return Host.Self is Character self && HealOne(self, false);
            foreach (var e in GetNearestEntities(radius, objType))
                if (e is Character c && HealOne(c, true))
                    return true;
            return false;
        }
    }

    internal class HealGroup : Behavior
    {
        private readonly float radius;
        private readonly int amount;
        private readonly string group;
        private HealGroup(float radius, int amount, string group) { this.radius = radius; this.amount = amount; this.group = group; }
        public static HealGroup Instance(float radius, int amount, string group) => Cached(Tuple.Create(radius, amount, group), () => new HealGroup(radius, amount, group));

        protected override bool TickCore(TickTime time)
        {
            var ret = false;
            foreach (var c in GetNearestEntitiesByGroup(radius, group).OfType<Enemy>())
            {
                var hp = Math.Min(c.Health + amount, c.MaxHealth);
                if (hp == c.Health)
                    continue;
                var n = hp - c.Health;
                c.Health = hp;
                Effect(EffectType.Potion, c, 0xffffffff);
                Effect(EffectType.Trail, Host.Self, 0xffffffff, new Position(c.X, c.Y));
                c.World.BroadcastIfVisible(new Notification() { ObjectId = c.Id, Message = "+" + n, Color = new ARGB(0xff00ff00) }, c);
                ret = true;
            }
            return ret;
        }
    }

    // the tutorial guns: one shot every 2 to 3.5 s in the direction their name gives
    internal class TutorialTower : Behavior
    {
        public static readonly TutorialTower Instance = new TutorialTower();

        protected override bool TickCore(TickTime time)
        {
            var remaining = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : 0;
            remaining -= time.ElapsedMsDelta;
            var ret = false;
            if (remaining <= 0)
            {
                var id = Host.Self.ObjectDesc.IdName;
                var angle = id.StartsWith("South") ? Math.PI / 2 : id.StartsWith("North") ? Math.PI * 3 / 2 : id.StartsWith("West") ? Math.PI : 0;
                DoomedRuntime.Fire(Host.Self, 0, angle, 0, 1);
                remaining = Rng.Next(2000, 3500);
                ret = true;
            }
            Host.StateStorage[Key] = remaining;
            return ret;
        }
    }
}
