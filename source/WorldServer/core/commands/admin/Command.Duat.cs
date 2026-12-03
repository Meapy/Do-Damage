using System.Linq;
using NLog;
using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.logic.behaviors;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // Testing the Duat (behaviors/Duat.cs), admins only, inside it: `/duat` shows the run,
        // `/duat keeper` goes to the current keeper's platform, `/duat dais` back to the dais, and
        // `/duat pass` counts the current trial's objective as met.
        internal class DuatTest : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "duat";
            private static readonly Logger Log = LogManager.GetCurrentClassLogger();

            protected override bool Process(Player player, TickTime time, string args)
            {
                var world = player.World;
                if (world?.IdName != "The Duat")
                {
                    player.SendError("Only in the Duat.");
                    return false;
                }
                var duat = DuatRun.Of(world);
                switch (args.Trim().ToLowerInvariant())
                {
                    case "keeper":
                        if (duat.Platform == null)
                        {
                            player.SendError("No keeper yet.");
                            return false;
                        }
                        var p = DuatLayout.Platform(duat.Platform);
                        player.TeleportPosition(time, p.X + 3, p.Y + 3, true, DuatLayout.Height(p.Floor));
                        return true;
                    case "dais":
                        player.TeleportPosition(time, DuatLayout.CentreX, DuatLayout.CentreY + 3, true, DuatLayout.Height(2));
                        return true;
                    case "pass":
                        duat.Objective = true;
                        player.SendInfo("The current trial's objective counts as met.");
                        return true;
                }
                var k = DuatUtil.Find(world, DuatUtil.Kheperu);
                var hp = k == null ? "gone" : $"{k.Health * 100.0 / k.MaxHealth:0.0}% ({k.CurrentState?.Name})";
                var line = $"Duat: round {duat.Round + 1}, Kheperu {hp}, stretch ends at {duat.Until * 100:0}%, " +
                    $"keeper {(duat.Round < duat.Keepers.Count ? duat.Keepers[duat.Round].Keeper : "-")}, " +
                    $"trial {(duat.Round < duat.Trials.Count ? duat.Trials[duat.Round] : "-")} (met {duat.Objective}), " +
                    $"failures {duat.Failures}, your Unmade {player.Unmade}, cancelled {duat.Cancelled}, " +
                    $"open {string.Join(" + ", duat.Open.OrderBy(s => s))}, " +
                    $"monsters {string.Join(", ", world.Enemies.Values.Where(e => !e.Dead).GroupBy(e => e.ObjectDesc.IdName).Select(g => $"{g.Key} x{g.Count()}"))}";
                player.SendInfo(line);
                Log.Info(line);
                return true;
            }
        }
    }
}
