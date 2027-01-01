using WorldServer.networking;
using Xunit;

namespace Tests
{
    public class DepartureTests
    {
        private static readonly long Lasts = (long)Departure.KeyLasts.TotalMilliseconds;

        // the key of the second press would replace the one the client is on its way with
        [Fact]
        public void A_portal_pressed_twice_sends_its_player_once()
        {
            var departure = new Departure();
            Assert.True(departure.Take(1000));
            Assert.False(departure.Take(1000));
            Assert.False(departure.Take(1300));
            Assert.False(departure.Take(1000 + Lasts - 1));
        }

        [Fact]
        public void A_client_still_here_when_its_key_ran_out_can_be_sent_again()
        {
            var departure = new Departure();
            Assert.True(departure.Take(0));
            Assert.True(departure.Take(Lasts));
            Assert.False(departure.Take(Lasts + 1));
        }

        // clients are pooled
        [Fact]
        public void The_next_connection_can_be_sent_at_once()
        {
            var departure = new Departure();
            Assert.True(departure.Take(1000));
            departure.Reset();
            Assert.True(departure.Take(1001));
        }
    }
}
