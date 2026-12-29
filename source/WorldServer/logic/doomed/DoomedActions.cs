using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl.doomed;
using WorldServer.networking.packets.outgoing;

// Spawning, orders, speech, conditions and looks. (The engine: DoomedRuntime.cs.)
namespace WorldServer.logic.doomed
{
    internal class SpawnMinionImmediate : Behavior
    {
        private readonly ushort? objType;
        private readonly float radius;
        private readonly int minCount, maxCount;
        private SpawnMinionImmediate(ushort? objType, float radius, int minCount, int maxCount) { this.objType = objType; this.radius = radius; this.minCount = minCount; this.maxCount = maxCount; }
        public static SpawnMinionImmediate Instance(ushort? objType, float radius, int minCount, int maxCount) =>
            Cached(Tuple.Create(objType, radius, minCount, maxCount), () => new SpawnMinionImmediate(objType, radius, minCount, maxCount));

        protected override bool TickCore(TickTime time)
        {
            var count = Rng.Next(minCount, maxCount + 1);
            for (var i = 0; i < count; i++)
                DoomedRuntime.Spawn(Host.Self, objType, Host.Self.X + (float)(Rng.NextDouble() * 2 - 1) * radius, Host.Self.Y + (float)(Rng.NextDouble() * 2 - 1) * radius);
            return true;
        }
    }

    internal class SpawnRoot : Behavior
    {
        private readonly ushort? objType;
        private readonly float radius, targetRadius;
        private SpawnRoot(ushort? objType, float radius, float targetRadius) { this.objType = objType; this.radius = radius; this.targetRadius = targetRadius; }
        public static SpawnRoot Instance(ushort? objType, float radius, float targetRadius) => Cached(Tuple.Create(objType, radius, targetRadius), () => new SpawnRoot(objType, radius, targetRadius));

        protected override bool TickCore(TickTime time)
        {
            foreach (var i in GetNearestEntities(radius, null).ToArray())
                if (!i.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                    DoomedRuntime.Spawn(Host.Self, objType, i.X + (float)(Rng.NextDouble() * 2 - 1) * targetRadius, i.Y + (float)(Rng.NextDouble() * 2 - 1) * targetRadius);
            return true;
        }
    }

    internal class SpawnMinion : Behavior
    {
        private readonly ushort? objType;
        private readonly float radius;
        private readonly int maxCount, minTick, maxTick;
        private SpawnMinion(ushort? objType, float radius, int maxCount, int minTick, int maxTick) { this.objType = objType; this.radius = radius; this.maxCount = maxCount; this.minTick = minTick; this.maxTick = maxTick; }
        public static SpawnMinion Instance(ushort? objType, float radius, int maxCount, int minTick, int maxTick) =>
            Cached(Tuple.Create(objType, radius, maxCount, minTick, maxTick), () => new SpawnMinion(objType, radius, maxCount, minTick, maxTick));

        protected override bool TickCore(TickTime time)
        {
            var remaining = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : 0;
            remaining -= time.ElapsedMsDelta;
            var ret = false;
            if (remaining <= 0)
            {
                if (CountEntity(radius, objType) < maxCount)
                    DoomedRuntime.Spawn(Host.Self, objType, Host.Self.X, Host.Self.Y);
                remaining = Rng.Next(minTick, maxTick);
                ret = true;
            }
            Host.StateStorage[Key] = remaining;
            return ret;
        }
    }

    internal class Reproduce : Behavior
    {
        private readonly ushort? objType;
        private readonly int maxCount, min, max;
        private readonly float radius;
        private Reproduce(ushort? objType, int maxCount, int cooldown, float radius) { this.objType = objType; this.maxCount = maxCount; this.radius = radius; min = (int)(cooldown * 0.95); max = (int)(cooldown * 1.05); }
        public static Reproduce Instance(ushort? objType, int maxCount, int cooldown = 10000, float radius = 5) =>
            Cached(Tuple.Create(objType, maxCount, cooldown, radius), () => new Reproduce(objType, maxCount, cooldown, radius));

        protected override bool TickCore(TickTime time)
        {
            var remaining = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : Rng.Next(min, max);
            remaining -= time.ElapsedMsDelta;
            var ret = false;
            if (remaining <= 0)
            {
                if (CountEntity(radius, objType) < maxCount)
                {
                    float x = Host.Self.X, y = Host.Self.Y;
                    if (radius != 5)
                    {
                        var angle = Rng.NextDouble() * 2 * Math.PI;
                        x += (float)(radius * 0.5 * Math.Cos(angle));
                        y += (float)(radius * 0.5 * Math.Sin(angle));
                        if (!Host.Self.World.IsPassable(x, y))
                        {
                            x = Host.Self.X;
                            y = Host.Self.Y;
                        }
                    }
                    DoomedRuntime.Spawn(Host.Self, objType, x, y);
                }
                remaining = Rng.Next(min, max);
                ret = true;
            }
            Host.StateStorage[Key] = remaining;
            return ret;
        }
    }

