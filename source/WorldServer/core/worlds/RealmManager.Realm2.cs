using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.setpieces;
using WorldServer.core.structures;
using WorldServer.core.worlds.realm2;
using WorldServer.utils;

namespace WorldServer.core.worlds
{
    // Realm 2 (Realm2World): its map comes with a layout, and the realm runs by it. It opens with
    // the shore and lowlands, the midlands and the Godlands, whose monsters live by terrain as in
    // the realm. Events come as the realm's do (EnsureQuest: one at a time for a few players, more
    // for a crowd): first the two Lucky gods in their midland clearings, then the lands' events in a
    // random order, each bringing its own land, drawn into the Godlands (or out in the sea with a
    // bridge or pool) further from the shore than the last, in any direction. Each land keeps its
    // monsters, in small groups as the gods are, and two of each of its quests. Realm 2 needs the Lucky
    // gods and eleven of its fourteen lands to close (EventsNeeded), more for a crowd; once every land
    // has come, more come to new lands.
    public sealed partial class RealmManager
    {
        public Realm2Layout Layout;

        private const double PopulationLow = 0.75;      // a land below this share of its monsters is topped up
        private const int SpawnClear = 12;              // tiles from any player a monster may appear
        private const int TilesPerMob = 125;            // as the realm's Godlands
        private const double LandRadius = 50;
        private const int Realm2StaleMs = 90000;        // an event nobody has touched lets the next come after this
        private const int Realm2DroughtMs = 12000;      // with no event running this long, one comes wherever it can
        private const int Realm2GapMs = 6000;           // after an event comes or falls, before the next (EventGapMs)
        private const double Apart = 90;                // a land's heart at least this far from every other land's
        private const double MaxBack = 15;              // how much nearer the shore than the last a land may come

        private Dictionary<ushort, (Realm2Theme Theme, bool Quest)> _areaMobs;
        private readonly Queue<string> _upcoming = new Queue<string>();
        private double _lastAlong;
        private int _lands;                             // event lands drawn so far

        private void InitLayout()
        {
            var data = World.GameServer.Resources.GameData;
            _areaMobs = new Dictionary<ushort, (Realm2Theme, bool)>();
            foreach (var theme in Realm2Themes.Events)
            {
                foreach (var id in theme.Mobs.Select(m => m.Id))
                    if (data.IdToObjectType.TryGetValue(id, out var type))
                        _areaMobs[type] = (theme, false);
                    else
                        Log.Warn("Realm 2: no monster '{0}' ({1})", id, theme.Key);
                foreach (var id in theme.Quests)
                    if (data.IdToObjectType.TryGetValue(id, out var type))
                        _areaMobs[type] = (theme, true);
                    else
                        Log.Warn("Realm 2: no quest '{0}' ({1})", id, theme.Key);
            }

            // the Lucky gods first, in either order, then the event lands in a random one
            var mid = Layout.Areas.First(a => a.Kind == Realm2Themes.Midlands);
            foreach (var (evt, _) in mid.Events.OrderBy(_ => Random.Shared.Next()))
                _upcoming.Enqueue(evt);
            QueueLands();
            _lastAlong = Layout.GodlandsFrom;
            PlaceCrystal();
        }

        private void QueueLands()
        {
            foreach (var theme in Realm2Themes.Events.OrderBy(_ => Random.Shared.Next()))
                _upcoming.Enqueue(theme.Event);
        }

        private void LayoutWelcome(Player player)
        {
            player.SendInfo("Welcome to Realm 2!");
            player.SendInfo($"Its events bring lands of their own as they come: defeat {EventsNeeded} and Oryx must face you. Quests, camps and gods count a little too.");
            player.SendInfo("Head out from the shore, through the midlands to the Godlands.");
            player.SendEnemy("Oryx the Mad God", "You wander into MY menagerie? Every beast here answers to me!");

            // arriving beside a waystone, out in the lands: a moment to get their bearings, as
            // teleporting to one gives (Player.Teleport)
            if (Beacons().Any(b => b.DistTo(player) < BeaconRadius))
                player.ApplyConditionEffect(ConditionEffectIndex.Invulnerable, ArrivalInvulnerableMs);
        }

