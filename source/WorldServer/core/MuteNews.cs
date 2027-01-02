using System;
using System.Linq;
using Shared.database;
using Shared.isc;
using Shared.isc.data;
using WorldServer.core.objects;

namespace WorldServer.core
{
    /// <summary>
    /// Somebody was muted or unmuted, in the game or on the staff dashboard: the players at that
    /// address on this server are at once, and are told. Others find out as they come in (Player).
    /// </summary>
    public sealed class MuteNews
    {
        private readonly GameServer _server;

        public MuteNews(GameServer server)
        {
            _server = server;
        }

        public void Init() => _server.InterServerManager.AddHandler<MuteMsg>(Channel.Mute, OnMute);

        /// <summary>Mutes an account's address, everywhere; 0 minutes until it's lifted.</summary>
        public void Mute(string ip, int minutes, string by) => _server.InterServerManager.Publish(Channel.Mute, new MuteMsg
        {
            Ip = ip,
            Until = Mutes.Set(_server.Database.Conn, ip, minutes, DateTime.UtcNow),
            By = by,
            Minutes = minutes
        });

        /// <summary>Lifts it, everywhere; whether there was one.</summary>
        public bool Unmute(string ip, string by)
        {
            var was = Mutes.Lift(_server.Database.Conn, ip);
            _server.InterServerManager.Publish(Channel.Mute, new MuteMsg { Ip = ip, By = by });
            return was;
        }

        // a whole line for each unit, as the client translates whole lines; 60 min and 24 hours
        // rather than one of the next
        internal static string Told(string by, int minutes)
        {
            if (minutes == 0)
                return $"You have been muted by {by}.";
            if (minutes % 1440 == 0 && minutes > 1440)
                return $"You have been muted by {by} for {minutes / 1440} days.";
            if (minutes % 60 == 0 && minutes > 60)
                return $"You have been muted by {by} for {minutes / 60} hours.";
            return $"You have been muted by {by} for {minutes} min.";
        }

        private void OnMute(object sender, InterServerEventArgs<MuteMsg> e)
        {
            var news = e.Content;
            if (string.IsNullOrEmpty(news.Ip))
                return;
            foreach (var client in _server.ConnectionManager.Clients.Keys.Where(c => c.IpAddress == news.Ip).ToList())
            {
                var player = client.Player;
                if (player == null || client.Account is not { IsAdmin: false })
                    continue;
                var was = player.Muted;
                player.MutedUntil = news.Until;
                if (news.Until != null)
                    player.SendInfo(Told(news.By, news.Minutes));
                else if (was)
                    player.SendInfo("You are no longer muted. Please do not spam. Thank you.");
            }
        }
    }
}
