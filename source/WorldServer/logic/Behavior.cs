using Shared;
using NLog;
using System;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.logic
{
    public abstract class Behavior : IStateChildren
    {
        public const float TO_RADIANS = MathF.PI / 180.0f;

        protected static readonly Logger Log = LogManager.GetCurrentClassLogger();

        [ThreadStatic]
        private static Random rand;
        protected static Random Random => rand ?? (rand = new Random());

        public static ushort GetObjType(string id)
        {
            if (!BehaviorDb.InitGameData.IdToObjectType.TryGetValue(id, out ushort ret))
            {
                ret = BehaviorDb.InitGameData.IdToObjectType["Pirate"];
                Log.Warn($"Object type '{id}' not found. Using Pirate ({ret.To4Hex()}).");
            }
            return ret;
        }

        /// <summary>One of the squares of `region` within `range` of the host in its world, or null if there are none.</summary>
        protected static IntPoint? RegionTileNear(Entity host, TileRegion region, double range)
        {
            var near = host.World.Map.Regions
                .Where(r => r.Value == region && Math.Abs((int)host.X - r.Key.X) <= range && Math.Abs((int)host.Y - r.Key.Y) <= range)
                .Select(r => r.Key).ToList();
            return near.Count > 0 ? near[Random.Next(near.Count)] : null;
        }

        public void OnStateEntry(Entity host, TickTime time)
        {
            if (host == null || host.World == null)
                return;

            if (!host.StateStorage.TryGetValue(this, out object state))
                state = null;

            OnStateEntry(host, time, ref state);

            if (state == null)
                host.StateStorage.Remove(this);
            else
                host.StateStorage[this] = state;
        }

        public void OnStateExit(Entity host, TickTime time)
        {
            if (host == null || host.World == null)
                return;

            if (!host.StateStorage.TryGetValue(this, out object state))
                state = null;

            OnStateExit(host, time, ref state);

            if (state == null)
                host.StateStorage.Remove(this);
            else
                host.StateStorage[this] = state;
        }

        public void Tick(Entity host, TickTime time)
        {
            if (host == null || host.World == null)
                return;

            if (!host.StateStorage.TryGetValue(this, out object state))
                state = null;

            TickCore(host, time, ref state);

            if (state == null)
                host.StateStorage.Remove(this);
            else
                host.StateStorage[this] = state;
        }

        public bool TickOrdered(Entity host, TickTime time)
        {
            if (!host.StateStorage.TryGetValue(this, out object state))
                state = null;

            var ret = TickCoreOrdered(host, time, ref state);

            if (state == null)
                host.StateStorage.Remove(this);
            else
                host.StateStorage[this] = state;

            return ret;
        }

        public virtual void OnDeath(Entity host, ref TickTime time) { }

        protected internal virtual void Resolve(State parent) { }

        protected virtual void OnStateEntry(Entity host, TickTime time, ref object state) { }

        protected virtual void OnStateExit(Entity host, TickTime time, ref object state) { }

        protected virtual void TickCore(Entity host, TickTime time, ref object state) { }

        protected virtual bool TickCoreOrdered(Entity host, TickTime time, ref object state) => true;
    }
}