        /// <summary>
        /// For /realm2 next: bring the next event now, whatever is running; with `land` (a word of a
        /// land's key or name: thief, star, blight, cube...), that land's event.
        /// </summary>
        public string ForceLayoutEvent(string land = null, bool empowered = false)
        {
            if (Layout == null || DisableSpawning)
                return "No events come here now.";
            if (_upcoming.Count == 0)
                QueueLands();
            if (!string.IsNullOrEmpty(land))
            {
                var w = land.ToLowerInvariant();
                var theme = Realm2Themes.Events.FirstOrDefault(t => t.Key.StartsWith(w) || t.Name.Contains(w));
                if (theme == null)
                    return $"No land '{land}': " + string.Join(", ", Realm2Themes.Events.Select(t => t.Key));
                var rest = _upcoming.Where(e => e != theme.Event).ToList();
                _upcoming.Clear();
                _upcoming.Enqueue(theme.Event);
                foreach (var e in rest)
                    _upcoming.Enqueue(e);
            }
            var next = _upcoming.Peek();
            if (empowered && !EmpoweredLines.ContainsKey(next))
                return $"{EventTitle(next)} doesn't come Empowered.";
            if (empowered)
                ComeEmpowered(next);
            if (!SpawnNextLayoutEvent(true))
                return $"Nowhere fits {EventTitle(next)}.";
            _lastEventChange = _now;
            return $"{EventTitle(next)} is coming{(empowered ? ", Empowered" : "")}.";
        }

        // ---- events

        // EnsureQuest's turn for an event: false if none could come now (no spot fits)
        private bool SpawnNextLayoutEvent(bool force = false)
        {
            if (_upcoming.Count == 0)
                QueueLands();
            var evt = _upcoming.Peek();
            var mid = Layout.Areas.First(a => a.Kind == Realm2Themes.Midlands);
            foreach (var (name, at) in mid.Events)
                if (name == evt)
                {
                    _upcoming.Dequeue();
                    SpawnLayoutEvent(name, at, mid, true);
                    return true;
                }

            var theme = Realm2Themes.Events.First(t => t.Event == evt);
            var site = PickSite(force) ?? (force ? PickSite(true, true) : null);
            if (site == null)
                return false;
            _upcoming.Dequeue();
            var area = DrawLand(theme, site.Value.At, site.Value.LinkTo, site.Value.Pool);
            SpawnLayoutEvent(evt, area.Center, area, true);
            return true;
        }

        // Where the next land goes: the eleven it needs spread evenly along the Godlands from the midlands to
        // its far end (the nth at about n/11 of the way), never nearer the shore than the last, any
        // way across; best on the Godlands' coast, sticking out into the sea, so its middle stays
        // free (or, a quarter of the time, out in the sea beside it, joined by a bridge or pool);
        // out of sight of everyone but not far from someone, and clear of the events still running.
        // `force` (a drought): players only need to be off the land's heart, not out of it, and
        // needn't be near; `anywhere`: nor does the way out, and lands need only be 60 apart.
        private (IntPoint At, IntPoint? LinkTo, bool Pool)? PickSite(bool force = false, bool anywhere = false)
        {
            var players = World.Players.Values.ToArray();
            var running = _parts.Where(p => p.Counted && !p.Enemy.Dead && p.Enemy.World == World)
                .Select(p => new IntPoint((int)p.Enemy.X, (int)p.Enemy.Y)).ToList();
            var edge = (int)(LandRadius * 1.25) + 6;
            var island = Random.Shared.NextDouble() < 0.25;
            var count = Realm2Themes.LandsToClose;
            var span = Layout.GodlandsTo - Layout.GodlandsFrom;
            var target = Layout.GodlandsFrom + span * ((_lands % count) + 0.6) / count;

            for (var pass = 0; pass < 5; pass++)
            {
                var lo = Math.Max(_lastAlong - (pass < 4 ? MaxBack : 80), target - 40 - pass * 15);
                var hi = target + 45 + pass * 25;
                for (var tries = 0; tries < 500; tries++)
                {
                    var x = Random.Shared.Next(edge, Layout.Width - edge);
                    var y = Random.Shared.Next(edge, Layout.Height - edge);
                    var along = Layout.Along(x, y);
                    if (!anywhere && (along < lo || along > hi))
                        continue;
                    var p = new IntPoint(x, y);
                    // well apart from every land before it: they may touch, not pile up
                    var apart = anywhere || pass >= 4 ? 60 : pass < 3 ? Apart : 75;
                    if (Layout.Areas.Any(a => a.Theme != null && Realm2Canvas.Dist(a.Center, x, y) < apart))
                        continue;
                    if (!anywhere && running.Any(r => Realm2Canvas.Dist(r, x, y) < 85))
                        continue;
                    // no one inside the land when it comes; someone within reach of it, if anyone's here
                    if (players.Any(pl => pl.DistTo(x, y) < (force ? 20 : LandRadius + 8)))
                        continue;
                    if (!force && pass < 2 && players.Length > 0 && !players.Any(pl => pl.DistTo(x, y) < 150))
                        continue;
                    // nothing of the starter lands or midlands under it, nor the Godlands kept as they are
                    if (Covers(p, LandRadius * 1.2, a => a.Kind is Realm2Themes.Starter or Realm2Themes.Midlands))
                        continue;
                    if (Layout.Untouched.Any(u => Realm2Canvas.Dist(u.At, x, y) < LandRadius * 1.25 + u.R))
                        continue;
                    if (OverBusyCamp(x, y, LandRadius * 1.25))
                        continue;

                    if (island && pass < 2)
                    {
                        if (Layout.AreaOf[x, y] >= 0)
                            continue;
                        var to = NearestLand(p, LandRadius * 0.9, LandRadius + 28);
                        if (to == null)
                            continue;
                        return (p, to, Random.Shared.NextDouble() < 0.4);
                    }
                    if (Layout.AreaOf[x, y] < 0)
                        continue;
                    if (pass < 2 && !Covers(p, LandRadius * 0.9, a => false, true))
                        continue;
                    return (p, null, false);
                }
            }
            return null;
        }

