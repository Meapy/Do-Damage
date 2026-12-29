using System;
using System.Collections.Generic;
using System.Linq;
using Shared;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.utils;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.worlds.impl
{
    // The Support Bot by the Nexus spawn: it tells new players about /gear (now and then, and to
    // each player who comes near) and every five minutes puts out a wave of GIFT_COUNT XP ducks
    // on the pond round the spawn's island, a new wave only once every duck of the last one has
    // been shot down. A level 1 character arriving doesn't wait for that: the ones shot down are
    // replaced at once, so there are always GIFT_COUNT for them (NewcomerArrived). The bot is
    // Doomed Realms' pet, its pet behaviour cleared so it stands still;
    // the ducks (`NG XP Duck`, tools/build_nexus_garden.py) have the testing objects' XP Gift's
    // numbers: 600 HP, no attacks, the usual kill experience. At Christmas the pond is frozen
    // (MapEvents, tools/build_nexus_christmas.py): the ducks waddle on its ice instead, in Santa
    // hats (`NX XP Duck`, the same numbers). Halfway between the
    // gift checks, every five minutes too, it opens a portal to a random dungeon south of the
    // spawn, which stays until the next one replaces it or its dungeon is cleared. Players inside
    // stay: a dungeon lives while it has players, whatever happens to its portal.
    public sealed class NexusGuide
    {
        private const string BOT = "Support Bot";
        // the XP gifts: ducks swimming in the pond round the spawn's island (tools/build_nexus_garden.py)
        private const string GIFT = "NG XP Duck";
        // at Christmas, on the frozen pond (`ICE`, tools/build_nexus_christmas.py)
        private const string CHRISTMAS_GIFT = "NX XP Duck";
        private const string ICE = "NX Ice";
        private const string NAME = "#Support Bot";
        private const int GIFT_COUNT = 100;
        private const float GIFT_INTERVAL = 300f;   // seconds
        private const float TALK_INTERVAL = 45f;
        private const float TALK_RANGE = 15f;
        private const float GREET_RANGE = 5f;
        private const float GREET_AGAIN = 300f;     // a player is greeted again after this long

        // beside the spawn: the bot on the map's Nexus_Bot tile, its portal on Nexus_Dungeon, the
        // ducks on the pond round the spawn (the middle of the Spawn region's tiles, on their
        // floor). A map without the markers has them where the garden did (tools/build_nexus.py,
        // CENTRE (68, 61), the spawn 5 tiles square on an island of deck about 11 tiles round):
        // the bot left of the Armoire, the portal south of it
        private static readonly (float X, float Y) BotSpot = (66.5f, 65.5f);
        private static readonly (float X, float Y) Centre = (68.5f, 61.5f);
        // the pond reaches from the island's edge (about 11 tiles out) to about 18
        private const float GIFT_MIN_RADIUS = 10f;
        private const float GIFT_MAX_RADIUS = 19f;
        // the Support Bot is Doomed Realms' pet, drawn small (Size 40); by the spawn it stands taller
        private const int BOT_SIZE = 90;
        // the dungeon portal (without a marker): on the island south of the spawn, past the Armoire
        private static readonly (float X, float Y) PortalSpot = (68.5f, 68.5f);

        // the dungeons it picks from: those realm monsters drop, and a few more of the same kind
        private static readonly string[] DungeonPortals =
        {
            "Pirate Cave Portal", "Forest Maze Portal", "Spider Den Portal", "Snake Pit Portal", "Glowing Portal",
            "Undead Lair Portal", "Abyss of Demons Portal", "Toxic Sewers Portal", "Treasure Cave Portal",
            "Mad Lab Portal", "Manor of the Immortals Portal", "Puppet Theatre Portal", "Haunted Cemetery Portal",
            "Woodland Labyrinth", "The Crawling Depths", "Candyland Portal", "Ice Cave Portal",
            "Tomb of the Ancients Portal", "Ocean Trench Portal", "Davy Jones' Locker Portal", "Mountain Temple Portal",
        };

        // tips for new players, said in turn, each followed by the XP gifts' news (GiftNews)
        private static readonly string[] Lines =
        {
            "New here? Type /gear for free starter gear!",
            "Type /godlands to jump straight to the Godlands, the realm's toughest and richest part. Get some levels first!",
            "Type /realm to go to a realm. Your Nexus key, or the Nexus button on a phone, brings you back here from anywhere.",
            "The spawn heals you while you stand on it, and so do the stone water basins around it.",
            "Type /vault to store items in your vault; they stay safe when a character dies.",
            "Type /shop to see the shops: abilities, weapons, armor, potions and keys for fame.",
            "The realm portal is sunk into the floor of the shrine, north-west across the cobbled bridge: walk onto it to enter.",
            "The Divine Forge, in the village east of the spawn just north of the shopping street, forges items and buys the ones you don't need for fame. /forge takes you there.",
            "The Marketplace is in the village east of the spawn: talk to the Market Broker to sell your items to other players for fame, or buy theirs. /market takes you there.",
            "Type /tell <name> <message> to whisper, and /trade <name> to trade.",
            "Type /commands to see every command you can use.",
            "Do Damage is open source: github.com/Meapy/Do-Damage",
            "Elder dungeons drop much better loot and have a chance of dropping a potion that will max a stat!"
        };

        // the same on the islands (a Nexus of floors), where the places are elsewhere
        private static readonly string[] IslandLines = Lines.Select(l =>
            l.StartsWith("The realm portal") ? "The realm portal is sunk into the floor of the shrine on the island below, south down the stone bridge: walk onto it to enter."
            : l.StartsWith("The Divine Forge") ? "The Divine Forge is in the smithy at the south-west of the market island, west across the bridge. It forges items and buys the ones you don't need for fame. /forge takes you there."
            : l.StartsWith("The Marketplace") ? "The Marketplace is on the market island, west across the bridge: talk to the Market Broker to sell your items to other players for fame, or buy theirs. /market takes you there."
            : l).Concat(new[] { "The Hall of Champions is on top of the Arena tower, east across the bridge. There's a bar up there too: mind the barman." }).ToArray();

        private readonly World _world;
        private Entity _bot;
        private readonly List<Entity> _gifts = new List<Entity>();
        private float _giftTimer;
        private bool _newcomer;     // a level 1 character arrived since the last update
        private float _dungeonTimer = GIFT_INTERVAL / 2;
        private Entity _portal;
        private float _clearedFor;
        private const float CLEARED_WAIT = 15f;     // seconds with no boss left before a dungeon counts as cleared
        private List<ushort> _dungeons;
        private float _talkTimer = TALK_INTERVAL;
        private float _greetCheck;
        private int _line;
        private bool _giftNewsNext;
        private readonly Dictionary<int, float> _greeted = new Dictionary<int, float>();   // player id, time left
        private float _clock;

        // where they are on this map (Init)
        private (float X, float Y) _botSpot = BotSpot, _portalSpot = PortalSpot, _centre = Centre;
        private int _pondLevel;

        public NexusGuide(World world) => _world = world;

        public void Init()
        {
            if (_world.Marker(TileRegion.Nexus_Bot) is { } bot)
                _botSpot = (bot.X, bot.Y);
            if (_world.Marker(TileRegion.Nexus_Dungeon) is { } portal)
                _portalSpot = (portal.X, portal.Y);
            var spawn = _world.RegionTiles(TileRegion.Spawn);
            if (spawn.Count > 0)
            {
                _centre = ((float)spawn.Average(s => s.Point.X) + 0.5f, (float)spawn.Average(s => s.Point.Y) + 0.5f);
                _pondLevel = _world.Levels == null ? 0 : (int)MathF.Round(spawn[0].Z / _world.LevelHeight);
            }
            var (x, y) = FindSpot(_botSpot);
            _bot = _world.CreateNewEntity(BOT, x, y);
            if (_bot == null)
                return;
            _bot.SwitchTo(null);    // not the pet that follows its owner
            _bot.Size = BOT_SIZE;
            _bot.ApplyPermanentConditionEffect(ConditionEffectIndex.Invincible);

            // only portals whose dungeon this server has
            var data = _world.GameServer.Resources.GameData;
            _dungeons = DungeonPortals
                .Select(n => data.IdToObjectType.TryGetValue(n, out var t) ? t : (ushort)0)
                .Where(t => t != 0 && data.Portals.TryGetValue(t, out var d) && d.DungeonName != null && data.GetWorld(d.DungeonName) != null)
                .ToList();
        }

        /// <summary>A level 1 character came into the Nexus: the next update fills the pond up for
        /// them (not at once: the world is still going through what's entering it).</summary>
        public void NewcomerArrived() => _newcomer = true;

        public void Update(ref TickTime time)
        {
            if (_bot == null)
                return;
            var dt = time.DeltaTime;
            _clock += dt;

            _giftTimer -= dt;
            if (_giftTimer <= 0)
            {
                _giftTimer = GIFT_INTERVAL;
                _gifts.RemoveAll(g => g.Dead);
                if (_gifts.Count == 0)
                    SpawnGifts();
            }
            if (_newcomer)
            {
                _newcomer = false;
                SpawnGifts();
            }

            _dungeonTimer -= dt;
            if (_dungeonTimer <= 0)
            {
                _dungeonTimer = GIFT_INTERVAL;
                OpenDungeon();
            }

            CheckCleared(dt);

            _talkTimer -= dt;
            if (_talkTimer <= 0)
            {
                _talkTimer = TALK_INTERVAL;
                if (_giftNewsNext)
                    SayNear(GiftNews());
                else
                {
                    var lines = _world.Levels != null ? IslandLines : Lines;
                    _line %= lines.Length;
                    SayNear(lines[_line], tip: true);
                    _line = (_line + 1) % lines.Length;
                }
                _giftNewsNext = !_giftNewsNext;
            }

            _greetCheck -= dt;
            if (_greetCheck <= 0)
            {
                _greetCheck = 0.5f;
                Greet();
            }
        }

        // the portal's dungeon is cleared once a boss has died there and no boss has been left for
        // CLEARED_WAIT seconds (a boss that spawns after another dies keeps it open), or it closed
        // with none left: close the portal
        private void CheckCleared(float dt)
        {
            if (!(_portal is Portal portal) || portal.Dead || !(portal.WorldInstance is World dungeon))
                return;
            _clearedFor = dungeon.QuestKills > 0 && dungeon.Quests.Count == 0 ? _clearedFor + dt : 0;
            // a cleared dungeon whose players have all left (so it closed) doesn't wait
            if (_clearedFor == 0 || (_clearedFor < CLEARED_WAIT && !dungeon.Deleted))
                return;
            _world.LeaveWorld(_portal);
            var name = portal.PortalDescr.DungeonName ?? portal.ObjectDesc.IdName;
            StaticLogger.Instance.Info($"Nexus: {name} ({dungeon.Id}) was cleared; its portal closed");
            if (!name.StartsWith("The "))
                name = "The " + name;
            SayNear($"{name} has been cleared, so I closed its portal. The next one opens in {Span(_dungeonTimer)}.");
        }

        // a portal to a random dungeon, in place of the last one
        private void OpenDungeon()
        {
            if (_dungeons.Count == 0)
                return;
            if (_portal != null && !_portal.Dead)
                _world.LeaveWorld(_portal);
            var (x, y) = FindSpot(_portalSpot);
            _portal = _world.CreateNewEntity(_dungeons[Random.Shared.Next(_dungeons.Count)], x, y);
            _clearedFor = 0;
            if (_portal == null)
                return;
            var name = (_portal.ObjectDesc as PortalDesc)?.DungeonName ?? _portal.ObjectDesc.IdName;
            StaticLogger.Instance.Info($"Nexus: opened a {name} portal");
            SayNear($"I opened a dungeon portal next to the spawn: {name}! It stays open for {Span(GIFT_INTERVAL)}.");
        }

        // how many gifts are left, and when the next ones come: new gifts come at the next check
        // (every GIFT_INTERVAL) that finds the last ones all shot down
        private string GiftNews()
        {
            _gifts.RemoveAll(g => g.Dead);
            var wait = Span(_giftTimer);
            if (_gifts.Count == 0)
                return $"All the XP ducks are gone! {GIFT_COUNT} new ones come in {wait}. Next dungeon portal in {Span(_dungeonTimer)}.";
            var left = _gifts.Count == 1 ? "1 XP duck is" : $"{_gifts.Count} XP ducks are";
            return $"{left} left on the pond! Shoot them all in the next {wait} and {GIFT_COUNT} new ones come. Next dungeon portal in {Span(_dungeonTimer)}.";
        }

        private static string Span(float seconds)
        {
            var s = Math.Max(1, (int)MathF.Ceiling(seconds));
            if (s < 60)
                return s == 1 ? "1 second" : $"{s} seconds";
            var m = (s + 30) / 60;
            return m == 1 ? "1 minute" : $"{m} minutes";
        }

        /// <summary>Dry ground at the island's edge by the duck nearest a spot; null without ducks.</summary>
        public (float X, float Y, float? Z)? Shore(float x, float y)
        {
            var duck = _gifts.Where(g => !g.Dead && g.World == _world).OrderBy(g => (g.X - x) * (g.X - x) + (g.Y - y) * (g.Y - y)).FirstOrDefault();
            if (duck == null)
                return null;
            var paths = new WalkPaths(_world);
            var (cx, cy) = _centre;
            var a = MathF.Atan2(duck.Y - cy, duck.X - cx);
            for (var r = 13f; r > 3; r -= 0.5f)
            {
                var (sx, sy) = (cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
                if (paths.Walkable((int)sx, (int)sy, _pondLevel))
                    return (sx, sy, _pondLevel * _world.LevelHeight);
            }
            return null;
        }

        // fills the pond up to GIFT_COUNT ducks, each on its own open tile (no object or other duck on
        // it) round the island, on the spawn's floor: its water, or at Christmas its ice
        private void SpawnGifts()
        {
            _gifts.RemoveAll(g => g.Dead);
            var missing = GIFT_COUNT - _gifts.Count;
            if (missing <= 0)
                return;
            var taken = _gifts.Select(g => ((int)g.X, (int)g.Y)).ToHashSet();
            var christmas = _world.MapEvent == MapEvents.Christmas;
            var data = _world.GameServer.Resources.GameData;
            var gift = christmas && data.IdToObjectType.ContainsKey(CHRISTMAS_GIFT) ? CHRISTMAS_GIFT : GIFT;
            var ice = christmas && data.IdToTileType.TryGetValue(ICE, out var iceType) ? iceType : (ushort)0xFFFF;
            var tiles = new List<(int X, int Y)>();
            var map = _world.Levels?[_pondLevel] ?? _world.Map;
            var (cx, cy) = _centre;
            for (var y = (int)(cy - GIFT_MAX_RADIUS); y <= cy + GIFT_MAX_RADIUS; y++)
                for (var x = (int)(cx - GIFT_MAX_RADIUS); x <= cx + GIFT_MAX_RADIUS; x++)
                {
                    var d = MathF.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    if (d < GIFT_MIN_RADIUS || d > GIFT_MAX_RADIUS || !map.Contains(x, y) || map[x, y].ObjType != 0 || map[x, y].TileId == 0xFF)
                        continue;
                    if (((int)_botSpot.X == x && (int)_botSpot.Y == y) || ((int)_portalSpot.X == x && (int)_portalSpot.Y == y))
                        continue;
                    var desc = data.Tiles[map[x, y].TileId];
                    if (!taken.Contains((x, y)) && !desc.NoWalk && (desc.Sink || map[x, y].TileId == ice))
                        tiles.Add((x, y));
                }
            var z = _world.Levels == null ? (float?)null : _pondLevel * _world.LevelHeight;
            foreach (var (x, y) in tiles.OrderBy(_ => Random.Shared.Next()).Take(missing))
            {
                var duck = _world.CreateNewEntity(gift, x + 0.5f, y + 0.5f, z);
                if (duck != null)
                    _gifts.Add(duck);
            }
            if (_gifts.Count > 0)
                SayNear($"{_gifts.Count} XP ducks on the pond! Shoot them for experience.");
        }

        // each player who comes near hears about /gear, at most once every GREET_AGAIN seconds
        private void Greet()
        {
            foreach (var id in _greeted.Where(g => g.Value <= _clock).Select(g => g.Key).ToList())
                _greeted.Remove(id);
            foreach (var player in _world.Players.Values)
            {
                if (_greeted.ContainsKey(player.Id) || player.SqDistTo(_bot) > GREET_RANGE * GREET_RANGE)
                    continue;
                _greeted[player.Id] = _clock + GREET_AGAIN;
                // someone on their First Steps has a guide; without one, they hear which comes next
                if (player.Guides?.HasGuide == true)
                    continue;
                var line = player.Quests?.Book.NewcomerStep is { } step
                    ? $"Hi {player.Name}! Your next step: {step.Describe()}"
                    : player.Level < commands.doomed.GearCommand.MAX_LEVEL
                    ? $"Hi {player.Name}! Type /gear for free starter gear, then /realm to go fight. /godlands takes you to the Godlands."
                    : $"Hi {player.Name}! Type /godlands to go straight to the Godlands.";
                player.Client.SendPacket(Speech(line));
            }
        }

        // (a tip isn't for someone whose guide is telling them what to do next)
        private void SayNear(string text, bool tip = false)
        {
            var packet = Speech(text);
            foreach (var player in _world.Players.Values)
                if (player.SqDistTo(_bot) < TALK_RANGE * TALK_RANGE && !(tip && player.Guides?.HasGuide == true))
                    player.Client.SendPacket(packet);
        }

        private Text Speech(string text) =>
            new Text() { Name = NAME, ObjectId = _bot.Id, NumStars = -1, BubbleTime = 5, Recipient = "", Txt = text };

        // the spot, or the nearest open tile to it if the map has changed
        private (float X, float Y) FindSpot((float X, float Y) spot)
        {
            for (var r = 0; r <= 3; r++)
                for (var dy = -r; dy <= r; dy++)
                    for (var dx = -r; dx <= r; dx++)
                        if (_world.IsPassable(spot.X + dx, spot.Y + dy, true))
                            return (spot.X + dx, spot.Y + dy);
            return spot;
        }
    }
}
