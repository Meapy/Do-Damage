using System;
using System.Text.RegularExpressions;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    partial class Player
    {
        // letters and digits of any script: with only a-z kept, every line in Korean or Russian came
        // out empty, so each looked like the last and quick chat was dropped as spam
        private static readonly Regex _nonAlphaNum = new Regex(@"[^\p{L}\p{M}\p{Nd} ]", RegexOptions.CultureInvariant);
        private static readonly Regex _repetition = new Regex("(.)(?<=\\1\\1)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private string _lastMessage = "";
        private int _lastMessageDeviation = int.MaxValue;
        private long _lastMessageTime = 0;
        private bool _spam = false;

        public static int LengthThreshold(int length) => length > 4 ? 3 : 0;

        public static int LevenshteinDistance(string s, string t)
        {
            var n = s.Length;
            var m = t.Length;
            var d = new int[n + 1, m + 1];

            if (n == 0)
                return m;

            if (m == 0)
                return n;

            for (var i = 0; i <= n; d[i, 0] = i++) ;
            for (var j = 0; j <= m; d[0, j] = j++) ;

            for (var i = 1; i <= n; i++)
                for (var j = 1; j <= m; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + ((t[j - 1] == s[i - 1]) ? 0 : 1));

            return d[n, m];
        }

        /// <summary>A line as it's compared with the last one: its letters and digits, a
        /// repeated letter once.</summary>
        internal static string ForComparing(string message) =>
            _repetition.Replace(_nonAlphaNum.Replace(message, "").ToLowerInvariant(), "");

        public bool CompareAndCheckSpam(string message, long time)
        {
            if (time - _lastMessageTime < 500)
            {
                _lastMessageTime = time;

                if (_spam)
                    return true;
                else
                {
                    _spam = true;
                    return false;
                }
            }

            var strippedMessage = ForComparing(message);

            if (time - _lastMessageTime > 10000)
            {
                _lastMessageDeviation = LevenshteinDistance(_lastMessage, strippedMessage);
                _lastMessageTime = time;
                _lastMessage = strippedMessage;
                _spam = false;
                return false;
            }
            else
            {
                var deviation = LevenshteinDistance(_lastMessage, strippedMessage);
                _lastMessageTime = time;
                _lastMessage = strippedMessage;

                if (_lastMessageDeviation <= LengthThreshold(_lastMessage.Length) && deviation <= LengthThreshold(message.Length))
                {
                    _lastMessageDeviation = deviation;

                    if (_spam)
                        return true;
                    else
                    {
                        _spam = true;
                        return false;
                    }
                }
                else
                {
                    _lastMessageDeviation = deviation;
                    _spam = false;
                    return false;
                }
            }
        }

        public void SendClientText(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "*Client*",
            Txt = text
        });

        public void SendClientTextFormat(string text, params object[] args) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "*Client*",
            Txt = string.Format(text, args)
        });

        public void SendEnemy(string name, string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = $"#{name}",
            Txt = text
        });

        public void SendEnemyFormat(string name, string text, params object[] args) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = $"#{name}",
            Txt = string.Format(text, args)
        });

        public void SendError(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "*Error*",
            Txt = text
        });

        public void SendErrorFormat(string text, params object[] args) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "*Error*",
            Txt = string.Format(text, args)
        });

        public void SendHelp(string text)
        {
            Client.SendPacket(new Text()
            {
                BubbleTime = 0,
                NumStars = -1,
                Name = "*Help*",
                Txt = text
            });
        }

        public void SendHelpFormat(string text, params object[] args) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "*Help*",
            Txt = string.Format(text, args)
        });

        public void SendInfo(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "",
            Txt = text
        });

        public void SendSubtext(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "&",
            Txt = text
        });

        internal void AnnouncementReceived(string text, string user = null) => Client.Player.SendInfo(string.Concat($"<{user ?? "ANNOUNCEMENT"}> ", text));

        internal void RealmRecieved(string text)
        {
            if (Client?.Player == this)
                SendRealm(text);
        }
        internal void ArenaRecieved(string text) => Client.Player.SendArena(text);

        internal void DeathNotif(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "Death",
            Txt = text,
            TextColor = 0xFFFFFF,
            NameColor = 0xff2f00
        });

        internal void GuildReceived(int objId, int stars, string from, string text, int hard = 0) => Client.SendPacket(new Text()
        {
            ObjectId = objId,
            BubbleTime = 10,
            NumStars = stars,
            HardMarks = hard,
            Name = from,
            Recipient = "*Guild*",
            Txt = text
        });

        internal void AllReceived(int stars, string from, string text, int hard = 0) => Client.SendPacket(new Text()
        {
            ObjectId = -1,
            BubbleTime = 0,
            NumStars = stars,
            HardMarks = hard,
            Name = from,
            Recipient = "*All*",
            Txt = text
        });

        internal void HelpCallReceived(string from, int stars, string place, int hard = 0) => Client.SendPacket(new Text()
        {
            ObjectId = -1,
            BubbleTime = 0,
            NumStars = stars,
            HardMarks = hard,
            Name = from,
            Txt = $"is requesting help in {place}. Accept the call or /visit them, or click here to join and help."
        });

        internal void PartyReceived(int objId, int stars, string from, string text, int hard = 0) => Client.SendPacket(new Text()
        {
            ObjectId = objId,
            BubbleTime = 10,
            NumStars = stars,
            HardMarks = hard,
            Name = from,
            Recipient = "*Party*",
            Txt = text
        });

        internal void SendRealm(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "Realm",
            Txt = text,
            TextColor = 0xFFFFFF,
            NameColor = 0xFF681F
        });

        internal void SendArena(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "Arena",
            Txt = text,
            TextColor = 0xFFFFFF,
            NameColor = 0x42f578
        });

        internal void SendLootNotif(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "Loot Notifier",
            Txt = text,
            TextColor = 0xFFFFFF,
            NameColor = 0xAD054F
        });

        internal void SendMarketNotif(string text) => Client.SendPacket(new Text()
        {
            BubbleTime = 0,
            NumStars = -1,
            Name = "Marketplace",
            Txt = text,
            TextColor = 0xFFFFFF,
            NameColor = 0xF1C40F
        });

        internal void TellReceived(int objId, int stars, int admin, string from, string to, string text, int hard = 0) => Client.SendPacket(new Text()
        {
            ObjectId = objId,
            BubbleTime = 10,
            NumStars = stars,
            HardMarks = hard,
            Name = from,
            Recipient = to,
            Txt = text
        });
    }
}