        // whether any of a ring of points round c lies in an area `what` takes (or, with voidToo, in the water)
        private bool Covers(IntPoint c, double r, Func<Realm2Area, bool> what, bool voidToo = false)
        {
            for (var a = 0.0; a < Math.PI * 2; a += Math.PI / 8)
                for (var d = r / 3; d <= r; d += r / 3)
                {
                    var area = Layout.AreaAt((int)(c.X + Math.Cos(a) * d), (int)(c.Y + Math.Sin(a) * d));
                    if (area == null ? voidToo : what(area))
                        return true;
                }
            return false;
        }

        private IntPoint? NearestLand(IntPoint c, double from, double to)
        {
            for (var d = from; d <= to; d += 2)
                for (var a = 0.0; a < Math.PI * 2; a += Math.PI / 24)
                {
                    var x = (int)(c.X + Math.Cos(a) * d);
                    var y = (int)(c.Y + Math.Sin(a) * d);
                    if (Layout.AreaAt(x, y) is Realm2Area area && (area.Kind == Realm2Themes.Godlands || area.Theme != null))
                        return new IntPoint(x, y);
                }
            return null;
        }

        // Draws the land into the world, clearing the monsters that stood there, and peoples it.
        // Its size and painter's seed are given when a snapshot draws it again (Restore), and
        // whether its Lost Sentry still stands.
        private Realm2Area DrawLand(Realm2Theme theme, IntPoint at, IntPoint? linkTo, bool pool, double? size = null, int? seed = null, bool sentry = true)
        {
            var radius = size ?? LandRadius + Random.Shared.Next(-3, 7);
            var painterSeed = seed ?? Random.Shared.Next();
            var painter = new Realm2EventPainter(World.GameServer.Resources.GameData, painterSeed, theme, at, radius);
            painter.Paint((x, y) => Layout.AreaAt(x, y) != null, linkTo, pool);

            var area = new Realm2Area
            {
                Index = Layout.Areas.Count, Theme = theme, Kind = theme.Key, Center = at, Radius = radius,
                Link = linkTo == null ? null : pool ? "pool" : "bridge", LinkTo = linkTo, PainterSeed = painterSeed,
                Lairs = painter.Lairs,
            };
            area.Events.Add((theme.Event, at));
            Layout.Areas.Add(area);
            var mine = new HashSet<IntPoint>();
            foreach (var p in painter.Tiles)
            {
                if (p.X < 0 || p.Y < 0 || p.X >= Layout.Width || p.Y >= Layout.Height || !mine.Add(p))
                    continue;
                if (Layout.AreaAt(p.X, p.Y) is Realm2Area was)
                    was.Tiles--;
                Layout.AreaOf[p.X, p.Y] = area.Index;
            }
            area.Tiles = mine.Count;

            ClearCampsUnder(mine);
            foreach (var enemy in World.Enemies.Values.ToArray())
                if (!_partTypes.ContainsKey(enemy.ObjectType) && mine.Contains(new IntPoint((int)enemy.X, (int)enemy.Y)))
                    World.LeaveWorld(enemy);

            // the Godlands it covers have no gods any more: fewer for the rest, at the same density
            var covered = mine.Count(p => World.Map[p.X, p.Y].Terrain == Shared.resources.TerrainType.Mountains);
            var gods = (int)Shared.resources.TerrainType.Mountains - 1;
            EnemyMaxCounts[gods] = Math.Max(0, EnemyMaxCounts[gods] - covered / RegionMobs[Shared.resources.TerrainType.Mountains].Item1);

            var c = painter.Canvas;
            SetPieces.RenderFromData(World, new IntPoint(c.X0 + c.W / 2, c.Y0 + c.H / 2), c.Export(), true);
            _lastAlong = Math.Max(_lastAlong, Layout.Along(at.X, at.Y));
            _lands++;
            Populate(area);
            if (painter.Shrine is IntPoint shrine && sentry)
                WakeSentry(shrine, area);
            _snapshotDirty = true;
            return area;
        }

