using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using StackExchange.Redis;

namespace Shared.database
{
    /// <summary>One line of the game's chat, as the staff dashboard's Chat tab shows it. Never an IP.</summary>
    public sealed class ChatLine
    {
        /// <summary>Its place in the archive (ChatArchive gives it): later lines have higher ones.</summary>
        public long Id;
        /// <summary>When it was said, Unix milliseconds.</summary>
        public long At;
        /// <summary>One of <see cref="ChatLog.Channels"/>.</summary>
        public string Channel;
        public int From;
        public string Name;
        /// <summary>Who a PM or a Scrying Glass line is to.</summary>
        public int To;
        public string ToName;
        /// <summary>The guild or party it was said in.</summary>
        public int Group;
        public string GroupName;
        public string World;
        public string Server;
        public string Text;
        /// <summary>Written on the dashboard, not in the game.</summary>
        public bool Dashboard;
    }

    /// <summary>
    /// The chat on its way from the world servers to the account server, for the dashboard: whoever
    /// sends a line puts it at the end of the Redis list chat.queue, and the account server takes
    /// them off every second (ChatArchive). They're not kept in Redis, as its backups are kept for
    /// good. The list is cut at <see cref="MaxQueued"/>, in case nothing takes them.
    /// chat.answer.&lt;staff&gt;.&lt;player&gt; lets that player answer a PM sent on the dashboard
    /// while its sender isn't in the game.
    /// </summary>
    public static class ChatLog
    {
        public const string QueueKey = "chat.queue";
        public const int MaxQueued = 5000;
        public static readonly TimeSpan AnswerFor = TimeSpan.FromHours(24);

        public const string Local = "local", All = "all", Guild = "guild", Party = "party", Tell = "pm", Glass = "glass", Help = "help";
        public static readonly string[] Channels = { Local, All, Guild, Party, Tell, Glass, Help };

        private static string AnswerKey(int staff, int player) => $"chat.answer.{staff}.{player}";

        /// <summary>Records a line, without waiting for Redis (the world servers' threads call it).</summary>
        public static void Add(IDatabase db, ChatLine line)
        {
            if (line.At == 0)
                line.At = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            db.ListRightPush(QueueKey, JsonConvert.SerializeObject(line, Compact), flags: CommandFlags.FireAndForget);
            db.ListTrim(QueueKey, -MaxQueued, -1, CommandFlags.FireAndForget);
        }

        /// <summary>Takes every waiting line, oldest first; each goes to one caller only.</summary>
        public static List<ChatLine> Take(IDatabase db)
        {
            var tran = db.CreateTransaction();
            var waiting = tran.ListRangeAsync(QueueKey);
            _ = tran.KeyDeleteAsync(QueueKey);
            return tran.Execute() ? waiting.Result.Select(value => Parse(value)).Where(line => line != null).ToList() : new List<ChatLine>();
        }

        public static void LetAnswer(IDatabase db, int staff, int player) => db.StringSet(AnswerKey(staff, player), 1, AnswerFor);

        /// <summary>Whether this player may answer that member of staff, who may be out of the game.</summary>
        public static bool MayAnswer(IDatabase db, int staff, int player) => db.KeyExists(AnswerKey(staff, player));

        internal static readonly JsonSerializerSettings Compact = new() { DefaultValueHandling = DefaultValueHandling.Ignore };

        internal static ChatLine Parse(string json)
        {
            try { return JsonConvert.DeserializeObject<ChatLine>(json); }
            catch (JsonException) { return null; }
        }
    }
}
