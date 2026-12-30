using System;

[Flags]
public enum MessageId : byte
{
    FAILURE = 0,
    CREATE_SUCCESS = 1,
    CREATE = 2,
    PLAYERSHOOT = 3,
    MOVE = 4,
    PLAYERTEXT = 5,
    TEXT = 6,
    SERVERPLAYERSHOOT = 7,
    DAMAGE = 8,
    UPDATE = 9,
    UPDATEACK = 10,
    NOTIFICATION = 11,
    NEWTICK = 12,
    INVSWAP = 13,
    USEITEM = 14,
    SHOWEFFECT = 15,
    HELLO = 16,
    GOTO = 17,
    INVDROP = 18,
    INVRESULT = 19,
    RECONNECT = 20,
    PING = 21,
    PONG = 22,
    MAPINFO = 23,
    LOAD = 24,
    PIC = 25,
    SETCONDITION = 26,
    TELEPORT = 27,
    USEPORTAL = 28,
    DEATH = 29,
    BUY = 30,
    BUYRESULT = 31,
    AOE = 32,
    GROUNDDAMAGE = 33,
    PLAYERHIT = 34,
    ENEMYHIT = 35,
    AOEACK = 36,
    SHOOTACK = 37,
    OTHERHIT = 38,
    SQUAREHIT = 39,
    GOTOACK = 40,
    EDITACCOUNTLIST = 41,
    ACCOUNTLIST = 42,
    QUESTOBJID = 43,
    CHOOSENAME = 44,
    NAMERESULT = 45,
    CREATEGUILD = 46,
    GUILDRESULT = 47,
    GUILDREMOVE = 48,
    GUILDINVITE = 49,
    ALLYSHOOT = 50,
    ENEMYSHOOT = 51,
    REQUESTTRADE = 52,
    TRADEREQUESTED = 53,
    TRADESTART = 54,
    CHANGETRADE = 55,
    TRADECHANGED = 56,
    ACCEPTTRADE = 57,
    CANCELTRADE = 58,
    TRADEDONE = 59,
    TRADEACCEPTED = 60,
    CLIENTSTAT = 61,
    CHECKCREDITS = 62,
    ESCAPE = 63,
    FILE = 64,
    INVITEDTOGUILD = 65,
    JOINGUILD = 66,
    CHANGEGUILDRANK = 67,
    PLAYSOUND = 68,
    GLOBAL_NOTIFICATION = 69,
    RESKIN = 70,
    PARTY_INVITE = 71,
    INVITED_TO_PARTY = 72,
    JOIN_PARTY = 73,
    USE_STORAGE = 74,
    SWITCH_MUSIC = 75,
    MARKET_SEARCH = 76,
    MARKET_SEARCH_RESULT = 77,
    MARKET_BUY = 78,
    MARKET_BUY_RESULT = 79,
    MARKET_ADD = 80,
    MARKET_ADD_RESULT = 81,
    MARKET_REMOVE = 82,
    MARKET_REMOVE_RESULT = 83,
    MARKET_MY_OFFERS = 84,
    MARKET_MY_OFFERS_RESULT = 85,
    BREAKDOWN_SLOT = 86,
    IMMINENT_ARENA_WAVE = 87,
    VIEW_RADIUS = 88,
    // The client asks for its quest's top damage dealers (once a connection); the AIR client
    // never asks, so it never gets QUEST_DAMAGE.
    QUEST_DAMAGE_SUBSCRIBE = 89,
    QUEST_DAMAGE = 90,
    // The same for everyone who hit the quest, with their classes, its maximum health and
    // whether it has died (the client keeps the bosses it fought).
    QUEST_DAMAGE_FULL_SUBSCRIBE = 91,
    QUEST_DAMAGE_FULL = 92,
    // The client asks for its character's fame records (kills, dungeons, accuracy...), and gets
    // them every few seconds while they change.
    FAME_STATS_SUBSCRIBE = 93,
    FAME_STATS = 94,
    // The Divine Forge's window (Rust client): the client asks for the recipes and sell prices
    // (FORGE_DATA), forges a recipe from inventory slots or sells slots for fame, and gets
    // FORGE_RESULT for each. The AIR client never sends them.
    FORGE_DATA_REQUEST = 95,
    FORGE_DATA = 96,
    FORGE = 97,
    FORGE_SELL = 98,
    FORGE_RESULT = 99,
    // The forge storage's shards (after FORGE_DATA_REQUEST and when they change), and the
    // client taking one out into the inventory. An older client ignores FORGE_SHARDS.
    FORGE_SHARDS = 100,
    FORGE_WITHDRAW = 101,
    // What the account's vault holds that the forge can take (after FORGE_DATA_REQUEST and each
    // forging). An older client ignores it.
    FORGE_VAULT = 102,
    // Quests, daily login rewards and achievements (Rust client): the client asks for them
    // (QUESTS_REQUEST), gets them all (QUESTS_DATA) and from then on what changes
    // (QUEST_PROGRESS) and popups (QUEST_NOTICE); it claims rewards, swaps a quest or picks a
    // name colour (QUEST_CLAIM) and gets QUEST_RESULT. The server sends none of these to a client
    // that never asked, so the AIR client and older Rust clients never get them.
    QUESTS_REQUEST = 103,
    QUESTS_DATA = 104,
    QUEST_CLAIM = 105,
    QUEST_RESULT = 106,
    QUEST_NOTICE = 107,
    QUEST_PROGRESS = 108,
    // The Enchanter's window (Rust client, ImprintHandlers.cs): the client asks for the forge
    // storage's shards (answered with FORGE_SHARDS), imprints an inventory slot's item and gets
    // IMPRINT_RESULT. The AIR client and older Rust clients never send them.
    IMPRINT_REQUEST = 109,
    IMPRINT = 110,
    IMPRINT_RESULT = 111,
    // The Enthroned gear in the account's vault (after IMPRINT_REQUEST and each vault imprint), and
    // the client imprinting one of them by chest and slot.
    IMPRINT_VAULT = 112,
    IMPRINT_VAULT_APPLY = 113,
    // The vault window (Rust client, VaultContentsHandler.cs): every item in the account's vault
    // chests, by chest and slot, and where the chests stand when the player is in their vault.
    // Read-only. The AIR client and older Rust clients never ask.
    VAULT_CONTENTS_REQUEST = 114,
    VAULT_CONTENTS = 115,
    // A realm's events (Rust client, RealmManager.Events.cs): the client asks for them once in each
    // world (REALM_EVENTS_SUBSCRIBE), and in a realm gets the running events, its side quests and
    // Realm 2's beacons with the count to close it (REALM_EVENTS) whenever they change; it picks
    // the one its quest arrow follows (QUEST_PICK, 0 for the nearest as before). The AIR client
    // and older Rust clients never ask, so they're never sent REALM_EVENTS.
    REALM_EVENTS_SUBSCRIBE = 116,
    REALM_EVENTS = 117,
    QUEST_PICK = 118,
    // The Arena's votes between waves (Rust client, DoomedBattleArena): the client votes to start
    // the next wave or to combine waves (ARENA_VOTE, 255 to subscribe), and gets everyone's votes
    // (ARENA_VOTES) whenever they change. The AIR client and older Rust clients never subscribe;
    // typing GO in chat still counts as a vote to start.
    ARENA_VOTE = 119,
    ARENA_VOTES = 120,
    // The Marketplace window (Rust client 2.3.3, MarketHandlers.cs): the client asks for the
    // listings with the version it has (MARKET_BROWSE), and gets them when they changed, with its
    // Marketplace box and history every time (MARKET_LISTINGS); it lists an item from the
    // inventory or the vault (MARKET_SELL), buys, takes back or collects (MARKET_ACT), and each
    // of those is answered by MARKET_RESULT. Older clients use MARKET_SEARCH to MARKET_MY_OFFERS.
    MARKET_BROWSE = 121,
    MARKET_LISTINGS = 122,
    MARKET_SELL = 123,
    MARKET_ACT = 124,
    MARKET_RESULT = 125,
    // A player's /visit (Rust client 2.3.7, Command.Visit): the client says once in each world
    // that it can show visit requests (VISIT_ANSWER 255), is asked whether someone may join it
    // (VISIT_REQUEST, with no seconds when the request has gone), and answers 1 (Yes) or 0 (No).
    // From 2.3.8 it also says it can show /summon requests (VISIT_ANSWER 254), which VISIT_REQUEST
    // then marks with a last byte. Clients that never said so get the request in chat (/yes, /no).
    VISIT_ANSWER = 126,
    VISIT_REQUEST = 127,
    // Community goals (Rust client, core/community/CommunityGoals.cs): the client asks for them
    // once in each world and every few seconds while their window is open (COMMUNITY_REQUEST),
    // gets them all (COMMUNITY_DATA), claims a tier or the top prize (COMMUNITY_CLAIM), and gets
    // popups (COMMUNITY_NOTICE): a claim's answer, a tier the server reached, the week's goals.
    // The AIR client and older Rust clients never ask, and get the news in the chat instead.
    COMMUNITY_REQUEST = 128,
    COMMUNITY_DATA = 129,
    COMMUNITY_CLAIM = 130,
    COMMUNITY_NOTICE = 131,
    // A world of stacked floors (StairTowerWorld): the floors above the map, sent on entering
    // (LAYERS), and the height the client walks at, before each MOVE there (HEIGHT).
    LAYERS = 132,
    HEIGHT = 133,
    // Pings (Rust client, the middle mouse button; Player.Pings.cs): the client says once in each
    // world that it can show them (PING_MARK 255), which the server answers with a PING_SHOW of
    // kind 255, so the client only pings a server that knows pings. A ping (PING_MARK 0-4) goes to
    // the player's party and guild in the world and the players near them or the ping
    // (PING_SHOW). The AIR client and older Rust clients never say so, and get none.
    PING_MARK = 134,
    PING_SHOW = 135,
    // The Collection in the vault (Rust client 2.3.10, CollectionHandler.cs): the client asks
    // (COLLECTION_REQUEST) and gets every piece of gear there is to collect, what the account has
    // had, and where the untiered gear comes from (COLLECTION).
    COLLECTION_REQUEST = 136,
    COLLECTION = 137,
    // The Pen Keeper by the Arena court (Rust client 2.3.10, PetPen.cs): the client asks or acts
    // (PET_PEN_ACT: 0 asks, 1 takes the pet back, 2 puts in the pet of an inventory slot's
    // generator, 3 raises it Small to Medium with a Superburger, 4 gives him the inventory's Shards
    // of the Mad God, which he keeps for the account, 5 raises it Medium to Large with 25 of them)
    // and gets the pet as it is now, with the shards he keeps and what happened (PET_PEN).
    PET_PEN_ACT = 138,
    PET_PEN = 139,
    // The Nexus's places on the minimap (Rust client 2.3.10, NexusPlaces.cs): the client asks on
    // entering the Nexus (NEXUS_PLACES_REQUEST) and gets where its NPCs and portals stand, so the
    // map shows the way to them before anyone has walked there (NEXUS_PLACES).
    NEXUS_PLACES_REQUEST = 140,
    NEXUS_PLACES = 141,
    // The Cosmic Anvil (Rust client 2.4.7, CorruptHandler.cs): corrupt the Enthroned item in an
    // inventory slot with an Unstable Essence (CORRUPT); the answer says how each value moved
    // (CORRUPT_RESULT). Numbered from 160, clear of the ids Meapy's releases take next.
    CORRUPT = 160,
    CORRUPT_RESULT = 161,
    // The Scrying Glass in the Nexus (Rust client 2.5.9, core/spectate/SpectatorHub.cs): the
    // client asks to watch while the glass is in view, opens and closes its big view and steps
    // between players (SPECTATE: 0 stop, 1 watch the glass, 2 open the big view, 3 next, 4
    // previous, 5 close it, 6 stay on the one shown, 7 let the glass pick again, 8 ask to join the one shown: a /visit request). The server says who is shown, in which world (SPECTATE_INFO, a new
    // serial each time the picture starts afresh), and sends what that player sees, each message
    // wrapped with the serial and its own id (SPECTATE_FEED: Update, NewTick, shots, effects).
    // SPECTATE_STATUS has the list's place and how many watch; the big view's watchers talk in
    // SPECTATE_SAY, which reaches them all as SPECTATE_CHAT.
    SPECTATE = 162,
    SPECTATE_INFO = 163,
    SPECTATE_FEED = 164,
    SPECTATE_STATUS = 165,
    SPECTATE_CHAT = 166,
    SPECTATE_SAY = 167,
    // Lingering at the grave (Rust client 2.5.13, Player.Grave.cs): the client says once in each
    // world that it can stay as a ghost when it dies (GRAVE 255). Its death then comes with
    // GRAVE_INFO (how long the ghost may stay, ms) and the connection stays open, until the client
    // closes it to go on to its death screen. Clients that never said so are disconnected at death.
    GRAVE = 168,
    GRAVE_INFO = 169,
    // The Arena's rounds (Rust client 2.6.1, Season 2: ArenaRounds.cs), to clients that subscribed
    // to its votes (ARENA_VOTE 255): what the next fight will be while the votes are open, what a
    // fight is as it begins, an Empowered boss rising in it, and a boss rush's next boss.
    ARENA_ROUND = 170,
    // The Realm Pass (Rust client 2.6.1, core/pass/PassTracker.cs): the client asks for the pass
    // window's data or acts on it (PASS_ACT: 0 ask, 1 claim a tier or -1 all, 2 unlock the Gilded
    // track at the price shown, 3 wear an aura, 4 wear a name colour, 5 open the caches); it gets
    // the window's data (PASS_DATA), each gain of pass XP once it has asked (PASS_XP), and each
    // act's answer (PASS_RESULT).
    PASS_ACT = 171,
    PASS_DATA = 172,
    PASS_XP = 173,
    PASS_RESULT = 174,
    // Gilded Realm Pass perks (Rust client 2.6.4). COMMUNITY_BOOST rallies a community goal: for a
    // while everyone's share of it counts double, and the one who rallied shares its top prize
    // (CommunityGoals.Rally; the answer is a COMMUNITY_NOTICE and a fresh COMMUNITY_DATA). The
    // dungeon guide: the client says once in each world that it can show the way (GUIDE_SUBSCRIBE,
    // 1 on, 0 off) and a Gilded player in a dungeon gets the shortest walk to its boss every
    // second or so (DUNGEON_GUIDE, Player.Guide.cs).
    COMMUNITY_BOOST = 175,
    GUIDE_SUBSCRIBE = 176,
    DUNGEON_GUIDE = 177,
    // The Marketplace's deals (Rust client 2.6.12, MarketHandlers.cs), only once MARKET_LISTINGS
    // said the server has them: offers and auction bids, buy orders, and an item's last sales
    // (MARKET_DEAL; each answered by MARKET_RESULT, the sales by MARKET_PRICES).
    MARKET_DEAL = 178,
    MARKET_PRICES = 179,
    // An auction's bids (Rust client 2.7.1), after MARKET_DEAL 9.
    MARKET_BIDS = 180,
    // The Realmforge (Rust client 2.7.1, RealmforgeHandler.cs): the realm's signature lines forged,
    // tempered and re-formed at the Divine Forge, each answered by REALMFORGE_RESULT.
    REALMFORGE = 181,
    REALMFORGE_RESULT = 182,
    // Squares of a world of stacked floors changed while players are in it (the Duat's map,
    // built as the run gets there: World.SetFloorTiles), for the Rust client; anyone arriving
    // later gets them in LAYERS.
    FLOOR_TILES = 183,
    // The keys held, for a death replay (the Rust client, core/replay/ReplayRecorder.cs): the
    // client offers them once in each world (REPLAY_KEYS 255); a world that keeps death replays
    // answers with REPLAY_KEYS (no body), and from then on the client says each change of what it
    // holds (the bits of ReplayRecorder.Key*). An older server doesn't know it: one unknown
    // message per world, and no answer, so nothing more is sent.
    REPLAY_KEYS = 184,
    // The Records' Death fame (Rust client): the client asks (no body) what its character's death
    // would pay now, every few seconds while it shows, and the same id answers (DeathFame: the
    // fame, the total and every bonus, met or not). An older server ignores the ask.
    DEATH_FAME = 185,
    // the vault window: move an empty chest to the Hard Mode section or back (chest number, to hard)
    VAULT_CHEST_MOVE = 186,
    // A new player's guide (the Rust client; core/adventurers/Guides.cs): the client says once in
    // each world that it knows them (GUIDE_LINE, no body), when the quest data has First Steps to
    // do; from then on the guide's lines come as GUIDE_LINE, in place of English balloons, and who
    // is guiding and where as GUIDE_STATE.
    GUIDE_LINE = 187,
    GUIDE_STATE = 188,
    // The Key & Pet Storage in the vault and the larger guild halls (Rust client 2.7.8,
    // core/keypets/KeyPetStorage.cs): the client asks or acts (KEY_PETS_ACT), and gets everything
    // kept in it, its limits and what the next ones cost, with what the act came to (KEY_PETS).
    KEY_PETS_ACT = 189,
    KEY_PETS = 190,
    // Tracking in the realm (the Rust client 2.7.11's Track window; RealmManager.Track.cs): the client
    // asks for the list of what there is, or has something tracked or no more (TRACK), and gets the
    // list (TRACK_LIST), where what it tracks is as that changes (TRACK_STATE), and from then on in
    // that world each land it walks into (LAND_HERE). An older server ignores the ask.
    TRACK = 191,
    TRACK_LIST = 192,
    TRACK_STATE = 193,
    LAND_HERE = 194,
    // The Crucible's climb (Rust client 2.6.4, CrucibleWorld.cs): lobby countdowns, ascents,
    // champions arriving, their phases, floors cleared and the victory, for its banners and sky.
    CRUCIBLE = 175,
    // From the world proxy (tools/world_proxy.py), before the client's first message: the
    // client's address. Only taken on a connection from this PC; clients never send it.
    PROXY_INFO = 250
}