        private void SpawnLayoutEvent(string name, IntPoint at, Realm2Area area, bool announce)
        {
            if (DisableSpawning)
                return;
            _spawned++;
            _snapshotDirty = true;
            _placing = _eventPieces[name] = new List<Entity>();
            switch (name)
            {
                case "Pentaract":
                    // its five towers on the points of the pentagram the arena is scored with
                    Place("Pentaract", at.X + 0.5f, at.Y + 0.5f);
                    for (var i = 0; i < 5; i++)
                    {
                        var a = Math.PI * 2 * i / 5 - Math.PI / 2;
                        Place("Pentaract Tower", at.X + 0.5f + (float)(Math.Cos(a) * 13), at.Y + 0.5f + (float)(Math.Sin(a) * 13));
                    }
                    // and a few more eyes than the realm's: two watching beside each tower from the start
                    for (var i = 0; i < 10; i++)
                    {
                        var a = Math.PI * 2 * i / 10 - Math.PI / 2 + Math.PI / 10;
                        Place("Pentaract Eye", at.X + 0.5f + (float)(Math.Cos(a) * 11), at.Y + 0.5f + (float)(Math.Sin(a) * 11));
                    }
                    break;
                case "Garnet Statue":
                    // the two statues either side of the garden's altar, which wakes them
                    Place("Garnet Statue", at.X - 5.5f, at.Y + 0.5f);
                    Place("Jade Statue", at.X + 6.5f, at.Y + 0.5f);
                    Place("Encounter Altar", at.X + 0.5f, at.Y + 0.5f);
                    break;
                case "Skull Shrine":
                    // its flaming skulls, as the realm's shrine has by the time anyone finds it (its
                    // Reproduce only works with nobody near, and Realm 2's lands come close to players)
                    Place("Skull Shrine", at.X + 0.5f, at.Y + 0.5f);
                    for (var i = 0; i < 16; i++)
                    {
                        var a = Math.PI * 2 * i / 16 + Random.Shared.NextDouble() * 0.3;
                        var d = 5 + Random.Shared.NextDouble() * 5;
                        Place(i % 2 == 0 ? "Red Flaming Skull" : "Blue Flaming Skull", at.X + 0.5f + (float)(Math.Cos(a) * d), at.Y + 0.5f + (float)(Math.Sin(a) * d));
                    }
                    break;
                case "shtrs Defense System":
                    // the Avatar comes with its own arena
                    var sp = new ShtrsDefenseSystem();
                    sp.RenderSetPiece(World, new IntPoint(at.X - sp.Size / 2, at.Y - sp.Size / 2));
                    break;
                default:
                    Place(name, at.X + 0.5f, at.Y + 0.5f);
                    break;
            }
            _placing = null;
            if (announce)
            {
                RealmBroadcast(area.Theme != null
                    ? $"{EventTitle(name)} has risen, and {area.Name} with it!"
                    : $"{EventTitle(name)} has been spawned in {area.Name}!");
                OryxOn(name, l => l.Comes);
            }
        }

        private Entity Place(string id, float x, float y)
        {
            var entity = Entity.Resolve(World.GameServer, id);
            if (entity == null)
            {
                Log.Warn("Realm 2: no entity '{0}'", id);
                return null;
            }
            entity.Move(x, y);
            World.EnterWorld(entity);
            _placing?.Add(entity);
            return entity;
        }

        private static string EventTitle(string name)
        {
            foreach (var dat in CriticalEnemies)
                if (dat.Id == name)
                    return dat.Title;
            return name;
        }

        // ---- monsters

        // Every minute: each event land's monsters topped up to its share of its size, and any of its
        // quests that's down brought back, out of sight.
        private void LayoutPopulation()
        {
            if (DisableSpawning || _areaMobs == null)
                return;
            foreach (var area in Layout.Areas)
                if (area.Theme != null)
                    Populate(area);
            MaybeRares();
        }

