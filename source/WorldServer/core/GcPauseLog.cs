using System;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using WorldServer.utils;

namespace WorldServer.core
{
    /// <summary>
    /// Logs each garbage collection pause over 50 ms ("GC pause") with what the collection was:
    /// its generation, kind and reason, and where the time went: stopping the threads, getting
    /// ready, collecting, and starting the threads again. A pause stops every world, so these are
    /// lag spikes that Tick stats only sum up.
    /// </summary>
    public sealed class GcPauseLog : EventListener
    {
        private const double LogOverMs = 50;
        private static readonly string[] Kinds = { "blocking", "background", "foreground" };
        private static readonly string[] Reasons =
        {
            "small allocations", "induced", "low memory", "empty", "large allocations", "out of space (small)",
            "out of space (large)", "induced, not forced", "stress", "low memory (induced)", "induced, compacting",
            "low memory (host)", "PM full", "PM low memory", "PM full (induced)", "PM full (low memory)",
            "under the heap's hard limit", "BGC tuning (small)", "BGC tuning (large)", "service flush"
        };

        // when this pause began, had every thread stopped, began collecting and let the threads go
        // (default: not seen)
        private DateTime _suspended, _stopped, _collecting, _restarting;
        private string _what = "";

        // the processor time the server had used, and when, as the last pause ended: a long pause
        // with little of it since then means the machine gave the server no time, not that it worked
        private TimeSpan _user, _system;
        private DateTime _measured;

        private static GcPauseLog _instance;

        public static void Start() => _instance ??= new GcPauseLog();

        protected override void OnEventSourceCreated(EventSource source)
        {
            if (source.Name == "Microsoft-Windows-DotNETRuntime")
                EnableEvents(source, EventLevel.Informational, (EventKeywords)0x1); // GC
        }

        protected override void OnEventWritten(EventWrittenEventArgs e)
        {
            switch (e.EventId)
            {
                case 9: // GCSuspendEEBegin: the pause starts
                    _suspended = e.TimeStamp;
                    _stopped = _collecting = _restarting = default;
                    _what = "";
                    break;
                case 8: // GCSuspendEEEnd: every thread has stopped
                    _stopped = e.TimeStamp;
                    break;
                case 7: // GCRestartEEBegin
                    _restarting = e.TimeStamp;
                    break;
                case 1: // GCStart: what this collection is (one pause can hold more than one)
                    if (_collecting == default)
                        _collecting = e.TimeStamp;
                    var gen = Convert.ToInt32(e.Payload[1]);
                    var reason = Convert.ToInt32(e.Payload[2]);
                    var kind = Convert.ToInt32(e.Payload[3]);
                    _what += (_what.Length > 0 ? ", " : "") + $"gen {gen} {Name(Kinds, kind)} ({Name(Reasons, reason)})";
                    break;
                case 3: // GCRestartEEEnd: the pause ends
                    if (_suspended == default)
                        break;
                    var ms = (e.TimeStamp - _suspended).TotalMilliseconds;
                    if (ms >= LogOverMs)
                        StaticLogger.Instance.Warn($"GC pause {ms:0} ms: {(_what.Length > 0 ? _what : "the end of a background collection")}, heap {GC.GetTotalMemory(false) >> 20} MB; {Split(_suspended, _stopped, _collecting, _restarting, e.TimeStamp)}{ProcessorTime(e.TimeStamp)}");
                    else
                        ProcessorTime(e.TimeStamp);
                    _suspended = default;
                    break;
            }
        }

        private string ProcessorTime(DateTime now)
        {
            using var process = Process.GetCurrentProcess();
            var (user, system) = (process.UserProcessorTime, process.PrivilegedProcessorTime);
            var said = _measured == default ? "" : FormattableString.Invariant(
                $"; processor time in the {(now - _measured).TotalMilliseconds:0} ms since the last pause: {(user - _user).TotalMilliseconds:0} own, {(system - _system).TotalMilliseconds:0} system");
            (_user, _system, _measured) = (user, system, now);
            return said;
        }

        /// <summary>Where a pause's time went, in ms; a step whose event didn't come counts in the next.</summary>
        public static string Split(DateTime began, DateTime stopped, DateTime collecting, DateTime restarting, DateTime ended)
        {
            var last = began;
            double Step(DateTime at)
            {
                if (at < last) // not seen
                    return 0;
                var ms = (at - last).TotalMilliseconds;
                last = at;
                return ms;
            }
            return FormattableString.Invariant($"stopping {Step(stopped):0.0}, preparing {Step(collecting):0.0}, collecting {Step(restarting):0.0}, restarting {Step(ended):0.0}");
        }

        private static string Name(string[] names, int i) => i >= 0 && i < names.Length ? names[i] : i.ToString();
    }
}
