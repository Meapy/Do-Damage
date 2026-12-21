using System;
using System.Linq;
using WorldServer.core.objects;

namespace WorldServer.core.worlds
{
    // Realm 2's bar: its events are what close it, but everything else fought there counts a little.
    // A camp, a waystone's guardian, a land's quest, a god or a land's monster each fill a share of an
    // event (Worth), together never more than five events' worth, so at least eight of its thirteen
    // always have to be beaten. Each also brings the next event a little sooner.
    public sealed partial class RealmManager
    {
        public const int EventWorth = 200, GuardianWorth = 50, CampWorth = 40, QuestWorth = 12, MobWorth = 1;
        public const int BonusEvents = 5;           // the most events the rest can stand in for
        public const int LeastEvents = 8;           // and the fewest that must still be beaten

        private int _bonus;                         // what the rest has come to, in the same measure

        /// <summary>How far a Realm 2 is, in events: those beaten and what the rest comes to.</summary>
        public static double Progress(int events, int bonus, int needed) =>
            events + Math.Min(bonus / (double)EventWorth, Math.Clamp(needed - LeastEvents, 0, BonusEvents));

        private double RealmProgress => Layout == null ? _EventCount : Progress(_EventCount, _bonus + _companyKills, EventsNeeded);

        /// <summary>The whole events' worth of it, as the list and the news count.</summary>
        public int EventsDone => (int)(RealmProgress + 1e-6);

        // the hundredths of the next one
        private int EventsPart => Math.Clamp((int)((RealmProgress - EventsDone) * 100), 0, 99);

        // OnEnemyKilled, Realm 2 only: what wasn't an event
        private void CountKill(Enemy enemy)
        {
            // (spawned ones never come here: RealmWorld.EnemyKilled; nor an event's parts or a
            // camp's own, which count with their event or camp)
            if (enemy.DamageCounter.TotalDamage <= 0 || _partTypes.ContainsKey(enemy.ObjectType) || _camps.Any(c => c.Others.Contains(enemy)))
                return;
            if (_areaMobs != null && _areaMobs.TryGetValue(enemy.ObjectType, out var kind))
                AddBonus(kind.Quest ? QuestWorth : MobWorth, kind.Quest ? 8000 : 400);
            else if (enemy.Terrain == Shared.resources.TerrainType.Mountains)
                AddBonus(MobWorth, 400);
        }

        // `sooner`: ms off the wait for the next event
        private void AddBonus(int worth, int sooner)
        {
            if (DisableSpawning || World.Closed)
                return;
            _lastEventChange -= sooner;
            foreach (var part in _parts)
                part.Since -= sooner;

            var before = EventsDone;
            _bonus += worth;
            _snapshotDirty = true;
            if (EventsDone == before)
                return;
            var needed = EventsNeeded;
            RealmBroadcast($"Your hunting has cost Oryx as much as another event! [{EventsDone}/{needed}]");
            var line = OryxLines.Pick(OryxLines.Hunted, null, Random.Shared);
            _lastTaunt = _now;
            World.StartNewTimer(OryxAfterMs, (w, t) =>
            {
                if (!World.Closed)
                    BroadcastMsg(line);
            });
            MaybeVoice(needed);
            SendEventLists();
            CloseIfDone(needed);
        }
    }
}
