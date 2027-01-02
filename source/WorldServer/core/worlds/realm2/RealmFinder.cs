using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.logic;

namespace WorldServer.core.worlds.realm2
{
    /// <summary>What a player can have tracked in a realm (TRACK), as the client's Track window lists them.</summary>
    public enum TrackKind : byte { None = 0, Dungeon = 1, Monster = 2, Land = 3 }

    /// <summary>
    /// Everything in a realm worth finding (/track, the Track window): each monster with the lands it
    /// lives in and the dungeons it opens, with the chance of each. It's read from what the realm is run
    /// by (its monsters by terrain, the lands, the camps, the rares) and from the behaviours
    /// (PortalSources), so new monsters and drops are in it by themselves. The same for every realm;
    /// where each stands now is RealmManager.Track.cs's.
    /// </summary>
    public sealed class RealmFinder
    {
        public const byte Common = 0, Quest = 1, Event = 2, Camp = 3, Rare = 4;

        public sealed class Source
        {
            public ushort Type;
            public string Name;
            public byte Kind;
            /// <summary>The lands it lives in, as Lands' places. A camp's: where it may be.</summary>
            public readonly SortedSet<int> Lands = new();
            /// <summary>The dungeons it opens: each one's portal, and the chance from 0 to 1.</summary>
            public readonly Dictionary<ushort, double> Portals = new();
            /// <summary>The monsters that are it (an event's parts, what a rare one turns into).</summary>
            public readonly HashSet<ushort> Types = new();
            /// <summary>Those that bring it, to go to while none of it stands.</summary>
            public readonly HashSet<ushort> Bringers = new();
            public string EventId;
        }

        /// <summary>The lands: the three every realm has, then the events' as Realm2Themes has them (key, name, event).</summary>
        public static readonly (string Key, string Name, string Event)[] Lands =
            new[] { Realm2Themes.Starter, Realm2Themes.Midlands, Realm2Themes.Godlands }
                .Select(k => (k, new Realm2Area { Kind = k }.Name, (string)null))
                .Concat(Realm2Themes.Events.Select(t => (t.Key, t.Name, t.Event))).ToArray();

        public static int LandOf(string key) => Array.FindIndex(Lands, l => l.Key == key);

        public readonly List<Source> Sources = new();
        public readonly Dictionary<ushort, Source> ByType = new();
        /// <summary>The dungeons, by portal: the name, and who opens it, the best chance first.</summary>
        public readonly Dictionary<ushort, (string Name, List<Source> From)> Dungeons = new();

        /// <summary>Each event's monster, by its id.</summary>
        public readonly Dictionary<string, ushort> EventTypes = new();
        /// <summary>Every monster that is one of the sources or brings one.</summary>
        public readonly HashSet<ushort> Tracked = new();