        private void Populate(Realm2Area area)
        {
            var count = 0;
            foreach (var enemy in World.Enemies.Values)
                if (_areaMobs.TryGetValue(enemy.ObjectType, out var kind) && !kind.Quest && Layout.AreaAt((int)enemy.X, (int)enemy.Y) == area)
                    count++;

            // in groups of two to four, as the gods come
            var target = area.Tiles / TilesPerMob;
            if (count < target * PopulationLow)
                while (count < target)
                {
                    var placed = SpawnGroup(area, PickMob(area.Theme), 2 + Random.Shared.Next(3)).Count;
                    if (placed == 0)
                        break;
                    count += placed;
                }
            // each quest is followed by itself, not looked for on its land: one lured over the border,
            // or standing where a later land was drawn, still lives, and a second must not come
            var data = World.GameServer.Resources.GameData;
            bool Lives(string quest) => area.Quests.TryGetValue(quest, out var e) && !e.Dead && e.World == World;
            var questsAt = area.Theme.Quests.Where(Lives).Select(q => new IntPoint((int)area.Quests[q].X, (int)area.Quests[q].Y)).ToList();
            foreach (var quest in area.Theme.Quests)
                if (data.IdToObjectType.ContainsKey(quest) && !Lives(quest) && SpawnQuest(area, quest, questsAt) is Entity placed)
                {
                    area.Quests[quest] = placed;
                    questsAt.Add(new IntPoint((int)placed.X, (int)placed.Y));
                }
            if (area.Theme.Afloat is (string afloat, int wanted))
                KeepAfloat(area, afloat, wanted);
        }

        // a land's monsters of the water (the Wreck Coast's ghost sloops), on its pools, out of sight
        private void KeepAfloat(Realm2Area area, string id, int wanted)
        {
            var data = World.GameServer.Resources.GameData;
            if (area.Theme.Pools == null || !data.IdToObjectType.TryGetValue(id, out var type)
                || !data.IdToTileType.TryGetValue(area.Theme.Pools, out var water))
                return;
            var have = World.Enemies.Values.Count(e => e.ObjectType == type && Layout.AreaAt((int)e.X, (int)e.Y) == area);
            for (var tries = 0; have < wanted && tries < 400; tries++)
            {
                var angle = Random.Shared.NextDouble() * Math.PI * 2;
                var dist = Random.Shared.NextDouble() * area.Radius;
                var x = (int)(area.Center.X + Math.Cos(angle) * dist);
                var y = (int)(area.Center.Y + Math.Sin(angle) * dist);
                if (x < 0 || y < 0 || x >= Layout.Width || y >= Layout.Height || World.Map[x, y].TileId != water
                    || Layout.AreaAt(x, y) != area || !World.IsPassable(x, y) || World.AnyPlayerNearby(x, y, SpawnClear))
                    continue;
                if (Place(id, x + 0.5f, y + 0.5f) != null)
                    have++;
            }
        }

        private static string PickMob(Realm2Theme theme)
        {
            var roll = Random.Shared.NextDouble() * theme.Mobs.Sum(m => m.Weight);
            foreach (var (id, weight) in theme.Mobs)
            {
                roll -= weight;
                if (roll <= 0)
                    return id;
            }
            return theme.Mobs[^1].Id;
        }

        // A land's quests, each in its lair; with no room for one there (players in it, a later land over
        // it, or the land had none to spare), apart from each other in its middle ring, the second roughly across the land
        // from the first, never within 22 tiles of another of its quests. Null if it found no place.
        private Entity SpawnQuest(Realm2Area area, string id, List<IntPoint> others)
        {
            if (Layout.LairOf(area, id) is IntPoint p && !World.AnyPlayerNearby(p.X, p.Y, SpawnClear)
                && others.All(o => Realm2Canvas.Dist(o, p.X, p.Y) >= 8))
                return Place(id, p.X + 0.5f, p.Y + 0.5f);
            for (var tries = 0; tries < 80; tries++)
            {
                var angle = others.Count == 0
                    ? Random.Shared.NextDouble() * Math.PI * 2
                    : Math.Atan2(others[0].Y - area.Center.Y, others[0].X - area.Center.X) + Math.PI + (Random.Shared.NextDouble() - 0.5) * 1.8;
                var dist = area.Radius * (0.45 + Random.Shared.NextDouble() * 0.35);
                var x = (int)(area.Center.X + Math.Cos(angle) * dist);
                var y = (int)(area.Center.Y + Math.Sin(angle) * dist);
                if (Layout.AreaAt(x, y) != area || !World.IsPassable(x, y) || World.AnyPlayerNearby(x, y, SpawnClear)
                    || others.Any(o => Realm2Canvas.Dist(o, x, y) < 22))
                    continue;
                return Place(id, x + 0.5f, y + 0.5f);
            }
            return SpawnGroup(area, id, 1).FirstOrDefault();
        }

