using System;
using System.Collections.Generic;
using StackExchange.Redis;

namespace Shared.database
{
    /// <summary>
    /// Since when somebody has been in the game (Redis `online.since.&lt;account&gt;`, Unix seconds), for the
    /// staff dashboard. Each world is a connection of its own, and an update moves everyone to another
    /// world server, so it's kept in Redis: the world server they're on renews it, and it runs out a
    /// minute or two after they've gone. Back sooner than that, they go on where they were.
    /// </summary>
    public static class PlaySession
    {
        public static readonly TimeSpan Kept = TimeSpan.FromMinutes(2);
        public static readonly TimeSpan RenewEvery = TimeSpan.FromSeconds(30);

        public static string Key(int accountId) => $"online.since.{accountId}";

        /// <summary>Somebody connects to a world: since when they've been on, this moment if they weren't.</summary>
        public static long Begin(IDatabase db, int accountId, DateTime utcNow)
        {
            var now = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
            db.StringSet(Key(accountId), now, Kept, When.NotExists);
            var since = db.StringGet(Key(accountId));
            Renew(db, new[] { accountId });
            return since.TryParse(out long started) ? started : now;
        }

        /// <summary>These are still in the game. Doesn't wait for Redis.</summary>
        public static void Renew(IDatabase db, IEnumerable<int> accountIds)
        {
            foreach (var id in accountIds)
                db.KeyExpire(Key(id), Kept, CommandFlags.FireAndForget);
        }
    }
}
