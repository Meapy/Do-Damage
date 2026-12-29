using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.resurrection;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using BL = WorldServer.logic.loot;

// The behaviour engine of the Doomed Realms server (its wserver/logic/Behavior.cs and friends),
// rebuilt on betterSkillys so the monsters of the ported dungeons keep their original logic.
// Their definitions are in DoomedMonsters.cs; the behaviours are in the files beside this one.
//
// Semantics are the original's: every behaviour returns whether it "did something", composites
// (If, IfNot, QueuedBehavior, ...) branch on that, and per-monster memory (cooldowns, keys,
// states) lives in a DrHost attached to the entity. Instance(...) returns a shared node for the
// same arguments, as the original did, so identical nodes share their memory.
namespace WorldServer.logic.doomed
{
    internal sealed class DrHost
    {
        private static readonly ConditionalWeakTable<Entity, DrHost> Hosts = new ConditionalWeakTable<Entity, DrHost>();

        public Entity Self { get; private set; }
        public Dictionary<int, object> StateStorage { get; } = new Dictionary<int, object>();
        public Dictionary<int, object> StateTable { get; } = new Dictionary<int, object>();
        public string State = "idle";
        public string SubState = "1";
        public Definition Definition;

        public static DrHost Get(Entity entity) => Hosts.GetValue(entity, e => new DrHost { Self = e });

        // null for a monster that runs none of these behaviours (most of them)
        public static DrHost Find(Entity entity) => Hosts.TryGetValue(entity, out var host) ? host : null;
    }

    internal sealed class Definition
    {
        public readonly Behavior[] Behaviors;
        public readonly ConditionalBehavior[] CondBehaviors;
        public readonly LootBehavior Loot;

        public Definition(Behavior[] behaviors, ConditionalBehavior[] condBehaviors, LootBehavior loot)
        {
            Behaviors = behaviors ?? new Behavior[0];
            CondBehaviors = condBehaviors ?? new ConditionalBehavior[0];
            Loot = loot;
        }
    }

    // The betterSkillys behaviour that runs a Doomed Realms definition.
    internal sealed class DoomedBehaves : WorldServer.logic.Behavior
    {
        private readonly Definition _def;

