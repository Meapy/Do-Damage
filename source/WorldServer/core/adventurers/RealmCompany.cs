using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.realm2;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// The Lantern Company out in Realm 2 (the Nexus's own): one party, as players would go about it.
    /// They hunt the Godlands, going from god to god together, near whoever else is hunting there.
    /// When a player comes near an event they teleport to them and fight it with them till it falls;
    /// with nobody hunting, they go to one by themselves now and then, and leave it half beaten for players. /help in the
    /// realm brings them to whoever calls for a while, and whoever of them is by a player who takes
    /// a portal goes along (Band). How many depends on the players there (CompanyRules.InRealm). With
    /// nobody in the realm only their clocks and their shots' wear run. What they do for the realm's
    /// bar, and in an empty realm, is RealmManager.Company.cs.
    /// </summary>
    public sealed class RealmCompany : Party
    {
        private const float UNSEEN_KILL_S = 75;     // with nobody in the realm, about a monster each this often

        private readonly RealmWorld _realm;
        private float _second = 8;                  // the realm's first ticks have its map's things to make

        private enum Doing { Hunt, Go, Event, After, Escort }

        private Doing _doing;
        private float _for = 60, _clock;            // for how long yet (Hunt, After, Escort), or how long it has been (Event)
        private float _killIn = UNSEEN_KILL_S;
        private Enemy _event;                       // the event they're off to, or at
        private string _eventName;
        private (float X, float Y) _place;          // where that is, or was
        private float _eta;                         // when they'd have walked there
        private float _alone;                       // as far down as they take it, with no player there, for so long
        private Player _friend;                     // whom they're with (Escort)
        private float _jumpIn, _callIn;             // before they may teleport, or be called, again
        private (float X, float Y)? _goal;          // hunting: where the first of them is heading
        private float _heading = (float)Random.Shared.NextDouble() * MathF.PI * 2;
        private int _astray;
        private readonly Dictionary<Enemy, float> _left = new Dictionary<Enemy, float>();  // left for players until then
        private readonly Dictionary<Enemy, float> _lost = new Dictionary<Enemy, float>();  // no way there until then

        public RealmCompany(RealmWorld world) : base(world) => _realm = world;

        private RealmManager Realm => _realm.RealmManager;

        /// <summary>The event the party is at or on its way to, if any.</summary>
        public Enemy Event => _doing is Doing.Go or Doing.Event ? _event : null;

        // whoever has been here longest leads the way
        private Member Lead => Members.Values.FirstOrDefault(m => m.Entity.World != null);

        public void Update(ref TickTime time)
        {
            Begin(ref time);
            var dt = time.DeltaTime;
            _clock += dt;
            _second -= dt;
            if (_second <= 0)
            {
                _second = 1;
                Balance();
                Plan();
            }
            if (Members.Count == 0)
                return;
            if (World.Players.Count == 0)
            {
                Unseen(dt);
                return;
            }
            var lead = Lead;
            foreach (var m in Members.Values)
            {
                if (m.Entity.World == null)
                    continue;
                m.StayFor -= dt;
                if (Jumping(m, dt))
                    continue;
                switch (_doing)
                {
                    case Doing.Escort:
                        if (Here(_friend, World))
                            Accompany(m, _friend, dt);
                        break;
                    case Doing.Event:
                        AtEvent(m, dt);
                        break;
                    case Doing.Go:
                        Support(m, dt);
                        if (m == lead)
                            March(m, _event.X, _event.Y, dt);
                        else
                            Follow(m, lead.Entity, dt);
                        break;
                    case Doing.After:
                        Linger(m, dt);
                        break;
                    default:
                        Hunt(m, lead, dt);
                        break;
                }
            }
        }

        // with nobody in the realm: an event worn down, a monster now and then
        private void Unseen(float dt)
        {
            foreach (var m in Members.Values)
            {
                m.StayFor -= dt;
                m.JumpTo = null;
                m.Foe = null;
                m.Path.Clear();
                m.Shot -= dt;
                if (_doing != Doing.Event || m.Shot > 0)
                    continue;
                m.Shot = Company.Cadence(m.Who);
                var foe = Realm.CompanyAim(_event, _eventName, m.Entity);
                foe.Wear(CompanyRules.EventHit(foe.MaxHealth, m.Shot, Members.Count, false), CompanyRules.EventFloor(foe.MaxHealth, false));
            }
            _killIn -= dt * Members.Count;
            if (_killIn > 0)
                return;
            _killIn = UNSEEN_KILL_S * (0.8f + (float)Random.Shared.NextDouble() * 0.4f);
            Realm.CompanyKill();
        }

        // ---- each second: what they're about now

        private void Plan()
        {
            if (Lead is not { } lead)
                return;
            _jumpIn--;
            _callIn--;
            foreach (var off in new[] { _left, _lost })
                foreach (var e in off.Where(l => l.Value <= _clock || l.Key.Dead || l.Key.World != World).Select(l => l.Key).ToArray())
                    off.Remove(e);
            if (_doing is Doing.Go or Doing.Event && (_event.Dead || _event.World != World))
            {
                // it has fallen: about the place for a moment, as anyone would for the bags
                if (_doing == Doing.Event)
                    (_doing, _for, _jumpIn) = (Doing.After, 12, Math.Max(_jumpIn, 6));
                else
                    Rove(60);
                return;
            }
            if (_doing == Doing.Escort)
            {
                if (--_for > 0 && Here(_friend, World))
                    return;
                _friend = null;
                Rove(60);
                return;
            }
            // a player near an event: there, to them
            if (_jumpIn <= 0 && Called() is { } call)
            {
                (_event, _eventName) = (call.Core, call.Event);
                _place = (_event.X, _event.Y);
                (_doing, _for, _alone, _jumpIn) = (Doing.Event, 0, 0, CompanyRules.JumpEveryS);
                JumpTo(call.Player);
                World.StartNewTimer(3500, (w, t) =>
                {
                    if (_doing == Doing.Event && Lead is { } first)
                        Talk.Say(first.Entity, CompanyLines.When.Join, now: true);
                });
                return;
            }
            // someone hunts the Godlands, and nobody is at this event: rather with them
            if (_doing is Doing.Go or Doing.Event && _jumpIn <= 0 && !Joined && Hunters().Any())
            {
                Rove(60);
                ToGodlands();
                return;
            }
            switch (_doing)
            {
                case Doing.After:
                    if (--_for <= 0)
                        Rove(60 + Random.Shared.Next(60));
                    return;
                case Doing.Hunt:
                    if (--_for <= 0 && !Hunters().Any())
                    {
                        var next = Realm.CompanyEventsUp().Where(t => !_lost.ContainsKey(t.Core) && !_left.ContainsKey(t.Core))
                            .OrderBy(t => World.Players.Count == 0 ? t.Core.DistTo(lead.Entity) : NearestPlayer(t.Core.X, t.Core.Y)).FirstOrDefault();
                        if (next.Core != null)
                            Off(next, lead);
                        else
                            _for = 30;
                        return;
                    }
                    // out of the Godlands, or a player hunting there who has none of them about
                    if (World.Players.Count > 0 && _jumpIn <= 0 && (!InGodlands(lead.Entity) || Hunters().Any(p => p.DistTo(lead.Entity) > CompanyRules.HuntTogether)))
                        ToGodlands();
                    return;
                case Doing.Go:
                    _place = (_event.X, _event.Y);
                    _eta--;
                    if (_event.DistTo(lead.Entity) < CompanyRules.AtEvent || World.Players.Count == 0 && _eta <= 0)
                    {
                        (_doing, _for, _alone) = (Doing.Event, 0, 0);
                        return;
                    }
                    // no way there on foot: another one
                    if (_eta < -CompanyRules.LostAfterS)
                    {
                        _lost[_event] = _clock + CompanyRules.LeftForS;
                        Rove(20);
                    }
                    return;
                case Doing.Event:
                    _place = (_event.X, _event.Y);
                    _for++;
                    var joined = Joined;
                    _alone = joined || _event.Health > CompanyRules.EventFloor(_event.MaxHealth, false) ? 0 : _alone + 1;
                    if (_alone >= CompanyRules.LeaveAfterS || _for >= CompanyRules.MostAtEventS * (joined ? 4 : 1))
                    {
                        _left[_event] = _clock + CompanyRules.LeftForS;
                        Rove(60 + Random.Shared.Next(60));
                    }
                    return;
            }
        }

        private bool Joined => NearestPlayer(_event.X, _event.Y) < CompanyRules.WithPlayers;

        // The event a player is nearest to, if near enough: not while they're at one with players already.
        private (Enemy Core, string Event, Player Player)? Called()
        {
            if (_doing == Doing.Event && Joined)
                return null;
            (Enemy, string, Player)? best = null;
            var reach = CompanyRules.CalledFrom;
            foreach (var (core, name) in Realm.CompanyEventsUp())
                foreach (var p in World.Players.Values)
                    if (p.DistTo(core) is var d && d < reach && Here(p, World)
                        && !p.HasConditionEffect(Shared.resources.ConditionEffectIndex.Paused) && p.Guides?.HasGuide != true)
                        (best, reach) = ((core, name, p), (float)d);
            // (at that one already, on their way back to it: they walk)
            return best is { } b && b.Item1 == Event && Lead is { } lead && lead.Entity.DistTo(b.Item1) < 25 ? null : best;
        }

        // off to an event by themselves
        private void Off((Enemy Core, string Event) next, Member lead)
        {
            (_event, _eventName) = next;
            _place = (_event.X, _event.Y);
            _doing = Doing.Go;
            foreach (var m in Members.Values)
            {
                m.Foe = null;
                m.Path.Clear();
            }
            Talk.Say(lead.Entity, CompanyLines.When.Go, _event.ObjectDesc.DisplayName ?? _eventName);
            var far = (float)_event.DistTo(lead.Entity);
            if (World.Players.Count > 0 && far > 50 && Approach() is { } at)
            {
                Scatter(at);
                far = 25;
            }
            _eta = far / CompanyRules.TravelSpeed;
        }

        // a walk away from the event, on ground with a way to it
        private (float X, float Y)? Approach()
        {
            for (int tries = 0, searches = 0; tries < 24 && searches < 3; tries++)
            {
                var a = Random.Shared.NextDouble() * Math.PI * 2;
                var d = 16 + tries / 2;
                var (x, y) = ((int)(_event.X + Math.Cos(a) * d), (int)(_event.Y + Math.Sin(a) * d));
                if (!Paths.Walkable(x, y, 0))
                    continue;
                searches++;
                if (!Paths.Walkable((int)_event.X, (int)_event.Y, 0) || Paths.Find((x, y), 0, ((int)_event.X, (int)_event.Y), 0, 40) != null)
                    return (x + 0.5f, y + 0.5f);
            }
            return null;
        }

        // all of them teleport to a spot, one after another
        private void Scatter((float X, float Y) at)
        {
            _jumpIn = CompanyRules.JumpEveryS;
            _goal = null;
            var n = 0;
            foreach (var m in Members.Values)
            {
                var to = Beside(at, m.Who);
                Jump(m, () => (to.X, to.Y, 0), 0.3f + 0.6f * n++ + (float)Random.Shared.NextDouble() * 0.5f);
            }
        }

        // each one's own place about a spot
        private (float X, float Y) Beside((float X, float Y) at, int who)
        {
            for (var i = 0; i < 8; i++)
            {
                var a = (who + i) * MathF.PI / 4 + 0.4f;
                var (x, y) = (at.X + MathF.Cos(a) * 1.8f, at.Y + MathF.Sin(a) * 1.8f);
                if (Paths.Walkable((int)x, (int)y, 0))
                    return (x, y);
            }
            return at;
        }

        private void Rove(float seconds)
        {
            (_doing, _for, _goal) = (Doing.Hunt, seconds, null);
            foreach (var m in Members.Values)
                m.Foe = null;
        }

        // ---- hunting

        private bool GodlandsAt(float x, float y) => Realm.Layout.AreaAt((int)x, (int)y)?.Kind == Realm2Themes.Godlands;

        private bool InGodlands(Entity e) => GodlandsAt(e.X, e.Y);

        private IEnumerable<Player> Hunters() => World.Players.Values.Where(p => Here(p, World) && InGodlands(p));

        private void ToGodlands()
        {
            if (Ground() is { } at)
                Scatter(at);
        }

        // Somewhere in the Godlands to hunt: a little way off a player hunting there, if there's one.
        private (float X, float Y)? Ground()
        {
            var layout = Realm.Layout;
            var hunters = Hunters().ToArray();
            for (var tries = 0; tries < 300; tries++)
            {
                int x, y;
                if (hunters.Length > 0 && tries < 60)
                {
                    var p = hunters[Random.Shared.Next(hunters.Length)];
                    var a = Random.Shared.NextDouble() * Math.PI * 2;
                    var d = 7 + Random.Shared.NextDouble() * 7;
                    (x, y) = ((int)(p.X + Math.Cos(a) * d), (int)(p.Y + Math.Sin(a) * d));
                }
                else
                    (x, y) = (Random.Shared.Next(layout.Width), Random.Shared.Next(layout.Height));
                if (GodlandsAt(x, y) && Paths.Walkable(x, y, 0) && !Realm.CompanyKeepsOff(x, y))
                    return (x + 0.5f, y + 0.5f);
            }
            return null;
        }

        // From god to god: the first of them finds the next, the rest go for it, or for what's by them.
        private void Hunt(Member m, Member lead, float dt)
        {
            var e = m.Entity;
            Support(m, dt);
            if (m != lead && e.DistTo(lead.Entity) > CompanyRules.Leash)
                m.Foe = null;
            m.LookIn -= dt;
            if (m.Foe != null && (!Hurts(m.Foe) || !Fair(m.Foe) || m.Foe.DistTo(e) > 28))
            {
                m.Foe = null;
                m.LookIn = 0.4f + (float)Random.Shared.NextDouble() * 1.2f;     // a breath after each
            }
            if (m.Foe == null && m.LookIn <= 0)
            {
                m.LookIn = 0.5f;
                m.Foe = m == lead ? Prey(e, 22) : Prey(e, 8) ?? (lead.Foe != null && e.DistTo(lead.Foe) < 24 ? lead.Foe : null);
            }
            if (m.Foe != null)
            {
                _astray = m == lead ? 0 : _astray;
                Engage(m, m.Foe, dt);
                return;
            }
            if (m != lead)
            {
                Follow(m, lead.Entity, dt);
                return;
            }
            // nothing in sight: on through the Godlands, waiting for whoever is behind
            if (Members.Values.Any(o => o.JumpTo == null && o.Entity.DistTo(e) is > 10 and < 24))
                return;
            if (_goal is { } goal && e.DistTo(goal.X, goal.Y) > 2.5f && m.Stuck < CompanyRules.StuckS)
            {
                m.Stuck += dt;      // (counted from the last goal: a stretch takes less than that)
                WalkTo(m, goal.X, goal.Y, 0, CompanyRules.TravelSpeed, dt);
                return;
            }
            m.Stuck = 0;
            _goal = null;
            var hunter = Hunters().OrderBy(p => p.DistTo(e)).FirstOrDefault();
            if (hunter != null && hunter.DistTo(e) > 12)
                _heading = MathF.Atan2(hunter.Y - e.Y, hunter.X - e.X);
            foreach (var turn in new[] { 0f, 0.6f, -0.6f, 1.2f, -1.2f, 2f, -2f, MathF.PI })
            {
                var a = _heading + turn;
                var (x, y) = (e.X + MathF.Cos(a) * 15, e.Y + MathF.Sin(a) * 15);
                if (!GodlandsAt(x, y) || !Paths.Walkable((int)x, (int)y, 0) || Realm.CompanyKeepsOff((int)x, (int)y))
                    continue;
                _heading = a + (float)(Random.Shared.NextDouble() - 0.5) * 0.6f;
                _goal = (x, y);
                break;
            }
            // nowhere on from here, or nothing to hunt about here: elsewhere
            if ((_goal == null || ++_astray > 8) && _jumpIn <= 0)
            {
                _astray = 0;
                ToGodlands();
            }
            if (Random.Shared.NextDouble() < 0.3)
                Chatter(m);
        }

        // straight on towards somewhere far, a stretch at a time, round what's in the way
        private void March(Member m, float x, float y, float dt)
        {
            var e = m.Entity;
            if (Members.Values.Any(o => o.JumpTo == null && o.Entity.DistTo(e) is > 9 and < 24))
                return;     // it waits for whoever is behind
            m.SearchIn -= dt;
            if (m.Path.Count == 0 && m.SearchIn <= 0)
            {
                m.SearchIn = 1;
                var far = (float)e.DistTo(x, y);
                var straight = MathF.Atan2(y - e.Y, x - e.X);
                foreach (var turn in new[] { 0f, 0.4f, -0.4f, 0.8f, -0.8f, 1.3f, -1.3f, 1.9f, -1.9f })
                {
                    var d = Math.Min(16, Math.Max(3, far - 6));
                    var (tx, ty) = (e.X + MathF.Cos(straight + turn) * d, e.Y + MathF.Sin(straight + turn) * d);
                    if (Paths.Walkable((int)tx, (int)ty, 0) && Paths.To(e, tx, ty, within: 26) is { Count: > 0 } leg)
                    {
                        m.Path = leg;
                        break;
                    }
                }
            }
            Paths.Step(e, m.Path, CompanyRules.TravelSpeed * dt);
        }

        // ---- at an event

        // Its heart, or what guards it while that can't be hurt; every other one of them sees to what
        // the players are shooting round it.
        private void AtEvent(Member m, float dt)
        {
            Support(m, dt);
            m.LookIn -= dt;
            if (m.LookIn <= 0)
            {
                m.LookIn = 1;
                m.Foe = m.Who % 2 == 0 ? null : Prey(m.Entity, 9, f => HitByPlayers(f) && f != _event);
            }
            var foe = m.Foe != null && Hurts(m.Foe) ? m.Foe : Realm.CompanyAim(_event, _eventName, m.Entity);
            if (foe.DistTo(m.Entity) > 45)
            {
                // left behind
                if (Lead is { } lead && lead != m && lead.Entity.DistTo(_event) < 40)
                    Follow(m, lead.Entity, dt);
                else
                    March(m, _event.X, _event.Y, dt);
                return;
            }
            Engage(m, foe, dt);
        }

        // about where it fell, for the bags and a word
        private void Linger(Member m, float dt)
        {
            Support(m, dt);
            m.Foe = null;
            m.Wait -= dt;
            if (m.Path.Count == 0 && m.Wait <= 0)
            {
                m.Wait = 2 + (float)Random.Shared.NextDouble() * 3;
                m.SearchIn = 0;
                var a = Random.Shared.NextDouble() * Math.PI * 2;
                WalkTo(m, _place.X + (float)Math.Cos(a) * 3, _place.Y + (float)Math.Sin(a) * 3, 0, 3, dt);
            }
            else
                Paths.Step(m.Entity, m.Path, 3 * dt);
        }

        // ---- what they may do

        protected override bool Fair(Enemy foe) => HitByPlayers(foe) || !Realm.CompanyKeeps(foe);

        protected override (int Hit, int Floor) Share(Enemy foe, float cadence)
        {
            if (Realm.CompanyEventPart(foe))
            {
                var joined = NearestPlayer(foe.X, foe.Y) < CompanyRules.WithPlayers;
                return (CompanyRules.EventHit(foe.MaxHealth, cadence, Members.Count, joined), CompanyRules.EventFloor(foe.MaxHealth, joined));
            }
            if (Boss(foe))
                return (CompanyRules.BossHit(foe.MaxHealth, cadence, Members.Count), CompanyRules.BossFloor(foe.MaxHealth));
            return (CompanyRules.Hit(foe.MaxHealth, cadence), CompanyRules.Floor(foe.MaxHealth, HitByPlayers(foe), NearestPlayer(foe.X, foe.Y)));
        }

        protected override void Killed(Member m, bool players)
        {
            if (!players)
                Realm.CompanyKill();
            Talk.Say(m.Entity, CompanyLines.When.Kill);
        }

        // ---- who is here, who comes, who moves on, who goes home

        private void Balance()
        {
            var open = Company.On && !_realm.Closed && !Realm.DisableSpawning && !World.GameServer.Draining;
            Company.Wanted = open ? CompanyRules.InRealm(World.Players.Count) : 0;
            if (!open)
            {
                Disband();
                return;
            }
            Company.BusyInRealm = _doing == Doing.Escort || _doing == Doing.Event && Joined;
            // off with somebody (Band): only out of here
            foreach (var who in Members.Keys.Where(w => Company.At(w) != Company.Place.Realm).ToArray())
                Remove(who);
            Company.FillRealm();
            foreach (var who in Company.In(Company.Place.Realm))
                if (!Members.ContainsKey(who))
                    Arrive(who);

            var tooMany = Members.Count - Company.Wanted;
            foreach (var (who, m) in Members.ToArray())
            {
                if (m.StayFor > 0 && tooMany <= 0 || _doing != Doing.Hunt)
                    continue;
                tooMany--;
                Remove(who);
                Company.Move(who, Company.Place.Away);     // the Nexus has them out of its portal when it has room
            }
        }

        private void Arrive(int who)
        {
            var spot = Lead is { } lead ? Beside((lead.Entity.X, lead.Entity.Y), who) : Ground() ?? Anywhere();
            if (spot is not { } at)
                return;     // nowhere now: the next second
            Add(who, (at.X, at.Y, 0)).StayFor = 900 + (float)Random.Shared.NextDouble() * 900;
        }

        private (float X, float Y)? Anywhere()
        {
            var layout = Realm.Layout;
            for (var tries = 0; tries < 60; tries++)
            {
                var (x, y) = (Random.Shared.Next(layout.Width), Random.Shared.Next(layout.Height));
                if (layout.AreaAt(x, y) != null && Paths.Walkable(x, y, 0))
                    return (x + 0.5f, y + 0.5f);
            }
            return null;
        }

        /// <summary>All of them home: the realm closes, or they're turned off.</summary>
        public void Disband()
        {
            foreach (var who in Members.Keys.ToArray())
                Remove(who);
            foreach (var who in Company.In(Company.Place.Realm))
                Company.Move(who, Company.Place.Away);
            _friend = null;
        }

        /// <summary>Who of them goes along with a player who takes a portal: those by them, but not the
        /// whole party from others who are with it.</summary>
        public int[] With(Player player)
        {
            var others = World.Players.Values.Any(p => p != player && Members.Values.Any(m => m.Entity.DistTo(p) < CompanyRules.WithPlayers));
            return Members.Values.Where(m => m.Entity.World != null && m.Entity.DistTo(player) < CompanyRules.WithPlayers)
                .OrderBy(m => m.Who == Company.Oda ? -1 : m.Entity.DistTo(player)).Take(others ? 2 : 3).Select(m => m.Who).ToArray();
        }

        // ---- called

        /// <summary>/help in the realm: they teleport to whoever calls, and stay with them for a while.</summary>
        public string Help(Player player)
        {
            if (player.IsHardMode)
                return "The Lantern Company leaves Hard Mode to you.";
            if (Members.Count == 0)
                return "None of the Lantern Company is in this realm just now.";
            if (_doing == Doing.Escort && _friend != player && Here(_friend, World))
                return $"The Lantern Company is with {_friend.Name} just now.";
            if (_callIn > 0)
                return $"The Lantern Company has only just come to a call: try again in {_callIn:0} s.";
            _callIn = CompanyRules.CallEveryS;
            Stay(player, CompanyRules.EscortS);
            return $"{Names()} of the Lantern Company {(Members.Count == 1 ? "is" : "are")} on the way.";
        }

        private void Stay(Player player, float seconds)
        {
            (_doing, _friend, _for) = (Doing.Escort, player, seconds);
            JumpTo(player);
            World.StartNewTimer(3500, (w, t) =>
            {
                if (Lead is { } first)
                    Talk.Say(first.Entity, CompanyLines.When.Join, now: true);
            });
        }

        /// <summary>/dismiss: whether they were with this player, and leave them to it.</summary>
        public bool Dismiss(Player player)
        {
            if (_doing != Doing.Escort || _friend != player)
                return false;
            _friend = null;
            Rove(60);
            _jumpIn = 0;
            ToGodlands();
            return true;
        }

        /// <summary>An event has been beaten: one of those near cheers.</summary>
        public void EventFell(Entity at)
        {
            if (at == null)
                return;
            var near = Members.Values.Where(m => m.Entity.World != null && m.Entity.DistTo(at.X, at.Y) < 60).OrderBy(m => m.Entity.DistTo(at.X, at.Y)).FirstOrDefault();
            if (near != null)
                World.StartNewTimer(2500, (w, t) => Talk.Say(near.Entity, CompanyLines.When.Event, now: true));
        }

        /// <summary>For /company here: the party comes to a player, for a look.</summary>
        public string Fetch(Player player)
        {
            if (Members.Count == 0)
                return "None of them is in this realm now.";
            Stay(player, 20);
            return $"{Names()}: here.";
        }

        /// <summary>For /company status.</summary>
        public string Status() => $"{_doing}{(Event is { } at ? $" {_eventName} ({at.X:0}, {at.Y:0}) {at.Health}/{at.MaxHealth}" : "")}{(_friend != null ? $" {_friend.Name}" : "")}: {Where()}";
    }
}
