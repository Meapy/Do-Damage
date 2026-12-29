using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    public class ChatSpamTests
    {
        [Theory]
        [InlineData("Hello, World!!!", "helo world")]
        [InlineData("안녕하세요!", "안녕하세요")]
        [InlineData("ㅋㅋㅋㅋㅋ", "ㅋ")]
        [InlineData("こんにちは。", "こんにちは")]
        [InlineData("你好，世界", "你好世界")]
        [InlineData("Привет :)", "привет ")]
        public void LinesKeepTheirLetters(string line, string compared) => Assert.Equal(compared, Player.ForComparing(line));

        [Fact]
        public void DifferentLinesInOtherScriptsAreNotTheSame()
        {
            string[] lines = { "안녕하세요 여러분", "오늘 던전 같이 가실 분 있나요", "저는 마법사입니다" };
            for (var i = 1; i < lines.Length; i++)
            {
                var (a, b) = (Player.ForComparing(lines[i - 1]), Player.ForComparing(lines[i]));
                Assert.True(Player.LevenshteinDistance(a, b) > Player.LengthThreshold(b.Length));
            }
        }
    }
}
