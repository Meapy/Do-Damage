using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.adventurers;
using WorldServer.core.objects;

namespace WorldServer.core.worlds
{
    // What the Lantern Company does to Realm 2 (core/adventurers/RealmCompany.cs walks them about
    // it). Their kills fill the bar a little, one event's worth at most and inside the share that
    // everything but events may fill. In a realm with nobody in it, nor in a dungeon off it, for ten
    // minutes, they beat one of its running events every twelve (the one the party is at first): off screen, dropping and opening
    // nothing. A realm players have helped with keeps its last events for them; one nobody has touched
    // they may finish, so it isn't the same stale realm all night. The numbers are CompanyRules'.
    public sealed partial class RealmManager
    {
        private int _companyKills;              // counted ones, CompanyRules.MostKills at most
        private int _companyEvents;             // events they beat here
        private long _emptySince = -1, _lastCompanyEvent = -CompanyRules.EventEveryMs;
        private bool _companyHurry;             // /company empty all

        // what SpawnLayoutEvent put down for each event, beyond its parts (EventParts): the statues'
        // altar, the shrine's skulls, the Pentaract's eyes
        private readonly Dictionary<string, List<Entity>> _eventPieces = new Dictionary<string, List<Entity>>();
        private List<Entity> _placing;

        // ---- what they may do

        /// <summary>Whether it's for players to begin on: an event's, a camp's, a land's quest.</summary>
        public bool CompanyKeeps(Enemy enemy) => Kept(enemy);

        /// <summary>Whether it's a part of one of the running events.</summary>
        public bool CompanyEventPart(Enemy enemy) => _parts.Any(p => p.Enemy == enemy);

        /// <summary>Whether a new player's guide may wear it down for them (GuideRules.Wears).</summary>
        public bool CompanyMayWear(Enemy enemy) => !Kept(enemy);

        /// <summary>The events running now, each by its heart.</summary>
        public IEnumerable<(Enemy Core, string Event)> CompanyEventsUp() =>
            _parts.Where(p => p.Counted && !p.Static && !p.Enemy.Dead && p.Enemy.World == World).Select(p => (p.Enemy, p.Event));

        /// <summary>What of an event one of them shoots at: its heart, or, while that can't be hurt, the
        /// nearest of its other parts that can.</summary>
        public Enemy CompanyAim(Enemy core, string name, Entity from) =>
            Hurts(core) ? core
                : _parts.Where(p => p.Event == name && !p.Enemy.Dead && p.Enemy.World == World && Hurts(p.Enemy) && p.Enemy.DistTo(core) < CompanyRules.EventReach)
                    .Select(p => p.Enemy).OrderBy(e => e.DistTo(from)).FirstOrDefault() ?? core;

        private static bool Hurts(Enemy e) => !e.ObjectDesc.Invincible
            && !e.HasConditionEffect(Shared.resources.ConditionEffectIndex.Invincible)
            && !e.HasConditionEffect(Shared.resources.ConditionEffectIndex.Invulnerable);

        // an event's, a camp's, a land's quest, or one that can't be hurt
        private bool Kept(Enemy e)
        {
            var desc = e.ObjectDesc;
            return !desc.Enemy || desc.Invincible || desc.Quest || desc.Encounter || desc.Hero || e.PartOf != null
                || e.HasConditionEffect(Shared.resources.ConditionEffectIndex.Invincible)
                || e.HasConditionEffect(Shared.resources.ConditionEffectIndex.Invulnerable)
                || _partTypes.ContainsKey(e.ObjectType)
                || _areaMobs != null && _areaMobs.TryGetValue(e.ObjectType, out var kind) && kind.Quest
                || CompanyKeepsOff((int)e.X, (int)e.Y);
        }

        /// <summary>Ground they stay off between events: round a running event, a camp, or an open waystone's circle.</summary>
        public bool CompanyKeepsOff(int x, int y) =>
            _parts.Any(p => !p.Enemy.Dead && p.Enemy.World == World && p.Enemy.DistTo(x + 0.5f, y + 0.5f) < CompanyRules.EventReach)
            || _camps.Any(c => c.Standing && realm2.Realm2Canvas.Dist(c.At, x, y) < c.Kind.Radius + 6)
            || _sideQuests.Any(q => !q.Dead && q.World == World && q.DistTo(x + 0.5f, y + 0.5f) < CompanyRules.EventReach)
            || NearBeacon(x, y, BeaconRadius);

