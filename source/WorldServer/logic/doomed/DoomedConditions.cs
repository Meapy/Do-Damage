using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;

// The behaviours that decide and repeat: when, whether and how often others run. (The engine: DoomedRuntime.cs.)
namespace WorldServer.logic.doomed
{
    internal class NullBehavior : Behavior
    {
        public static readonly NullBehavior Instance = new NullBehavior();
        protected override bool TickCore(TickTime time) => true;
    }

    internal class RunBehaviors : Behavior
    {
        private readonly Behavior[] behavs;
        public RunBehaviors(params Behavior[] behaviors) => behavs = behaviors;

        protected override bool TickCore(TickTime time)
        {
            foreach (var i in behavs)
                i.Tick(Host, time);
            return true;
        }
    }

    internal class QueuedBehavior : Behavior
    {
        private readonly Behavior[] behavs;
        public QueuedBehavior(params Behavior[] behaviors) => behavs = behaviors;

        protected override bool TickCore(TickTime time)
        {
            var idx = Host.StateStorage.TryGetValue(Key, out var obj) ? (int)obj : 0;
            bool repeat;
            var c = 0;
            var ret = false;
            do
            {
                repeat = false;
                if (behavs[idx].Tick(Host, time))
                {
                    repeat = true;
                    idx++;
                    if (idx == behavs.Length)
                    {
                        idx = 0;
                        ret = true;
                    }
                }
                c++;
            } while (repeat && c < 2);
            Host.StateStorage[Key] = idx;
            return ret;
        }
    }

    internal class SetKey : Behavior
    {
        private readonly int key, val;
        public SetKey(int key, int val) { this.key = key; this.val = val; }

        protected override bool TickCore(TickTime time)
        {
            Host.StateStorage[key] = val;
            Host.StateTable.Clear();
            return true;
        }
    }

    internal class RemoveKey : Behavior
    {
        private readonly int key;
        public RemoveKey(int key) => this.key = key;
        public RemoveKey(Behavior behav) => key = behav.Key;

        protected override bool TickCore(TickTime time)
        {
            Host.StateStorage.Remove(key);
            return true;
        }
    }

    internal class Cooldown : Behavior
    {
        private readonly Behavior behav;
        private readonly int cooldown;
        private Cooldown(int cooldown, Behavior behav) { this.cooldown = cooldown; this.behav = behav; }
        public static Cooldown Instance(int cooldown, Behavior behav = null) => Cached(Tuple.Create(cooldown, behav), () => new Cooldown(cooldown, behav));

        protected override bool TickCore(TickTime time)
        {
            var remaining = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : Rng.Next(0, Math.Max(1, cooldown));
            remaining -= time.ElapsedMsDelta;
            bool ret;
            if (remaining <= 0)
            {
                behav?.Tick(Host, time);
                remaining = Rng.Next((int)(cooldown * 0.95), (int)(cooldown * 1.05) + 1);
                ret = true;
            }
            else
                ret = false;
            Host.StateStorage[Key] = remaining;
            return ret;
        }
    }

    internal class RandomDelay : Behavior
    {
        private readonly int min, max;
        private RandomDelay(int min, int max) { this.min = min; this.max = max; }
        public static RandomDelay Instance(int min, int max) => Cached(Tuple.Create(min, max), () => new RandomDelay(min, max));

        protected override bool TickCore(TickTime time)
        {
            var remaining = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : Rng.Next(min, max);
            remaining -= time.ElapsedMsDelta;
            var ret = remaining <= 0;
            if (ret)
                remaining = Rng.Next(min, max);
            Host.StateStorage[Key] = remaining;
            return ret;
        }
    }

    internal class CooldownExact : Behavior
    {
        private readonly Behavior behav;
        private readonly int cooldown;
        private CooldownExact(int cooldown, Behavior behav) { this.cooldown = cooldown; this.behav = behav; }
        public static CooldownExact Instance(int cooldown, Behavior behav = null) => Cached(Tuple.Create(cooldown, behav), () => new CooldownExact(cooldown, behav));

        protected override bool TickCore(TickTime time)
        {
            var remaining = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : cooldown;
            remaining -= time.ElapsedMsDelta;
            bool ret;
            if (remaining <= 0)
            {
                behav?.Tick(Host, time);
                remaining = cooldown;
                ret = true;
            }
            else
                ret = false;
            Host.StateStorage[Key] = remaining;
            return ret;
        }
    }

