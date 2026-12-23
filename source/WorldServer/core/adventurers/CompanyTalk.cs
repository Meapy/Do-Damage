using System;
using System.Collections.Generic;
using System.Linq;

namespace WorldServer.core.adventurers
{
    /// <summary>When one of them may say something as they speak only now and then: at most one
    /// balloon (or a line and its answer) every CompanyRules.SpeakEveryS in a world, to someone who
    /// isn't fighting, and nobody the same line twice running.</summary>
    public sealed class CompanyTalk
    {
        private float _quiet = 10, _lately;
        private readonly Dictionary<int, string> _last = new Dictionary<int, string>();

        public void Tick(float dt)
        {
            _quiet -= dt;
            _lately -= dt;
        }

        public bool Ready => _quiet <= 0;

        /// <summary>`about`: what a line's {0} is, an event's name. `now`: there's a reason for it (a boss,
        /// somebody nearly dead), so in the middle of a fight too.</summary>
        public bool Say(Adventurer speaker, CompanyLines.When when, string about = null, bool now = false)
        {
            if (now ? _lately > 0 || !speaker.Heard() : !Ready || !speaker.Audience())
                return false;
            var lines = CompanyLines.Of(speaker.Who, when);
            _last.TryGetValue(speaker.Who, out var last);
            var line = lines.Where(l => l != last || lines.Length == 1).OrderBy(_ => Random.Shared.Next()).First();
            _last[speaker.Who] = line;
            speaker.Say(about == null ? line : string.Format(line, about));
            Spoken();
            return true;
        }

        /// <summary>A line and a friend's answer, if both are there to say them.</summary>
        public bool Chat(Adventurer one, Adventurer other)
        {
            if (!Ready || !one.Audience())
                return false;
            var talks = CompanyLines.Between(one.Who, other.Who);
            if (talks.Length == 0)
                return false;
            var (line, answer) = talks[Random.Shared.Next(talks.Length)];
            one.Say(line);
            one.World.StartNewTimer(2600, (w, t) => other.Say(answer));
            Spoken();
            return true;
        }

        private void Spoken()
        {
            _quiet = CompanyRules.SpeakEveryS + (float)Random.Shared.NextDouble() * 25;
            _lately = 6;
        }
    }
}
