using System;
using System.Linq;
using Shared;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // /shiny [slot]: rolls the untiered item in a slot Shiny (Shared/resources/ShinyRolls.cs), again
        // each time it's said, to try them out. The slot is weapon, ability, armor, ring (the weapon with
        // none), or 1 to 16 for the inventory and backpack. "/shiny off [slot]" makes it plain again.
        // Not counted among those found (its number stays 0).
        internal class Shiny : Command
        {
            private static readonly string[] Worn = { "weapon", "ability", "armor", "ring" };

            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "shiny";

            protected override bool Process(Player player, TickTime time, string args)
            {
                var words = args.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
                var off = words.Remove("off");
                var where = words.FirstOrDefault() ?? "weapon";
                var slot = Array.IndexOf(Worn, where);
                if (slot < 0)
                    slot = int.TryParse(where, out var n) && n >= 1 && n <= (player.HasBackpack ? 16 : 8) ? n + 3 : -1;
                if (slot < 0)
                {
                    player.SendError("Which slot? weapon, ability, armor, ring, or a number for the inventory.");
                    return false;
                }
                var item = player.Inventory[slot];
                var data = player.Inventory.Data[slot];
                if (off)
                {
                    if (data?.IsShiny != true)
                    {
                        player.SendError("That slot holds nothing Shiny.");
                        return false;
                    }
                    var plain = data.Copy();
                    plain.Shiny = plain.ShinyStats = null;
                    plain.ShinyNo = null;
                    plain.ShinyBy = null;
                    player.Inventory.Data[slot] = plain;
                    player.Stats.ReCalculateValues();
                    player.SendInfo($"{item.DisplayName} is plain again.");
                    return true;
                }
                var kind = ShinyRolls.KindOf(player.GameServer.Resources.GameData, item);
                if (kind == ShinyKind.None)
                {
                    player.SendError("Only untiered weapons, abilities, armor and rings can be Shiny.");
                    return false;
                }
                var shiny = ShinyRolls.Roll(kind, item, Random.Shared, 0, player.Name, data);
                player.Inventory.Data[slot] = shiny;
                player.Stats.ReCalculateValues();
                player.SendInfo($"Shiny {item.DisplayName}: {shiny.ShinyOf(ShinyRolls.Quality) / 10}% quality.");
                return true;
            }
        }
    }
}
