using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.setpieces;
using WorldServer.core.structures;
using WorldServer.core.worlds.realm2;
using WorldServer.utils;

namespace WorldServer.core.worlds
{
    // Realm 2's camps (Realm2Camps.cs): small bosses in places of their own, from the lowlands to the
    // Godlands, so there's something to find between the events' lands. They stand from the start,
    // each coming onto the map and the events list (as a side quest) once someone is near enough to
    // see it. No land rises over a camp being fought; one nobody is at goes when a land covers it.
    // Cleared ones make way for new ones, out of sight, after a while. The snapshot keeps them.
    //
    // The sealed waystones (Realm2Camps.Waystones) are camps as well: three in the Godlands from the
    // start, each opening as a waystone (RealmManager.Realm2.cs) when its guardian falls. One a land
    // covers comes up again elsewhere; one opened stays open.
    public sealed partial class RealmManager
    {
        private sealed class Camp
        {
            public Realm2Camp Kind;
            public IntPoint At;
            public int Seed;
            public Enemy Boss;
            public readonly List<Entity> Others = new List<Entity>();
            public bool Found;

            public bool Standing => Boss != null && !Boss.Dead && Boss.World != null;
        }

        private const double CampFoundAt = 26;          // tiles from a camp's heart that bring it onto the map
        private const int CampsLow = 8;                 // fewer standing than this: new ones come
        private const int CampAgainMs = 4 * 60000;      // at most one this often

        private readonly List<Camp> _camps = new List<Camp>();
        private readonly Queue<Realm2Camp> _campQueue = new Queue<Realm2Camp>();  // still to set out, a couple a tick
        private const int CampsATick = 2;
        private bool _campsPlaced;
        private long _lastCamp, _lastSealed;
        private HashSet<string> _opened;                // the sealed waystones opened, by key; null: none set out yet

        // with the events list, every 2 s
        private void CampTick()
        {
            if (DisableSpawning)
                return;
            _camps.RemoveAll(c => !c.Standing);
            // the sealed waystones first: they want the most room (far from each other and every camp)
            if (_opened == null || _now - _lastSealed >= CampAgainMs)
            {
                _opened ??= new HashSet<string>();
                _lastSealed = _now;
                foreach (var kind in Realm2Camps.Waystones)
                    if (!_opened.Contains(kind.Key) && _camps.All(c => c.Kind != kind) && !_campQueue.Contains(kind))
                        _campQueue.Enqueue(kind);
            }
            if (!_campsPlaced)
            {
                _campsPlaced = true;
                _lastCamp = _now;
                foreach (var kind in Realm2Camps.Fresh(Random.Shared))
                    _campQueue.Enqueue(kind);
            }
            // a few a tick: finding each a site can take a while
            for (var n = 0; n < CampsATick && _campQueue.Count > 0; n++)
                PlaceCamp(_campQueue.Dequeue());
            foreach (var camp in _camps.Where(c => !c.Found))
                foreach (var player in World.Players.Values)
                    if (player.DistTo(camp.At.X, camp.At.Y) < CampFoundAt)
                    {
                        camp.Found = true;
                        _snapshotDirty = true;
                        player.SendInfo(camp.Kind.Seals == null
                            ? $"You've come upon {camp.Kind.Name}! It's on the realm's map now."
                            : $"You've come upon {camp.Kind.Name}, guarding a sealed waystone! Defeat the guardian to open it for everyone.");
                        break;
                    }

            if (_campQueue.Count == 0 && _camps.Count(c => c.Kind.Seals == null) < CampsLow && _now - _lastCamp >= CampAgainMs)
            {
                _lastCamp = _now;
                var standing = _camps.Select(c => c.Kind).ToHashSet();
                var kinds = Realm2Camps.All.Where(k => !standing.Contains(k)).ToList();
                if (kinds.Count > 0)
                    PlaceCamp(kinds[Random.Shared.Next(kinds.Count)]);
            }
        }

