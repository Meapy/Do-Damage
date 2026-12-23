using System;
using System.Linq;
using System.Reflection.Metadata.Ecma335;

namespace Shared
{
    public class ServerSettings
    {
        public bool supporterOnly { get; set; } = false;
        public double lootEvent { get; set; } = 0; // .5 gives 50%
        public double expEvent { get; set; } = 0;
        public double wkndBoost { get; set; } = 0.30;
        // The chance an untiered item a monster drops is Shiny (Shared/resources/ShinyRolls.cs), .025 is
        // 1 in 40. 0: none drop; those found stay as they are.
        public double shinyChance { get; set; } = 0;
        // A damage event: the enemies named (object ids) deal this much less damage, .2 is 20%
        // (WorldServer/core/DamageEvent.cs). 0: none.
        public double damageEvent { get; set; } = 0;
        public string[] damageEventEnemies { get; set; } = new string[] { };
        public string logFolder { get; set; } = "undefined";
        public int maxConnections { get; set; } = 0;
        public int maxPlayers { get; set; } = 0;
        public int maxRealms { get; set; } = 1;
        public string resourceFolder { get; set; } = "undefined";
        // Where the published game client is (tools/build_client_rs.py --publish), served at
        // /client/ for players' clients to update from. Empty: dist/client in the checkout the
        // server runs from.
        public string clientFolder { get; set; } = "";
        // The account server: what the Discord bot proves itself with for linking accounts and
        // resetting passwords (App/Controllers/DiscordController.cs), or BSK_DISCORD_SECRET in the
        // environment. Empty: no linking. deploy/deploy.py sets it (SETUP-LOCAL.md, "Discord").
        public string discordSecret { get; set; } = "";
        // The account server's gold store (App/Controllers/GoldController.cs, dodmg.com/gold):
        // PayPal's keys and where the money goes. Without a client id and secret it sells nothing.
        // deploy/deploy.py fills it from deploy/paypal.local.json (SETUP-LOCAL.md, "Gold store").
        public PayPalSettings paypal { get; set; } = new PayPalSettings();
        public int restartTime { get; set; } = 0;
        // An isolated test stack (tools/testclient/iso_stack.py sets it; never the live servers):
        // every character that enters a world is maxed, as /max does, at full health and mana,
        // with a Lil' Oryx pet to keep them up (Player.TestStackStart).
        public bool testStack { get; set; } = false;
        // The first world id is worldIdBase + 1. Each world server behind the proxy gets its own
        // range (1000000 for slot a, 2000000 for b), so the proxy knows which one has a world.
        public int worldIdBase { get; set; } = 0;
        // The Redis hash that keeps this server's realms across restarts (RealmSnapshots). Each
        // server in the list (Europe, Europe 2) needs its own, or one opens the other's realms;
        // the slots of one server share theirs.
        public string realmsKey { get; set; } = "realms";
        // On an admin-only server (Testing): where everyone else is sent instead of being turned
        // away, "<host>:<port>" (the main server's, play.dodmg.com:2051). Empty: turned away.
        public string sendPlayersTo { get; set; } = "";
        public string version { get; set; } = "undefined";
        // An event's maps, such as "Christmas": a world whose map is "<map>.jm" plays
        // "<map> <mapEvent>.jm" instead where there is one (its floors too). Empty: the seasons'
        // (Shared/resources/MapEvents.cs: Christmas all December, the Nexus islands snowed in,
        // tools/build_nexus_christmas.py); "none": never.
        public string mapEvent { get; set; } = "";
        // The free guilds event: making a guild costs nothing until this moment, in UTC
        // ("2026-12-01T00:00:00Z"; Shared/database/guild/GuildPrice.cs). Empty: none.
        public string freeGuildsUntil { get; set; } = "";
        // Timed events, each with its name, start, end and effects (Shared/resources/ServerEvents.cs),
        // such as Halloween Sweet Treats' doubled potion drops. Each runs only between its dates.
        public resources.ServerEvent[] events { get; set; } = new resources.ServerEvent[] { };
        // The Lantern Company, the NPC adventurers who walk about the Nexus and Realm 2 and guide new
        // players (WorldServer/core/adventurers); an admin's /company off does it until a restart.
        public bool adventurers { get; set; } = true;
        public int[] whitelist { get; set; } = new int[] { };
        // A player who stands still in the Nexus this long is saved and sent back to the
        // character list (Shared/NexusAfk.cs); admins are exempt. 0: never.
        public double nexusAfkMinutes { get; set; } = 20;
    }
}
