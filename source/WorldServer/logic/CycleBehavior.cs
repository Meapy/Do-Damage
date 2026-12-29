using System;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic
{
    internal enum CycleStatus
    {
        NotStarted,
        InProgress,
        Completed
    }

    internal abstract class CycleBehavior : Behavior
    {
        // what the tick under way came to: the thread's, as the monsters that share this behaviour
        // may be ticking in other worlds. Read it from Run.
        [ThreadStatic]
        private static CycleStatus _status;
        protected static CycleStatus Status { get => _status; set => _status = value; }

        public CycleStatus Run(Entity host, TickTime time)
        {
            Status = CycleStatus.NotStarted;
            Tick(host, time);
            return Status;
        }
    }
}
