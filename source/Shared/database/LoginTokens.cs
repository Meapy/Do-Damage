using StackExchange.Redis;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Shared.database
{
    /// <summary>
    /// Sign-in tokens: what a client keeps for "Remember me" in place of the password, so the
    /// password itself is never written to the player's device. The account server makes one for
    /// a password (/account/token), and it then does wherever the password does (the account
    /// server's requests, the world server's Hello) except to change the password or make another
    /// token. Changing the password ends every token of the account; signing out ends that one.
    ///
    /// A token is <see cref="Prefix"/> and 32 random bytes in base64url. Redis keeps only its
    /// SHA-256, in the hash loginTokens.&lt;account id&gt; (hash in hex to the Unix time it was
    /// last used); a token unused for <see cref="Life"/> is dropped when next seen, and an account
    /// keeps its <see cref="MaxPerAccount"/> most recently used. The hash itself expires
    /// <see cref="Life"/> after its last use.
    /// </summary>
    public static class LoginTokens
    {
        public const string Prefix = "bsk1.";
        public static readonly TimeSpan Life = TimeSpan.FromDays(90);
        public const int MaxPerAccount = 20;

        // A token's last use is written again only when it's older than this: one write a day
        // rather than one a request.
        private static readonly TimeSpan TouchEvery = TimeSpan.FromDays(1);

        // 32 bytes in base64url, without padding
        private const int TokenChars = 43;

        public static string Key(int accountId) => $"loginTokens.{accountId}";

        /// <summary>Whether this could be a token (a password could look like one too: checking it is what tells).</summary>
        public static bool LooksLikeToken(string text) =>
            text != null && text.Length == Prefix.Length + TokenChars && text.StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>A new token for the account.</summary>
        public static string Issue(IDatabase db, int accountId, DateTime now)
        {
            var token = Prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var key = Key(accountId);
            db.HashSet(key, Hash(token), Unix(now));
            db.KeyExpire(key, Life);
            Trim(db, key, now);
            return token;
        }

        /// <summary>Whether the token is one of the account's, still in use.</summary>
        public static bool Check(IDatabase db, int accountId, string token, DateTime now)
        {
            if (!LooksLikeToken(token))
                return false;
            var key = Key(accountId);
            var field = Hash(token);
            var last = db.HashGet(key, field);
            if (last.IsNull || !long.TryParse(last, out var usedAt))
                return false;
            var since = Unix(now) - usedAt;
            if (since > (long)Life.TotalSeconds)
            {
                db.HashDelete(key, field, CommandFlags.FireAndForget);
                return false;
            }
            if (since > (long)TouchEvery.TotalSeconds)
            {
                db.HashSet(key, field, Unix(now), flags: CommandFlags.FireAndForget);
                db.KeyExpire(key, Life, CommandFlags.FireAndForget);
            }
            return true;
        }

        /// <summary>Ends one token (the client signing out).</summary>
        public static void Forget(IDatabase db, int accountId, string token)
        {
            if (LooksLikeToken(token))
                db.HashDelete(Key(accountId), Hash(token));
        }

        /// <summary>Ends every token of the account (its password changed).</summary>
        public static void ForgetAll(IDatabase db, int accountId) => db.KeyDelete(Key(accountId));

        /// <summary>How many tokens the account has (tests, the staff).</summary>
        public static long Count(IDatabase db, int accountId) => db.HashLength(Key(accountId));

        // Drops the tokens unused past Life and, beyond MaxPerAccount, the least recently used.
        private static void Trim(IDatabase db, string key, DateTime now)
        {
            var entries = db.HashGetAll(key);
            if (entries.Length <= MaxPerAccount)
                return;
            var cutoff = Unix(now) - (long)Life.TotalSeconds;
            var byUse = entries
                .Select(e => (field: e.Name, at: long.TryParse(e.Value, out var at) ? at : 0))
                .OrderByDescending(e => e.at)
                .ToList();
            var drop = byUse.Where((e, i) => i >= MaxPerAccount || e.at < cutoff).Select(e => e.field).ToArray();
            if (drop.Length > 0)
                db.HashDelete(key, drop);
        }

        private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private static long Unix(DateTime time) => new DateTimeOffset(time.ToUniversalTime()).ToUnixTimeSeconds();
    }
}