        public DoomedBehaves(Definition def) => _def = def;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World == null)
                return;
            var h = DrHost.Get(host);
            h.Definition = _def;
            foreach (var b in _def.Behaviors)
                b.Tick(h, time);
            // "Other" conditions are checked every tick (ChefTaunt)
            foreach (var c in _def.CondBehaviors)
                if (c.Condition == BehaviorCondition.Other)
                    c.Behave(BehaviorCondition.Other, h, time, null, null);
        }

        public override void OnDeath(Entity host, ref TickTime time)
        {
            var h = DrHost.Get(host);
            foreach (var c in _def.CondBehaviors)
                if ((c.Condition & BehaviorCondition.OnDeath) != 0)
                    c.Behave(BehaviorCondition.OnDeath, h, time, null, null);
        }
    }

    // Used by the generated BehaviorDb.DoomedMonsters.cs.
    internal static class DoomedSetup
    {
        public static WorldServer.logic.State State(Definition def) => new WorldServer.logic.State(new DoomedBehaves(def));

        public static BL.MobDrops[] Drops(string id, Definition def)
        {
            var extra = DoomedExtraLoot.Extra.TryGetValue(id, out var make) ? make() : new BL.MobDrops[0];
            if (def.Loot == null)
                return extra;
            var data = BehaviorDb.InitGameData;
            var maxHp = data.IdToObjectType.TryGetValue(id, out var type) && data.ObjectDescs.TryGetValue(type, out var desc) ? desc.MaxHP : 0;
            return def.Loot.ToDrops(maxHp).Concat(extra).ToArray();
        }
    }

    internal static class DoomedRuntime
    {
        // Entity.OnChatTextReceived calls this for ChatEvent behaviours.
        public static void OnChat(Entity entity, Player player, string text, TickTime time)
        {
            var h = DrHost.Find(entity);
            if (h?.Definition == null)
                return;
            foreach (var c in h.Definition.CondBehaviors)
                if (c.Condition == BehaviorCondition.OnChat)
                    c.Behave(BehaviorCondition.OnChat, h, time, text, player);
        }

        public static void OnHit(Entity entity, Player player, TickTime time)
        {
            var h = DrHost.Find(entity);
            if (h?.Definition == null)
                return;
            foreach (var c in h.Definition.CondBehaviors)
                if ((c.Condition & BehaviorCondition.OnHit) != 0)
                    c.Behave(BehaviorCondition.OnHit, h, time, null, player);
        }

        // Object types are written by id in the generated definitions.
        public static ushort? T(string id)
        {
            if (BehaviorDb.InitGameData != null && BehaviorDb.InitGameData.IdToObjectType.TryGetValue(id, out var t))
                return t;
            return null;
        }

        public static void Fire(Entity host, int projectileIndex, double startAngle, double angleInc, int count)
        {
            if (host.World == null || !host.ObjectDesc.Projectiles.TryGetValue(projectileIndex, out var desc))
                return;
            var dmg = (double)BehaviorBase.Rng.Next(desc.MinDamage, desc.MaxDamage);
            if (host is Enemy enemy)
                dmg *= enemy.DamageScale;
            if (host.HasConditionEffect(ConditionEffectIndex.Weak))
                dmg /= 2;
            host.World.BroadcastEnemyShootIfVisible(new EnemyShootMessage()
            {
                Spawned = host.Spawned,
                BulletId = host.GetNextBulletId(count),
                OwnerId = host.Id,
                StartingPos = new Position(host.X, host.Y),
                Angle = (float)startAngle,
                Damage = (short)dmg,
                BulletType = (byte)desc.BulletType,
                AngleInc = (float)angleInc,
                NumShots = (byte)count,
                ObjectType = host.ObjectType,
                ProjectileDesc = desc,
            }, host);
        }

        public static Entity Spawn(Entity parent, ushort? objType, float x, float y)
        {
            if (objType == null || parent.World == null)
                return null;
            var entity = Entity.Resolve(parent.GameServer, objType.Value);
            if (entity == null)
                return null;
            if (entity is Enemy child && parent is Enemy enemyParent && enemyParent.Spawned)
                child.Spawned = true;
            entity.Move(x, y);
            entity.SummonedBy(parent);
            parent.World.EnterWorld(entity);
            return entity;
        }
    }

    [Flags]
    public enum BehaviorCondition
    {
        OnSpawn = 1,
        OnHit = 2,
        OnDeath = 4,
        OnChat = 5,
        Other = 8,
    }

    // Doomed Realms condition flag names, mapped to betterSkillys' ConditionEffectIndex by name.
    public enum ConditionEffects
    {
        Dead, Quiet, Weak, Slowed, Sick, Dazed, Stunned, Blind, Hallucinating, Drunk, Confused, StunImmume,
        Invisible, Paralyzed, Speedy, Bleeding, NotUsed, Healing, Damaging, Berserk, Paused, Stasis, StasisImmune,
        Invincible, Invulnerable, Armored, ArmorBroken
    }

    public abstract class BehaviorBase
    {
        private static int _nextKey = 1000;
        private static readonly Dictionary<object, object> Cache = new Dictionary<object, object>();
        internal static Random Rng => Random.Shared;

        protected BehaviorBase() => Key = System.Threading.Interlocked.Increment(ref _nextKey);

        public int Key { get; set; }
        // The monster being run: the thread's, not the node's, as every monster with the same
        // behaviour shares one node and worlds tick on threads of their own. Only for the length
        // of a tick: what runs later (a timer's callback) keeps the entity it needs.
        [ThreadStatic]
        private static DrHost _host;
        internal static DrHost Host { get => _host; set => _host = value; }

        protected static T Cached<T>(object key, Func<T> make) where T : class
        {
            lock (Cache)
            {
                var k = Tuple.Create(typeof(T), key);
                if (!Cache.TryGetValue(k, out var ret))
                    Cache[k] = ret = make();
                return (T)ret;
            }
        }

        public static ConditionEffectIndex ToIndex(ConditionEffects e)
        {
            var name = e == ConditionEffects.StunImmume ? "StunImmune" : e.ToString();
            return Enum.TryParse(name, out ConditionEffectIndex i) ? i : ConditionEffectIndex.Nothing;
        }

        public static float Dist(Entity a, Entity b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        public static double Dist(double x1, double y1, double x2, double y2) => Math.Sqrt((x1 - x2) * (x1 - x2) + (y1 - y2) * (y1 - y2));

        public const int MAGIC_EYE_KEY = -11;
        private bool VisibleToEnemy(Entity e, bool gate = false) => !(e is IPlayer p)
            || p.IsVisibleToEnemy(gate && BossResurrection.InEmpoweredFight(Host.Self)) || Host.StateStorage.ContainsKey(MAGIC_EYE_KEY);

        // gate: a check that moves the fight on (IsEntityPresent and the like) rather than an aim:
        // in an Empowered boss's fight it sees cloaked players, so hiding can't hold a phase back
        protected Entity GetNearestEntity(ref float dist, ushort? objType, bool gate = false)
        {
            var self = Host.Self;
            if (self.World == null) return null;
            Entity ret = null;
            if (objType == null)
            {
                foreach (var i in self.World.PlayersCollision.HitTest(self.X, self.Y, dist))
                {
                    if (!(i is Player) || !VisibleToEnemy(i, gate)) continue;
                    var d = Dist(i, self);
                    if (d < dist) { dist = d; ret = i; }
                }
                // to aim at (not a check that moves the fight on): with no player, the nearest of
                // the Mechanic's turrets (Turret.NearestFor), players first
                if (ret == null && !gate && Turret.NearestFor(self, dist) is { } turret)
                {
                    dist = Dist(turret, self);
                    ret = turret;
                }
            }
            else
            {
                foreach (var i in self.World.EnemiesCollision.HitTest(self.X, self.Y, dist))
                {
                    if (i.ObjectType != objType.Value || i.AllyOwnerId != -1 || i == self) continue;
                    var d = Dist(i, self);
                    if (d < dist) { dist = d; ret = i; }
                }
            }
            return ret;
        }

        protected IEnumerable<Entity> GetNearestEntities(float dist, ushort? objType, bool gate = false)
        {
            var self = Host.Self;
            if (self.World == null) yield break;
            if (objType == null)
            {
                foreach (var i in self.World.PlayersCollision.HitTest(self.X, self.Y, dist).ToArray())
                    if (i is Player && VisibleToEnemy(i, gate) && Dist(i, self) < dist)
                        yield return i;
            }
            else
            {
                foreach (var i in self.World.EnemiesCollision.HitTest(self.X, self.Y, dist).ToArray())
                    if (i.ObjectType == objType.Value && Dist(i, self) < dist)
                        yield return i;
            }
        }

        protected IEnumerable<Entity> GetNearestEntitiesByGroup(float dist, string group)
        {
            var self = Host.Self;
            if (self.World == null) yield break;
            foreach (var i in self.World.EnemiesCollision.HitTest(self.X, self.Y, dist).ToArray())
                if (i.ObjectDesc != null && i.ObjectDesc.Group == group && Dist(i, self) < dist)
                    yield return i;
        }

        protected Entity NearestOfGroup(float radius, string group, out float dist)
        {
            Entity ret = null;
            dist = radius;
            foreach (var i in GetNearestEntitiesByGroup(radius, group))
            {
                var d = Dist(i, Host.Self);
                if (i != Host.Self && d < dist) { dist = d; ret = i; }
            }
            return ret;
        }

        protected int CountEntity(float dist, ushort? objType, bool gate = false) => GetNearestEntities(dist, objType, gate).Count();
        protected int CountEntity(float dist, string group) => GetNearestEntitiesByGroup(dist, group).Count();

        protected static float GetSpeedMultiplier(Entity entity)
        {
            var ret = 1f;
            if (entity.HasConditionEffect(ConditionEffectIndex.Slowed))
                ret = 0.5f;
            if (entity.HasConditionEffect(ConditionEffectIndex.Paralyzed) || entity.HasConditionEffect(ConditionEffectIndex.Stasis) ||
                entity.HasConditionEffect(ConditionEffectIndex.Petrify))
                ret = 0;
            return ret;
        }

        // movement per tick, as Doomed Realms: speed / 1.5 tiles per second
        protected static float Step(float speed, TickTime time) => speed / 1.5f * (time.ElapsedMsDelta / 1000f);

        protected bool ValidateAndMove(float x, float y)
        {
            if (Host.Self.World == null || Host.Self.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return false;
            Host.Self.ValidateAndMove(x, y);
            return true;
        }

        protected void MoveToward(float tx, float ty, float speed, TickTime time)
        {
            if (tx == Host.Self.X && ty == Host.Self.Y)
                return;
            var vect = new Vector2(tx - Host.Self.X, ty - Host.Self.Y);
            if (vect.Length() == 0)
                return;
            vect = Vector2.Normalize(vect) * Step(speed, time);
            ValidateAndMove(Host.Self.X + vect.X, Host.Self.Y + vect.Y);
        }

        protected static void AOE(World world, Position pos, float radius, bool players, Action<Entity> callback)
        {
            var targets = (players ? world.PlayersCollision.HitTest(pos.X, pos.Y, radius) : world.EnemiesCollision.HitTest(pos.X, pos.Y, radius)).ToArray();
            foreach (var i in targets)
            {
                if (players ? !(i is Player) : !(i is Enemy)) continue;
                if (Dist(i.X, i.Y, pos.X, pos.Y) < radius)
                    callback(i);
            }
        }

        protected void Taunt(string text)
        {
            var self = Host.Self;
            if (self.World == null) return;
            if (text.Contains("{PLAYER}"))
            {
                var dist = 10f;
                var player = GetNearestEntity(ref dist, null);
                if (player == null) return;
                text = text.Replace("{PLAYER}", player.Name);
            }
            if (self is Character c)
                text = text.Replace("{HP}", c.Health.ToString());
            self.World.BroadcastIfVisible(new Text()
            {
                Name = "#" + (self.ObjectDesc.DisplayId ?? self.ObjectDesc.IdName),
                ObjectId = self.Id,
                NumStars = -1,
                BubbleTime = 5,
                Recipient = "",
                Txt = text,
                CleanText = ""
            }, self);
        }

        protected void Effect(EffectType type, Entity target, uint color, Position pos1 = default, Position pos2 = default)
        {
            Host.Self.World?.BroadcastIfVisible(new ShowEffect() { EffectType = type, TargetObjectId = target.Id, Color = new ARGB(color), Pos1 = pos1, Pos2 = pos2 }, Host.Self);
        }
    }

    public abstract class Behavior : BehaviorBase
    {
        internal bool Tick(DrHost host, TickTime time)
        {
            var prev = Host;
            Host = host;
            try
            {
                return host.Self.World != null && TickCore(time);
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"[Doomed behaviour] {GetType().Name} on {host.Self.ObjectDesc?.IdName}: {e.Message}");
                return true;
            }
            finally
            {
                Host = prev;
            }
        }

        internal bool Tick(Entity entity, TickTime time) => Tick(DrHost.Get(entity), time);

        protected abstract bool TickCore(TickTime time);
    }

    public abstract class ConditionalBehavior : BehaviorBase
    {
        public abstract BehaviorCondition Condition { get; }

        internal void Behave(BehaviorCondition cond, DrHost host, TickTime time, string msg, Player player)
        {
            var prev = Host;
            Host = host;
            try
            {
                BehaveCore(cond, time, msg, player);
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"[Doomed behaviour] {GetType().Name} on {host.Self.ObjectDesc?.IdName}: {e.Message}");
            }
            finally
            {
                Host = prev;
            }
        }

        protected abstract void BehaveCore(BehaviorCondition cond, TickTime time, string msg, Player player);
    }
}
