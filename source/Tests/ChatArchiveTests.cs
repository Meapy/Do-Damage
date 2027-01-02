using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.database;
using Xunit;

namespace Tests
{
    public sealed class ChatArchiveTests : IDisposable
    {
        private static readonly DateTime Now = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
        private static readonly ChatFilter Any = new();
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "chat-" + Guid.NewGuid().ToString("N"));

        public void Dispose() => Directory.Delete(_folder, true);

        private ChatArchive Open(DateTime? now = null) => new(_folder, now ?? Now);

        private static ChatLine Line(string text, string channel = ChatLog.All, int from = 1, int to = 0) =>
            new() { At = 1, Channel = channel, From = from, Name = "P" + from, To = to, ToName = to > 0 ? "P" + to : null, World = "Nexus", Text = text };

        private static void Add(ChatArchive archive, int count, DateTime now, string text = "") =>
            archive.Append(Enumerable.Range(0, count).Select(i => Line(text + i)).ToArray(), now);

        private static string[] Texts(IEnumerable<ChatLine> lines) => lines.Select(line => line.Text).ToArray();

        [Fact]
        public void AWatcherGetsEachLineOnce()
        {
            var archive = Open();
            Add(archive, 3, Now);
            var (lines, more, last) = archive.Before(0, Any, 100);
            Assert.Equal(new[] { "0", "1", "2" }, Texts(lines));
            Assert.False(more);
            Assert.Empty(archive.After(last, Any).Lines);
            archive.Append(new[] { Line("new") }, Now);
            var (next, then) = archive.After(last, Any);
            Assert.Equal(new[] { "new" }, Texts(next));
            Assert.Empty(archive.After(then, Any).Lines);
        }

        [Fact]
        public void LinesAndTheirIdsLastThroughARestart()
        {
            var archive = Open();
            Add(archive, 5, Now);
            var last = archive.Before(0, Any, 1).Last;
            archive = Open();
            Assert.Equal(last, archive.Before(0, Any, 1).Last);
            archive.Append(new[] { Line("later") }, Now);
            Assert.Equal(new[] { "later" }, Texts(archive.After(last, Any).Lines));
        }

        [Fact]
        public void OlderLinesComeAPageAtATimeAcrossDays()
        {
            var archive = Open(Now.AddDays(-1));
            Add(archive, 30, Now.AddDays(-1), "a");
            Add(archive, 30, Now, "b");
            var all = new List<string>();
            long before = 0;
            bool more;
            do
            {
                var page = archive.Before(before, Any, 25);
                all.InsertRange(0, Texts(page.Lines));
                before = page.Lines[0].Id;
                more = page.More;
            } while (more);
            Assert.Equal(Enumerable.Range(0, 30).Select(i => "a" + i).Concat(Enumerable.Range(0, 30).Select(i => "b" + i)), all);
        }

        [Fact]
        public void SomebodyFarBehindCatchesUpWithoutAGap()
        {
            var archive = Open();
            Add(archive, 1, Now, "first");
            var last = archive.Before(0, Any, 1).Last;
            for (var i = 0; i < 4; i++)
                Add(archive, 1000, Now, i + ":");
            var got = new List<ChatLine>();
            while (true)
            {
                var (lines, next) = archive.After(last, Any);
                if (next == last)
                    break;
                got.AddRange(lines);
                last = next;
            }
            Assert.Equal(4000, got.Count);
            Assert.Equal(got.Select(line => line.Id), Enumerable.Range(0, 4000).Select(i => got[0].Id + i));
        }

        [Fact]
        public void AFilterThatShowsNothingStillMovesOn()
        {
            var archive = Open();
            Add(archive, 1, Now);
            var last = archive.Before(0, Any, 1).Last;
            Add(archive, 700, Now);
            var none = new ChatFilter { Channels = new() { ChatLog.Party } };
            var (lines, next) = archive.After(last, none);
            Assert.Empty(lines);
            Assert.Equal(last + 500, next);
            Assert.Equal(last + 700, archive.After(next, none).Last);
        }

        [Fact]
        public void FiltersByChannelTextNameAndPair()
        {
            var archive = Open();
            archive.Append(new[]
            {
                Line("hello Nexus"), Line("psst", ChatLog.Tell, 1, 2), Line("yes?", ChatLog.Tell, 2, 1),
                Line("other", ChatLog.Tell, 1, 3), Line("raid", ChatLog.Guild, 2)
            }, Now);
            string[] Show(ChatFilter filter) => Texts(archive.Before(0, filter, 100).Lines);
            Assert.Equal(new[] { "psst", "yes?", "other" }, Show(new ChatFilter { Channels = new() { ChatLog.Tell } }));
            Assert.Equal(new[] { "psst", "yes?" }, Show(new ChatFilter { A = 2, B = 1 }));
            Assert.Equal(new[] { "RAID" }.Select(t => t.ToLower()), Show(new ChatFilter { Query = "RAID" }));
            Assert.Equal(new[] { "other" }, Show(new ChatFilter { Query = "p3" }));
            Assert.Empty(Show(new ChatFilter { Channels = new() }));
        }

        [Fact]
        public void ConversationsAreOnePerPairLatestFirst()
        {
            var archive = Open();
            archive.Append(new[] { Line("a", ChatLog.Tell, 1, 2), Line("b", ChatLog.Tell, 3, 1), Line("c", ChatLog.Tell, 2, 1), Line("not one") }, Now);
            foreach (var each in new[] { archive, Open() })
                Assert.Equal(new[] { ("c", 2), ("b", 1) }, each.Conversations().Select(talk => (talk.Last.Text, talk.Count)));
        }

        [Fact]
        public void LinesAreGoneAfterThirtyDays()
        {
            var archive = Open(Now.AddDays(-30));
            archive.Append(new[] { Line("old", ChatLog.Tell, 1, 2) }, Now.AddDays(-30));
            archive.Append(new[] { Line("kept", ChatLog.Tell, 1, 3) }, Now.AddDays(-29));
            Assert.Equal(2, archive.Conversations().Count);
            // nobody says anything today, and still they go
            archive.Append(Array.Empty<ChatLine>(), Now);
            Assert.Equal(new[] { "kept" }, Texts(archive.Before(0, Any, 100).Lines));
            Assert.Equal("kept", Assert.Single(archive.Conversations()).Last.Text);
            Assert.Single(Directory.GetFiles(_folder));
        }

        [Fact]
        public void ALineCutShortSpoilsNoOther()
        {
            var archive = Open();
            Add(archive, 2, Now);
            File.AppendAllText(Directory.GetFiles(_folder).Single(), "{\"Id\":99,\"Te");
            archive = Open();
            archive.Append(new[] { Line("after") }, Now);
            Assert.Equal(new[] { "0", "1", "after" }, Texts(Open().Before(0, Any, 100).Lines));
        }

        [Fact]
        public void IdsGoOnWhenTheFilesAreGone()
        {
            var archive = Open();
            Add(archive, 5, Now);
            var last = archive.Before(0, Any, 1).Last;
            foreach (var file in Directory.GetFiles(_folder))
                File.Delete(file);
            archive = Open(Now.AddMinutes(1));
            archive.Append(new[] { Line("new") }, Now);
            Assert.Equal(new[] { "new" }, Texts(archive.After(last, Any).Lines));
        }
    }
}
