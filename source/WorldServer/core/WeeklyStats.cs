using NLog;
using Shared.database.leaderboard;
using StackExchange.Redis;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;

namespace WorldServer.core
{
    // The server's week, for the Herald in the Nexus (DbWeeklyStats): counted here as it happens,
    // from any world thread, and added to Redis every FlushSeconds and when the server stops, so a
    // kill costs nothing more than a dictionary increment.
    public static class WeeklyStats
    {
        private const int FlushSeconds = 30;

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly ConcurrentDictionary<string, long> Counts = new ConcurrentDictionary<string, long>();
        private static readonly ConcurrentDictionary<ushort, long> Kills = new ConcurrentDictionary<ushort, long>();
        private static readonly ConcurrentDictionary<DateTime, ActiveDay> ActiveAccounts = new ConcurrentDictionary<DateTime, ActiveDay>();
        private static IDatabase _db;
        private static Timer _timer;

        private sealed class ActiveDay
        {
            public readonly ConcurrentDictionary<int, byte> Seen = new ConcurrentDictionary<int, byte>();
            public readonly ConcurrentDictionary<int, byte> Pending = new ConcurrentDictionary<int, byte>();
        }

        public static void Start(IDatabase db)
        {
            _db = db;
            _timer = new Timer(_ => Flush(), null, TimeSpan.FromSeconds(FlushSeconds), TimeSpan.FromSeconds(FlushSeconds));
        }

        public static void Count(string stat, long n = 1) => Counts.AddOrUpdate(stat, n, (_, v) => v + n);

        // A player's own doing: an admin's (commands, tests) would skew the week and the staff dashboard.
        public static void Count(objects.Player player, string stat, long n = 1)
        {
            if (player?.IsAdmin != true)
                Count(stat, n);
        }

        public static void Killed(ushort type) => Kills.AddOrUpdate(type, 1, (_, v) => v + 1);

        public static void Active(int accountId)
        {
            if (accountId > 0)
            {
                var day = ActiveAccounts.GetOrAdd(DateTime.UtcNow.Date, _ => new ActiveDay());
                if (day.Seen.TryAdd(accountId, 0))
                    day.Pending.TryAdd(accountId, 0);
            }
        }

        public static void Stop()
        {
            _timer?.Dispose();
            _timer = null;
            Flush();
        }

        private static void Flush()
        {
            if (_db == null)
                return;
            var counts = Take(Counts);
            var kills = Take(Kills);
            var activeAccounts = TakeActiveAccounts();
            if (counts.Count == 0 && kills.Count == 0 && activeAccounts.Length == 0)
                return;
            try
            {
                if (counts.Count != 0 || kills.Count != 0)
                    DbWeeklyStats.Add(_db, counts, kills);
                foreach (var (date, accounts) in activeAccounts)
                    DbWeeklyStats.AddActiveAccounts(_db, date, accounts);
            }
            catch (Exception e)
            {
                foreach (var (date, accounts) in activeAccounts)
                {
                    var day = ActiveAccounts.GetOrAdd(date, _ => new ActiveDay());
                    foreach (var accountId in accounts)
                        day.Pending.TryAdd(accountId, 0);
                }
                Log.Warn(e, "Weekly stats: couldn't save this batch");
            }
        }

        // what's been counted, taken out (anything counted meanwhile waits for the next flush)
        private static System.Collections.Generic.Dictionary<T, long> Take<T>(ConcurrentDictionary<T, long> from)
        {
            var taken = new System.Collections.Generic.Dictionary<T, long>();
            foreach (var key in from.Keys.ToList())
                if (from.TryRemove(key, out var n) && n != 0)
                    taken[key] = n;
            return taken;
        }

        private static (DateTime Date, int[] Accounts)[] TakeActiveAccounts()
        {
            var taken = new System.Collections.Generic.List<(DateTime Date, int[] Accounts)>();
            var yesterday = DateTime.UtcNow.Date.AddDays(-1);
            foreach (var (date, day) in ActiveAccounts.ToArray())
            {
                var accounts = new System.Collections.Generic.List<int>();
                foreach (var accountId in day.Pending.Keys.ToList())
                    if (day.Pending.TryRemove(accountId, out _))
                        accounts.Add(accountId);
                if (accounts.Count != 0)
                    taken.Add((date, accounts.ToArray()));
                if (date < yesterday && day.Pending.IsEmpty)
                    ActiveAccounts.TryRemove(date, out _);
            }
            return taken.ToArray();
        }
    }
}
