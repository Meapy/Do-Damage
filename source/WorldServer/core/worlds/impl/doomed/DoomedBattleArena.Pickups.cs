using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.worlds.impl.doomed
{
    // The Arena's pickups (ArenaPickups, docs/plans/arena-season-3.md "Pickups"): put down on the floor
    // during fights, the first ArenaPickups.FirstMs in and then one every 20 to 30 s, at most
    // ArenaPickups.MaxOnFloor at once, never near a player or on the dais, only on good ground; a
    // boss drops one now and then, an elite more rarely; a Showdown opens with a legendary in the
    // middle. Whoever walks onto one first takes it (ties: whoever has fewer powers running), and
    // its power is theirs (Player.ArenaPowers.cs). Left alone, one fades after ArenaPickups.LastsMs.
    public sealed partial class DoomedBattleArena
    {
        private sealed class Pickup
        {
            public StaticObject Obj;
            public ArenaPower Power;
            public long Until;
        }

        private readonly List<Pickup> _pickups = new List<Pickup>();
        private readonly Random _pickupRng = new Random();
        private long _nextPickupAt;
        // the monsters that may drop one as they die: bosses, and elites
        private readonly Dictionary<Enemy, bool> _dropWatch = new Dictionary<Enemy, bool>();

        // the Aegis Altars' domes: where, until when; everyone inside takes AegisPercent less
        public const int AegisPercent = 50;
        public const float AegisRadius = 4;
        private const uint AegisColor = 0xFFFFE8A0;
        private readonly List<(float X, float Y, long Until)> _aegis = new List<(float, float, long)>();

        private long PickupNow => _time.TotalElapsedMs;

        // the fight's pickup twist: Overflow (one every OverflowGapMs) or Drought (none); a combined
        // fight with both overflows
        private bool _overflow, _drought;

        // a fight begins: its first pickup soon; a Showdown's legendary in the middle at once
        private void StartPickups(IEnumerable<ArenaRound> rounds)
        {
            _overflow = rounds.Any(r => r.Twist == ArenaTwist.Overflow);
            _drought = !_overflow && rounds.Any(r => r.Twist == ArenaTwist.Drought);
            _nextPickupAt = PickupNow + (_overflow ? ArenaPickups.OverflowGapMs / 2 : ArenaPickups.FirstMs);
            if (_drought)
            {
                // a dry wave: what's on the floor goes too
                ClearPickups();
                return;
            }
            if (rounds.Any(r => r.Format == ArenaFormat.Showdown))
            {
                var power = ArenaPickups.Pick(Wave, Stage, _pickupRng, PickupRarity.Legendary);
                PutPickup(power, Middle.X, Middle.Y + 4, near: true);
            }
        }

        // a monster that may leave a pickup where it falls
        private void WatchDrop(Enemy e, bool boss)
        {
            if (e != null && (boss || e.IsRare || e.IsEpic || e.IsLegendary))
                _dropWatch[e] = boss;
        }

        private void TickPickups(bool fighting)
        {
            var now = PickupNow;
            // the monsters watched, fallen
            foreach (var (e, boss) in _dropWatch.ToList())
            {
                if (!e.Dead && e.World == this)
                    continue;
                _dropWatch.Remove(e);
                if (fighting && !_drought && _pickupRng.Next(boss ? ArenaPickups.BossOneIn : ArenaPickups.EliteOneIn) == 0)
                    PutPickup(ArenaPickups.Pick(Wave, Stage, _pickupRng), e.X, e.Y, near: true);
            }
            // the next one due
            if (fighting && !_drought && now >= _nextPickupAt)
            {
                _nextPickupAt = now + (_overflow ? ArenaPickups.OverflowGapMs : ArenaPickups.NextGapMs(_pickupRng));
                var most = ArenaPickups.MaxOnFloor(Players.Count) + (_overflow ? ArenaPickups.OverflowMore : 0);
                if (_pickups.Count < most && FreeSpot() is { } spot)
                    PutPickup(ArenaPickups.Pick(Wave, Stage, _pickupRng), spot.X + 0.5f, spot.Y + 0.5f, near: false);
            }
            // taken, or faded
            foreach (var p in _pickups.ToList())
            {
                if (p.Obj.World != this)
                {
                    _pickups.Remove(p);
                    continue;
                }
                var taker = Players.Values
                    .Where(pl => !pl.Dead && pl.Health > 0 && pl.DistTo(p.Obj.X, p.Obj.Y) <= ArenaPickups.TakeRadius)
                    .OrderBy(pl => pl.ArenaPowerCount).ThenBy(pl => pl.DistTo(p.Obj.X, p.Obj.Y)).FirstOrDefault();
                if (taker != null)
                {
                    _pickups.Remove(p);
                    var at = new Position(p.Obj.X, p.Obj.Y);
                    LeaveWorld(p.Obj);
                    taker.GainArenaPower(p.Power, at);
                    continue;
                }
                if (now >= p.Until)
                {
                    _pickups.Remove(p);
                    LeaveWorld(p.Obj);
                }
            }
            _aegis.RemoveAll(a => now >= a.Until);
        }

        // a pickup at (x, y): `near` puts it on the nearest good square instead when that one won't do
        private void PutPickup(ArenaPower power, float x, float y, bool near)
        {
            if (!GameServer.Resources.GameData.IdToObjectType.TryGetValue(ArenaPickups.ObjectId(power), out var type))
                return;
            var spot = new IntPoint((int)x, (int)y);
            if (!GoodSpot(spot, false))
            {
                if (!near)
                    return;
                var found = Squares().Where(q => GoodSpot(q, false))
                    .OrderBy(q => (q.X - spot.X) * (q.X - spot.X) + (q.Y - spot.Y) * (q.Y - spot.Y)).FirstOrDefault(new IntPoint(-1, -1));
                if (found.X < 0)
                    return;
                spot = found;
            }
            var obj = new StaticObject(GameServer, type, null, true, false, false);
            obj.Move(spot.X + 0.5f, spot.Y + 0.5f);
            EnterWorld(obj);
            _pickups.Add(new Pickup { Obj = obj, Power = power, Until = PickupNow + ArenaPickups.LastsMs });
            // its beam and glow, and when it fades (the Rust client's arenapowers.rs)
            var at = new Position(obj.X, obj.Y);
            BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = obj.Id, Pos1 = at, Pos2 = new Position(1, Player.ArenaPickupLook),
                Color = new ARGB(ArenaPickups.Color(power)), Duration = ArenaPickups.LastsMs, ObjectType = (ushort)power,
            }, ref at);
        }

        // the stage's squares, within its reach of the middle
        private IEnumerable<IntPoint> Squares()
        {
            var r = (int)ArenaStages.OwnRadius;
            for (var dy = -r; dy <= r; dy++)
                for (var dx = -r; dx <= r; dx++)
                    if (ArenaStages.Owned(dx, dy))
                        yield return new IntPoint(_middle.X + dx, _middle.Y + dy);
        }

        // a square a pickup may lie on: good ground with nothing on it, inside the ring, off the
        // dais, no other pickup there; `apart`: at least KeepAway from every player
        private bool GoodSpot(IntPoint q, bool apart)
        {
            if (!Map.Contains(q.X, q.Y) || _inside != null && !_inside.Contains(q))
                return false;
            var tile = Map[q.X, q.Y];
            if (tile.ObjType != 0 || !GameServer.Resources.GameData.Tiles.TryGetValue(tile.TileId, out var desc) || !ArenaPickups.GoodGround(desc))
                return false;
            var (cx, cy) = (q.X + 0.5f, q.Y + 0.5f);
            if (MathF.Sqrt((cx - _middle.X - 0.5f) * (cx - _middle.X - 0.5f) + (cy - _middle.Y - 0.5f) * (cy - _middle.Y - 0.5f)) < ArenaPickups.DaisClear)
                return false;
            if (_pickups.Any(p => (int)p.Obj.X == q.X && (int)p.Obj.Y == q.Y))
                return false;
            return !apart || Players.Values.All(p => p.DistTo(cx, cy) >= ArenaPickups.KeepAway);
        }

        private IntPoint? FreeSpot()
        {
            var spots = Squares().Where(q => GoodSpot(q, true)).ToList();
            return spots.Count == 0 ? null : spots[_pickupRng.Next(spots.Count)];
        }

        private void ClearPickups()
        {
            foreach (var p in _pickups)
                if (p.Obj.World == this)
                    LeaveWorld(p.Obj);
            _pickups.Clear();
            _dropWatch.Clear();
            _aegis.Clear();
        }

        // the Aegis Altar's dome where it was taken (an Ascendant's dome to the client, at AegisPercent)
        public void RaiseAegis(Position at, int ms)
        {
            _aegis.Add((at.X, at.Y, PickupNow + ms));
            BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = 0, Pos1 = at, Pos2 = new Position(AegisRadius, Forcefield.LOOK_SEEN),
                Color = new ARGB(AegisColor), Duration = ms, ObjectType = AegisPercent,
            }, ref at);
        }

        public bool InAegis(float x, float y)
        {
            var now = PickupNow;
            return _aegis.Any(a => now < a.Until && MathF.Sqrt((x - a.X) * (x - a.X) + (y - a.Y) * (y - a.Y)) <= AegisRadius);
        }

        // /arenatest pickup: one at the admin's feet
        public bool TestPickup(Player admin, ArenaPower power)
        {
            _tested = true;
            var before = _pickups.Count;
            PutPickup(power, admin.X + 2, admin.Y, near: true);
            return _pickups.Count > before;
        }
    }
}
