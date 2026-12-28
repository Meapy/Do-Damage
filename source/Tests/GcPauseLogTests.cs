using System;
using WorldServer.core;
using Xunit;

namespace Tests
{
    public class GcPauseLogTests
    {
        private static readonly DateTime Began = new DateTime(2026, 12, 28, 20, 13, 20, DateTimeKind.Utc);

        [Fact]
        public void APauseIsSplitIntoItsSteps() =>
            Assert.Equal("stopping 2.0, preparing 1.0, collecting 900.5, restarting 0.5",
                GcPauseLog.Split(Began, Began.AddMilliseconds(2), Began.AddMilliseconds(3), Began.AddMilliseconds(903.5), Began.AddMilliseconds(904)));

        [Fact]
        public void AStepNotSeenCountsInTheNext() =>
            Assert.Equal("stopping 0.0, preparing 3.0, collecting 0.0, restarting 7.0",
                GcPauseLog.Split(Began, default, Began.AddMilliseconds(3), default, Began.AddMilliseconds(10)));
    }
}