    internal class Transmute : Behavior
    {
        private readonly ushort? objType;
        private readonly int minCount, maxCount;
        public Transmute(ushort? objType, int minCount = 1, int maxCount = 1) { this.objType = objType; this.minCount = minCount; this.maxCount = maxCount; }

        protected override bool TickCore(TickTime time)
        {
            var c = Rng.Next(minCount, maxCount + 1);
            for (var i = 0; i < c; i++)
                DoomedRuntime.Spawn(Host.Self, objType, Host.Self.X, Host.Self.Y);
            Host.Self.World.LeaveWorld(Host.Self);
            return true;
        }
    }

    // Paints one of Doomed Realms' small ground set pieces at the monster ((int)X - offset,
    // (int)Y - offset at the top left), on tiles without an object. Only the Abyss lava bomb uses
    // them: lava spreading from its tile and drawing back (TempLava1 to 8, as rows of the pattern,
    // 1 the first ground and 2 the second).
    internal class MonsterSetPiece : Behavior
    {
        private static readonly Dictionary<string, (string Tile1, string Tile2, string[] Rows)> Pieces = new Dictionary<string, (string, string, string[])>
        {
            ["TempLava1"] = ("Lava Blend", null, new[] { "1" }),
            ["TempLava2"] = ("Lava Blend", null, new[] { ".1.", "111", ".1." }),
            ["TempLava3"] = ("Lava Blend", null, new[] { "..1..", ".111.", "11111", ".111.", "..1.." }),
            ["TempLava4"] = ("Lava Blend", null, new[] { ".111.", "11111", "11111", "11111", ".111." }),
            ["TempLava5"] = ("Lava Blend", "Red Quad", new[] { ".212.", "21112", "11111", "21112", ".212." }),
            ["TempLava6"] = ("Lava Blend", "Red Quad", new[] { "..2..", ".212.", "21112", ".212.", "..2.." }),
            ["TempLava7"] = ("Lava Blend", "Red Quad", new[] { ".2.", "212", ".2." }),
            ["TempLava8"] = ("Red Quad", null, new[] { "1" }),
        };

        private readonly string piece;
        private readonly int offset;
        private MonsterSetPiece(string piece, int offset) { this.piece = piece; this.offset = offset; }
        public static MonsterSetPiece Instance(string piece, int offset) => Cached(Tuple.Create(piece, offset), () => new MonsterSetPiece(piece, offset));

        protected override bool TickCore(TickTime time)
        {
            var world = Host.Self.World;
            if (world is DoomedBattleArena || !Pieces.TryGetValue(piece, out var p))
                return false;
            var dat = Host.Self.GameServer.Resources.GameData;
            ushort? Ground(string id) => id != null && dat.IdToTileType.TryGetValue(id, out var t) ? t : (ushort?)null;
            var grounds = new[] { Ground(p.Tile1), Ground(p.Tile2) };
            int x0 = (int)Host.Self.X - offset, y0 = (int)Host.Self.Y - offset;
            for (var y = 0; y < p.Rows.Length; y++)
                for (var x = 0; x < p.Rows[y].Length; x++)
                {
                    var c = p.Rows[y][x];
                    if (c != '1' && c != '2' || !world.Map.Contains(x0 + x, y0 + y))
                        continue;
                    var ground = grounds[c - '1'];
                    var tile = world.Map[x0 + x, y0 + y];
                    if (ground == null || tile.ObjType != 0 || tile.TileId == ground.Value)
                        continue;
                    tile.TileId = ground.Value;
                    tile.UpdateCount++;
                }
            return true;
        }
    }

    internal class Flashing : Behavior
    {
        private readonly int time;
        private readonly uint color;
        private Flashing(int time, uint color) { this.time = time; this.color = color; }
        public static Flashing Instance(int time, uint color) => Cached(Tuple.Create(time, color), () => new Flashing(time, color));

        protected override bool TickCore(TickTime t)
        {
            var left = Host.StateStorage.TryGetValue(Key, out var obj) ? (int)obj : time;
            bool ret;
            if (left == time)
            {
                Effect(EffectType.Flashing, Host.Self, color, new Position(time / 1000f, 1));
                ret = false;
                left -= t.ElapsedMsDelta;
            }
            else if (left < 0)
            {
                ret = true;
                left = time;
            }
            else
            {
                ret = false;
                left -= t.ElapsedMsDelta;
            }
            Host.StateStorage[Key] = left;
            return ret;
        }
    }

    internal class SetConditionEffect : Behavior
    {
        private readonly ConditionEffectIndex eff;
        private SetConditionEffect(ConditionEffectIndex eff) => this.eff = eff;
        public static SetConditionEffect Instance(ConditionEffectIndex eff) => Cached(eff, () => new SetConditionEffect(eff));
        protected override bool TickCore(TickTime time) { Host.Self.ApplyConditionEffect(eff, -1); return true; }
    }

