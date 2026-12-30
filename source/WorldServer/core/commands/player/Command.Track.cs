using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.realm2;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // /track <a dungeon, monster or land>: what the Track window does, by name (the wiki's pages have
        // it to copy); /track stop ends it.
        internal class TrackCommand : Command
        {
            public override string CommandName => "track";

            protected override bool Process(Player player, TickTime time, string args)
            {
                args = args.Trim();
                if (args.Length == 0)
                {
                    player.SendInfo("Usage: /track <dungeon, monster or land>, or /track stop. The Track button by the map lists them all.");
                    return true;
                }
                if (args.ToLowerInvariant() is "stop" or "off" or "none")
                {
                    player.StopTrack();
                    player.SendInfo("Tracking stopped.");
                    return true;
                }
                var finder = player.GameServer.RealmFinder;
                if (finder.Find(args) is not var (kind, id, name))
                {
                    player.SendError($"Nothing called \"{args}\" can be tracked in the realm.");
                    return false;
                }
                if (!player.StartTrack(kind, id))
                {
                    player.SendInfo("You're in it already!");
                    return true;
                }
                player.SendInfo($"Tracking {name}.");
                if (player.World is not RealmWorld { RealmManager: { Layout: not null } realm })
                {
                    player.SendInfo("Head into the realm to be shown the way.");
                    return true;
                }
                // in words too, for a client without the tracker
                var at = realm.WhereIs(player);
                var land = at.Land >= 0 ? RealmFinder.Lands[at.Land].Name : null;
                if (at.Status is TrackState.Here or TrackState.Coming or TrackState.Somewhere && land != null && kind != TrackKind.Land
                    && finder.ByType.TryGetValue(at.Source, out var source))
                    player.SendInfo(at.Status switch
                    {
                        TrackState.Here => $"{source.Name} is in {land}.",
                        TrackState.Coming => $"{source.Name} hasn't come to {land} yet.",
                        _ => $"{source.Name} is somewhere in {land}: nobody has found it yet.",
                    });
                return true;
            }
        }
    }
}
