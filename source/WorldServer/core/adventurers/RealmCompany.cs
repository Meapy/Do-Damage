using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// The Lantern Company out in Realm 2 (the Nexus's own): one party, as players would go about it.
    /// They go where the players are: to the event someone is fighting, else the one nearest somebody,
    /// and by whoever hasn't met them for a while. They travel together, shooting what's in the way,
    /// fight the event with whoever is there, stay till it falls (or, with no player come to it, until it's half beaten:
    /// the rest is a player's), stand about where it fell, and go on to the next. Between events they
    /// stroll, rest, talk and hunt the realm's ordinary monsters. They come and go, and skip ahead
    /// on a long way, only where nobody can see it. How many depends on the players there
    /// (CompanyRules.InRealm). Far from everybody only their clocks and their shots' wear run. What
    /// they do for the realm's bar, and in an empty realm, is RealmManager.Company.cs.
    /// </summary>
    public sealed class RealmCompany
    {
        private const float ROAM = 9;               // tiles about the middle of a stay
        private const float REST_AFTER_FIGHT = 8;
        private const float MOVE_S = 240;           // with no event on, elsewhere this often
        private const float UNSEEN_KILL_S = 75;     // out of everyone's sight, about a monster each this often

        private sealed class Member
        {
            public Adventurer Entity;
            public List<(float X, float Y)> Path = new List<(float X, float Y)>();
            public (float X, float Y) Home;         // the middle of its stay
            public float StayFor, Wait, Hunt = UNSEEN_KILL_S, FightAgain;
            public Enemy Foe;
            public float FightFor, Shot, Turn;      // Turn: which way it circles, 1 or -1
            public float SearchIn, TurnIn, Reach;   // the next look for a path; when it changes how it circles
            public float Cast = 4;
        }

        private readonly RealmWorld _world;
        private readonly Company _company;
        private readonly WalkPaths _paths;
        private readonly CompanyTalk _talk = new CompanyTalk();
        private readonly Dictionary<int, Member> _members = new Dictionary<int, Member>();
        private float _second = 8;                  // the realm's first ticks have its map's things to make

        private enum Doing { Roam, Travel, Event, After }

        // the party's: what it's about, for how long yet (Roam, After) or how long it has been (Event)
        private Doing _doing;
        private float _for = 20, _clock, _moveIn = MOVE_S;
        private Enemy _event;                       // the event it's off to, or at
        private string _eventName;
        private (float X, float Y) _place;          // where that is, or was
        private float _eta;                         // out of sight, when it would have walked there
        private float _alone;                       // half beaten, with no player there, for so long
        private float _unmet;                       // no player has seen any of them for so long
        private bool _met;                          // someone has, since the realm was last empty
        private readonly Dictionary<Enemy, float> _lost = new Dictionary<Enemy, float>();  // no way there until then
        private readonly Dictionary<Enemy, float> _left = new Dictionary<Enemy, float>();  // left for players until then

        public RealmCompany(RealmWorld world)
        {
            _world = world;
            _company = world.GameServer.Company;
            _paths = new WalkPaths(world);
        }

        private RealmManager Realm => _world.RealmManager;

        /// <summary>The event the party is at or on its way to, if any.</summary>
        public Enemy Event => _doing is Doing.Travel or Doing.Event ? _event : null;

        // whoever has been here longest leads the way
        private Member Lead => _members.Values.FirstOrDefault(m => m.Entity.World != null);

        public void Update(ref TickTime time)
        {
            var dt = time.DeltaTime;
            _clock += dt;
            _second -= dt;
            if (_second <= 0)
            {
                _second = 1;
                Balance();
                Plan();
            }
            _talk.Tick(dt);

            var searched = false;       // one path a tick
            foreach (var m in _members.Values)
            {
                var e = m.Entity;
                if (e.World == null)
                    continue;
                m.StayFor -= dt;
                m.FightAgain -= dt;
                m.SearchIn -= dt;
                var nearest = Nearest(e.X, e.Y);
                if (nearest > CompanyRules.NearPlayers)
                {
                    m.Foe = null;
                    m.Path.Clear();
                    if (_doing == Doing.Event)
                        Attack(m, dt, false, ref searched);
                    m.Hunt -= dt;
                    if (m.Hunt <= 0)
                    {
                        m.Hunt = UNSEEN_KILL_S * (0.8f + (float)Random.Shared.NextDouble() * 0.4f);
                        Realm.CompanyKill();
                    }
                    continue;
                }
                if (_doing == Doing.Event)
                {
                    m.Foe = null;
                    Attack(m, dt, true, ref searched);
                    continue;
                }
                if (_doing == Doing.Travel)
                {
                    m.Foe = null;
                    Walk(m, dt, ref searched);
                    Harry(m, dt);
                    continue;
                }
                if (m.Foe != null)
                {
                    Fight(m, dt);
                    continue;
                }
                if (m.Path.Count > 0)
                {
                    _paths.Step(e, m.Path, (e.DistTo(m.Home.X, m.Home.Y) > ROAM + 2 ? CompanyRules.TravelSpeed : Company.Speed(e.Who)) * dt);
                    if (m.Path.Count == 0)
                        m.Wait = 4 + (float)Random.Shared.NextDouble() * 8;
                    continue;
                }
                m.Wait -= dt;
                if (_doing == Doing.Roam && m.FightAgain <= 0 && PickFight(m))
                    continue;
                // somebody has stopped on it: it moves along
                if (m.Wait > 1 && nearest < 0.8f)
                    m.Wait = 1;
                if (m.Wait > 3 && _talk.Ready)
                    Talk(m, nearest);
                if (m.Wait > 0 || searched)
                    continue;
                searched = true;
                Stroll(m);
            }
        }

        // ---- the party

        // each second: what it's about now
        private void Plan()
        {
            if (Lead is not { } lead)
                return;
            foreach (var off in new[] { _left, _lost })
                foreach (var e in off.Where(l => l.Value <= _clock || l.Key.Dead || l.Key.World != _world).Select(l => l.Key).ToArray())
                    off.Remove(e);
            Meeting();
            if (_doing is Doing.Travel or Doing.Event && (_event.Dead || _event.World != _world))
            {
                // it has fallen: about the place for a moment, as anyone would for the bags
                if (_doing == Doing.Event)
                    Gather(20);
                else
                    Rove(4);
                return;
            }
            if (Join())
                return;
            switch (_doing)
            {
                case Doing.After:
                    if (--_for <= 0)
                        Rove(4 + Random.Shared.Next(8));
                    return;
                case Doing.Roam:
                    if (--_for > 0)
                        return;
                    var next = Open().Where(t => !_left.ContainsKey(t.Core))
                        .OrderBy(t => _world.Players.Count == 0 ? t.Core.DistTo(lead.Entity) : Nearest(t.Core.X, t.Core.Y)).FirstOrDefault();
                    if (next.Core != null)
                        Off(next);
                    return;
                case Doing.Travel:
                    _place = (_event.X, _event.Y);
                    _eta--;
                    if (_event.DistTo(lead.Entity) < CompanyRules.AtEvent)
                    {
                        _doing = Doing.Event;
                        _for = _alone = 0;
                        foreach (var m in _members.Values)
                            m.Path.Clear();
                        return;
                    }
                    // no way there on foot, with somebody looking: another one
                    if (_eta < -CompanyRules.LostAfterS)
                    {
                        _lost[_event] = _clock + CompanyRules.LeftForS;
                        Rove(5);
                        return;
                    }
                    if (_eta <= 0 && !Seen() && Approach() is { } at)
                    {
                        Set(at);
                        // where nobody is about to see them walk the last of it, they're there
                        _eta = 20;
                        if (Nearest(_event.X, _event.Y) > CompanyRules.NearPlayers)
                            (_doing, _for, _alone) = (Doing.Event, 0, 0);
                    }
                    return;
                case Doing.Event:
                    _place = (_event.X, _event.Y);
                    _for++;
                    var joined = Nearest(_event.X, _event.Y) < CompanyRules.WithPlayers;
                    _alone = joined || _event.Health > CompanyRules.EventFloor(_event.MaxHealth) ? 0 : _alone + 1;
                    if (_alone >= CompanyRules.LeaveAfterS || _for >= CompanyRules.MostAtEventS * (joined ? 3 : 1))
                    {
                        _left[_event] = _clock + CompanyRules.LeftForS;
                        Rove(5);
                    }
                    return;
            }
        }

        private IEnumerable<(Enemy Core, string Event)> Open() => Realm.CompanyEventsUp().Where(t => !_lost.ContainsKey(t.Core));

        // off to an event, all together
        private void Off((Enemy Core, string Event) next)
        {
            (_event, _eventName) = next;
            _place = (_event.X, _event.Y);
            _eta = CompanyRules.WalkSeconds((float)_event.DistTo(Lead.Entity), _world.Players.Count > 0);
            _doing = Doing.Travel;
            foreach (var m in _members.Values)
            {
                m.Path.Clear();
                m.Foe = null;
                m.SearchIn = 0;
            }
            _talk.Say(Lead.Entity, CompanyLines.When.Go, _event.ObjectDesc.DisplayName ?? _eventName);
        }

        // how long since a player had one of them on their screen
        private void Meeting()
        {
            if (_world.Players.Count == 0)
                (_unmet, _met) = (0, false);
            else if (_members.Values.Any(m => Nearest(m.Entity.X, m.Entity.Y) < CompanyRules.Met))
                (_unmet, _met) = (0, true);
            else
                _unmet++;
        }

        // With nobody seeing them: off to the event a player is at, or by somebody who hasn't met them
        // for a while. Whether they changed what they're about.
        private bool Join()
        {
            if (_world.Players.Count == 0 || _unmet < CompanyRules.JoinAfterS || Seen())
                return false;
            var at = Open().Where(t => Nearest(t.Core.X, t.Core.Y) < CompanyRules.WithPlayers)
                .OrderBy(t => Nearest(t.Core.X, t.Core.Y)).FirstOrDefault();
            if (at.Core != null)
            {
                if (at.Core == Event)
                    return false;
                Off(at);
                return true;
            }
            if (_unmet < (_met ? CompanyRules.MeetAgainS : CompanyRules.MeetFirstS) || Beyond() is not { } by)
                return false;
            Set(by.From);
            Rove(CompanyRules.VisitS);
            foreach (var m in _members.Values)
            {
                m.Home = by.To;
                m.Wait = (float)Random.Shared.NextDouble() * 2;
            }
            _unmet = 0;
            return true;
        }

        // Out of everyone's sight, with a way to some player: From there To within their screen, but not on top of them.
        private ((float X, float Y) From, (float X, float Y) To)? Beyond()
        {
            var players = _world.Players.Values.ToArray();
            if (players.Length == 0)
                return null;
            var p = players[Random.Shared.Next(players.Length)];
            var turn = Random.Shared.NextDouble() * Math.PI * 2;
            var searches = 0;
            for (var i = 0; i < 16 && searches < 3; i++)
            {
                var a = turn + i * Math.PI / 8;
                var d = Math.Max(p.SightRadius, 15) + 5;
                var (x, y) = ((int)(p.X + Math.Cos(a) * d), (int)(p.Y + Math.Sin(a) * d));
                var (tx, ty) = ((int)(p.X + Math.Cos(a) * 7), (int)(p.Y + Math.Sin(a) * 7));
                if (!_paths.Walkable(x, y, 0) || !_paths.Walkable(tx, ty, 0) || Adventurer.Watched(_world, x, y))
                    continue;
                searches++;
                if (_paths.Find((x, y), 0, (tx, ty), 0, 30) != null)
                    return ((x + 0.5f, y + 0.5f), (tx + 0.5f, ty + 0.5f));
            }
            return null;
        }

        private void Gather(float seconds)
        {
            _doing = Doing.After;
            _for = seconds;
            foreach (var m in _members.Values)
            {
                m.Home = _place;
                m.Path.Clear();
                m.Foe = null;
                m.Wait = (float)Random.Shared.NextDouble() * 1.5f;
            }
        }

        private void Rove(float seconds)
        {
            _doing = Doing.Roam;
            _for = seconds;
            if (Lead is { } lead)
                foreach (var m in _members.Values)
                    m.Home = (lead.Entity.X, lead.Entity.Y);
        }

        // whether anyone sees any of them
        private bool Seen() => _members.Values.Any(m => Adventurer.Watched(_world, m.Entity.X, m.Entity.Y));

        // somewhere nobody sees, a walk away from the event they're off to
        private (float X, float Y)? Approach()
        {
            for (var tries = 0; tries < 24; tries++)
            {
                var a = Random.Shared.NextDouble() * Math.PI * 2;
                var d = 16 + tries;
                var (x, y) = ((int)(_event.X + Math.Cos(a) * d), (int)(_event.Y + Math.Sin(a) * d));
                if (!_paths.Walkable(x, y, 0) || Adventurer.Watched(_world, x, y))
                    continue;
                // (one search a second at most: the next in a second)
                return !_paths.Walkable((int)_event.X, (int)_event.Y, 0) || _paths.Find((x, y), 0, ((int)_event.X, (int)_event.Y), 0, 45) != null
                    ? (x + 0.5f, y + 0.5f) : null;
            }
            return null;
        }

        // all of them there, side by side
        private void Set((float X, float Y) at)
        {
            foreach (var m in _members.Values)
            {
                m.Path.Clear();
                m.SearchIn = 0;
                var to = Beside(at, m.Entity.Who);
                m.Entity.Move(to.X, to.Y);
            }
        }

        // each one's own place about a spot
        private (float X, float Y) Beside((float X, float Y) at, int who)
        {
            for (var i = 0; i < 8; i++)
            {
                var a = (who + i) * MathF.PI / 4 + 0.4f;
                var (x, y) = (at.X + MathF.Cos(a) * 1.8f, at.Y + MathF.Sin(a) * 1.8f);
                if (_paths.Walkable((int)x, (int)y, 0))
                    return (x, y);
            }
            return at;
        }

        // On the way to an event: the first finds it, a stretch at a time, and the rest keep by them.
        private void Walk(Member m, float dt, ref bool searched)
        {
            var (e, lead) = (m.Entity, Lead);
            if (m == lead)
            {
                // it waits for whoever is behind
                if (_members.Values.Any(o => o.Entity.DistTo(e) is > 9 and < 30))
                    return;
                if (m.Path.Count == 0 && m.SearchIn <= 0 && !searched)
                {
                    searched = true;
                    m.SearchIn = 1.5f;
                    m.Path = Stretch(e) ?? new List<(float X, float Y)>();
                }
                _paths.Step(e, m.Path, CompanyRules.TravelSpeed * dt);
                return;
            }
            var off = (float)e.DistTo(lead.Entity);
            if (off > 30 && !Adventurer.Watched(_world, e.X, e.Y) && !Adventurer.Watched(_world, lead.Entity.X, lead.Entity.Y))
            {
                var there = Beside((lead.Entity.X, lead.Entity.Y), e.Who);
                e.Move(there.X, there.Y);
                m.Path.Clear();
                return;
            }
            if (m.SearchIn <= 0 && !searched && off > 2.5f)
            {
                searched = true;
                m.SearchIn = 0.8f;
                var to = Beside((lead.Entity.X, lead.Entity.Y), e.Who);
                m.Path = _paths.To(e, to.X, to.Y, within: 34) ?? new List<(float X, float Y)>();
            }
            _paths.Step(e, m.Path, CompanyRules.TravelSpeed * (off > 5 ? 1.35f : 1) * dt);
        }

        // the next stretch towards the event, as straight as the ground lets it
        private List<(float X, float Y)> Stretch(Adventurer e)
        {
            var far = (float)_event.DistTo(e);
            var straight = MathF.Atan2(_event.Y - e.Y, _event.X - e.X);
            foreach (var turn in new[] { 0f, 0.4f, -0.4f, 0.8f, -0.8f, 1.3f, -1.3f, 1.9f, -1.9f })
            {
                var d = Math.Min(16, Math.Max(3, far - 6));
                var (x, y) = (e.X + MathF.Cos(straight + turn) * d, e.Y + MathF.Sin(straight + turn) * d);
                if (_paths.Walkable((int)x, (int)y, 0) && _paths.To(e, x, y, within: 26) is { Count: > 0 } leg)
                    return leg;
            }
            return null;
        }

        // ---- shooting

        // What it shoots of the event: its heart, or what guards it while that can't be hurt.
        private void Attack(Member m, float dt, bool seen, ref bool searched)
        {
            var (e, foe) = (m.Entity, Realm.CompanyAim(_event, _eventName, m.Entity));
            var range = Company.Range(e.Who);
            if (seen)
            {
                var d = (float)foe.DistTo(e);
                if (d > range + 7)
                {
                    if (m.SearchIn <= 0 && !searched)
                    {
                        searched = true;
                        m.SearchIn = 1;
                        m.Path = _paths.To(e, foe.X, foe.Y, within: 40) ?? new List<(float X, float Y)>();
                    }
                    _paths.Step(e, m.Path, CompanyRules.TravelSpeed * dt);
                    return;
                }
                m.Path.Clear();
                Dodge(m, foe, range, dt);
                if (d > range + 1.5f)
                    return;
            }
            m.Shot -= dt;
            if (m.Shot > 0)
                return;
            m.Shot = Company.Cadence(e.Who);
            if (seen)
                e.Shoot(MathF.Atan2(foe.Y - e.Y, foe.X - e.X));
            foe.Wear(CompanyRules.EventHit(foe.MaxHealth, m.Shot, _members.Count), CompanyRules.EventFloor(foe.MaxHealth));
        }

        // Round a foe as a player goes: in and out, one way and then the other, and not on top of a friend.
        private void Dodge(Member m, Enemy foe, float range, float dt)
        {
            m.TurnIn -= dt;
            if (m.TurnIn <= 0)
            {
                m.TurnIn = 1.2f + (float)Random.Shared.NextDouble() * 2.5f;
                if (Random.Shared.NextDouble() < 0.6)
                    m.Turn = -m.Turn;
                m.Reach = (float)Random.Shared.NextDouble() * Math.Min(1.8f, range * 0.35f);
            }
            var by = _members.Values.FirstOrDefault(o => o != m && o.Entity.DistTo(m.Entity) < 0.9f);
            if (by != null && m.Entity.Who < by.Entity.Who && by.Turn == m.Turn)
                m.Turn = -m.Turn;
            m.Entity.Circle(_paths, foe, range - m.Reach, CompanyRules.DodgeSpeed * dt, ref m.Turn);
            if (Company.Casts(m.Entity.Who) is { } color)
            {
                m.Cast -= dt;
                if (m.Cast <= 0)
                {
                    m.Cast = 6 + (float)Random.Shared.NextDouble() * 4;
                    m.Entity.Cast(color, foe);
                }
            }
        }

        // As they go: a shot at what's in reach, and never at what a player is at.
        private void Harry(Member m, float dt)
        {
            m.Shot -= dt;
            if (m.Shot > 0)
                return;
            m.Shot = Company.Cadence(m.Entity.Who);
            if (Prey(m, Company.Range(m.Entity.Who) + 1.5f, false) is not { } foe)
                return;
            m.Entity.Shoot(MathF.Atan2(foe.Y - m.Entity.Y, foe.X - m.Entity.X));
            if (foe.Wear(CompanyRules.Hit(foe.MaxHealth, m.Shot)))
                Realm.CompanyKill();
        }

        private float Nearest(float x, float y)
        {
            var best = float.MaxValue;
            foreach (var p in _world.Players.Values)
                best = Math.Min(best, (float)p.DistTo(x, y));
            return best;
        }

        // each second: who is here, who comes, who moves on, who goes home
        private void Balance()
        {
            var open = _company.On && !_world.Closed && !Realm.DisableSpawning && !_world.GameServer.Draining;
            _company.Wanted = open ? CompanyRules.InRealm(_world.Players.Count) : 0;
            if (!open)
            {
                Disband();
                return;
            }
            _company.SetOut();
            foreach (var who in _company.In(Company.Place.Realm))
                if (!_members.ContainsKey(who))
                    Arrive(who);

            var tooMany = _members.Count - _company.Wanted;
            foreach (var (who, m) in _members.ToArray())
            {
                if (m.StayFor > 0 && tooMany <= 0)
                    continue;
                // never while someone sees it, nor out of a fight: it stays on until then
                if (m.Foe != null || Adventurer.Watched(_world, m.Entity.X, m.Entity.Y))
                    continue;
                tooMany--;
                Leave(who);
            }
            // with nothing on, somewhere else now and then, all together
            if (_doing == Doing.Roam && --_moveIn <= 0 && !Seen() && Spot() is { } at)
            {
                _moveIn = MOVE_S;
                Set(at);
                foreach (var m in _members.Values)
                    m.Home = at;
            }
        }

        private static void NewStay(Member m)
        {
            m.StayFor = 900 + (float)Random.Shared.NextDouble() * 900;
            m.Wait = 2 + (float)Random.Shared.NextDouble() * 6;
        }

        private void Arrive(int who)
        {
            // with the others, if nobody would see it come; the first anywhere
            (float X, float Y)? spot = Lead is not { } lead ? Spot()
                : Adventurer.Watched(_world, lead.Entity.X, lead.Entity.Y) ? null : Beside((lead.Entity.X, lead.Entity.Y), who);
            if (spot is not { } at)
                return;     // nowhere now: the next second
            var e = new Adventurer(_world.GameServer, who);
            e.Move(at.X, at.Y);
            _world.EnterWorld(e);
            var m = new Member { Entity = e, Home = at, Turn = Random.Shared.Next(2) == 0 ? 1 : -1 };
            NewStay(m);
            _members[who] = m;
        }

        private void Leave(int who)
        {
            if (!_members.Remove(who, out var m))
                return;
            if (m.Entity.World != null)
                _world.LeaveWorld(m.Entity);
            _company.Move(who, Company.Place.Away);     // the Nexus has them out of its portal when it has room
        }

        /// <summary>All of them home: the realm closes, or they're turned off.</summary>
        public void Disband()
        {
            foreach (var who in _members.Keys.ToArray())
                Leave(who);
            foreach (var who in _company.In(Company.Place.Realm))
                _company.Move(who, Company.Place.Away);
        }

        // Somewhere for a stay: dry ground nobody can see, clear of events and camps. Often within
        // a walk of a player, so they're met; else anywhere on land.
        private (float X, float Y)? Spot()
        {
            var layout = Realm.Layout;
            var players = _world.Players.Values.ToArray();
            for (var tries = 0; tries < 60; tries++)
            {
                int x, y;
                if (players.Length > 0 && tries < 40 && Random.Shared.NextDouble() < 0.6)
                {
                    var p = players[Random.Shared.Next(players.Length)];
                    var a = Random.Shared.NextDouble() * Math.PI * 2;
                    var d = p.SightRadius + 6 + Random.Shared.NextDouble() * 35;
                    (x, y) = ((int)(p.X + Math.Cos(a) * d), (int)(p.Y + Math.Sin(a) * d));
                }
                else
                    (x, y) = (Random.Shared.Next(layout.Width), Random.Shared.Next(layout.Height));
                if (layout.AreaAt(x, y) == null || !_paths.Walkable(x, y, 0) || Adventurer.Watched(_world, x, y)
                    || Realm.CompanyKeepsOff(x, y))
                    continue;
                return (x + 0.5f, y + 0.5f);
            }
            return null;
        }

        private void Stroll(Member m)
        {
            var e = m.Entity;
            var friend = _members.TryGetValue(Company.Friend(e.Who), out var f) && f.Foe == null ? f.Entity : null;
            for (var tries = 0; tries < 6 && m.Path.Count == 0; tries++)
            {
                var (hx, hy) = friend != null && tries == 0 && e.DistTo(friend) is > 3 and < 18 ? (friend.X, friend.Y) : m.Home;
                var a = Random.Shared.NextDouble() * Math.PI * 2;
                var d = Random.Shared.NextDouble() * (tries == 0 && friend != null ? 2 : _doing == Doing.After ? 4 : ROAM);
                var (x, y) = (hx + (float)(Math.Cos(a) * d), hy + (float)(Math.Sin(a) * d));
                if (_doing == Doing.Roam && Realm.CompanyKeepsOff((int)x, (int)y) && !Realm.CompanyKeepsOff((int)e.X, (int)e.Y))
                    continue;
                m.Path = _paths.To(e, x, y, within: 30) ?? new List<(float X, float Y)>();
            }
            if (m.Path.Count == 0)
                m.Wait = 4;
        }

        private void Talk(Member m, float nearest)
        {
            var other = _members.Values.FirstOrDefault(o => o != m && o.Foe == null && o.Path.Count == 0 && o.Entity.DistTo(m.Entity) < 5);
            if (other != null && _talk.Chat(m.Entity, other.Entity))
            {
                m.Wait = Math.Max(m.Wait, 6);
                other.Wait = Math.Max(other.Wait, 6);
                return;
            }
            if (Random.Shared.NextDouble() < 0.02)
                _talk.Say(m.Entity, nearest < 5 && Random.Shared.NextDouble() < 0.6 ? CompanyLines.When.Greet
                    : m.StayFor < 60 ? CompanyLines.When.Home : CompanyLines.When.Idle);
        }

        // ---- fights

        private float NearestTo(Entity e) => Nearest(e.X, e.Y);

        // the nearest monster it may shoot; for a fight of its own (`own`), with one friend at it at most
        private Enemy Prey(Member m, float reach, bool own)
        {
            Enemy best = null;
            foreach (var entity in _world.EnemiesCollision.HitTest(m.Entity.X, m.Entity.Y, reach))
                if (entity is Enemy foe && !foe.Dead && foe.DistTo(m.Entity) is var d && d < reach
                    && (!own || _members.Values.Count(o => o.Foe == foe) < 2) && Realm.CompanyMayFight(foe, NearestTo(foe)))
                    (best, reach) = (foe, (float)d);
            return best;
        }

        private bool PickFight(Member m)
        {
            m.FightAgain = 2;       // looks about again in a while
            if (Prey(m, CompanyRules.FightReach, true) is not { } best)
                return false;
            m.Foe = best;
            m.FightFor = 0;
            m.Shot = 0.6f;
            m.Path.Clear();
            return true;
        }

        private void Fight(Member m, float dt)
        {
            var (e, foe) = (m.Entity, m.Foe);
            m.FightFor += dt;
            var d = foe.World == _world && !foe.Dead ? (float)foe.DistTo(e) : float.MaxValue;
            // a player's hit on it, or a player beside it, and it's theirs
            if (d > 16 || m.FightFor > 90 || !Realm.CompanyMayFight(foe, NearestTo(foe)))
            {
                Rest(m, 10);
                return;
            }

            var range = Company.Range(e.Who);
            Dodge(m, foe, range, dt);

            m.Shot -= dt;
            if (m.Shot > 0 || d > range + 2.5f)
                return;
            m.Shot = Company.Cadence(e.Who);
            e.Shoot(MathF.Atan2(foe.Y - e.Y, foe.X - e.X));
            if (!foe.Wear(CompanyRules.Hit(foe.MaxHealth, m.Shot)))
                return;
            Realm.CompanyKill();
            _talk.Say(e, CompanyLines.When.Kill);
            Rest(m, REST_AFTER_FIGHT);
        }

        private static void Rest(Member m, float seconds)
        {
            m.Foe = null;
            m.FightAgain = seconds * (0.7f + (float)Random.Shared.NextDouble() * 0.6f);
            m.Wait = 3 + (float)Random.Shared.NextDouble() * 4;
        }

        /// <summary>An event has been beaten: one of those near cheers.</summary>
        public void EventFell(Entity at)
        {
            if (at == null)
                return;
            var near = _members.Values.Where(m => m.Entity.World != null && m.Entity.DistTo(at.X, at.Y) < 60).OrderBy(m => m.Entity.DistTo(at.X, at.Y)).FirstOrDefault();
            if (near == null)
                return;
            // (they've only just stopped fighting: the line waits until they can read it)
            _world.StartNewTimer(12000, (w, t) => _talk.Say(near.Entity, CompanyLines.When.Event));
        }

        /// <summary>For /company here: the party comes to a player, for a look.</summary>
        public string Fetch(Player player)
        {
            var m = _members.Values.OrderBy(o => o.Entity.DistTo(player)).FirstOrDefault();
            if (m == null)
                return "None of them is in this realm now.";
            Set((player.X, player.Y));
            Rove(20);
            return $"{string.Join(", ", _members.Values.Select(o => Company.Names[o.Entity.Who]))}: here.";
        }

        /// <summary>For /company status.</summary>
        public string Status() => $"{_doing}{(Event is { } at ? $" {_eventName} ({at.X:0}, {at.Y:0}) {at.Health}/{at.MaxHealth}, eta {_eta:0}" : "")}, unmet {_unmet:0} s: " + string.Join(", ", _members.Values.Select(m =>
            $"{Company.Names[m.Entity.Who]} ({m.Entity.X:0}, {m.Entity.Y:0}{(m.Foe != null ? $", fighting {m.Foe.ObjectDesc.IdName} {m.Foe.Health}/{m.Foe.MaxHealth}" : "")})"));
    }
}
