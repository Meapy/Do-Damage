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
        // Testing the Hidden Interregnum (InterregnumWorld), admins only, inside it: `/inter` says where the fight
        // stands, `/inter hp 0.3` sets everyone's health in it, `/inter hp 0.3 izel` only hers; `/inter wanderer`
        // sends the four away and brings him; `/inter as flurry` puts him into that attack (dodge, ram, flurry,
        // shade, beaten, finale).
        internal class InterregnumTest : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "inter";

            protected override bool Process(Player player, TickTime time, string args)
            {
                if (player.World is not InterregnumWorld room)
                {
                    player.SendError("Only in the Hidden Interregnum.");
                    return false;
                }
                var a = args.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
                var bosses = room.Enemies.Values.Where(e => !e.Dead && e.ObjectDesc.Quest).ToList();
                if (a.Length > 1 && a[0] == "hp" && float.TryParse(a[1], System.Globalization.CultureInfo.InvariantCulture, out var part))
                {
                    foreach (var e in bosses.Where(e => a.Length < 3 || e.ObjectDesc.IdName.Contains(a[2], StringComparison.OrdinalIgnoreCase)))
                        e.Health = Math.Max(1, (int)(e.MaxHealth * part));
                }
                else if (a.Length == 1 && a[0] == "wanderer" && room.Fight < InterregnumWorld.Stage.Wanderer)
                {
                    foreach (var e in room.Enemies.Values.Where(e => e.ObjectDesc.IdName != "Interregnum Gate" || e.X != InterregnumWorld.CentreX || e.Y != InterregnumWorld.CentreY).ToList())
                        room.LeaveWorld(e);
                    room.Reach(InterregnumWorld.Stage.MercsDown);
                    foreach (var gate in room.Enemies.Values.Where(e => e.ObjectDesc.IdName == "Interregnum Gate").ToList())
                        Interregnum.Switch(gate, "wanderer");
                    return true;
                }
                else if (a.Length == 2 && a[0] == "as")
                {
                    foreach (var e in bosses.Where(e => e.ObjectDesc.IdName == InterregnumWorld.Boss))
                        Interregnum.Switch(e, a[1]);
                    return true;
                }
                player.SendInfo($"{room.Fight}; " + string.Join(", ", bosses.Select(e => $"{e.ObjectDesc.IdName} {e.Health}/{e.MaxHealth} ({e.CurrentState?.Name})"))
                    + "; " + string.Join(", ", room.Enemies.Values.Where(e => !e.Dead && !bosses.Contains(e)).GroupBy(e => e.ObjectDesc.IdName).Select(g => $"{g.Count()} {g.Key}")));
                return true;
            }
        }
    }
}
