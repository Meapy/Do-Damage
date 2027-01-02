using System.Linq;
using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.realm2;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // /realm2, for everyone: go into the Nexus's Realm 2, the one its portal leads to (never a new
        // one, so there's only ever the one; not those a Realm 2 Key opens). In a Realm 2, admins can
        // list its lands, /realm2 next to bring its next event now (/realm2 next
        // <land> for that land's: thief, star, blight...; `empowered` after it brings it Empowered,
        // RealmManager.Empowered.cs), or
        // /realm2 <land> (its key or a word of its name: midlands, godlands, cube, penta, garden...;
        // last for the last event's) to go there; /realm2 camp lists its camps, and /realm2 camp <camp>
        // (tavern, wolves, dragon, sword, merchant, smith, brood, rebels) goes to one; /realm2 lair
        // [land] [1 or 2] goes to a quest's lair in a land (the last event's by default).
        internal class Realm2 : Command
        {
            public override string CommandName => "realm2";

            /// <summary>Sends the player into the Nexus's Realm 2 (for /realm2, /realm and /godlands).</summary>
            internal static bool EnterNexusRealm2(Player player)
            {
                var open = player.GameServer.WorldManager.Nexus.PortalMonitor.Realm2();
                if (open == null)
                {
                    player.SendError("The Nexus's Realm 2 is still being built: try again in a moment.");
                    return false;
                }
                if (open.IsPlayersMax())
                {
                    player.SendError($"Realm 2 ({open.GetDisplayName()}) is full: try again in a moment.");
                    return false;
                }
                player.Reconnect(open);
                return true;
            }

            protected override bool Process(Player player, TickTime time, string args)
            {
                args = args.Trim();
                if (player.World is not Realm2World realm)
                    return EnterNexusRealm2(player);

                if (!player.Client.Account.Admin && player.Client.Account.Rank < (int)RankingType.Admin)
                {
                    player.SendInfo($"You're in Realm 2: {realm.GetDisplayName()}.");
                    return true;
                }

                var areas = realm.Layout.Areas;
                if (args == "next" || args.StartsWith("next "))
                {
                    var land = args.Length > 4 ? args[5..].Trim() : "";
                    var empowered = land == "empowered" || land.EndsWith(" empowered", System.StringComparison.OrdinalIgnoreCase);
                    if (empowered)
                        land = land[..^9].Trim();
                    player.SendInfo(realm.RealmManager.ForceLayoutEvent(land.Length > 0 ? land : null, empowered));
                    return true;
                }
                if (args == "camp" || args == "camps" || args.StartsWith("camp "))
                {
                    var (says, at, radius) = realm.RealmManager.FindCamp(args.Length > 5 ? args[5..].Trim() : null);
                    player.SendInfo(says);
                    if (at is core.structures.IntPoint camp)
                    {
                        player.ResetNewbiePeriod();
                        player.TeleportPosition(time, camp.X + 0.5f, camp.Y + radius + 1.5f, true);
                    }
                    return true;
                }
                if (args == "lair" || args.StartsWith("lair "))
                {
                    var words = args.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Skip(1).ToList();
                    var n = words.Count > 0 && int.TryParse(words[^1], out var last) ? last : 1;
                    var land = words.Count == 0 || char.IsDigit(words[0][0])
                        ? realm.RealmManager.NewestLand is { Lairs.Count: > 0 } newest ? newest : areas.FirstOrDefault(a => a.Lairs.Count > 0)
                        : areas.FirstOrDefault(a => a.Lairs.Count > 0 && a.Kind.StartsWith(words[0]));
                    if (land == null || n < 1 || n > land.Lairs.Count)
                    {
                        player.SendError("No such lair.");
                        return false;
                    }
                    player.ResetNewbiePeriod();
                    player.TeleportPosition(time, land.Lairs[n - 1].X + 0.5f, land.Lairs[n - 1].Y + 9, true);
                    return true;
                }
                if (args.Length == 0)
                {
                    player.SendInfo(string.Join(", ", areas.Select(a => $"{a.Kind} ({a.Center.X}, {a.Center.Y})")));
                    return true;
                }

                var word = args.ToLowerInvariant();
                var area = args == "last" ? realm.RealmManager.NewestLand ?? areas[^1] : areas.FirstOrDefault(a => a.Kind == word)
                    ?? areas.FirstOrDefault(a => a.Kind.StartsWith(word))
                    ?? areas.FirstOrDefault(a => a.Name.Contains(word));
                if (area == null)
                {
                    player.SendError($"No area '{args}': {string.Join(", ", areas.Select(a => a.Kind))}");
                    return false;
                }

                player.ResetNewbiePeriod();
                // beside an event land's arena; the heart of the others
                var off = area.Theme != null ? Realm2EventPainter.ArenaRadius + 6 : 0;
                // onto open ground: a land's scenery or walls there would send the move back
                int tx = area.Center.X, ty = area.Center.Y + off;
                for (var r = 0; r < 12 && !realm.IsPassable(tx, ty); r++)
                    for (var dx = -r; dx <= r; dx++)
                        foreach (var dy in new[] { -r, r })
                            if (realm.IsPassable(area.Center.X + dx, area.Center.Y + off + dy) && !realm.IsPassable(tx, ty))
                                (tx, ty) = (area.Center.X + dx, area.Center.Y + off + dy);
                player.TeleportPosition(time, tx + 0.5f, ty + 0.5f, true);
                player.SendInfo($"{area.Name}");
                return true;
            }
        }
    }
}