        private Camp PlaceCamp(Realm2Camp kind)
        {
            var beacons = Beacons().Select(b => new IntPoint((int)b.X, (int)b.Y)).ToList();
            var taken = _camps.Select(c => c.At).Concat(beacons).ToList();
            var ways = kind.Seals == null ? null : _camps.Where(c => c.Kind.Seals != null).Select(c => c.At).Concat(beacons).ToList();
            var apart = World.Enemies.Values.Where(e => e.ObjectDesc.IdName is "Mysterious Crystal").ToList();
            var at = Realm2Camps.Site(Layout, kind, DryGround, taken, Random.Shared,
                (x, y) => !World.AnyPlayerNearby(x, y, kind.Radius + 20) && apart.All(e => e.DistTo(x, y) > 24)
                    && (kind.Seals == null || ways.All(w => Realm2Canvas.Dist(w, x, y) > Realm2Camps.WaystonesApart)));
            if (at == null)
            {
                Log.Warn("{0}: nowhere for {1}", World.IdName, kind.Name);
                return null;
            }
            return RaiseCamp(kind, at.Value, Random.Shared.Next(), false);
        }

        // somewhere to stand, whatever scenery is on it (a camp's ground replaces it)
        private bool DryGround(int x, int y) =>
            World.GameServer.Resources.GameData.Tiles.TryGetValue(World.Map[x, y].TileId, out var tile) && !tile.NoWalk && tile.MaxDamage == 0 && !tile.Sink;

        // also where a snapshot had one (RestoreLayout)
        private Camp RaiseCamp(Realm2Camp kind, IntPoint at, int seed, bool found)
        {
            var c = Realm2Camps.Draw(World.GameServer.Resources.GameData, kind, at, seed);
            SetPieces.RenderFromData(World, new IntPoint(c.X0 + c.W / 2, c.Y0 + c.H / 2), c.Export(), true);
            foreach (var enemy in World.Enemies.Values.ToArray())
                if (!_partTypes.ContainsKey(enemy.ObjectType) && !enemy.ObjectDesc.Quest && enemy.DistTo(at.X + 0.5f, at.Y + 0.5f) < kind.Radius + 3)
                    World.LeaveWorld(enemy);

            var camp = new Camp { Kind = kind, At = at, Seed = seed, Found = found };
            foreach (var (id, x, y) in kind.Followers)
                if (Place(id, at.X + 0.5f + (float)x, at.Y + 0.5f + (float)y) is Entity other)
                    camp.Others.Add(other);
            // in the middle, or beside what already stands there (the smith's anvil, a sealed waystone)
            var aside = kind.Followers.Any(f => f.X == 0 && Math.Abs(f.Y) < 3) ? 3f : 0f;
            camp.Boss = Place(kind.Boss, at.X + 0.5f, at.Y + 0.5f + aside) as Enemy;
            if (camp.Boss == null)
            {
                foreach (var other in camp.Others)
                    World.LeaveWorld(other);
                return null;
            }
            _camps.Add(camp);
            _snapshotDirty = true;
            return camp;
        }

        private static bool CampBusy(Camp camp) =>
            camp.Standing && camp.Boss.DamageCounter.TotalDamage > 0 || camp.Others.Any(o => o is Enemy e && e.DamageCounter.TotalDamage > 0);

        // PickSite: whether a land here would rise over a camp someone is fighting, or stands at
        private bool OverBusyCamp(int x, int y, double reach) => _camps.Any(c =>
            Realm2Canvas.Dist(c.At, x, y) < reach + c.Kind.Radius
            && (c.Standing && World.Players.Values.Any(p => p.DistTo(c.At.X, c.At.Y) < c.Kind.Radius + 22)
                || CampBusy(c) && World.Players.Values.Any(p => p.DistTo(c.At.X, c.At.Y) < 60)));

        // DrawLand: the camps a new land lies over go, with everyone in them
        private void ClearCampsUnder(HashSet<IntPoint> land)
        {
            foreach (var camp in _camps.ToArray())
            {
                var under = false;
                for (var a = 0; a < 16 && !under; a++)
                    under = land.Contains(new IntPoint((int)(camp.At.X + Math.Cos(a * Math.PI / 8) * camp.Kind.Radius), (int)(camp.At.Y + Math.Sin(a * Math.PI / 8) * camp.Kind.Radius)));
                if (!under && !land.Contains(camp.At))
                    continue;
                _camps.Remove(camp);
                _snapshotDirty = true;
                foreach (var e in camp.Others.Append(camp.Boss).Where(e => e != null && e.World == World))
                    World.LeaveWorld(e);
            }
        }