        public RealmFinder(XmlData data, PortalSources portals)
        {
            ushort? TypeOf(string id) => data.IdToObjectType.TryGetValue(id, out var type) && data.ObjectDescs.ContainsKey(type) ? type : null;

            // whole: what it brings opens its dungeons in its name (a boss's helpers); else each of
            // those stands on its own (a mage's warriors)
            Source Put(string id, byte kind, bool whole, params string[] lands)
            {
                if (TypeOf(id) is not ushort type)
                    return null;
                if (!ByType.TryGetValue(type, out var source))
                {
                    ByType[type] = source = new Source { Type = type, Name = data.ObjectDescs[type].DisplayName, Kind = kind };
                    source.Types.Add(type);
                    Sources.Add(source);
                }
                foreach (var land in lands)
                    source.Lands.Add(LandOf(land));
                foreach (var member in portals.Family(type))
                {
                    if (!portals.Portals.TryGetValue(member, out var drops) || member != type && !Leads(drops).Any())
                        continue;
                    if (whole || member == type)
                    {
                        if (data.ObjectDescs[member].Enemy)
                            source.Types.Add(member);
                        Drops(source, drops);
                    }
                    else if (Put(data.ObjectTypeToId[member], kind, false, lands) is Source child)
                        child.Bringers.Add(type);
                }
                return source;
            }

            // the portals that lead to a dungeon players can enter
            IEnumerable<KeyValuePair<ushort, double>> Leads(Dictionary<ushort, double> drops) =>
                drops.Where(d => data.Portals[d.Key].DungeonName is string name && data.GetWorld(name) is WorldResource world
                    && world.Instance == WorldResourceInstanceType.Dungeon && SealedDungeons.WhyDungeon(name) == null);

            void Drops(Source source, Dictionary<ushort, double> drops)
            {
                foreach (var (portal, chance) in Leads(drops))
                    source.Portals[portal] = Math.Max(chance, source.Portals.GetValueOrDefault(portal));
            }

            foreach (var (terrain, id) in RealmManager.MonstersByTerrain)
                Put(id, Common, false, LandOf(terrain));
            foreach (var theme in Realm2Themes.Events)
            {
                foreach (var (id, _) in theme.Mobs)
                    Put(id, Common, false, theme.Key);
                if (theme.Afloat is (string afloat, _))
                    Put(afloat, Common, false, theme.Key);
                foreach (var id in theme.Quests)
                    Put(id, Quest, true, theme.Key);
                PutEvent(theme.Event, theme.Key);
            }
            foreach (var evt in RealmManager.LuckyEvents)
                PutEvent(evt, Realm2Themes.Midlands);
            foreach (var camp in Realm2Camps.All.Concat(Realm2Camps.Waystones))
                Put(camp.Boss, Camp, true, camp.On);
            foreach (var (id, terrains) in RealmManager.RareMonsters)
                Put(id, Rare, true, terrains.Select(LandOf).Distinct().ToArray());
            // it wakes with the Lord of the Lost Lands (RealmManager.WakeSentry)
            if (Put(RealmManager.SentryId, Rare, true, "lost") is Source sentry)
                sentry.EventId = Realm2Themes.Events.First(t => t.Key == "lost").Event;
            // it comes where an event fell
            Put(logic.behaviors.Glitch.Id, Rare, true, Lands.Skip(1).Select(l => l.Key).ToArray());

            void PutEvent(string evt, string land)
            {
                var source = Put(evt, Event, true, land);
                if (source == null)
                    return;
                source.EventId = evt;
                EventTypes[evt] = source.Type;
                foreach (var part in RealmManager.PartsOf(evt))
                    if (TypeOf(part) is ushort type)
                    {
                        source.Types.Add(type);
                        foreach (var member in portals.Family(type))
                            if (portals.Portals.TryGetValue(member, out var drops))
                                Drops(source, drops);
                    }
            }

            foreach (var source in Sources)
            {
                Tracked.UnionWith(source.Types);
                Tracked.UnionWith(source.Bringers);
            }
            foreach (var source in Sources)
                foreach (var portal in source.Portals.Keys)
                {
                    if (!Dungeons.TryGetValue(portal, out var dungeon))
                        Dungeons[portal] = dungeon = (data.Portals[portal].DungeonName, new List<Source>());
                    dungeon.From.Add(source);
                }
            foreach (var (portal, dungeon) in Dungeons)
                dungeon.From.Sort((a, b) => b.Portals[portal].CompareTo(a.Portals[portal]));
        }

        /// <summary>The land monsters of this terrain live in (Realm2Generator.Paint).</summary>
        public static string LandOf(TerrainType terrain) => terrain switch
        {
            TerrainType.Mountains => Realm2Themes.Godlands,
            TerrainType.ShoreSand or TerrainType.ShorePlains or TerrainType.LowSand or TerrainType.LowPlains or TerrainType.LowForest => Realm2Themes.Starter,
            _ => Realm2Themes.Midlands,
        };

        /// <summary>
        /// For /track: the dungeon, land or monster these words name (its English name): the whole name
        /// first, then one starting with them, then one with them in it, dungeons before lands before monsters.
        /// </summary>
        public (TrackKind Kind, ushort Id, string Name)? Find(string words)
        {
            var w = Plain(words);
            if (w.Length < 2)
                return null;
            var all = Dungeons.Select(d => (Kind: TrackKind.Dungeon, Id: d.Key, d.Value.Name))
                .Concat(Lands.Select((l, i) => (Kind: TrackKind.Land, Id: (ushort)i, l.Name)))
                .Concat(Sources.OrderByDescending(s => s.Portals.Count > 0).Select(s => (Kind: TrackKind.Monster, Id: s.Type, s.Name)))
                .Select(e => (Entry: e, Name: Plain(e.Name))).ToList();
            foreach (var test in new Func<string, bool>[] { n => n == w, n => n.StartsWith(w), n => n.Contains(w) })
                foreach (var (entry, name) in all)
                    if (test(name))
                        return entry;
            return null;
        }

        private static string Plain(string name)
        {
            var plain = new string(name.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray()).Trim();
            return plain.StartsWith("the ") ? plain[4..] : plain;
        }
    }
}
