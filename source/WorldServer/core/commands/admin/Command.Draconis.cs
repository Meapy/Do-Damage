using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // Testing the Lair of Draconis (DraconisWorld), admins only, inside it: `/lod` says where the
        // dungeon stands, `/lod pyyr,nikao` (or `all`) counts those dragons slain, in that order, before
        // the first is chosen, `/lod fight limoz` chooses the next, `/lod go` goes to the fight,
        // `/lod hp 0.3` sets its boss's health, `/lod back` returns through the Death Statue.
        internal class LodTest : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "lod";

            protected override bool Process(Player player, TickTime time, string args)
            {
                if (player.World is not DraconisWorld lair)
                {
                    player.SendError("Only in the Lair of Draconis.");
                    return false;
                }
                var a = args.Trim().ToLowerInvariant().Split(' ', 2);
                var boss = (lair.TheWyvern ?? lair.CurrentDragon) as Enemy;
                switch (a[0])
                {
                    case "":
                        break;
                    case "go":
                        if (lair.Here(boss))
                            player.TeleportPosition(time, boss.X, boss.Y + 6, true);
                        return true;
                    case "back":
                        if (!lair.Here(lair.DeathStatueNow) || !lair.Teleport(player, lair.DeathStatueNow))
                            player.SendError("No Death Statue stands.");
                        return true;
                    case "hp":
                        if (lair.Here(boss) && a.Length > 1 && float.TryParse(a[1], System.Globalization.CultureInfo.InvariantCulture, out var part))
                            boss.Health = System.Math.Max(1, (int)(boss.MaxHealth * part));
                        return true;
                    case "fight":
                        if (a.Length < 2 || !lair.ChooseByName(a[1]))
                            player.SendError("No such dragon to choose now.");
                        return true;
                    default:
                        if (!lair.Skip(args))
                            player.SendError("Too late: a dragon is chosen.");
                        break;
                }
                player.SendInfo(lair.Info());
                return true;
            }
        }
    }
}
