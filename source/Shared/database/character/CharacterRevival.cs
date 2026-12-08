using System;
using Shared.database.account;
using StackExchange.Redis;

namespace Shared.database.character
{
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
            return transaction.Execute();
        }
    }
}
