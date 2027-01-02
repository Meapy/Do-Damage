using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace Shared.database
{
    /// <summary>Which lines of the chat to show; anything left empty lets every line through.</summary>
    public sealed class ChatFilter
    {
        /// <summary>The channels shown (ChatLog.Channels); null for all of them.</summary>
        public HashSet<string> Channels;
        /// <summary>Part of the text, a name, a guild or a world.</summary>
        public string Query;
        /// <summary>The PMs between these two accounts only.</summary>
        public int A, B;

        public bool Shows(ChatLine line)
        {
            if (A > 0 && B > 0)
            {
                if (line.Channel != ChatLog.Tell || (line.From != A || line.To != B) && (line.From != B || line.To != A))
                    return false;
            }
            else if (Channels != null && !Channels.Contains(line.Channel))
                return false;
            return string.IsNullOrEmpty(Query) || Has(line.Text) || Has(line.Name) || Has(line.ToName) || Has(line.GroupName) || Has(line.World);
        }

        private bool Has(string text) => text != null && text.Contains(Query, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The PMs between two players: the last of them, and how many there are.</summary>
    public sealed record ChatConversation(ChatLine Last, int Count);

    /// <summary>
    /// The game's chat for the staff dashboard, kept <see cref="KeepDays"/> days in one file a UTC
    /// day (yyyy-MM-dd.jsonl, a ChatLine a line), written by the account server alone. Files and not
    /// Redis, whose backups are kept for good.
    /// </summary>
    public sealed class ChatArchive
    {
        public const int KeepDays = 30;
        /// <summary>The newest lines, in memory: all that somebody watching asks for.</summary>
        private const int Recent = 1000;
        /// <summary>The most lines looked through for one answer, so a watcher catching up doesn't wait.</summary>
        private const int MaxAfter = 500;

        private readonly object _lock = new();
        private readonly string _folder;
        private readonly List<ChatLine> _recent = new();
        private readonly Dictionary<(int, int), ChatConversation> _conversations = new();
        private long _lastId;
        private DateTime _cleaned;

        public ChatArchive(string folder, DateTime now)
        {
            _folder = folder;
            Directory.CreateDirectory(folder);
            Clean(now);
        }

        /// <summary>Adds these lines, giving each its id. A file that can't be written throws, with the
        /// lines still shown from memory.</summary>
        public void Append(IReadOnlyCollection<ChatLine> lines, DateTime now)
        {
            lock (_lock)
            {
                if (now.Date != _cleaned)
                    Clean(now);
                if (lines.Count == 0)
                    return;
                var text = new StringBuilder();
                foreach (var line in lines)
                {
                    line.Id = ++_lastId;
                    Hold(line);
                    text.Append(JsonConvert.SerializeObject(line, ChatLog.Compact)).Append('\n');
                }
                var options = new FileStreamOptions { Mode = FileMode.Append, Access = FileAccess.Write, Share = FileShare.Read };
                if (!OperatingSystem.IsWindows())
                    options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
                using var file = new FileStream(PathOf(now), options);
                file.Write(Encoding.UTF8.GetBytes(text.ToString()));
            }
        }

        /// <summary>
        /// The lines after the one with this id, oldest first, and the id to ask after next time:
        /// lines may be left when it isn't the archive's last.
        /// </summary>
        public (List<ChatLine> Lines, long Last) After(long id, ChatFilter filter)
        {
            lock (_lock)
            {
                if (id >= _lastId)
                    return (new List<ChatLine>(), _lastId);
                IEnumerable<ChatLine> lines = _recent.Count > 0 && _recent[0].Id <= id + 1
                    ? _recent
                    : Files().SelectMany(ReadFile);
                var next = lines.Where(line => line.Id > id).Take(MaxAfter).ToList();
                return (next.Where(filter.Shows).ToList(), next.Count > 0 ? next[^1].Id : _lastId);
            }
        }

        /// <summary>
        /// The newest lines before the one with this id (0: the newest of all), oldest first; whether
        /// there are older ones; and the archive's last id, to ask After from.
        /// </summary>
        public (List<ChatLine> Lines, bool More, long Last) Before(long id, ChatFilter filter, int count)
        {
            lock (_lock)
            {
                var found = new List<ChatLine>();
                foreach (var file in Files().Reverse())
                {
                    found.InsertRange(0, ReadFile(file).Where(line => (id <= 0 || line.Id < id) && filter.Shows(line)));
                    if (found.Count > count)
                        return (found.GetRange(found.Count - count, count), true, _lastId);
                }
                return (found, false, _lastId);
            }
        }

        /// <summary>Every two players who wrote to each other, the latest first.</summary>
        public List<ChatConversation> Conversations()
        {
            lock (_lock)
                return _conversations.Values.OrderByDescending(talk => talk.Last.Id).ToList();
        }

        private string PathOf(DateTime day) => Path.Combine(_folder, day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".jsonl");

        // the days' files, oldest first
        private string[] Files() => Directory.GetFiles(_folder, "????-??-??.jsonl").OrderBy(file => file, StringComparer.Ordinal).ToArray();

        // a line cut short when the server was killed is skipped
        private static IEnumerable<ChatLine> ReadFile(string path) =>
            File.ReadLines(path).Select(ChatLog.Parse).Where(line => line != null && line.Id > 0);

        private void Hold(ChatLine line)
        {
            _recent.Add(line);
            if (_recent.Count > Recent * 2)
                _recent.RemoveRange(0, _recent.Count - Recent);
            if (line.Channel == ChatLog.Tell)
            {
                var pair = (Math.Min(line.From, line.To), Math.Max(line.From, line.To));
                _conversations[pair] = new ChatConversation(line, (_conversations.TryGetValue(pair, out var talk) ? talk.Count : 0) + 1);
            }
        }

        // Deletes the days past keeping and reads the rest in again, so their PMs leave the list too.
        private void Clean(DateTime now)
        {
            _cleaned = now.Date;
            var oldest = PathOf(now.Date.AddDays(-KeepDays + 1));
            foreach (var file in Files().Where(file => string.CompareOrdinal(Path.GetFileName(file), Path.GetFileName(oldest)) < 0))
                File.Delete(file);
            _recent.Clear();
            _conversations.Clear();
            foreach (var file in Files())
            {
                foreach (var line in ReadFile(file))
                {
                    _lastId = Math.Max(_lastId, line.Id);
                    Hold(line);
                }
                // so the next line doesn't join one cut short
                using var end = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
                if (end.Length == 0)
                    continue;
                end.Seek(-1, SeekOrigin.End);
                if (end.ReadByte() != '\n')
                    end.WriteByte((byte)'\n');
            }
            // ids go on from the clock, so a page left open doesn't ask after one that's yet to come
            // when the files were deleted
            _lastId = Math.Max(_lastId, _lastId == 0 ? new DateTimeOffset(now).ToUnixTimeSeconds() : 0);
        }
    }
}
