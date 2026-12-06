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
        // Testing the Duat (behaviors/Duat.cs, DuatKeepers.cs), admins only, inside it: `/duat`
        // shows the run, `/duat keeper` goes to the current keeper's platform, `/duat dais` back to
        // the dais, `/duat pass` and `/duat fail` end the current keeper's trial passed or failed,
        // `/duat next <name>` makes the keeper whose name has <name> in it the next to come, and
        // `/duat skip` brings Kheperu down to where his current boss phase ends (in his finale: to
        // Dawn, then to his end), and `/duat phase
        // <name>` puts him in the boss phase whose state has <name> in it (Veiled, Lights, Narrow,
        // Spiral, Flames, Stillness, Shadows, Forms) now if he's in one, else makes it his next
        // (`rebirth`: his finale, now).
        // Moving about builds the map on the way at once (DuatMap); `/duat show` builds all of it.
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
                var words = args.Trim().ToLowerInvariant().Split(' ', 2, System.StringSplitOptions.RemoveEmptyEntries);
                var keeperNow = duat.Round < duat.Keepers.Count ? DuatUtil.Find(world, duat.Keepers[duat.Round].Keeper) : null;
                switch (words.Length > 0 ? words[0] : "")
                {
                    case "keeper":
                        if (duat.Platform == null)
                        {
                            player.SendError("No keeper yet.");
                            return false;
                        }
                        duat.Map?.ShowNow();
                        var p = DuatLayout.Platform(duat.Platform);
                        player.TeleportPosition(time, p.X + 3, p.Y + 3, true, DuatLayout.Height(p.Floor));
                        return true;
                    case "dais":
                        duat.Map?.ShowNow();
                        player.TeleportPosition(time, DuatLayout.CentreX, DuatLayout.CentreY + 3, true, DuatLayout.DaisHeight);
                        return true;
                    case "show":
                        duat.Map?.ShowAll();
                        player.SendInfo("The whole Duat is there.");
                        return true;
                    case "pass":
                    case "fail":
                        if (keeperNow == null)
                        {
                            player.SendError("No keeper is out.");
                            return false;
                        }
                        if (words[0] == "pass")
                            DuatUtil.Switch(keeperNow, "Fall");
                        else
                            duat.Failed = true;
                        player.SendInfo($"{keeperNow.ObjectDesc.IdName}'s trial: {words[0]}ed.");
                        return true;
                    case "skip":
                    {
                        var kh = DuatUtil.Find(world, DuatUtil.Kheperu);
                        if (kh == null)
                        {
                            player.SendError("He isn't here.");
                            return false;
                        }
                        // in his finale: down to Dawn, then to his end
                        if (kh.CurrentState?.Name == "Rebirth")
                        {
                            var to = kh.Health > kh.MaxHealth * 0.15 ? 0.15 : 0.03;
                            kh.Health = System.Math.Max(1, (int)(kh.MaxHealth * to) - 1);
                            player.SendInfo($"Kheperu down to {to * 100:0}%.");
                            return true;
                        }
                        // before his first boss phase there's no mark to bring him down to
                        if (duat.Until <= 0)
                        {
                            player.SendError("His first boss phase hasn't begun.");
                            return false;
                        }
                        kh.Health = System.Math.Max(1, (int)(kh.MaxHealth * duat.Until) - 1);
                        player.SendInfo($"Kheperu down to {duat.Until * 100:0}%.");
                        return true;
                    }
                    case "phase":
                    {
                        var kh = DuatUtil.Find(world, DuatUtil.Kheperu);
                        var want = words.Length > 1 ? words[1] : "";
                        // his finale, now (the run's own end, the Rift and the spoils, only comes
                        // after the last keeper)
                        if (want.Length > 0 && "rebirth".Contains(want) && kh != null)
                        {
                            DuatUtil.Switch(kh, "Rebirth");
                            DuatBanner.Cue(world, DuatBanner.RebirthCue, kh.ObjectType);
                            player.SendInfo("Kheperu: Rebirth, now.");
                            return true;
                        }
                        var name = DuatRun.AllPatterns.FirstOrDefault(n => want.Length > 0 && n.ToLowerInvariant().Contains(want));
                        if (name == null)
                        {
                            player.SendError($"No boss phase has \"{want}\" in its name: {string.Join(", ", DuatRun.AllPatterns)}.");
                            return false;
                        }
                        var now = kh != null && DuatRun.AllPatterns.Contains(kh.CurrentState?.Name);
                        var called = duat.Platform != null && duat.Round < duat.Keepers.Count && duat.Keepers[duat.Round].Platform == duat.Platform;
                        var at = now ? duat.Round : duat.Round + (called ? 1 : 0);
                        if (at >= duat.Patterns.Count)
                        {
                            player.SendError("He has no boss phase left before the Rebirth.");
                            return false;
                        }
                        duat.Patterns[at] = name;
                        if (now)
                        {
                            DuatUtil.Switch(kh, name);
                            if (DuatBanner.PhaseCue(name) is var cue and > 0)
                                DuatBanner.Cue(world, cue, kh.ObjectType);
                        }
                        player.SendInfo(now ? $"Kheperu: {name}, now." : $"His next boss phase: {name}.");
                        return true;
                    }
                    case "next":
                    {
                        var want = words.Length > 1 ? words[1] : "";
                        var from = duat.Round + (keeperNow != null || duat.Platform != null && duat.Keepers[duat.Round].Platform == duat.Platform ? 1 : 0);
                        var at = duat.Keepers.FindIndex(from, k => want.Length > 0 && k.Keeper.ToLowerInvariant().Contains(want));
                        if (at < 0)
                        {
                            player.SendError($"No keeper still to come has \"{want}\" in its name: {string.Join(", ", duat.Keepers.Skip(from).Select(k => k.Keeper))}.");
                            return false;
                        }
                        (duat.Keepers[from], duat.Keepers[at]) = (duat.Keepers[at], duat.Keepers[from]);
                        player.SendInfo($"Next keeper: {duat.Keepers[from].Keeper}.");
                        return true;
                    }
                }
                var k = DuatUtil.Find(world, DuatUtil.Kheperu);
                var hp = k == null ? "gone" : $"{k.Health * 100.0 / k.MaxHealth:0.0}% ({k.CurrentState?.Name})";
                var line = $"Duat: round {duat.Round + 1}, Kheperu {hp}, stretch ends at {duat.Until * 100:0}%, " +
                    $"keeper {(duat.Round < duat.Keepers.Count ? duat.Keepers[duat.Round].Keeper : "-")}, " +
                    $"to come {string.Join(", ", duat.Keepers.Skip(duat.Round + 1).Select(k => k.Keeper))}, " +
                    $"failures {duat.Failures}, your Unmade {player.Unmade}, cancelled {duat.Cancelled}, " +
                    $"open {string.Join(" + ", duat.Open.OrderBy(s => s))}, " +
                    $"built {string.Join(", ", duat.Map?.ShownPieces.OrderBy(s => s) ?? Enumerable.Empty<string>())}{(duat.Map?.Building == true ? " (building)" : "")}, " +
                    $"monsters {string.Join(", ", world.Enemies.Values.Where(e => !e.Dead).GroupBy(e => e.ObjectDesc.IdName).Select(g => $"{g.Key} x{g.Count()}"))}";
                player.SendInfo(line);
                Log.Info(line);
                return true;
            }
        }
    }
}
