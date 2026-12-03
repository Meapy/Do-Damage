using Shared.resources;
using System.Collections.Generic;
using WorldServer.core.net.stats;
using WorldServer.core.worlds;

namespace WorldServer.core.objects
{
    public sealed class ConditionEffectManager
    {
        public const byte CE_FIRST_BATCH = 0;
        public const byte CE_SECOND_BATCH = 1;
        public const byte NUMBER_CE_BATCHES = 2;
        public const byte NEW_CON_THREASHOLD = 32;

        private readonly StatTypeValue<int> _batch1;
        private readonly StatTypeValue<int> _batch2;

        private readonly Entity _host;
        private readonly int[] _masks;
        private readonly int[] _durations;

        public ConditionEffectManager(Entity host)
        {
            _host = host;

            _masks = new int[NUMBER_CE_BATCHES];
            _durations = new int[(int)ConditionEffectIndex.ConditionCount];

            _batch1 = new StatTypeValue<int>(host, StatDataType.ConditionBatch1, 0);
            _batch2 = new StatTypeValue<int>(host, StatDataType.ConditionBatch2, 0);
        }

        // an admin's /god (Player.God): invincible for good, whatever gives or takes invincibility
        // for a while (a crawl, a respawn's grace, /hide): nothing shortens or clears it
        private bool Held(byte effect) => effect == (byte)ConditionEffectIndex.Invincible && _host is Player { God: true };

        public void AddCondition(byte effect, int duration)
        {
            if (Held(effect))
                return;
            _durations[effect] = duration; // Math.Max(Durations[effect], duration);

            var batchType = GetBatch(effect);
            _masks[batchType] |= GetBit(effect);

            UpdateConditionStat(batchType);
            _host.InvokeStatChange(DurationStat(effect), duration);
        }

        public void ExtendCondition(byte effect, int duration)
        {
            if (Held(effect))
                return;
            if (_durations[effect] == -1 || duration <= _durations[effect])
                return;

            _durations[effect] = duration;
            var batchType = GetBatch(effect);
            _masks[batchType] |= GetBit(effect);

            UpdateConditionStat(batchType);
            _host.InvokeStatChange(DurationStat(effect), duration);
        }

        public void AddPermanentCondition(byte effect)
        {
            _durations[effect] = -1;

            var batchType = GetBatch(effect);
            _masks[batchType] |= GetBit(effect);

            UpdateConditionStat(batchType);
            _host.InvokeStatChange(DurationStat(effect), -1);
        }

        public bool HasCondition(byte effect) => (_masks[GetBatch(effect)] & GetBit(effect)) != 0;

        public void Update(ref TickTime time)
        {
            var dt = time.ElapsedMsDelta;
            if (_masks[CE_FIRST_BATCH] != 0 || _masks[CE_SECOND_BATCH] != 0)
                for (byte effect = 0; effect < _durations.Length; effect++)
                {
                    // only the effects the entity has: removing each absent one every tick (as
                    // before) cost a stat update apiece for every entity with any effect
                    if (!HasCondition(effect))
                        continue;
                    var duration = _durations[effect];
                    if (duration == -1)
                        continue;

                    if (duration <= dt)
                    {
                        RemoveCondition(effect);
                        continue;
                    }

                    _durations[effect] -= dt;
                }
        }

        // sends the condition flags again even though they haven't changed
        public void Resend()
        {
            _host.InvokeStatChange(StatDataType.ConditionBatch1, _batch1.GetValue());
            _host.InvokeStatChange(StatDataType.ConditionBatch2, _batch2.GetValue());
            for (byte effect = 1; effect < _durations.Length; effect++)
                if (HasCondition(effect))
                    _host.InvokeStatChange(DurationStat(effect), _durations[effect]);
        }

        public void RemoveCondition(byte effect)
        {
            if (Held(effect))
                return;
            var wasActive = HasCondition(effect) || _durations[effect] != 0;
            _durations[effect] = 0;

            var batchType = GetBatch(effect);
            _masks[batchType] &= ~GetBit(effect);
            UpdateConditionStat(batchType);
            if (wasActive)
                _host.InvokeStatChange(DurationStat(effect), 0);
        }


        private void UpdateConditionStat(byte batchType)
        {
            switch (batchType)
            {
                case CE_FIRST_BATCH:
                    _batch1.SetValue(_masks[CE_FIRST_BATCH]);
                    break;
                case CE_SECOND_BATCH:
                    _batch2.SetValue(_masks[CE_SECOND_BATCH]);
                    break;
            }
        }

        public void ExportStats(IDictionary<StatDataType, object> stats)
        {
            stats[StatDataType.ConditionBatch1] = _batch1.GetValue();
            stats[StatDataType.ConditionBatch2] = _batch2.GetValue();
            for (byte effect = 1; effect < _durations.Length; effect++)
                if (HasCondition(effect))
                    stats[DurationStat(effect)] = _durations[effect];
        }

        private static StatDataType DurationStat(byte effect) => (StatDataType)((byte)StatDataType.ConditionDurationBase + effect);

        private static int GetBit(int effect) => 1 << effect - (IsNewCondThreshold(effect) ? NEW_CON_THREASHOLD : 1);
        private static bool IsNewCondThreshold(int effect) => effect >= NEW_CON_THREASHOLD;
        private static byte GetBatch(int effect) => IsNewCondThreshold(effect) ? CE_SECOND_BATCH : CE_FIRST_BATCH;
    }
}