        private List<Entity> SpawnGroup(Realm2Area area, string id, int size)
        {
            var placed = new List<Entity>();
            for (var tries = 0; tries < 60; tries++)
            {
                var angle = Random.Shared.NextDouble() * Math.PI * 2;
                var dist = Realm2EventPainter.ArenaRadius + 6 + Random.Shared.NextDouble() * area.Radius;
                var x = (int)(area.Center.X + Math.Cos(angle) * dist);
                var y = (int)(area.Center.Y + Math.Sin(angle) * dist);
                if (Layout.AreaAt(x, y) != area || !World.IsPassable(x, y) || World.AnyPlayerNearby(x, y, SpawnClear)
                    || NearBeacon(x, y, BeaconRadius + 8) || area.Lairs.Any(l => Realm2Canvas.Dist(l, x, y) < Realm2EventPainter.LairRadius + 2))
                    continue;
                for (var i = 0; i < size; i++)
                {
                    var px = x + Random.Shared.Next(-3, 4);
                    var py = y + Random.Shared.Next(-3, 4);
                    if (Layout.AreaAt(px, py) == area && World.IsPassable(px, py) && Place(id, px + 0.5f, py + 0.5f) is Entity one)
                        placed.Add(one);
                }
                return placed;
            }
            return placed;
        }

        // ---- as events fall

        private bool _voiced;

        // one event short of the end, someone who isn't Oryx speaks up
        private void MaybeVoice(int needed)
        {
            if (_voiced || needed - EventsDone != 1)
                return;
            _voiced = true;
            foreach (var player in World.Players.Values)
                player.SendEnemy("Mysterious Voice", "This is interesting...");
            World.StartNewTimer(3500, (w, t) => BroadcastMsg("Wait, who said that?! This is MY realm!"));
        }

        private void LayoutEventDefeated(Entity at, int needed)
        {
            MaybeVoice(needed);

            _sinceBeacon++;
            if (at != null && _sinceBeacon >= 2)
                TryBeacon(new IntPoint((int)at.X, (int)at.Y));
        }

        // ---- beacons: every couple of events, a waystone in the heart of a land just cleared, far
        // from the shore and every other one. New arrivals come to the newest, so they don't walk the
        // whole way again, and anyone can teleport to any of them (the events panel). Three more stand
        // sealed in the Godlands, each held by a guardian (RealmManager.Camps.cs). Resting beside an
        // open one heals slowly.

        private readonly List<Entity> _beacons = new List<Entity>();
        private int _sinceBeacon;
        private const double BeaconApart = 110;
        private const int BeaconRadius = 5;
        private const int BeaconHeal = 40, BeaconMana = 20;     // every 2 s
        private const int ArrivalInvulnerableMs = 3000;   // arriving beside a waystone (LayoutWelcome)

        private IEnumerable<Entity> Beacons() => _beacons.Where(b => b.World == World);

        public bool IsBeacon(Entity entity) => _beacons.Contains(entity);

        // with the events list, every 2 s
        private void BeaconsHeal()
        {
            foreach (var beacon in Beacons())
                foreach (var player in World.Players.Values)
                {
                    if (player.Dead || player.DistTo(beacon) > BeaconRadius + 1)
                        continue;
                    if (!player.HasConditionEffect(ConditionEffectIndex.Sick))
                        Player.ActivateHealHp(player, BeaconHeal);
                    if (!player.HasConditionEffect(ConditionEffectIndex.Quiet))
                        Player.ActivateHealMp(player, BeaconMana);
                }
        }

        private void TryBeacon(IntPoint fell)
        {
            var area = Layout.AreaAt(fell.X, fell.Y);
            var at = area?.Theme != null ? area.Center : fell;
            if (Realm2Canvas.Dist(Layout.Start, at.X, at.Y) < BeaconApart
                || Beacons().Any(b => Realm2Canvas.Dist(at, b.X, b.Y) < BeaconApart))
                return;
            if (PlaceBeacon(at, area, true))
                _sinceBeacon = 0;
        }

