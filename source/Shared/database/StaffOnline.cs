using System.Collections.Generic;
using System.Linq;
using Shared.isc.data;

namespace Shared.database
{
    /// <summary>Somebody in the game. World is its name as players see it, or null while they're still
    /// coming in; Testing: on the admins' own server.</summary>
    public sealed record StaffOnline(int AccountId, string Server, bool Testing, string World, bool Hidden)
    {
        /// <summary>
        /// Everyone on the world servers, from the lists they share every two seconds (ISManager), each
        /// account once: in a hand-over between two servers the old one may still list a player, so
        /// the one with them in a world counts, and a public server before Testing.
        /// </summary>
        public static List<StaffOnline> Of(IEnumerable<ServerInfo> servers) =>
            servers.Where(server => server.type == ServerType.World && server.playerList != null)
                .SelectMany(server => ((IEnumerable<PlayerInfo>)server.playerList).Select(player => new StaffOnline(
                    player.AccountId, server.name, server.adminOnly,
                    player.WorldInstance == -1 ? null : player.WorldDisplay ?? player.WorldName, player.Hidden)))
                .GroupBy(player => player.AccountId)
                .Select(same => same.OrderBy(player => player.World == null).ThenBy(player => player.Testing).First())
                .ToList();
    }
}
