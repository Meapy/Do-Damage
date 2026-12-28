using System;
using System.Collections.Generic;
using System.Linq;
using StackExchange.Redis;

namespace Shared.database
{
    /// <summary>A country, by its two-letter code (null when it isn't known), and how many who last came
    /// into the game from there played in the window, and how many of them are in it now.</summary>
    public sealed record StaffCountry(string Code, int Players, int Online)
    {
        private const int Batch = 500;

        /// <summary>
        /// Where those who played since `since` (or are in `online` now) play from, the most first and those
        /// not known last: an account's lastSignInCountry, which the world server looks up from the address
        /// as they come in. Nobody's address is read. `leaveOut` aren't counted.
        /// </summary>
        public static StaffCountry[] Since(IDatabase database, DateTime since, IReadOnlyCollection<int> online, IReadOnlyCollection<int> leaveOut)
        {
            var from = new DateTimeOffset(since).ToUnixTimeSeconds();
            var now = online.ToHashSet();
            var skip = leaveOut.ToHashSet();
            var played = new List<(string Code, bool Online)>();
            foreach (var some in Enumerable.Range(1, Math.Max(0, (int)database.StringGet("nextAccId"))).Where(id => !skip.Contains(id)).Chunk(Batch))
            {
                var batch = database.CreateBatch();
                var reads = some.Select(id => (Id: id, Fields: batch.HashGetAsync($"account.{id}", new RedisValue[] { "lastSeen", "lastSignInCountry" }))).ToArray();
                batch.Execute();
                foreach (var (id, fields) in reads)
                {
                    var f = fields.Result;
                    if (now.Contains(id) || f[0].TryParse(out long seen) && seen >= from)
                        played.Add((f[1].IsNullOrEmpty ? null : f[1].ToString(), now.Contains(id)));
                }
            }
            return played.GroupBy(player => player.Code)
                .Select(group => new StaffCountry(group.Key, group.Count(), group.Count(player => player.Online)))
                .OrderBy(country => country.Code == null).ThenByDescending(country => country.Players)
                .ThenByDescending(country => country.Online).ThenBy(country => country.Code, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