        // also where a snapshot had one (Restore), without the news
        private bool PlaceBeacon(IntPoint at, Realm2Area area, bool announce, string name = null)
        {
            var data = World.GameServer.Resources.GameData;
            var half = BeaconRadius + 2;
            var c = new Realm2Canvas(data, Random.Shared.Next(), at.X - half, at.Y - half, half * 2 + 1, half * 2 + 1, null);
            c.Disc(at, BeaconRadius, "R2 Waystone Floor", (x, y) => Layout.AreaAt(x, y) != null);
            // its glowing circle, with a pylon at each corner
            c.Place(at.X, at.Y, "R2 Waystone Circle");
            foreach (var (x, y) in new[] { (-5, -5), (5, -5), (-5, 5), (5, 5) })
                if (Layout.AreaAt(at.X + x, at.Y + y) != null)
                    c.Place(at.X + x, at.Y + y, "R2 Waystone Pylon");
            SetPieces.RenderFromData(World, new IntPoint(c.X0 + c.W / 2, c.Y0 + c.H / 2), c.Export(), true);

            foreach (var enemy in World.Enemies.Values.ToArray())
                if (!_partTypes.ContainsKey(enemy.ObjectType) && enemy.DistTo(at.X + 0.5f, at.Y + 0.5f) < BeaconRadius + 6)
                    World.LeaveWorld(enemy);

            var beacon = Place("R2 Waystone Beacon", at.X + 0.5f, at.Y + 0.5f);
            if (beacon == null)
                return false;
            beacon.Name = name != null ? char.ToUpperInvariant(name[0]) + name[1..] : $"Waystone of {(area?.Name ?? "the Godlands")}";
            _beacons.Add(beacon);
            _snapshotDirty = true;
            if (announce)
                RealmBroadcast($"A waystone now shines in {area?.Name ?? "the Godlands"}! You can teleport to it from the events list.");
            return true;
        }

        private bool NearBeacon(int x, int y, double r) => Beacons().Any(b => b.DistTo(x + 0.5f, y + 0.5f) < r);

        // ---- the deep water: what wanders or is spawned out over the sea or a lake (flying minions,
        // a summon thrown off the coast) is gone, so no monster floats out there where nobody can follow

        private void SweepWater()
        {
            if (_partTypes.Count == 0)
                LoadPartTypes();
            var tiles = World.GameServer.Resources.GameData.Tiles;
            foreach (var enemy in World.Enemies.Values.ToArray())
            {
                if (enemy.Dead || _partTypes.ContainsKey(enemy.ObjectType) || enemy.ObjectDesc.Quest)
                    continue;
                int x = (int)enemy.X, y = (int)enemy.Y;
                if (x < 0 || y < 0 || x >= World.Map.Width || y >= World.Map.Height || Layout.AreaAt(x, y) != null)
                    continue;
                if (tiles.TryGetValue(World.Map[x, y].TileId, out var desc) && desc.NoWalk)
                    World.LeaveWorld(enemy);
            }
        }

        // ---- the realm's set-piece monsters, here without their set pieces: the Mysterious Crystal
        // (the Deadwater Docks) in a stretch of the Godlands no land is drawn over, and now and then
        // a Kage Kami (the Manor of the Immortals), a Red Demon or a Phoenix Lord (their pets)

        // where each comes, how many may stand at once, and the chance each minute of another while fewer do
        private static readonly (string Id, TerrainType[] On, int Max, double Chance)[] Rares =
        {
            ("Kage Kami", new[] { TerrainType.Mountains }, 2, 0.25),
            ("Red Demon", new[] { TerrainType.Mountains }, 2, 0.25),
            ("Phoenix Lord", new[] { TerrainType.MidSand, TerrainType.HighSand }, 2, 0.25),
        };

        private void PlaceCrystal()
        {
            if (DisableSpawning || Layout.Untouched.Count == 0)
                return;
            var keep = Layout.Untouched[Random.Shared.Next(Layout.Untouched.Count)];
            for (var tries = 0; tries < 200; tries++)
            {
                var a = Random.Shared.NextDouble() * Math.PI * 2;
                var d = Random.Shared.NextDouble() * keep.R * 0.6;
                var x = (int)(keep.At.X + Math.Cos(a) * d);
                var y = (int)(keep.At.Y + Math.Sin(a) * d);
                if (OnTerrain(x, y, TerrainType.Mountains))
                {
                    Place("Mysterious Crystal", x + 0.5f, y + 0.5f);
                    return;
                }
            }
        }

