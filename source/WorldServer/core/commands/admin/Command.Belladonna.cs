using System;
using System.Globalization;
using System.Linq;
using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.logic.behaviors;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // Testing Belladonna (BelladonnaFights.cs), admins only, wherever she is: `/bella` says where her
        // fight stands, `/bella go` goes to her, `/bella hp 0.3` sets her health and `/bella weed` kills
        // her seeds, or her buds, that can be hurt.
        internal class BellaTest : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "bella";

            protected override bool Process(Player player, TickTime time, string args)
            {
                var bella = player.World.Enemies.Values.Where(e => !e.Dead && e.ObjectDesc.IdName == "vlntns Botany Bella").OrderBy(e => e.DistTo(player)).FirstOrDefault();
                if (bella == null)
                {
                    player.SendError("She isn't here.");
                    return false;
                }
                var a = args.Trim().ToLowerInvariant().Split(' ', 2);
                var grown = player.World.Enemies.Values.Where(e => !e.Dead && Garden.Mine(e)).ToList();
                switch (a[0])
                {
                    case "go":
                        player.TeleportPosition(time, bella.X, bella.Y + 9, true);
                        break;
                    case "hp":
                        if (a.Length > 1 && float.TryParse(a[1], CultureInfo.InvariantCulture, out var part))
                            bella.Health = Math.Max(1, (int)(bella.MaxHealth * part));
                        break;
                    case "weed":
                        foreach (var e in grown.Where(e => !Garden.Flower(e) && !e.HasConditionEffect(Shared.resources.ConditionEffectIndex.Invulnerable)
                            && !e.HasConditionEffect(Shared.resources.ConditionEffectIndex.Invincible)))
                            e.Death(ref time);
                        break;
                }
                player.SendInfo($"Belladonna {bella.Health}/{bella.MaxHealth} ({bella.CurrentState?.Name}); "
                    + string.Join(", ", grown.Where(e => !e.Dead).GroupBy(e => e.ObjectDesc.IdName).Select(g => $"{g.Count()} {g.Key}")));
                return true;
            }
        }
    }
}