        // ---- the bar

        /// <summary>One of them has killed something.</summary>
        public void CompanyKill()
        {
            if (Layout == null || DisableSpawning || World.Closed)
                return;
            var needed = EventsNeeded;
            if (CompanyRules.KillCounts(_companyKills, Progress(_EventCount, _bonus + _companyKills + 1, needed), needed))
                _companyKills++;
        }

        // with the events list, every 2 s
        private void CompanyTick()
        {
            if (DisableSpawning || World.Closed || World.Company == null || !World.GameServer.Company.On || World.GameServer.Draining)
                return;
            var players = 0;
            World.GetPlayerCount(ref players);
            if (players > 0)
            {
                _emptySince = -1;
                _companyHurry = false;
                return;
            }
            if (_emptySince < 0)
                _emptySince = _now;
            if (CompanyRules.MayTakeEvent(players, _companyHurry ? long.MaxValue : _now - _emptySince, _companyHurry ? long.MaxValue : _now - _lastCompanyEvent,
                    _companyEvents, _eventHelpers.Count > 0, RealmProgress, EventsNeeded))
                TakeEvent();
        }

        // one of the running events is beaten: nothing of it is left but its land
        private void TakeEvent()
        {
            var core = _parts.Where(p => p.Counted && !p.Static && !p.Enemy.Dead && p.Enemy.World == World && !Touched(p)).OrderBy(p => p.Enemy == World.Company?.Event ? 0 : 1).ThenBy(p => p.Since).FirstOrDefault();
            if (core == null)
                return;
            _lastCompanyEvent = _now;
            var at = core.Enemy;
            var name = core.Event;
            ClearEvent(name, at);
            _EventCount++;
            _companyEvents++;
            _lastEventChange = _now;
            _snapshotDirty = true;
            var needed = EventsNeeded;
            LayoutEventDefeated(at, needed);
            SendEventLists();
            Log.Info($"{World.DisplayName}: the Lantern Company beat {name} in the empty realm, {_companyEvents} so far; {RealmProgress:0.00}/{needed}");
            if (RealmProgress >= needed)
                _ = World.CloseRealm(true);
        }

        // An event's monsters, what was placed with them, and whatever they brought in: gone, with no
        // death, so nothing drops, opens or counts for anyone. The land's own monsters stay.
        private void ClearEvent(string name, Entity at)
        {
            var gone = _parts.Where(p => p.Event == name && !p.Static && p.Enemy.World == World && !p.Enemy.Dead).Select(p => (Entity)p.Enemy).ToHashSet();
            if (_eventPieces.Remove(name, out var pieces))
                gone.UnionWith(pieces.Where(p => p.World == World && !p.Dead));
            foreach (var e in World.Enemies.Values)
                if (!e.Dead && e.DistTo(at.X, at.Y) < LandRadius && (gone.Contains(e.Summoner) || e.ParentEntity != null && gone.Contains(e.ParentEntity)
                    || e.SpawnedByBehavior && !_areaMobs.ContainsKey(e.ObjectType) && e.DistTo(at.X, at.Y) < CompanyRules.EventReach))
                    gone.Add(e);
            foreach (var e in gone)
                World.LeaveWorld(e);
            // the hive's bees are counted by threes (OnEnemyKilled)
            _beesDown -= _beesDown % 3;
        }

        /// <summary>For /company empty: as if nobody had been here for ten minutes, once, or until the
        /// realm closes (`all`).</summary>
        public string CompanyHurry(bool all)
        {
            var players = 0;
            World.GetPlayerCount(ref players);
            if (players > 0)
                return "Somebody is in the realm, or in a dungeon off it.";
            _emptySince = _now - CompanyRules.EmptyForMs;
            _lastCompanyEvent = _now - CompanyRules.EventEveryMs;
            _companyHurry = all;
            return $"{CompanyStatus()}. They beat {(all ? "one event after another" : "the next one")} from now.";
        }

        public string CompanyStatus() =>
            $"{World.DisplayName}: {RealmProgress:0.00}/{EventsNeeded}, of it {_companyKills} kills and {_companyEvents} events of the Company's; " +
            $"{(_eventHelpers.Count > 0 ? "players have helped with it" : "no player has helped with it")}; {(_emptySince < 0 ? "somebody is here" : $"empty for {(_now - _emptySince) / 1000} s")}";
    }
}