        // OnEnemyKilled: a camp's boss fell
        private bool CampCleared(Enemy enemy)
        {
            var camp = _camps.FirstOrDefault(c => c.Boss == enemy);
            if (camp == null)
                return false;
            _camps.Remove(camp);
            _snapshotDirty = true;
            if (camp.Kind.Seals != null)
            {
                OpenSealed(camp);
                return true;
            }
            AddBonus(CampWorth, 20000);
            RealmBroadcast($"{CampTitle(camp)} is no more!");
            SendEventLists();
            return true;
        }

        // a guardian fell: the chains come off its waystone, and it's worth more than a camp
        // (`adopted`: it fell on the other server, which counted it, Adopt)
        private void OpenSealed(Camp camp, bool adopted = false)
        {
            _opened ??= new HashSet<string>();
            _opened.Add(camp.Kind.Key);
            foreach (var e in camp.Others.Where(e => e.World == World))
                World.LeaveWorld(e);
            PlaceBeacon(camp.At, Layout.AreaAt(camp.At.X, camp.At.Y), false, camp.Kind.Seals);
            _snapshotDirty = true;
            if (adopted)
            {
                SendEventLists();
                return;
            }
            RealmBroadcast($"{CampTitle(camp)} has fallen, and their waystone is open! Teleport to it from the events list, and rest beside it to heal.");
            AddBonus(GuardianWorth, 25000);
            SendEventLists();
        }

        // the sealed waystones the other server opened (Adopt): open here too, without counting them again
        private void AdoptOpened(IEnumerable<string> opened)
        {
            if (Layout == null || opened == null)
                return;
            foreach (var key in opened)
            {
                if (_opened?.Contains(key) == true)
                    continue;
                var camp = _camps.FirstOrDefault(c => c.Kind.Key == key && c.Kind.Seals != null);
                if (camp == null)
                {
                    (_opened ??= new HashSet<string>()).Add(key);
                    continue;
                }
                _camps.Remove(camp);
                OpenSealed(camp, true);
            }
        }

        // the camps standing, for /realm2 and its status line
        private string CampsStatus() =>
            string.Join(", ", _camps.Select(c => $"{c.Kind.Key} ({c.At.X}, {c.At.Y}){(c.Found ? "" : " not found")}"));

        private static string CampTitle(Camp camp) => camp.Kind.Name.StartsWith("the ") ? "The " + camp.Kind.Name[4..] : camp.Kind.Name;

        /// <summary>
        /// For /realm2 camp: the camps standing; with `what` (a word of one's key or name), where that one
        /// is, a new one raised if none stands.
        /// </summary>
        public (string Says, IntPoint? At, int Radius) FindCamp(string what)
        {
            if (string.IsNullOrEmpty(what))
                return ("Camps: " + CampsStatus(), null, 0);
            var w = what.ToLowerInvariant();
            var kind = Realm2Camps.All.Concat(Realm2Camps.Waystones).FirstOrDefault(k => k.Key.StartsWith(w) || k.Name.ToLowerInvariant().Contains(w));
            if (kind == null)
                return ($"No camp '{what}': " + string.Join(", ", Realm2Camps.All.Concat(Realm2Camps.Waystones).Select(k => k.Key)), null, 0);
            if (kind.Seals != null && Beacons().FirstOrDefault(b => string.Equals(b.Name, kind.Seals, StringComparison.OrdinalIgnoreCase)) is Entity open)
                return ($"{open.Name}, open", new IntPoint((int)open.X, (int)open.Y), kind.Radius);
            if (kind.Seals != null && _opened?.Contains(kind.Key) == true)
                return ($"{kind.Name}'s waystone is open already.", null, 0);
            var camp = _camps.FirstOrDefault(c => c.Kind == kind && c.Standing) ?? PlaceCamp(kind);
            return camp == null ? ($"Nowhere fits {kind.Name}.", null, 0) : (kind.Name, camp.At, kind.Radius);
        }
    }
}
