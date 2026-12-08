using System;
using Shared.resources;
using Xunit;

namespace Tests
{
    // The Cosmic Anvil's roll (Corruption.Roll): each value goes up 1 time in 2 (0.6 from the red),
    // and on an account whose anvil an Essence Stabilizer made stable, 2 in 3 (3 in 4 from the red);
    // always by 1 to 3, and kept between -6 and +6.
    public class CorruptionTests
    {
        // how often a value at `from` goes up, over many rolls
        private static double UpShare(int from, bool stable)
        {
            var random = new Random(1234);
            var before = new[] { from, from, from, from };
            int up = 0, all = 0;
            for (var n = 0; n < 20000; n++)
                foreach (var v in Corruption.Roll(before, random, stable))
                {
                    Assert.InRange(Math.Abs(v - from), 1, Corruption.Step);
                    up += v > from ? 1 : 0;
                    all++;
                }
            return (double)up / all;
        }

        [Fact]
        public void AStableAnvilGoesUpTwoTimesInThree()
        {
            Assert.InRange(UpShare(0, false), 0.48, 0.52);
            Assert.InRange(UpShare(0, true), 0.645, 0.69);
            Assert.InRange(UpShare(-3, false), 0.58, 0.62);
            Assert.InRange(UpShare(-3, true), 0.73, 0.77);
        }

        [Fact]
        public void ValuesStayInBounds()
        {
            var random = new Random(7);
            for (var n = 0; n < 2000; n++)
                foreach (var stable in new[] { false, true })
                    Assert.All(Corruption.Roll(new[] { 6, -6, 5, -5 }, random, stable), v => Assert.InRange(v, Corruption.Min, Corruption.Max));
        }
    }
}
