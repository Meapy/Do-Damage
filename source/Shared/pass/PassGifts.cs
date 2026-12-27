using System;
using System.Linq;
using StackExchange.Redis;

namespace Shared.pass
{
    // Pass tiers and XP staff gave an account (the dashboard's player page), waiting in Redis until
    // the world server its player is on puts them on the pass (PassTracker.TakeGift): at once
    // for somebody in the game, else as they next come in. Nothing but that server writes an
    // account's pass. What isn't taken before the season ends goes to the season they next play in.
    public static class PassGifts
    {
        private static RedisKey Key(int accountId) => $"pass.given.{accountId}";

        public static void Add(IDatabase db, int accountId, int tiers, int xp)
        {
            if (tiers < 0 || xp < 0)
                throw new ArgumentOutOfRangeException(tiers < 0 ? nameof(tiers) : nameof(xp));
            var trans = db.CreateTransaction();
            if (tiers > 0)
                _ = trans.HashIncrementAsync(Key(accountId), "tiers", tiers);
            if (xp > 0)
                _ = trans.HashIncrementAsync(Key(accountId), "xp", xp);
            trans.Execute();
        }

        public static (int Tiers, int Xp) Waiting(IDatabase db, int accountId) => Read(db.HashGetAll(Key(accountId)));

        // Whether anything waits, without holding up the caller.
        public static System.Threading.Tasks.Task<bool> AnyAsync(IDatabase db, int accountId) => db.KeyExistsAsync(Key(accountId));

        // What waits, taken off: whoever gets it must put it on the pass. Nobody gets it twice.
        public static (int Tiers, int Xp) Take(IDatabase db, int accountId)
        {
            var trans = db.CreateTransaction();
            var waiting = trans.HashGetAllAsync(Key(accountId));
            _ = trans.KeyDeleteAsync(Key(accountId));
            return trans.Execute() ? Read(waiting.Result) : (0, 0);
        }

        private static (int Tiers, int Xp) Read(HashEntry[] entries)
        {
            int Of(string name) => (int)entries.FirstOrDefault(entry => entry.Name == name).Value;
            return (Of("tiers"), Of("xp"));
        }
    }
}
