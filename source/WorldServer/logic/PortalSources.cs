using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Shared.resources;

namespace WorldServer.logic
{
    /// <summary>
    /// What each monster's behaviours can leave: the portals it drops, with the chance of each, and the
    /// monsters it brings (spawns, throws, turns into), read from the behaviours themselves so nothing
    /// has to be listed twice. For the realm's tracking (RealmFinder).
    /// </summary>
    public sealed class PortalSources
    {
        /// <summary>A monster's own portals (type, chance from 0 to 1), its best chance of each.</summary>
        public readonly Dictionary<ushort, Dictionary<ushort, double>> Portals = new();
        /// <summary>The monsters it brings.</summary>
        public readonly Dictionary<ushort, HashSet<ushort>> Brings = new();

        private readonly XmlData _data;
        private readonly string _worlds;

        // the behaviours that put a monster in the world, by how their names begin (the rest that name
        // one follow it, heal it, order it about or take it away)
        private static readonly string[] Bringers =
        {
            "Spawn", "Reproduce", "Toss", "InvisiToss", "Transform", "Transmute", "DeathTransmute", "Evolve",
            "KeepMinions", "KeepChildren", "BringEvery", "BringIn", "DropObject"
        };

        public PortalSources(BehaviorDb db, XmlData data, string resourcePath)
        {
            _data = data;
            _worlds = Path.Combine(resourcePath, "worlds");
            foreach (var (type, def) in db.Definitions)
            {
                var portals = Portals[type] = new Dictionary<ushort, double>();
                var brings = Brings[type] = new HashSet<ushort>();
                var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
                Walk(def.Item1, portals, brings, seen);
                Walk(def.Item2, portals, brings, seen);
                brings.Remove(type);
            }
        }

        /// <summary>The monster and every one it brings, and those they bring in turn.</summary>
        public HashSet<ushort> Family(ushort type)
        {
            var family = new HashSet<ushort>();
            var next = new Stack<ushort>();
            next.Push(type);
            while (next.Count > 0)
                if (next.Pop() is var t && family.Add(t) && Brings.TryGetValue(t, out var brings))
                    foreach (var b in brings)
                        next.Push(b);
            return family;
        }

        private void Walk(object node, Dictionary<ushort, double> portals, HashSet<ushort> brings, HashSet<object> seen)
        {
            if (node == null || node is string || node.GetType().IsPrimitive || !seen.Add(node))
                return;
            if (node is State state)
            {
                foreach (var b in state.Behaviors)
                    Walk(b, portals, brings, seen);
                foreach (var s in state.States)
                    Walk(s, portals, brings, seen);
                return;
            }
            if (node is IEnumerable list)
            {
                foreach (var item in list)
                    Walk(item, portals, brings, seen);
                return;
            }
            var t = node.GetType();
            if (t.Namespace == null || !t.Namespace.StartsWith("WorldServer.logic") && !t.Namespace.StartsWith("System"))
                return;

            var fields = new List<FieldInfo>();
            for (var b = t; b != null && b != typeof(object); b = b.BaseType)
                fields.AddRange(b.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly));
            var chance = Chance(node, fields);
            if (chance <= 0)
                return;
            var bringer = Bringers.Any(b => t.Name.StartsWith(b, StringComparison.Ordinal));
            foreach (var f in fields)
            {
                // the bosses that must be near for it to happen, not what it leaves
                if (f.Name is "_lastOf" or "_under")
                    continue;
                var value = f.GetValue(node);
                if (value is string map && map.EndsWith(".jm", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var id in MapObjects(map))
                        if (_data.Portals.ContainsKey(id))
                            Add(portals, id, chance);
                        else if (_data.ObjectDescs[id].Class == "Character")
                            brings.Add(id);
                    continue;
                }
                IEnumerable<ushort> ids = value switch
                {
                    ushort id => new[] { id },
                    ushort[] many => many,
                    string text => _data.IdToObjectType.TryGetValue(text, out var id) ? new[] { id } : Array.Empty<ushort>(),
                    string[] texts => texts.Where(x => x != null && _data.IdToObjectType.ContainsKey(x)).Select(x => _data.IdToObjectType[x]),
                    _ => null,
                };
                if (ids == null)
                {
                    if (value is not State)
                        Walk(value, portals, brings, seen);
                    continue;
                }
                foreach (var id in ids)
                    if (_data.Portals.ContainsKey(id))
                        Add(portals, id, chance);
                    else if (bringer && _data.ObjectDescs.TryGetValue(id, out var desc) && desc.Class == "Character")
                        brings.Add(id);
            }
        }

        private static void Add(Dictionary<ushort, double> portals, ushort portal, double chance) =>
            portals[portal] = Math.Max(chance, portals.GetValueOrDefault(portal));

        // DropPortalOnDeath's _probability (of 1) and DeathPortal's percent; certain without one
        private static double Chance(object node, List<FieldInfo> fields)
        {
            foreach (var f in fields)
                switch (f.Name.TrimStart('_'))
                {
                    case "probability" when f.FieldType.IsPrimitive:
                        return Math.Min(1, Convert.ToDouble(f.GetValue(node)));
                    case "percent" when f.FieldType.IsPrimitive:
                        return Math.Min(1, Convert.ToDouble(f.GetValue(node)) / 100);
                }
            return 1;
        }

        // what a set piece holds: the Ghost Ship leaves its portal in one, the Hermit God brings its helpers in one
        private IEnumerable<ushort> MapObjects(string path)
        {
            var file = Path.Combine(_worlds, path);
            if (!File.Exists(file))
                yield break;
            foreach (var entry in JObject.Parse(File.ReadAllText(file))["dict"] ?? new JArray())
                foreach (var obj in entry["objs"] ?? new JArray())
                    if (_data.IdToObjectType.TryGetValue((string)obj["id"], out var id) && _data.ObjectDescs.ContainsKey(id))
                        yield return id;
        }
    }
}
