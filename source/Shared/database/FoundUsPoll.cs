using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using StackExchange.Redis;

namespace Shared.database
{
    /// <summary>One of the poll's answers and how many gave it: ever, and in the window asked for.</summary>
    public sealed record FoundUsCount(string Id, string Label, int Players, int Recent);

    /// <summary>
    /// "How did you find Do Damage?": asked in the Nexus by the Rust client's small card (foundus.rs),
    /// answered once an account (/foundus), counted on the staff dashboard. The hash `poll.foundUs`
    /// has an account's answer and when it gave it ("youtube|1798416000").
    /// </summary>
    public static class FoundUsPoll
    {
        public const string Key = "poll.foundUs";

        /// <summary>The card closed without an answer: kept as one, so they're never asked again.</summary>
        public const string Skipped = "skip";

        /// <summary>Somebody who let the card pass, neither answering nor closing it, is asked again after this.</summary>
        public static readonly TimeSpan AskAgainAfter = TimeSpan.FromDays(1);

        /// <summary>The answers, in the card's order: the same ids as foundus.rs has.</summary>
        public static readonly (string Id, string Label)[] Options =
        {
            ("realmdex-site", "RealmDex website"),
            ("realmdex-discord", "RealmDex Discord"),
            ("youtube", "YouTube"),
            ("instagram-facebook", "Instagram / Facebook"),
            ("tiktok", "TikTok"),
            ("google", "Google"),
            ("reddit", "Reddit"),
            ("friends", "Friends"),
            ("other", "Other")
        };

        private static string AskedKey(int accountId) => $"poll.foundUs.asked.{accountId}";

        /// <summary>
        /// Whether to ask the account now: it never answered or closed the card, and wasn't asked in the
        /// last AskAgainAfter (from now it counts as asked). The world server asks this as a player
        /// enters the Nexus.
        /// </summary>
        public static bool ToAsk(IDatabase db, int accountId) =>
            accountId > 0 && !db.HashExists(Key, accountId) &&
            db.StringSet(AskedKey(accountId), 1, AskAgainAfter, When.NotExists);

        /// <summary>Keeps an account's answer (or Skipped). False if it isn't one, or they gave one before: the first stays.</summary>
        public static bool Answer(IDatabase db, int accountId, string answer, DateTime now)
        {
            if (accountId <= 0 || answer != Skipped && Options.All(option => option.Id != answer))
                return false;
            var at = new DateTimeOffset(now.ToUniversalTime()).ToUnixTimeSeconds();
            if (!db.HashSet(Key, accountId, $"{answer}|{at.ToString(CultureInfo.InvariantCulture)}", When.NotExists))
                return false;
            db.KeyDelete(AskedKey(accountId), CommandFlags.FireAndForget);
            return true;
        }

        // every account's answer and when it gave it (unix seconds, 0 when that isn't known), but `leaveOut`'s
        private static IEnumerable<(int AccountId, string Answer, long At)> Given(IDatabase db, IReadOnlyCollection<int> leaveOut)
        {
            var skip = leaveOut.ToHashSet();
            foreach (var entry in db.HashGetAll(Key))
            {
                if (!entry.Name.TryParse(out int id) || skip.Contains(id))
                    continue;
                var parts = entry.Value.ToString().Split('|');
                yield return (id, parts[0], parts.Length > 1 && long.TryParse(parts[1], out var at) ? at : 0);
            }
        }

        /// <summary>Who gave an answer and when (null when that isn't known), the latest first, without `leaveOut`.</summary>
        public static (int AccountId, DateTime? At)[] Who(IDatabase db, string answer, IReadOnlyCollection<int> leaveOut) =>
            Given(db, leaveOut).Where(entry => entry.Answer == answer)
                .OrderByDescending(entry => entry.At).ThenByDescending(entry => entry.AccountId)
                .Select(entry => (entry.AccountId, entry.At > 0 ? DateTimeOffset.FromUnixTimeSeconds(entry.At).UtcDateTime : (DateTime?)null))
                .ToArray();

        /// <summary>Every answer with how many gave it, ever and since `since`, in the card's order; and how
        /// many closed the card instead. `leaveOut` aren't counted.</summary>
        public static (FoundUsCount[] Answers, int Skipped) Read(IDatabase db, DateTime since, IReadOnlyCollection<int> leaveOut)
        {
            var from = new DateTimeOffset(since.ToUniversalTime()).ToUnixTimeSeconds();
            var given = Given(db, leaveOut).ToLookup(entry => entry.Answer, entry => entry.At);
            return (Options.Select(option => new FoundUsCount(option.Id, option.Label, given[option.Id].Count(), given[option.Id].Count(at => at >= from))).ToArray(),
                given[Skipped].Count());
        }
    }
}
