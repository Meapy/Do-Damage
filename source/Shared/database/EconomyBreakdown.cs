using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.database
{
    /// <summary>What one account earned or spent on one thing on a day. Flow: "fame.earned", "gold.spent" and so on.</summary>
    public readonly record struct EconomyEntry(DateTime Day, int AccountId, string Flow, string Source, long Amount);

    public sealed record EconomyPlayer(int AccountId, long Amount, (string Source, long Amount)[] Sources, int MoreSources);

    /// <summary>Total and Players count everybody, Top only those who moved most.</summary>
    public sealed record EconomyShare(long Total, int Players, EconomyPlayer[] Top);

    /// <summary>Who is behind the staff dashboard's fame and gold.</summary>
    public static class EconomyBreakdown
    {
        /// <summary>Per flow, the accounts that moved most, each with what on, most first.</summary>
        public static Dictionary<string, EconomyShare> ByFlow(IEnumerable<EconomyEntry> entries, int players, int sources) =>
            entries.GroupBy(entry => entry.Flow).ToDictionary(flow => flow.Key, flow => Share(flow, players, sources));

        /// <summary>Per flow and source ("fame.spent.marketplace"), the accounts that moved most.</summary>
        public static Dictionary<string, EconomyShare> BySource(IEnumerable<EconomyEntry> entries, int players) =>
            entries.GroupBy(entry => $"{entry.Flow}.{entry.Source}").ToDictionary(source => source.Key, source => Share(source, players, 1));

        private static EconomyShare Share(IEnumerable<EconomyEntry> entries, int players, int sources)
        {
            var accounts = entries.GroupBy(entry => entry.AccountId).Select(account =>
            {
                var by = account.GroupBy(entry => entry.Source)
                    .Select(source => (Source: source.Key, Amount: source.Sum(entry => entry.Amount)))
                    .OrderByDescending(source => source.Amount).ThenBy(source => source.Source, StringComparer.Ordinal)
                    .ToArray();
                return new EconomyPlayer(account.Key, by.Sum(source => source.Amount), by.Take(sources).ToArray(), Math.Max(0, by.Length - sources));
            }).OrderByDescending(account => account.Amount).ThenBy(account => account.AccountId).ToArray();
            return new EconomyShare(accounts.Sum(account => account.Amount), accounts.Length, accounts.Take(players).ToArray());
        }
    }
}