    internal class Rand : Behavior
    {
        private readonly Behavior[] behavs;
        private Rand(Behavior[] behavs) => this.behavs = behavs;
        public static Rand Instance(params Behavior[] behavs) => Cached(string.Join(",", behavs.Select(b => b.Key)), () => new Rand(behavs));
        protected override bool TickCore(TickTime time) => behavs[Rng.Next(0, behavs.Length)].Tick(Host, time);
    }

    internal class If : Behavior
    {
        private readonly Behavior cond, result, no;
        private If(Behavior cond, Behavior result, Behavior no) { this.cond = cond; this.result = result; this.no = no; }
        public static If Instance(Behavior cond, Behavior result, Behavior no = null) => Cached(Tuple.Create(cond, result, no), () => new If(cond, result, no));

        protected override bool TickCore(TickTime time)
        {
            if (cond.Tick(Host, time))
                return result.Tick(Host, time);
            return no != null && no.Tick(Host, time);
        }
    }

    internal class IfNot : Behavior
    {
        private readonly Behavior cond, result;
        private IfNot(Behavior cond, Behavior result) { this.cond = cond; this.result = result; }
        public static IfNot Instance(Behavior cond, Behavior result) => Cached(Tuple.Create(cond, result), () => new IfNot(cond, result));
        protected override bool TickCore(TickTime time) => !cond.Tick(Host, time) && result.Tick(Host, time);
    }

    internal class IfExist : Behavior
    {
        private readonly int key;
        private readonly Behavior result, no;
        private IfExist(int key, Behavior result, Behavior no) { this.key = key; this.result = result; this.no = no; }
        public static IfExist Instance(int key, Behavior result, Behavior no = null) => Cached(Tuple.Create(key, result, no), () => new IfExist(key, result, no));

        protected override bool TickCore(TickTime time)
        {
            if (Host.StateStorage.ContainsKey(key))
                return result.Tick(Host, time);
            return no != null && no.Tick(Host, time);
        }
    }

    internal class IfEqual : Behavior
    {
        private readonly int key, value;
        private readonly Behavior result, no;
        private IfEqual(int key, int value, Behavior result, Behavior no) { this.key = key; this.value = value; this.result = result; this.no = no; }
        public static IfEqual Instance(int key, int value, Behavior result, Behavior no = null) => Cached(Tuple.Create(key, value, result, no), () => new IfEqual(key, value, result, no));

        protected override bool TickCore(TickTime time)
        {
            if (!Host.StateStorage.TryGetValue(key, out var obj))
                return false;
            if ((int)obj == value)
                return result.Tick(Host, time);
            return no != null && no.Tick(Host, time);
        }
    }

    internal class IfGreater : Behavior
    {
        private readonly int key, value;
        private readonly Behavior result, no;
        private IfGreater(int key, int value, Behavior result, Behavior no) { this.key = key; this.value = value; this.result = result; this.no = no; }
        public static IfGreater Instance(int key, int value, Behavior result, Behavior no = null) => Cached(Tuple.Create(key, value, result, no), () => new IfGreater(key, value, result, no));

        protected override bool TickCore(TickTime time)
        {
            if (!Host.StateStorage.TryGetValue(key, out var obj))
                return false;
            if ((int)obj > value)
                return result.Tick(Host, time);
            return no != null && no.Tick(Host, time);
        }
    }

