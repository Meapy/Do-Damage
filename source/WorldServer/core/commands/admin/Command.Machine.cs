using System;
using System.Linq;
using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.logic;
using WorldServer.logic.behaviors;

namespace WorldServer.core.commands
{
    public abstract partial class Command
    {
        // Testing The Machine (MachineWorld), admins only, inside it: `/machine` says where the fight stands,
        // `/machine hp 0.81` sets Null's health, `/machine call USEast` makes that the next group he calls,
        // `/machine quarter NE` the one the floor loses from now on, `/machine clear` ends the servers awake,
        // `/machine as crash` puts Null into that part of the fight (breach, firewalls, disconnect, crash,
        // crashing, reboot, servers1 to 4).
        internal class MachineTest : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "machine";

            protected override bool Process(Player player, TickTime time, string args)
            {
                if (player.World is not MachineWorld room)
                {
                    player.SendError("Only in The Machine.");
                    return false;
                }
                var a = args.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                var boss = room.Enemies.Values.FirstOrDefault(e => !e.Dead && e.ObjectDesc.IdName == MachineWorld.Boss);
                if (a.Length == 2 && a[0] == "hp" && boss != null && float.TryParse(a[1], System.Globalization.CultureInfo.InvariantCulture, out var part))
                    boss.Health = Math.Max(1, (int)(boss.MaxHealth * part));
                else if (a.Length == 2 && a[0] == "call")
                {
                    var group = BehaviorDb.MachGroups.Keys.FirstOrDefault(k => k.Equals(a[1], StringComparison.OrdinalIgnoreCase));
                    if (group == null)
                    {
                        player.SendError("One of " + string.Join(", ", BehaviorDb.MachGroups.Keys));
                        return false;
                    }
                    room.ForcedGroups.Enqueue(group);
                }
                else if (a.Length == 2 && a[0] == "quarter")
                    room.ForcedQuarter = MachineWorld.Quarters.FirstOrDefault(q => q.Equals(a[1], StringComparison.OrdinalIgnoreCase));
                else if (a.Length == 1 && a[0] == "clear" && BehaviorDb.MachGroups.TryGetValue(room.Group, out var awake))
                    foreach (var e in room.Enemies.Values.Where(e => !e.Dead && awake.Contains(e.ObjectDesc.IdName)).ToList())
                        e.Death(ref time);
                else if (a.Length == 2 && a[0] == "as" && boss != null)
                {
                    room.FloorBack();
                    Interregnum.Switch(boss, a[1]);
                }
                player.SendInfo($"{room.Fight}, called {(room.Group == "" ? "nobody" : room.Group)}; Null {boss?.Health}/{boss?.MaxHealth} ({boss?.CurrentState?.Name}); floor "
                    + $"{room.FloorState()}{(room.Quarter == "" ? "" : ", quarter " + room.Quarter)}; "
                    + string.Join(", ", room.Enemies.Values.Where(e => !e.Dead && e.CurrentState?.Name is "wake" or "fight").Select(e => $"{e.ObjectDesc.IdName} {e.Health}")));
                return true;
            }
        }

        // The Glitch by you in a few seconds, as if an event had fallen there (RealmManager.Glitch.cs), admins only
        internal class GlitchTest : Command
        {
            public override RankingType RankRequirement => RankingType.Admin;
            public override string CommandName => "glitch";

            protected override bool Process(Player player, TickTime time, string args)
            {
                if (player.World is not RealmWorld realm)
                {
                    player.SendError("Only in a realm.");
                    return false;
                }
                player.SendInfo(realm.RealmManager.GlitchNow(player));
                return true;
            }
        }
    }
}
