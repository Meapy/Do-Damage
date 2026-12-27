using System;
using System.Linq;
using Shared.database.account;
using Shared.database.leaderboard;
using StackExchange.Redis;

namespace Shared.database.character
{
    /// <summary>
    /// Brings a dead character back to its account's living ones. Its death goes from the graveyard
    /// (<c>dead.&lt;account&gt;</c>) and the Legends: every board and Recent Deaths, which the
    /// Scrying Glass's Replays tab lists too. The death's own record (<see cref="DbDeath"/>) and
    /// its replay stay in Redis, listed nowhere.
    /// </summary>
    public static class CharacterRevival
    {
        public static bool TryRevive(IDatabase db, DbAccount account, DbChar character, string lockToken)
        {
            if (db == null || account == null || account.IsNull || character == null || character.IsNull ||
                character.Account.AccountId != account.AccountId || !character.Dead || string.IsNullOrEmpty(lockToken))
                return false;

            var charId = BitConverter.GetBytes(character.CharId);
            var aliveKey = "alive." + account.AccountId;
            if (db.SetContains(aliveKey, charId))
                return false;

            var stats = character.Stats;
            character.Dead = false;
            character.Health = Math.Max(1, stats != null && stats.Length > 0 ? stats[0] : 1);
            character.MP = Math.Max(0, stats != null && stats.Length > 1 ? stats[1] : 0);

            var transaction = db.CreateTransaction();
            transaction.AddCondition(Condition.StringEqual($"lock:{account.AccountId}", lockToken));
            character.FlushAsync(transaction);
            transaction.SetAddAsync(aliveKey, charId);
            transaction.ListRemoveAsync("dead." + account.AccountId, charId);
            ForgetDeath(db, transaction, account.AccountId, character.CharId);
            return transaction.Execute();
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
