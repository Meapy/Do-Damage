using System;
using System.Linq;
using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // Testing the Beachzone (BeachzoneWorld), admins only, inside it: `/beach` says where it stands
        // (here and in the server's log) and which crabs are off the court, where the ball can't reach,
        // `/beach win` ends the next game, `/beach go pinch` (or barkeep, kahuna, god) goes there,
        // `/beach hp 0.3` sets the nearest host's or the god's health.
        internal class BeachTest : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "beach";

            protected override bool Process(Player player, TickTime time, string args)
            {
                if (player.World is not BeachzoneWorld beach)
                {
                    player.SendError("Only in the Beachzone.");
                    return false;
                }
                var a = args.Trim().ToLowerInvariant().Split(' ', 2);
                var hosts = beach.Enemies.Values.Where(e => !e.Dead && BeachzoneWorld.Helpers.ContainsKey(BeachzoneWorld.Plain(e.ObjectDesc.IdName))).ToList();
                switch (a[0])
                {
                    case "win":
                        hosts.Where(e => e != beach.PartyGod).OrderBy(e => e.DistTo(player)).FirstOrDefault()?.Death(ref time);
                        break;
                    case "go":
                        var to = hosts.FirstOrDefault(e => a.Length > 1 && e.ObjectDesc.IdName.Contains(a[1], StringComparison.OrdinalIgnoreCase));
                        if (to == null)
                            player.SendError("No such host here now.");
                        else
                            player.TeleportPosition(time, to.X - (to.X > 70 ? 6 : 0), to.Y - (to.X > 70 ? 0 : 6), true);
                        break;
                    case "hp":
                        var near = hosts.OrderBy(e => e.DistTo(player)).FirstOrDefault();
                        if (near != null && a.Length > 1 && float.TryParse(a[1], System.Globalization.CultureInfo.InvariantCulture, out var part))
                            near.Health = Math.Max(1, (int)(near.MaxHealth * part));
                        break;
                }
                var off = beach.Enemies.Values.Where(e => !e.Dead && RollBall.IsCrab(e) && !Court.Beachzone.Holds(e.X, e.Y, 0)).ToList();
                var told = $"{beach.Won} of {BeachzoneWorld.Hosts.Length} games won; " + string.Join(", ",
                    hosts.Where(e => !e.Dead).Select(e => $"{e.ObjectDesc.IdName} {e.Health}/{e.MaxHealth} ({e.CurrentState?.Name})"))
                    + "; " + string.Join(", ", beach.Enemies.Values.Where(e => !e.Dead && !hosts.Contains(e)).GroupBy(e => e.ObjectDesc.IdName).Select(g => $"{g.Count()} {g.Key}"))
                    + $"; {off.Count} off the court" + string.Concat(off.Select(e => $" ({e.X:0.0},{e.Y:0.0})"));
                player.SendInfo(told);
                beach.Log(told);
                return true;
            }
        }
    }
}
