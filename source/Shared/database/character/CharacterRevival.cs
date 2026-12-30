using System;
using System.Linq;
using Shared.database.account;
using Shared.database.leaderboard;
using Shared.resources;
using StackExchange.Redis;

namespace Shared.database.character
{
    /// <summary>
    /// Brings a dead character back to its account's living ones. Its death goes from the graveyard
    /// (<c>dead.&lt;account&gt;</c>) and the Legends: every board and Recent Deaths, which the
    /// Scrying Glass's Replays tab lists too. The death's own record (<see cref="DbDeath"/>) and
    /// its replay stay in Redis, listed nowhere. The first revival leaves the account the fame the
    /// death paid; every later one takes it back.
    /// </summary>
    public static class CharacterRevival
    {
        /// <summary>The source of the fame a revival takes back (<see cref="AdminAnalytics"/>).</summary>
        public const string FameSource = "revival";

        /// <summary>The fame reviving this dead character takes back: its last death's, but for its first revival.</summary>
        public static int FameOwed(DbChar character) => character.Revivals > 0 ? Math.Max(0, character.FinalFame) : 0;

        public static bool TryRevive(IDatabase db, DbAccount account, DbChar character, string lockToken) =>
            TryRevive(db, account, character, lockToken, out _);

        /// <param name="fameTaken">What came off the account's fame: less than owed when it has spent it, as fame doesn't go below 0.</param>
        public static bool TryRevive(IDatabase db, DbAccount account, DbChar character, string lockToken, out int fameTaken)
        {
            fameTaken = 0;
            if (db == null || account == null || account.IsNull || character == null || character.IsNull ||
                character.Account.AccountId != account.AccountId || !character.Dead || string.IsNullOrEmpty(lockToken))
                return false;

            var charId = BitConverter.GetBytes(character.CharId);
            var aliveKey = "alive." + account.AccountId;
            if (db.SetContains(aliveKey, charId))
                return false;

            var owed = FameOwed(character);
            var stats = character.Stats;
            character.Dead = false;
            character.Revivals++;
            character.Health = Math.Max(1, stats != null && stats.Length > 0 ? stats[0] : 1);
            character.MP = Math.Max(0, stats != null && stats.Length > 1 ? stats[1] : 0);

            var transaction = db.CreateTransaction();
            transaction.AddCondition(Condition.StringEqual($"lock:{account.AccountId}", lockToken));
            character.FlushAsync(transaction);
            transaction.SetAddAsync(aliveKey, charId);
            transaction.ListRemoveAsync("dead." + account.AccountId, charId);
            ForgetDeath(db, transaction, account.AccountId, character.CharId);
            var taken = owed > 0 ? TakeFame(db, transaction, account, owed) : 0;
            if (!transaction.Execute())
                return false;
            fameTaken = taken;
            return true;
        }

        // Off the fame to spend and the lifetime total, neither below 0: refused if either changes meanwhile.
        private static int TakeFame(IDatabase db, ITransaction transaction, DbAccount account, int owed)
        {
            int Take(string field)
            {
                var had = db.HashGet(account.Key, field);
                transaction.AddCondition(had.IsNull ? Condition.HashNotExists(account.Key, field) : Condition.HashEqual(account.Key, field, had));
                var take = Math.Min(owed, Math.Max(0, (int)had));
                if (take > 0)
                    transaction.HashDecrementAsync(account.Key, field, take);
                return take;
            }

            Take("totalFame");
            var taken = Take("fame");
            AdminAnalytics.RecordCurrency(transaction, account.AccountId, CurrencyType.Fame, -taken, FameSource);
            return taken;
        }

        /// <summary>
        /// Takes characters revived before revivals did it themselves (2.7.10) off the Legends: those
        /// listed there that are among their account's living. Returns how many there were.
        /// </summary>
        public static int ForgetRevived(IDatabase db)
        {
            var revived = DbLegend.All(db).Select(e => (e.AccId, e.ChrId))
                .Concat(DbRecentDeaths.Get(db, DbRecentDeaths.Max).Select(d => (AccId: d.AccountId, ChrId: d.CharId)))
                .Distinct()
                .Where(e => db.SetContains("alive." + e.AccId, BitConverter.GetBytes(e.ChrId)))
                .ToArray();
            foreach (var (accId, chrId) in revived)
            {
                var transaction = db.CreateTransaction();
                // it may be dying again on a world server this very moment
                transaction.AddCondition(Condition.SetContains("alive." + accId, BitConverter.GetBytes(chrId)));
                ForgetDeath(db, transaction, accId, chrId);
                transaction.Execute();
            }
            return revived.Length;
        }

        private static void ForgetDeath(IDatabase db, ITransaction transaction, int accountId, int charId)
        {
            DbLegend.Remove(transaction, accountId, charId);
            DbRecentDeaths.Remove(db, transaction, accountId, charId);
        }
    }
}