    internal class UnsetConditionEffect : Behavior
    {
        private readonly ConditionEffectIndex eff;
        private UnsetConditionEffect(ConditionEffectIndex eff) => this.eff = eff;
        public static UnsetConditionEffect Instance(ConditionEffectIndex eff) => Cached(eff, () => new UnsetConditionEffect(eff));
        protected override bool TickCore(TickTime time) { Host.Self.RemoveCondition(eff); return true; }
    }

    internal class SetConditionEffectTimed : Behavior
    {
        private readonly ConditionEffectIndex eff;
        private readonly int time;
        public SetConditionEffectTimed(ConditionEffectIndex eff, int time) { this.eff = eff; this.time = time; }
        protected override bool TickCore(TickTime t) { Host.Self.ApplyConditionEffect(eff, time); return true; }
    }

    internal class SimpleTaunt : Behavior
    {
        private readonly string taunt;
        public SimpleTaunt(string taunt) => this.taunt = taunt;
        protected override bool TickCore(TickTime time) { Taunt(taunt); return true; }
    }

    internal class RandomTaunt : Behavior
    {
        private readonly double prob;
        private readonly string taunt;
        public RandomTaunt(double prob, string taunt) { this.prob = prob; this.taunt = taunt; }

        protected override bool TickCore(TickTime time)
        {
            if (Rng.NextDouble() > prob) return false;
            Taunt(taunt);
            return true;
        }
    }

    internal class SetSize : Behavior
    {
        private readonly int size;
        private SetSize(int size) => this.size = size;
        public static SetSize Instance(int size) => Cached(size, () => new SetSize(size));
        protected override bool TickCore(TickTime time) { if (Host.Self.Size != size) Host.Self.Size = size; return true; }
    }

    internal class GrowSize : Behavior
    {
        private readonly int rate, target;
        private GrowSize(int rate, int target) { this.rate = rate; this.target = target; }
        public static GrowSize Instance(int rate, int target) => Cached(Tuple.Create(rate, target), () => new GrowSize(rate, target));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.Size >= target) return false;
            Host.Self.Size += rate / 2;
            return true;
        }
    }

    internal class ShrinkSize : Behavior
    {
        private readonly int rate, target;
        private ShrinkSize(int rate, int target) { this.rate = rate; this.target = target; }
        public static ShrinkSize Instance(int rate, int target) => Cached(Tuple.Create(rate, target), () => new ShrinkSize(rate, target));

        protected override bool TickCore(TickTime time)
        {
            if (Host.Self.Size <= target) return false;
            Host.Self.Size -= rate / 2;
            return true;
        }
    }

    internal class SetAltTexture : Behavior
    {
        private readonly int index;
        private SetAltTexture(int index) => this.index = index;
        public static SetAltTexture Instance(int index) => Cached(index, () => new SetAltTexture(index));
        protected override bool TickCore(TickTime time) { if (Host.Self.AltTextureIndex != index) Host.Self.AltTextureIndex = index; return true; }
    }

    internal class OrderGroup : Behavior
    {
        private readonly float radius;
        private readonly string group;
        private readonly Behavior behav;
        private OrderGroup(float radius, string group, Behavior behav) { this.radius = radius; this.group = group; this.behav = behav; }
        public static OrderGroup Instance(float radius, string group, Behavior behav) => Cached(Tuple.Create(radius, group, behav), () => new OrderGroup(radius, group, behav));

        protected override bool TickCore(TickTime time)
        {
            var ret = false;
            foreach (var i in GetNearestEntitiesByGroup(radius, group).ToArray())
                ret |= behav.Tick(i, time);
            return ret;
        }
    }

    internal class OrderEntity : Behavior
    {
        private readonly float radius;
        private readonly ushort? objType;
        private readonly Behavior behav;
        private OrderEntity(float radius, ushort? objType, Behavior behav) { this.radius = radius; this.objType = objType; this.behav = behav; }
        public static OrderEntity Instance(float radius, ushort? objType, Behavior behav) => Cached(Tuple.Create(radius, objType, behav), () => new OrderEntity(radius, objType, behav));

        protected override bool TickCore(TickTime time)
        {
            var d = radius;
            var x = GetNearestEntity(ref d, objType);
            return x != null && behav.Tick(x, time);
        }
    }

    internal class OrderAllEntity : Behavior
    {
        private readonly float radius;
        private readonly ushort? objType;
        private readonly Behavior behav;
        private OrderAllEntity(float radius, ushort? objType, Behavior behav) { this.radius = radius; this.objType = objType; this.behav = behav; }
        public static OrderAllEntity Instance(float radius, ushort? objType, Behavior behav) => Cached(Tuple.Create(radius, objType, behav), () => new OrderAllEntity(radius, objType, behav));

        protected override bool TickCore(TickTime time)
        {
            var ret = false;
            foreach (var i in GetNearestEntities(radius, objType).ToArray())
            {
                ret = true;
                behav.Tick(i, time);
            }
            return ret;
        }
    }
}