    internal abstract class HpCondition : Behavior
    {
        protected Behavior result, no;
        protected abstract bool Met(Character c);

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self is Character c && Met(c))
                return result.Tick(Host, time);
            return no != null && no.Tick(Host, time);
        }
    }

    internal class HpLesser : HpCondition
    {
        private readonly int threshold;
        private HpLesser(int threshold, Behavior result, Behavior no) { this.threshold = threshold; this.result = result; this.no = no; }
        public static HpLesser Instance(int threshold, Behavior result, Behavior no = null) => Cached(Tuple.Create(threshold, result, no), () => new HpLesser(threshold, result, no));
        protected override bool Met(Character c) => c.Health < threshold;
    }

    internal class HpGreaterEqual : HpCondition
    {
        private readonly int threshold;
        private HpGreaterEqual(int threshold, Behavior result, Behavior no) { this.threshold = threshold; this.result = result; this.no = no; }
        public static HpGreaterEqual Instance(int threshold, Behavior result, Behavior no = null) => Cached(Tuple.Create(threshold, result, no), () => new HpGreaterEqual(threshold, result, no));
        protected override bool Met(Character c) => c.Health >= threshold;
    }

    internal class DamageLesserEqual : HpCondition
    {
        private readonly int threshold;
        private DamageLesserEqual(int threshold, Behavior result, Behavior no) { this.threshold = threshold; this.result = result; this.no = no; }
        public static DamageLesserEqual Instance(int threshold, Behavior result, Behavior no = null) => Cached(Tuple.Create(threshold, result, no), () => new DamageLesserEqual(threshold, result, no));
        protected override bool Met(Character c) => c.MaxHealth - c.Health <= threshold;
    }

    internal class HpLesserPercent : HpCondition
    {
        private readonly float threshold;
        private HpLesserPercent(float threshold, Behavior result, Behavior no) { this.threshold = threshold; this.result = result; this.no = no; }
        public static HpLesserPercent Instance(float threshold, Behavior result, Behavior no = null) => Cached(Tuple.Create(threshold, result, no), () => new HpLesserPercent(threshold, result, no));
        protected override bool Met(Character c) => c.Health < threshold * c.MaxHealth;
    }

    internal class Not : Behavior
    {
        private readonly Behavior x;
        private Not(Behavior x) => this.x = x;
        public static Not Instance(Behavior x) => Cached(x, () => new Not(x));
        protected override bool TickCore(TickTime time) => !x.Tick(Host, time);
    }

    internal class And : Behavior
    {
        private readonly Behavior x, y;
        private And(Behavior x, Behavior y) { this.x = x; this.y = y; }
        public static And Instance(Behavior x, Behavior y) => Cached(Tuple.Create(x, y), () => new And(x, y));
        protected override bool TickCore(TickTime time) => x.Tick(Host, time) && y.Tick(Host, time);
    }

    internal class Or : Behavior
    {
        private readonly Behavior x, y;
        private Or(Behavior x, Behavior y) { this.x = x; this.y = y; }
        public static Or Instance(Behavior x, Behavior y) => Cached(Tuple.Create(x, y), () => new Or(x, y));
        protected override bool TickCore(TickTime time) => x.Tick(Host, time) || y.Tick(Host, time);
    }

    internal class False : Behavior
    {
        private readonly Behavior x;
        private False(Behavior x) => this.x = x;
        public static False Instance(Behavior x) => Cached(x, () => new False(x));
        protected override bool TickCore(TickTime time) { x.Tick(Host, time); return false; }
    }

    internal class True : Behavior
    {
        private readonly Behavior x;
        private True(Behavior x) => this.x = x;
        public static True Instance(Behavior x) => Cached(x, () => new True(x));
        protected override bool TickCore(TickTime time) { x.Tick(Host, time); return true; }
    }

    internal class Once : Behavior
    {
        private readonly Behavior x;
        private Once(Behavior x) => this.x = x;
        public static Once Instance(Behavior x) => Cached(x, () => new Once(x));

        protected override bool TickCore(TickTime time)
        {
            if (Host.StateStorage.ContainsKey(Key))
                return false;
            x.Tick(Host, time);
            Host.StateStorage[Key] = true;
            return true;
        }
    }

    internal class Timed : Behavior
    {
        private readonly Behavior behav;
        private readonly int time;
        private Timed(int time, Behavior behav) { this.time = time; this.behav = behav; }
        public static Timed Instance(int time, Behavior behav) => Cached(Tuple.Create(time, behav), () => new Timed(time, behav));

        protected override bool TickCore(TickTime t)
        {
            var remaining = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : time;
            remaining -= t.ElapsedMsDelta;
            var ret = behav.Tick(Host, t);
            if (remaining <= 0)
            {
                remaining = time;
                ret = true;
            }
            else if (ret)
                remaining = time;
            Host.StateStorage[Key] = remaining;
            return ret;
        }
    }

    internal class Despawn : Behavior
    {
        public static readonly Despawn Instance = new Despawn();
        protected override bool TickCore(TickTime time) { Host.Self.World.LeaveWorld(Host.Self); return true; }
    }

    internal class Die : Behavior
    {
        public static readonly Die Instance = new Die();

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self is Enemy e)
                e.Death(ref time);
            else
                Host.Self.World.LeaveWorld(Host.Self);
            return true;
        }
    }

    internal class IsEntityPresent : Behavior
    {
        private readonly float radius;
        private readonly ushort? objType;
        private IsEntityPresent(float radius, ushort? objType) { this.radius = radius; this.objType = objType; }
        public static IsEntityPresent Instance(float radius, ushort? objType) => Cached(Tuple.Create(radius, objType), () => new IsEntityPresent(radius, objType));
        protected override bool TickCore(TickTime time) { var d = radius; return GetNearestEntity(ref d, objType, gate: true) != null; }
    }

    internal class IsEntityNotPresent : Behavior
    {
        private readonly float radius;
        private readonly ushort? objType;
        private IsEntityNotPresent(float radius, ushort? objType) { this.radius = radius; this.objType = objType; }
        public static IsEntityNotPresent Instance(float radius, ushort? objType) => Cached(Tuple.Create(radius, objType), () => new IsEntityNotPresent(radius, objType));
        protected override bool TickCore(TickTime time) { var d = radius; return GetNearestEntity(ref d, objType, gate: true) == null; }
    }

    internal class EntityLesserThan : Behavior
    {
        private readonly float radius;
        private readonly int count;
        private readonly ushort? objType;
        private EntityLesserThan(float radius, int count, ushort? objType) { this.radius = radius; this.count = count; this.objType = objType; }
        public static EntityLesserThan Instance(float radius, int count, ushort? objType) => Cached(Tuple.Create(radius, count, objType), () => new EntityLesserThan(radius, count, objType));
        protected override bool TickCore(TickTime time) => CountEntity(radius, objType, gate: true) < count;
    }

    internal class EntityGroupLesserThan : Behavior
    {
        private readonly float radius;
        private readonly int count;
        private readonly string group;
        private EntityGroupLesserThan(float radius, int count, string group) { this.radius = radius; this.count = count; this.group = group; }
        public static EntityGroupLesserThan Instance(float radius, int count, string group) => Cached(Tuple.Create(radius, count, group), () => new EntityGroupLesserThan(radius, count, group));
        protected override bool TickCore(TickTime time) => CountEntity(radius, group) < count;
    }

    internal class WithinSpawn : Behavior
    {
        private readonly float radius;
        private WithinSpawn(float radius) => this.radius = radius;
        public static WithinSpawn Instance(float radius) => Cached(radius, () => new WithinSpawn(radius));

        protected override bool TickCore(TickTime time)
        {
            var sp = Host.Self.SpawnPoint ?? new Position(Host.Self.X, Host.Self.Y);
            return Dist(Host.Self.X, Host.Self.Y, sp.X, sp.Y) < radius;
        }
    }

    internal class CheckConditionEffects : Behavior
    {
        private readonly ConditionEffects[] effects;
        private CheckConditionEffects(ConditionEffects[] effects) => this.effects = effects;
        public static CheckConditionEffects Instance(ConditionEffects[] effects) => Cached(string.Join(",", effects), () => new CheckConditionEffects(effects));
        protected override bool TickCore(TickTime time) => effects.All(e => Host.Self.HasConditionEffect(ToIndex(e)));
    }

    // lets the monster target invisible players (BehaviorBase.GetNearestEntity checks it)
    internal class MagicEye : Behavior
    {
        public static readonly MagicEye Instance = new MagicEye();
        protected override bool TickCore(TickTime time) { Host.StateStorage[BehaviorBase.MAGIC_EYE_KEY] = true; return true; }
    }

    internal class PlaySound : Behavior
    {
        private PlaySound() { }
        public static PlaySound Instance(int soundIndex = 0) => Cached(soundIndex, () => new PlaySound());
        protected override bool TickCore(TickTime time) => true; // monster sounds are played by the client
    }

    // whether the monster stands on a tile of the region
    internal class CheckRegion : Behavior
    {
        private readonly TileRegion region;
        private CheckRegion(TileRegion region) => this.region = region;
        public static CheckRegion Instance(TileRegion region) => Cached(region, () => new CheckRegion(region));

        protected override bool TickCore(TickTime time)
        {
            var map = Host.Self.World?.Map;
            if (map == null || !map.Contains((int)Host.Self.X, (int)Host.Self.Y))
                return false;
            return map[(int)Host.Self.X, (int)Host.Self.Y].Region == region;
        }
    }

    // tells the world's minigame something happened ("sheep", "dmg:2", ...)
    internal class WorldEvent : Behavior
    {
        private readonly string type;
        private WorldEvent(string type) => this.type = type;
        public static WorldEvent Instance(string type) => Cached(type, () => new WorldEvent(type));

        protected override bool TickCore(TickTime time)
        {
            (Host.Self.World as IDoomedEventWorld)?.BehaviorEvent(type);
            return true;
        }
    }

    public interface IDoomedEventWorld
    {
        void BehaviorEvent(string type);
    }
}
