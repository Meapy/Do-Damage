using System;
using Shared.database.account;
using StackExchange.Redis;

namespace Shared.database
{
    /// <summary>
    /// Who can't talk: the key mutes.. is by address, as an account is made in a moment, so everyone
    /// playing from there is muted together, but never an admin. It ends by itself when the key runs
    /// out. Whoever sets or lifts one tells the world servers (Channel.Mute), which hold it for the
    /// players they have (WorldServer MuteNews).
    /// </summary>
    public static class Mutes
    {
        /// <summary>The longest one that ends by itself, a year.</summary>
        public const int MaxMinutes = 525600;

        /// <summary>Until when somebody muted for good is.</summary>
        public static readonly DateTime Forever = DateTime.MaxValue;

        private static RedisKey Key(string ip) => $"mutes:{ip}";

        /// <summary>Why this account can't be muted, or null when it can.</summary>
        public static string Refusal(DbAccount account)
        {
            if (account == null || account.IsNull)
                return "Account not found!";
            if (account.IsAdmin)
                return "Admins can't be muted.";
            return string.IsNullOrEmpty(account.IP) ? "They haven't been in the game yet, so there's no address to mute." : null;
        }

        /// <summary>Mutes an address for so many minutes, 0 until it's lifted; until when that is.</summary>
        public static DateTime Set(IDatabase db, string ip, int minutes, DateTime now)
        {
            if (string.IsNullOrEmpty(ip))
                throw new ArgumentException("no address", nameof(ip));
            if (minutes < 0 || minutes > MaxMinutes)
                throw new ArgumentOutOfRangeException(nameof(minutes));
            db.StringSet(Key(ip), "", minutes == 0 ? null : TimeSpan.FromMinutes(minutes));
            return minutes == 0 ? Forever : now.AddMinutes(minutes);
        }

        /// <summary>Lifts an address's mute; whether there was one.</summary>
        public static bool Lift(IDatabase db, string ip) => !string.IsNullOrEmpty(ip) && db.KeyDelete(Key(ip));

        /// <summary>Until when an address is muted, or null when it isn't.</summary>
        public static DateTime? Until(IDatabase db, string ip, DateTime now)
        {
            if (string.IsNullOrEmpty(ip) || !db.KeyExists(Key(ip)))
                return null;
            return db.KeyTimeToLive(Key(ip)) is { } left ? now + left : Forever;
        }

        /// <summary>How long, in words: "for 10 minutes", or "until it's lifted" for 0.</summary>
        public static string InWords(int minutes)
        {
            if (minutes == 0)
                return "until it's lifted";
            var (count, unit) = minutes % 1440 == 0 ? (minutes / 1440, "day") : minutes % 60 == 0 ? (minutes / 60, "hour") : (minutes, "minute");
            return $"for {count} {unit}{(count == 1 ? "" : "s")}";
        }
    }
}