        private void MaybeRares()
        {
            var data = World.GameServer.Resources.GameData;
            foreach (var (id, on, max, chance) in Rares)
            {
                if (Random.Shared.NextDouble() >= chance || !data.IdToObjectType.TryGetValue(id, out var type)
                    || World.Enemies.Values.Count(e => e.ObjectType == type) >= max)
                    continue;
                // picked from the tiles of its kinds of land (some, such as the midlands' sand, are
                // too scarce on the map to find by chance), checked again as lands cover some of them
                if (!_rareTiles.TryGetValue(id, out var tiles))
                    _rareTiles[id] = tiles = TilesOf(on);
                var placed = false;
                for (var tries = 0; tries < 100 && !placed && tiles.Count > 0; tries++)
                {
                    var p = tiles[Random.Shared.Next(tiles.Count)];
                    if (OnTerrain(p.X, p.Y, on) && !World.AnyPlayerNearby(p.X, p.Y) && !NearBeacon(p.X, p.Y, BeaconRadius + 8))
                        placed = Place(id, p.X + 0.5f, p.Y + 0.5f) != null;
                }
                if (!placed)
                    Log.Warn("Realm 2: nowhere for a {0}", id);
            }
        }

        private readonly Dictionary<string, List<IntPoint>> _rareTiles = new Dictionary<string, List<IntPoint>>();

        private List<IntPoint> TilesOf(TerrainType[] on)
        {
            var tiles = new List<IntPoint>();
            for (var x = 0; x < Layout.Width; x++)
                for (var y = 0; y < Layout.Height; y++)
                    if (on.Contains(World.Map[x, y].Terrain))
                        tiles.Add(new IntPoint(x, y));
            return tiles;
        }

        // land of one of these kinds as it still is (the Godlands a land covers aren't Godlands any
        // more), and somewhere to stand
        private bool OnTerrain(int x, int y, params TerrainType[] on) =>
            x >= 0 && y >= 0 && x < Layout.Width && y < Layout.Height
            && on.Contains(World.Map[x, y].Terrain) && World.IsPassable(x, y, true);

        // ---- the Lost Sentry: a side quest at its shrine in the Lost Lands, which opens the Lost
        // Halls. It doesn't count toward closing the realm; the events list and the map mark it.

        private const int SentryHealth = 45000;     // before the players near it scale it (EventHealthShare)

        private void WakeSentry(IntPoint at, Realm2Area area)
        {
            if (DisableSpawning || Entity.Resolve(World.GameServer, "LH Lost Sentry") is not Enemy sentry)
                return;
            sentry.MaxHealth = sentry.Health = SentryHealth;
            sentry.Move(at.X + 0.5f, at.Y + 0.5f);
            World.EnterWorld(sentry);
            _sideQuests.Add(sentry);
            RealmBroadcast($"The Lost Sentry stands guard over its shrine in {area.Name}. Defeat it to open the Lost Halls! (A side quest: light blue on your map.)");
        }

        private string LayoutStatus()
        {
            string Quests(Realm2Area a) => string.Join(" ", a.Quests.Values.Where(e => !e.Dead && e.World == World)
                .Select(e => $"{e.ObjectDesc.DisplayId ?? e.ObjectDesc.IdName} ({(int)e.X}, {(int)e.Y})"));
            // quests of the lands' kinds that no land keeps (an admin's, say): there should be no others
            var kept = Layout.Areas.SelectMany(a => a.Quests.Values).ToHashSet();
            var strays = World.Enemies.Values.Where(e => !e.Dead && _areaMobs.TryGetValue(e.ObjectType, out var k) && k.Quest && !kept.Contains(e))
                .Select(e => $"{e.ObjectDesc.DisplayId ?? e.ObjectDesc.IdName} ({(int)e.X}, {(int)e.Y}) by {e.ParentEntity?.ObjectDesc.IdName ?? "none"}").ToList();
            var lands = Layout.Areas.Where(a => a.Theme != null).Select(a => $"{a.Kind}{(a.Link != null ? " by " + a.Link : "")} ({a.Center.X}, {a.Center.Y}) quests: {Quests(a)}");
            var rare = World.Enemies.Values.Where(e => e.ObjectDesc.IdName is "Kage Kami" or "Red Demon" or "Phoenix Lord" or "Phoenix Reborn" or "Mysterious Crystal" or "Crystal Prisoner")
                .Select(e => $"{e.ObjectDesc.IdName} ({(int)e.X}, {(int)e.Y})");
            return $"Realm 2: next {string.Join(", ", _upcoming.Take(3).Select(EventTitle))}; lands: {string.Join(", ", lands)}; strays: {string.Join(" ", strays)}; {Layout.Areas.Where(a => a.Theme != null).Sum(a => a.Theme.Quests.Count(q => Layout.LairOf(a, q) == null))} without a lair; camps: {CampsStatus()}; kept: {string.Join(", ", Layout.Untouched.Select(u => $"({u.At.X}, {u.At.Y})"))}; rare: {string.Join(", ", rare)}";
        }
    }
}
