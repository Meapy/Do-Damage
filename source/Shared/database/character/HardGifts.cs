using System;
using System.Collections.Generic;
using System.Linq;
using Shared.database.account;
using StackExchange.Redis;

namespace Shared.database.character
{
    /// <summary>
    /// The rewards a Hard Mode character earned itself (quests, the Warcaller's goals), by item type,
    /// waiting on the character (<see cref="DbChar.HardGifts"/>) for its reward chest in the vault, as
    /// the account's wait in its Gift Chest (<see cref="DbAccount.Gifts"/>), which it can't open. Every
    /// change is conditional on what was read, so two at once never lose a reward. When the character
    /// dies or is deleted, what's left goes to the account's Gift Chest.
    /// </summary>
    public static class HardGifts
    {
        public const string Field = "hardGifts";
        private const int Tries = 8;

        /// <summary>Adds rewards. False: the character is gone or dead, and nothing was added.</summary>
        public static bool Add(IDatabase db, DbChar character, IReadOnlyCollection<ushort> items)
        {
            if (items.Count == 0)
                return true;
            var alive = "alive." + character.Account.AccountId;
            var id = BitConverter.GetBytes(character.CharId);
            for (var i = 0; i < Tries && db.SetContains(alive, id); i++)
            {
                var had = db.HashGet(character.Key, Field);
                var transaction = db.CreateTransaction();
                transaction.AddCondition(Condition.SetContains(alive, id));
                Set(transaction, character.Key, Field, had, Types(had).Concat(items));
                if (transaction.Execute())
                {
                    character.Reload(Field);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Takes one of an item out, as part of the transaction that puts it elsewhere. False: it isn't there.</summary>
        public static bool Remove(IDatabase db, ITransaction transaction, DbChar character, ushort item)
        {
            var had = db.HashGet(character.Key, Field);
            var left = Types(had);
            if (!left.Remove(item))
                return false;
            Set(transaction, character.Key, Field, had, left);
            return true;
        }

        /// <summary>Moves what's left to the account's Gift Chest; how many items that was.</summary>
        public static int Free(IDatabase db, DbAccount account, int charId)
        {
            var key = $"char.{account.AccountId}.{charId}";
            for (var i = 0; i < Tries; i++)
            {
                var had = db.HashGet(key, Field);
                var items = Types(had);
                if (items.Count == 0)
                    return 0;
                var gifts = db.HashGet(account.Key, "gifts");
                var transaction = db.CreateTransaction();
                Set(transaction, key, Field, had, Array.Empty<ushort>());
                Set(transaction, account.Key, "gifts", gifts, Types(gifts).Concat(items));
                if (!transaction.Execute())
                    continue;
                account.Reload("gifts");
                return items.Count;
            }
            throw new InvalidOperationException($"{key}: its rewards keep changing, so they couldn't be moved to the Gift Chest.");
        }

        private static List<ushort> Types(RedisValue value) =>
            ((byte[])value ?? Array.Empty<byte>()).Chunk(2).Select(b => BitConverter.ToUInt16(b)).ToList();

        private static void Set(ITransaction transaction, RedisKey key, string field, RedisValue had, IEnumerable<ushort> items)
        {
            transaction.AddCondition(had.IsNull ? Condition.HashNotExists(key, field) : Condition.HashEqual(key, field, had));
            var bytes = items.SelectMany(BitConverter.GetBytes).ToArray();
            if (bytes.Length == 0)
                transaction.HashDeleteAsync(key, field);
            else
                transaction.HashSetAsync(key, field, bytes);
        }
    }
}
