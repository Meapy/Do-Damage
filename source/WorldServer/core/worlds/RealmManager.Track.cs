using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds.realm2;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.worlds
{
    // What a player tracks (Player.Track: a dungeon, a monster or a land) and where it is in this
    // realm, worked out every second for each who tracks something: the way to a dungeon is the monster
    // worth going to (its chance against how far it is), the next one once that falls. What a camp nobody
    // has found hides stays hidden but for the land it's in. Also the whole list of what's worth finding
    // with where each stands, for the client's Track window, and the land each player walks in.
    public sealed partial class RealmManager
    {
        internal static IEnumerable<(TerrainType Terrain, string Id)> MonstersByTerrain =>
            RegionMobs.SelectMany(r => r.Value.Item2.Select(m => (r.Key, m.Item1)));

        internal static readonly string[] LuckyEvents = { "Lucky Djinn", "Lucky Ent God" };

        internal static IEnumerable<(string Id, TerrainType[] On)> RareMonsters =>
            Rares.Select(r => (r.Id, r.On)).Append(("Mysterious Crystal", new[] { TerrainType.Mountains }));

        // an event's monsters, those that open its dungeon among them
        internal static IEnumerable<string> PartsOf(string evt) =>
            evt == "Garnet Statue" ? EventParts[evt].Append("Encounter Altar") : EventParts[evt];

        private const int PortalNear = 40;          // an open portal this near is what a dungeon's tracker leads to
        private const double Reach = 60;            // tiles as good as next to you, weighing a chance against the way there
        private const double Rather = 1.5;          // another monster must be this much better to turn to it instead
        private const int WaystoneSaves = 40;       // tiles a waystone must save to be worth offering

        private RealmFinder Finder => World.GameServer.RealmFinder;

        private Dictionary<ushort, List<Entity>> _standing;

        // every second (the realm's tick): the enemies are gone through once for all the trackers
        private void TrackTick()
        {
            _standing = null;
            foreach (var player in World.Players.Values)
            {
                if (player.WantsTrack)
                    SendLand(player);
                if (player.Track.Kind != TrackKind.None)
                    SendTrack(player);
            }
            _standing = null;
        }

        private Dictionary<ushort, List<Entity>> Standing()
        {
            if (_standing != null)
                return _standing;
            var standing = new Dictionary<ushort, List<Entity>>();
            // one an admin placed opens nothing (DropPortalOnDeath)
            foreach (var enemy in World.Enemies.Values)
                if (!enemy.Dead && !enemy.Spawned && Finder.Tracked.Contains(enemy.ObjectType))
                {
                    if (!standing.TryGetValue(enemy.ObjectType, out var list))
                        standing[enemy.ObjectType] = list = new List<Entity>();
                    list.Add(enemy);
                }
            return _standing = standing;
        }

        private IEnumerable<Entity> StandingOf(IEnumerable<ushort> types)
        {
            foreach (var type in types)
                if (Standing().TryGetValue(type, out var list))
                    foreach (var e in list)
                        yield return e;
        }

        private bool Hidden(Entity e) => _camps.Any(c => !c.Found && c.Boss == e);

        // how many of the lands' events come before this one; null when it isn't on its way
        private int? ComesAfter(string evt)
        {
            var n = 0;
            foreach (var next in _upcoming)
                if (next == evt)
                    return n;
                else
                    n++;
            return null;
        }

        private Realm2Area AreaOfLand(int land) => land < 0 || land >= RealmFinder.Lands.Length ? null
            : Layout.Areas.FirstOrDefault(a => a.Kind == RealmFinder.Lands[land].Key);

        private int LandAt(double x, double y) => Layout.AreaAt((int)x, (int)y) is Realm2Area area ? RealmFinder.LandOf(area.Kind) : -1;

        /// <summary>Sends the player where what they track is, when that has changed.</summary>
        public void SendTrack(Player player)
        {
            var state = WhereIs(player);
            var key = $"{state.Status}.{state.Kind}.{state.Id}.{state.Source}.{state.ObjectId}.{(int)state.X}.{(int)state.Y}.{state.Land}.{state.Wait}.{state.Waystone}";
            if (!player.WantsTrack || key == player.TrackSent)
                return;
            player.TrackSent = key;
            player.Client.SendPacket(state);
        }

        /// <summary>Where what the player tracks is in this realm.</summary>
        public TrackState WhereIs(Player player)
        {
            var (kind, id) = player.Track;
            var state = new TrackState { Kind = (byte)kind, Id = id };
            if (Layout == null)
            {
                state.Status = TrackState.Away;
                return state;
            }
            if (kind == TrackKind.Land)
            {
                ToLand(state, id, TrackState.TheLand);
                return WithWaystone(state, player);
            }

            if (kind == TrackKind.Dungeon && OpenPortal(player, id) is Entity portal)
            {
                state.Status = TrackState.Open;
                state.ObjectId = portal.Id;
                state.Source = portal.ObjectType;
                (state.X, state.Y) = (portal.X, portal.Y);
                state.Land = LandAt(portal.X, portal.Y);
                return state;
            }

            var sources = kind == TrackKind.Dungeon
                ? Finder.Dungeons.TryGetValue(id, out var dungeon) ? dungeon.From : new List<RealmFinder.Source>()
                : Finder.ByType.TryGetValue(id, out var one) ? new List<RealmFinder.Source> { one } : new List<RealmFinder.Source>();
            double ChanceOf(RealmFinder.Source s) => kind == TrackKind.Dungeon ? s.Portals[id] : 1;
            // a new character isn't sent out to the Godlands for what the shore has too
            double Fit(Entity e) => player.Level < 15 && LandAt(e.X, e.Y) != 0 ? 0.05 : 1;

            (RealmFinder.Source Source, Entity At, double Score) best = default, held = default;
            foreach (var source in sources)
                foreach (var e in StandingOf(source.Types))
                {
                    if (Hidden(e))
                        continue;
                    var score = ChanceOf(source) * Fit(e) / (player.DistTo(e) + Reach);
                    if (score > best.Score)
                        best = (source, e, score);
                    if (e.Id == player.TrackTarget)
                        held = (source, e, score);
                }
            if (held.At != null && best.Score < held.Score * Rather)
                best = held;
            // none of it stands, but one that brings it does
            if (best.At == null)
                foreach (var source in sources)
                    foreach (var e in StandingOf(source.Bringers))
                        if (ChanceOf(source) * Fit(e) / (player.DistTo(e) + Reach) is var score && score > best.Score)
                            best = (source, e, score);
            if (best.At != null)
            {
                player.TrackTarget = best.At.Id;
                state.Status = TrackState.Here;
                state.ObjectId = best.At.Id;
                state.Source = best.Source.Type;
                state.Chance = kind == TrackKind.Dungeon ? best.Source.Portals[id] : 0;
                (state.X, state.Y) = (best.At.X, best.At.Y);
                state.Land = LandAt(best.At.X, best.At.Y);
                return WithWaystone(state, player);
            }
            player.TrackTarget = 0;

            void From(RealmFinder.Source source)
            {
                state.Source = source.Type;
                state.Chance = kind == TrackKind.Dungeon ? source.Portals[id] : 0;
            }
            // in a camp nobody has come upon: only its land
            foreach (var source in sources)
                if (StandingOf(source.Types).FirstOrDefault() is Entity hidden)
                {
                    From(source);
                    state.Status = TrackState.Somewhere;
                    state.Land = LandAt(hidden.X, hidden.Y);
                    return state;
                }
            // an event's, on its way
            var coming = sources.Where(s => s.EventId != null).Select(s => (Source: s, Wait: ComesAfter(s.EventId)))
                .Where(s => s.Wait != null).OrderBy(s => s.Wait).FirstOrDefault();
            if (coming.Source != null)
            {
                From(coming.Source);
                ToLand(state, coming.Source.Lands.First(), TrackState.Coming);
                state.Wait = coming.Wait.Value;
                return WithWaystone(state, player);
            }
            state.Status = TrackState.None;
            if (sources.Count > 0)
            {
                From(sources[0]);
                if (sources[0].Lands.Count == 1)
                    ToLand(state, sources[0].Lands.First(), TrackState.None);
            }
            return WithWaystone(state, player);
        }

        // to the land's heart; the three wide lands are somewhere to go only when one of them is what's tracked
        private void ToLand(TrackState state, int land, byte status)
        {
            state.Status = status;
            state.Land = land;
            var area = AreaOfLand(land);
            if (area?.Theme != null)
                (state.X, state.Y) = (area.Center.X + 0.5f, area.Center.Y + 0.5f);
            else if (status == TrackState.TheLand && area != null)
                (state.X, state.Y) = (area.Center.X + 0.5f, area.Center.Y + 0.5f);
        }

        // the dungeon's portal (its Elder one too) standing open near the player
        private Entity OpenPortal(Player player, ushort id)
        {
            var elder = ElderPortals.For(World.GameServer.Resources.GameData, id);
            Entity best = null;
            foreach (var e in World.Portals.Values)
                if ((e.ObjectType == id || e.ObjectType == elder) && player.DistTo(e) < PortalNear && (best == null || player.DistTo(e) < player.DistTo(best)))
                    best = e;
            return best;
        }

        // the waystone that saves the most of the way there, if one saves enough
        private TrackState WithWaystone(TrackState state, Player player)
        {
            if (state.X < 0)
                return state;
            var near = Beacons().OrderBy(b => b.DistTo(state.X, state.Y)).FirstOrDefault();
            if (near != null && near.DistTo(state.X, state.Y) + WaystoneSaves < player.DistTo(state.X, state.Y))
                state.Waystone = near.Id;
            return state;
        }

        private void SendLand(Player player)
        {
            // over water they're still in the land they came from
            var land = LandAt(player.X, player.Y);
            if (land < 0 || land == player.LandSent)
                return;
            player.LandSent = land;
            player.Client.SendPacket(new LandHere { Land = (byte)land });
        }

        /// <summary>All there is to track, with where each stands in this realm now (the Track window asks).</summary>
        public TrackList ListToTrack(Player player)
        {
            _standing = null;
            var list = new TrackList { InRealm = Layout != null, Finder = Finder };
            if (Layout == null)
                return list;
            foreach (var (key, _, evt) in RealmFinder.Lands)
            {
                var area = Layout.Areas.FirstOrDefault(a => a.Kind == key);
                var wait = evt != null ? ComesAfter(evt) : null;
                list.Lands.Add(new TrackList.LandNow
                {
                    X = area?.Center.X ?? -1,
                    Y = area?.Center.Y ?? -1,
                    Event = evt == null ? TrackList.NoEvent : EventRunning(evt) ? TrackList.EventHere : wait != null ? TrackList.EventComing : TrackList.EventGone,
                    Wait = wait ?? 0,
                });
            }
            foreach (var source in Finder.Sources)
            {
                var all = StandingOf(source.Types).ToList();
                var seen = all.Where(e => !Hidden(e)).ToList();
                var now = new TrackList.SourceNow { Count = seen.Count };
                if (seen.Count > 0)
                {
                    now.State = TrackState.Here;
                    now.Distance = (int)seen.Min(e => player.DistTo(e));
                }
                else if (all.Count > 0)
                    now.State = TrackState.Somewhere;
                else if (source.EventId != null && ComesAfter(source.EventId) is int wait)
                    (now.State, now.Count) = (TrackState.Coming, wait);
                else
                    now.State = TrackState.None;
                list.Sources.Add(now);
            }
            _standing = null;
            return list;
        }
    }
}
