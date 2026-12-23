using System;
using System.Linq;
using Shared;
using WorldServer.core.adventurers;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

namespace WorldServer.core.commands
{
    // A new player's guide (core/adventurers/Guides.cs): talk to it, let it take you where the step is
    // done, send it away or have it back. The client's panel and First Steps box say these.
    internal class GuideCommand : Command
    {
        public override string CommandName => "guide";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (player.Guides == null || player.World is TestWorld)
                return false;
            switch (args.Trim().ToLowerInvariant())
            {
                case "talk":
                    player.Guides.Ask(time);
                    return true;
                case "go":
                    player.Guides.Go(time);
                    return true;
                case "off":
                    player.Guides.SendAway(true);
                    return true;
                case "on":
                    player.Guides.SendAway(false);
                    return true;
                default:
                    player.SendInfo("Your guide through the First Steps: /guide talk, /guide go (where your step is done), /guide off (you know your way) and /guide on.");
                    return true;
            }
        }
    }

    // Staff: the Lantern Company (core/adventurers).
    internal class CompanyCommand : Command
    {
        public override RankingType RankRequirement => RankingType.Admin;
        public override string CommandName => "company";

        protected override bool Process(Player player, TickTime time, string args)
        {
            var company = player.GameServer.Company;
            var worlds = player.GameServer.WorldManager;
            switch (args.Trim().ToLowerInvariant())
            {
                case "on":
                case "off":
                    company.On = args.Trim().ToLowerInvariant() == "on";
                    player.SendInfo(company.On ? "The Lantern Company is on." : "The Lantern Company goes home, until /company on or a restart.");
                    return true;
                case "":
                case "status":
                    player.SendInfo(company.Status());
                    player.SendInfo($"Nexus: {worlds.Nexus.Company?.Status()}");
                    foreach (var dungeon in worlds.GetWorlds().Where(w => w.Band != null && !w.Deleted))
                        player.SendInfo($"{dungeon.GetDisplayName()}: {dungeon.Band.Status()}");
                    foreach (var realm in worlds.GetWorlds().OfType<RealmWorld>().Where(r => r.Company != null))
                    {
                        player.SendInfo($"{realm.GetDisplayName()}: {realm.Company.Status()}");
                        player.SendInfo(realm.RealmManager.CompanyStatus());
                    }
                    return true;
                case "here":
                    player.SendInfo((player.World as RealmWorld)?.Company?.Fetch(player) ?? "Only in the Nexus's Realm 2.");
                    return true;
                case "empty":
                case "empty all":
                    var all = args.Trim().EndsWith("all", StringComparison.OrdinalIgnoreCase);
                    var open = worlds.GetWorlds().OfType<RealmWorld>().FirstOrDefault(r => r.Company != null && !r.Closed);
                    if (open == null)
                        player.SendInfo("No realm of theirs is open.");
                    else
                        open.Post(() => player.SendInfo(open.RealmManager.CompanyHurry(all)));
                    return true;
                default:
                    player.SendInfo("Usage: /company on | off | status | here (the party in this realm comes to you) | empty (as if the realm had been empty for ten minutes: they beat an event) | empty all (one after another)");
                    return false;
            }
        }
    }
}
