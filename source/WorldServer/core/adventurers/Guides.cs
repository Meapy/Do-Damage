using System;
using System.Collections.Generic;
using System.Linq;
using Shared.quests;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.quests;
using WorldServer.core.resurrection;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing.guide;
using Place = WorldServer.core.adventurers.GuideRules.Place;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// A new player's guides through their First Steps (QuestTracker.TickNewcomer counts and pays
    /// them; docs/changes/2026-12.md, "The Lantern Company"): who of the Company is with them at each step,
    /// how they walk and what they say. The steps count without them too: with the Company turned
    /// off, or sent away with "I know my way", what's left here is the doors to steps 7 to 9, which
    /// /guide go opens (Guides.Doors.cs, with the help they give in those worlds). The rules are
    /// GuideRules'; the words, quests.json's guideLines.
    /// </summary>
    public sealed partial class Guides
    {
        private readonly Player _player;
        private readonly List<Companion> _with = new List<Companion>();
        private WalkPaths _paths;
        private string _step;
        private bool _said;                     // this step's first words, in this world
        private bool _fought;                   // "lanterns up!"
        private int _reminders, _progress = -1;
        private float _quiet, _here, _warnIn, _attendIn;
        private TickTime _time;
        private (int Who, float In)? _aside;    // someone here only to say one thing (NewcomerState.Say)
        private GuideStateMessage _sent;
        private float _sentAgo;

        // leading the way
        private List<(float X, float Y)> _leg = new List<(float X, float Y)>();
        private (float X, float Y, float? Z)? _goal;
        private float _legIn;
        private bool _portal;

        public Guides(Player player) => _player = player;

        /// <summary>The client has the lines in its own language, and the guide's face and mark (GUIDE_LINE).</summary>
        public bool Knows { get; private set; }

        public void Hello()
        {
            Knows = true;
            _sent = null;
        }

        private QuestTracker Quests => _player.Quests;
        private NewcomerState State => Quests?.Book.State.Newcomer;
        private QuestDef Step => Quests?.Book.NewcomerStep;
        private World World => _player.World;
        private bool Grown => _player.Level >= 20;

        /// <summary>Whether they have guides at all: the Company is on, and hasn't been sent away.</summary>
        private bool Guided => _player.GameServer.Company.On && State is { Off: false } && World is not TestWorld;

        public bool HasGuide => _with.Count > 0 || Guided && Step != null;

        public bool IsGuiding(int who)
        {
            foreach (var c in _with)
                if (c.Who == who && c.World != null)
                    return true;
            return false;
        }

        private Place Where
        {
            get
            {
                switch (World)
                {
                    case NexusWorld: return Place.Nexus;
                    case VaultWorld: return Place.Vault;
                    case RealmWorld: return Place.Realm;
                }
                if (World == null || World.OwnedBy != _player.AccountId)
                    return Place.Elsewhere;
                return World.IdName == SpriteWorld ? Place.Sprites : World.IdName == ElderWorld ? Place.Elder : Place.Elsewhere;
            }
        }

        private Companion Lead => _with.FirstOrDefault(o => o.World == World && o.GoesIn == null);

        // ---- each tick of the player's

        public void Tick(ref TickTime time)
        {
            if (World == null || State == null)
                return;
            var step = Step;
            if (step == null && _with.Count == 0 && _step == null)
                return;
            _time = time;
            var dt = time.DeltaTime;
            _here += dt;
            if (step?.Id != _step)
            {
                _step = step?.Id;
                _said = _portal = _fought = false;
                _reminders = 0;
                _quiet = 0;
                _progress = -1;
                _goal = null;
                _leg.Clear();
            }
            if (Where == Place.Elder)
                TickElderWorld(dt, step);
            _attendIn -= dt;
            if (_attendIn <= 0)
            {
                _attendIn = 0.5f;
                Attend(step);
            }
            foreach (var c in _with.ToArray())
                Act(c, dt, step);
            if (step != null && Guided)
                Talk(dt, step);
            Tell(dt, step);
        }

        // who is here now: the step's, once whoever finished the last one has had their say
        private void Attend(QuestDef step)
        {
            _with.RemoveAll(c => c.World == null);
            var raising = Raising;
            if (!Guided && !raising)
            {
                Dismiss(_ => true);
                return;
            }
            var want = (step == null ? Array.Empty<int>() : GuideRules.With(step.Id, Where, Grown, raising)).ToList();
            // a word from Oda after a rescue, or from Morrow after a death
            if (_aside == null && Where == Place.Nexus && State.Say is { } say && _here > 1.5f && Quests.Book.Data.GuideLine(say) is { } line)
                _aside = (Array.IndexOf(Company.Names, line.Who), 2.5f);
            if (_aside is { } aside && !want.Contains(aside.Who))
                want.Add(aside.Who);

            foreach (var c in _with)
                if (!want.Contains(c.Who))
                    c.GoesIn ??= 2;
                else if (c.GoesIn is { } left && left <= 2)
                    c.GoesIn = null;
            // the next come once the last have gone, but to the fight
            if (_with.Any(c => c.GoesIn > 0) && _aside == null && !raising)
                return;
            for (var n = 0; n < want.Count; n++)
                if (_with.All(c => c.Who != want[n]))
                    Come(want[n], n, want.Count);
        }

        private void Dismiss(Func<Companion, bool> which)
        {
            foreach (var c in _with.Where(which).ToArray())
            {
                _with.Remove(c);
                c.World?.LeaveWorld(c);
            }
        }

        private void Come(int who, int n, int of)
        {
            _paths ??= new WalkPaths(World);
            // the very first walks up; the rest are just there, a crowd of them in a ring
            var far = Where == Place.Nexus && _step == "gear" ? 8 : of > 2 ? 4.5f : GuideRules.Beside;
            var angle = of > 2 ? MathF.PI * 2 * n / of : (float)Random.Shared.NextDouble() * MathF.PI * 2;
            if (Near(far, angle) is not { } at)
                return;     // no room: in half a second
            var c = new Companion(_player.GameServer, _player, who);
            Put(c, at);
            World.EnterWorld(c);
            _with.Add(c);
        }

        // ground about that far from the player, that can be walked to them from
        private (float X, float Y)? Near(float far, float angle)
        {
            var me = ((int)_player.X, (int)_player.Y);
            if (_paths.LevelOf(me.Item1, me.Item2, _player.Z) is not { } level)
                return null;
            for (var i = 0; i < 16; i++)
            {
                var a = angle + (i % 2 == 0 ? 1 : -1) * i * 0.4f;
                var d = Math.Max(1.5f, far - i / 6 * 1.5f);
                var at = ((int)MathF.Floor(_player.X + MathF.Cos(a) * d), (int)MathF.Floor(_player.Y + MathF.Sin(a) * d));
                if (at != me && _paths.Walkable(at.Item1, at.Item2, level) && _paths.Find(at, level, me, level, (int)far + 6) != null)
                    return (at.Item1 + 0.5f, at.Item2 + 0.5f);
            }
            return null;
        }

        private void Put(Companion c, (float X, float Y) at)
        {
            c.Z = _player.Z;
            _paths.MoveTo(c, at.X, at.Y);
            c.Path.Clear();
            c.Stuck = 0;
            c.Off = float.MaxValue;
        }

        private void Rejoin(Companion c, float beside)
        {
            if (Near(beside, (float)Random.Shared.NextDouble() * MathF.PI * 2) is { } at)
                Put(c, at);
        }

        // ---- walking

        private void Act(Companion c, float dt, QuestDef step)
        {
            if (c.World != World)
                return;
            if (c.GoesIn is { } left)
            {
                c.GoesIn = left - dt;
                if (c.GoesIn <= 0)
                    Dismiss(o => o == c);
                return;
            }
            if (Raised is { } boss)
            {
                Fight(c, boss, dt);
                return;
            }
            var off = (float)c.DistTo(_player);
            if (off > GuideRules.LostAt)
            {
                Rejoin(c, GuideRules.Beside);
                return;
            }
            if (c == Lead && step != null)
            {
                c.ShotIn -= dt;
                if (c.ShotIn <= 0)
                {
                    c.ShotIn = 1.5f;
                    Help(c, step);
                }
                if (LeadsOn(c, off, dt, step))
                    return;
            }
            Follow(c, off, dt, Where == Place.Vault ? 2 : _with.Count > 2 ? 4.5f : GuideRules.Beside);
        }

        private void Follow(Companion c, float off, float dt, float beside)
        {
            if (off <= beside + 0.5f)
            {
                c.Path.Clear();
                c.Stuck = 0;
                c.Off = off;
                return;
            }
            c.SearchIn -= dt;
            if (c.SearchIn <= 0 && (off > beside + 1.5f || c.Path.Count > 0))
            {
                c.SearchIn = 0.5f;
                c.Path = _paths.To(c, _player.X, _player.Y, _player.Z, (int)GuideRules.LostAt) ?? new List<(float X, float Y)>();
            }
            if (c.Path.Count > 0)
                _paths.Step(c, c.Path, Math.Min(GuideRules.Pace(off) * dt, off - beside));
            // no nearer for a while (a bridge, a wall): beside the player again
            if (off < c.Off - 0.2f)
            {
                c.Stuck = 0;
                c.Off = off;
            }
            else
                c.Stuck += dt;
            if (c.Stuck > GuideRules.StuckS && off > beside + 1.5f)
                Rejoin(c, beside);
        }

        // Leading the way: to the pond, the portal, or a land as big as the player. False: no, with
        // the player.
        private bool LeadsOn(Companion c, float off, float dt, QuestDef step)
        {
            if (!_said)
                return false;
            _legIn -= dt;
            if (Where == Place.Realm && (step.Id is "level10" or "level20" || !Grown))
                Inland(c);
            else if (Where == Place.Nexus && _goal == null)
                _goal = step.Id == "level10" ? (World as NexusWorld)?.Pond(c.X, c.Y)
                    : step.Id == "level20" || step.Id == "gods" && !Grown ? World.Marker(TileRegion.Realm2_Portal) is { } p ? (p.X, p.Y, p.Z) : null
                    : null;
            if (_goal is not { } goal)
                return false;
            if (c.DistTo(goal.X, goal.Y) < 2.5f)
            {
                if (Where == Place.Realm)
                {
                    _goal = null;
                    return false;
                }
                if (step.Id == "level20" && off < 6 && !_portal)
                {
                    _portal = true;
                    Say(c, "level20.portal", step.Goal);
                }
                // there: it stands and waits, unless the player goes off elsewhere
                return off < GuideRules.ComesBackAt;
            }
            switch (GuideRules.Lead(off))
            {
                case GuideRules.Walk.Back:
                    _leg.Clear();
                    return false;
                case GuideRules.Walk.Wait:
                    return true;
            }
            if (_leg.Count == 0 && _legIn <= 0)
            {
                _legIn = 2;
                _leg = _paths.To(c, goal.X, goal.Y, goal.Z, Where == Place.Realm ? 22 : int.MaxValue) ?? new List<(float X, float Y)>();
            }
            if (_leg.Count == 0)
                return false;
            _paths.Step(c, _leg, Math.Clamp(8 - off, 1.5f, 5) * dt);
            return true;
        }

        // The next short way towards the land for the player's level; none once they're in it.
        private void Inland(Companion c)
        {
            if (World is not RealmWorld { RealmManager.Layout: { } layout } || layout.AreaAt((int)_player.X, (int)_player.Y) is not { } here)
                return;
            var at = here.Kind == worlds.realm2.Realm2Themes.Starter ? 0 : here.Kind == worlds.realm2.Realm2Themes.Midlands ? 1 : 2;
            if (at >= GuideRules.Land(_player.Level))
            {
                _goal = null;
                return;
            }
            if (_goal != null && _leg.Count > 0 || _legIn > 0)
                return;
            _legIn = 2;
            _goal = null;
            // the way out is a straight line from the shore (Realm2Layout.Axis), round what's in the way
            foreach (var turn in new[] { 0f, 0.5f, -0.5f, 1f, -1f, 1.5f, -1.5f })
            {
                var a = MathF.Atan2((float)layout.AxisY, (float)layout.AxisX) + turn;
                var (x, y) = (c.X + MathF.Cos(a) * 12, c.Y + MathF.Sin(a) * 12);
                if (_paths.Walkable((int)x, (int)y, 0) && _paths.To(c, x, y, within: 22) is { Count: > 0 } leg)
                {
                    _leg = leg;
                    _goal = (x, y, null);
                    return;
                }
            }
        }

        // A shot now and then: at the ducks, or at what's by the player in the realm while they're small.
        private void Help(Companion c, QuestDef step)
        {
            if (Where is not (Place.Nexus or Place.Realm) || step.Id is not ("level10" or "level20"))
                return;
            var realm = (World as RealmWorld)?.RealmManager;
            Enemy best = null;
            var reach = 9f;
            foreach (var e in World.EnemiesCollision.HitTest(_player.X, _player.Y, reach))
                if (e is Enemy foe && !foe.Dead && foe.ObjectDesc.Enemy && !foe.ObjectDesc.Invincible && !foe.HasConditionEffect(ConditionEffectIndex.Invincible)
                    && foe.DistTo(c) < 10 && (float)foe.DistTo(_player) is var d && d < reach && (realm == null || realm.CompanyMayWear(foe)))
                    (best, reach) = (foe, d);
            if (best == null)
                return;
            var others = best.DamageCounter.GetHitters().Any(h => h.Key != _player);
            var wear = realm == null ? 0 : GuideRules.Wears(_player.Level, _player.IsHardMode, others, best.Health, best.MaxHealth);
            // the ducks they only shoo; a monster worn down is left to the player
            if (wear == 0 && (realm != null || Random.Shared.NextDouble() < 0.5))
                return;
            c.Shoot(MathF.Atan2(best.Y - c.Y, best.X - c.X));
            if (wear > 0)
                best.Wear(wear, GuideRules.WearFloor(best.MaxHealth));
        }

        // ---- talking

        private void Talk(float dt, QuestDef step)
        {
            if (_aside is { } aside)
            {
                Aside(aside.Who, aside.In - dt);
                return;
            }
            if (Lead is not { } c)
                return;
            _warnIn -= dt;
            if (_player.Health < _player.Stats[0] * GuideRules.LowHealth && _warnIn <= 0 && !_player.OutOfCombat && Where == Place.Realm)
            {
                _warnIn = GuideRules.WarnEveryS;
                Say(c, "warn", 0);
                return;
            }
            if (Raised != null)
            {
                if (!_fought)
                    Say(c, "raise.fight", 0);
                _fought = true;
                return;
            }
            if (!_player.OutOfCombat)
                return;
            var near = c.DistTo(_player) < 7;
            if (!_said)
            {
                if (_here < 1.5f || !near)
                    return;
                _said = true;
                _quiet = 0;
                Open(c, step);
                return;
            }
            if (State.Progress != _progress)
            {
                _progress = State.Progress;
                _quiet = 0;
                return;
            }
            _quiet += dt;
            if (near && GuideRules.Reminds(_quiet, _reminders) && Quests.Book.Data.GuideLine((step.Id == "level10" && Where == Place.Realm ? "level20" : step.Id) + ".nudge") is { } nudge
                && nudge.Who == Company.Names[c.Who] && step.Level <= _player.Level)
            {
                _reminders++;
                _quiet = 0;
                Say(c, nudge.Id, step.Goal);
            }
        }

        // a step's first words; for a new character not grown yet, up to level 20 again first
        private void Open(Companion c, QuestDef step)
        {
            var again = !Grown && step.Id is ("gods" or "sprite" or "elder" or "raise");
            if (Where == Place.Realm && (again || step.Id is "level10" or "level20"))
                Say(c, "level20.realm", 20);
            else if (again)
                Say(c, step.Id == "gods" ? "level20.open" : "level", 20);
            else
                Say(c, step.Id + ".open", step.Goal);
        }

        // whoever came to say one thing says it, stays a little and goes
        private void Aside(int who, float left)
        {
            _aside = (who, left);
            if (left > 0)
                return;
            if (State.Say == null)
            {
                if (left < -9)
                    _aside = null;
                return;
            }
            if (_with.FirstOrDefault(o => o.Who == who && o.World == World) is not { } speaker)
                return;
            Say(speaker, State.Say, 0);
            State.Say = null;
            Quests.Changed();
        }

        /// <summary>A step is done (QuestTracker.TickNewcomer): whoever was with them says so, and stays a moment.</summary>
        public void Done(QuestDef step)
        {
            if (!Guided || Quests.Book.Data.GuideLine(step.Id + ".done") is not { } line)
                return;
            var who = Array.IndexOf(Company.Names, line.Who);
            // (Oda, who sent them home from the realm, is there in the Nexus)
            if (_with.All(c => c.Who != who || c.World != World))
                Come(who, 0, 1);
            if (_with.FirstOrDefault(c => c.Who == who && c.World == World) is not { } speaker)
                return;
            foreach (var c in _with)
                c.GoesIn = 7;
            World.StartNewTimer(700, (w, t) => Say(speaker, line.Id, step.Goal));
        }

        // A line over a guide: the client's own words for it, in its language, or the English.
        private void Say(Companion c, string id, int n)
        {
            if (c.World == null || _player.World != c.World || _player.Client?.Player != _player || Quests?.Book.Data.GuideLine(id) is not { } line)
                return;
            var text = QuestData.Fill(line.Text, n);
            if (Knows)
                _player.Client.SendPacket(new GuideLineMessage { ObjectId = c.Id, Line = id, N = n, Text = text });
            else
                c.Say(text);
        }

        // where the guide is, for the box's face, the mark over its head and the pointer to it
        private void Tell(float dt, QuestDef step)
        {
            if (!Knows)
                return;
            _sentAgo += dt;
            var c = step == null ? null : Lead;
            var now = new GuideStateMessage
            {
                Who = c == null ? (byte)255 : (byte)c.Who,
                ObjectId = c?.Id ?? 0,
                X = c?.X ?? 0,
                Y = c?.Y ?? 0,
                // something to talk to it for: its first words, the gear, a door, the lantern
                News = c != null && (!_said || step.Id is "gear" or "lantern" || step.Level > 0 && Grown && Where is (Place.Nexus or Place.Realm)),
                Off = State.Off,
                On = _player.GameServer.Company.On,
            };
            if (_sent != null && now.Same(_sent) && (c == null || _sentAgo < 0.5f || Math.Abs(now.X - _sent.X) + Math.Abs(now.Y - _sent.Y) < 0.5f))
                return;
            _sent = now;
            _sentAgo = 0;
            _player.Client.SendPacket(now);
        }
    }
}
