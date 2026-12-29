using System.Linq;
using Shared.isc;
using Shared.isc.data;

namespace WorldServer.core.pass
{
    /// <summary>
    /// Staff gave an account Realm Pass tiers or XP on the dashboard: the player, when they're on
    /// this server, gets them at once (PassTracker.TakeGift). Anyone else's wait in Redis.
    /// </summary>
    public sealed class PassGiftNews
    {
        private readonly GameServer _server;

        public PassGiftNews(GameServer server)
        {
            _server = server;
        }

        public void Init() => _server.InterServerManager.AddHandler<PassGiftMsg>(Channel.Pass, OnGift);

        private void OnGift(object sender, InterServerEventArgs<PassGiftMsg> e)
        {
            var id = e.Content.AccountId;
            foreach (var client in _server.ConnectionManager.Clients.Keys.Where(c => c.Player != null && c.Account?.AccountId == id).ToList())
            {
                var player = client.Player;
                player.World?.Post(() => player.Pass?.TakeGift());
            }
        }
    }
}
