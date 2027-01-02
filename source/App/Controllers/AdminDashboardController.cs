using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shared;
using Shared.champions;
using Shared.database;
using Shared.database.account;
using Shared.database.character;
using Shared.database.guild;
using Shared.isc;
using Shared.isc.data;
using Shared.pass;
using Shared.database.leaderboard;
using Shared.quests;
using Shared.utils;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;

namespace App.Controllers
{
    [ApiController]
    [Route("admin-dashboard")]
    public sealed partial class AdminDashboardController : ControllerBase
    {
        private const string CookieName = "bsk_admin";
        private static readonly TimeSpan SessionLife = TimeSpan.FromHours(8);
        private readonly CoreService _core;

        public AdminDashboardController(CoreService core) => _core = core;

        [HttpPost("signin")]
        public IActionResult SignIn([FromForm] string guid, [FromForm] string password)
        {
            NoStore();
            var status = _core.Database.Verify(guid?.Trim(), password, out var account);
            if (status != DbLoginStatus.OK)
                return Unauthorized(new { error = status == DbLoginStatus.TooManyAttempts
                    ? status.GetInfo()
                    : "The account name or password was not accepted." });
            if (account.Banned)
                return StatusCode(StatusCodes.Status403Forbidden, new { error = "This account is banned." });
            if (!account.IsAdmin)
                return StatusCode(StatusCodes.Status403Forbidden, new { error = "This game account is not an admin." });

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            _core.Database.Conn.StringSet(SessionKey(token), account.AccountId, SessionLife);
            Response.Cookies.Append(CookieName, token, CookieOptions(SessionLife));
            return Ok(new { name = account.Name, accountId = account.AccountId });
        }

        [HttpGet("session")]
        public IActionResult Session()
        {
            NoStore();
            var account = CurrentAdmin();
            return account == null
                ? Unauthorized(new { error = "Sign in with an admin game account." })
                : Ok(new { name = account.Name, accountId = account.AccountId });
        }

        [HttpPost("signout")]
        public IActionResult Logout()
        {
            NoStore();
            var token = Request.Cookies[CookieName];
            if (ValidToken(token))
                _core.Database.Conn.KeyDelete(SessionKey(token));
            Response.Cookies.Delete(CookieName, CookieOptions(TimeSpan.Zero));
            return Ok(new { ok = true });
        }

        [HttpGet("overview")]
        public IActionResult Overview([FromQuery] int days = 7)
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });

            days = days == 30 || days == 90 ? days : 7;
            var db = _core.Database.Conn;
            var now = DateTime.UtcNow;
            var (counts, monsters) = DbWeeklyStats.Read(db, 8, now);
            // Admins (the flag or rank 6) are left out of everything here, as their tests and
            // commands would skew it: their fame and gold (not logged now; this takes out what was),
            // dungeon clears, accounts, players online, gold orders and the weekly dungeon board.
            // The world servers leave them out of the week's counts (WeeklyStats).
            var admins = AdminAnalytics.AdminAccounts(db);
            var status = _core.Status.Report();
            var servers = _core.PlayersOnline()
                .Select(server => new
                {
                    name = server.Name,
                    players = server.Players,
                    capacity = server.Capacity
                }).ToArray();

            var week = QuestPeriods.WeekKey(now);
            var dungeonBoard = db.SortedSetRangeByRankWithScores(
                DbChampions.WeekKey(week, ChampionTab.WeeklyDungeons), 0, 7 + admins.Length, StackExchange.Redis.Order.Descending)
                .Where(entry => !admins.Contains((int)entry.Element)).Take(8)
                .Select(entry =>
                {
                    var id = (int)entry.Element;
                    return new
                    {
                        name = _core.Database.ResolveIgn(id) ?? $"Account {id}",
                        clears = (long)entry.Score
                    };
                }).ToArray();

            var species = monsters.Select(entry =>
            {
                var name = _core.Resources.GameData.ObjectDescs.TryGetValue(entry.Type, out var desc)
                    ? desc.IdName
                    : entry.Type.ToString(CultureInfo.InvariantCulture);
                return new { name, kills = entry.Kills };
            }).ToArray();

            var foundUs = FoundUsPoll.Read(db, now.Date.AddDays(-days + 1), admins);

            return Ok(new
            {
                generatedAt = now,
                accountCount = Math.Max(0, _core.Database.TotalAccounts - admins.Length),
                onlinePlayers = servers.Sum(server => server.players),
                servers,
                status,
                weekly = new
                {
                    start = DbWeeklyStats.WeekStart(now),
                    reset = QuestPeriods.NextReset(QuestPeriod.Weekly, now),
                    counts,
                    days = DbWeeklyStats.ReadDays(db, now).Select(day => new
                    {
                        date = day.Date,
                        activePlayers = day.Counts[DbWeeklyStats.ActivePlayers],
                        dungeons = day.Counts[DbWeeklyStats.Dungeons],
                        kills = day.Counts[DbWeeklyStats.Kills]
                    }),
                    topMonsters = species,
                    dungeonLeaders = dungeonBoard
                },
                economy = EconomyPeriod(db, days, 0, now, admins),
                popularDungeons = DungeonPeriod(db, days, 0, now, admins),
                countries = StaffCountry.Since(db, now.Date.AddDays(-days + 1),
                    StaffOnline.Of(_core.ISManager.GetServerList()).Where(player => !player.Testing).Select(player => player.AccountId).ToArray(), admins)
                    .Select(country => new { code = country.Code, players = country.Players, online = country.Online }),
                foundUs = new
                {
                    answers = foundUs.Answers.Select(answer => new { id = answer.Id, name = answer.Label, players = answer.Players, recent = answer.Recent }),
                    skipped = foundUs.Skipped
                },
                gold = GoldSummary(db, admins),
                historyDays = days
            });
        }

        // Who gave one of the answers to "How did you find Do Damage?": those the Overview counts, so no admins.
        [HttpGet("found-us")]
        public IActionResult FoundUs([FromQuery] string answer = null)
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            var option = FoundUsPoll.Options.FirstOrDefault(option => option.Id == answer);
            if (option.Id == null)
                return NotFound(new { error = "The card has no such answer." });

            var db = _core.Database.Conn;
            var living = LivingFame();
            var who = FoundUsPoll.Who(db, option.Id, AdminAnalytics.AdminAccounts(db));
            var accounts = StaffDirectory.Accounts(db, who.Select(entry => entry.AccountId)).ToDictionary(account => account.Id);
            return Ok(new
            {
                id = option.Id,
                name = option.Label,
                players = who.Where(entry => accounts.ContainsKey(entry.AccountId)).Select(entry =>
                {
                    var account = accounts[entry.AccountId];
                    return new
                    {
                        id = account.Id,
                        name = account.Name,
                        answered = entry.At,
                        joined = account.Joined,
                        online = account.Online,
                        lastSeen = account.LastSeen,
                        living = Living(living, account.Id),
                        guest = account.Guest,
                        banned = account.Banned
                    };
                })
            });
        }

        // Who is behind the Economy tab's numbers: the players who earned and spent most, a day at a
        // time and over the window, with what on. Apart from the overview, as it reads every
        // account's records: the page asks for it when the Economy tab is open.
        [HttpGet("economy-players")]
        public IActionResult EconomyPlayers([FromQuery] int days = 7)
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });

            days = days == 30 || days == 90 ? days : 7;
            var db = _core.Database.Conn;
            var today = DateTime.UtcNow.Date;
            var start = today.AddDays(-days + 1);
            return Ok(Movers(AdminAnalytics.ReadEconomyByAccount(db, start, today, AdminAnalytics.AdminAccounts(db)), start, days));
        }

        // Who earned and spent these, a day at a time and over the window: what the page's hover shows.
        private object Movers(IReadOnlyCollection<EconomyEntry> entries, DateTime start, int days)
        {
            var names = new Dictionary<int, string>();
            string Name(int id) => names.TryGetValue(id, out var name) ? name
                : names[id] = _core.Database.ResolveIgn(id) ?? $"Account {id}";
            var deaths = new Dictionary<int, List<DeathNote>>();
            List<DeathNote> Deaths(int id) => deaths.TryGetValue(id, out var list) ? list
                : deaths[id] = DeathsSince(id, start);

            // one day's deaths, or the whole window's
            object Flows(IEnumerable<EconomyEntry> of, DateTime? day) => EconomyBreakdown.ByFlow(of, 5, 4).ToDictionary(flow => flow.Key, flow => new
            {
                total = flow.Value.Total,
                players = flow.Value.Players,
                top = flow.Value.Top.Select(player =>
                {
                    var died = flow.Key == "fame.earned" && player.Sources.Any(source => source.Source == AdminAnalytics.DeathSource)
                        ? Deaths(player.AccountId).Where(death => day == null || death.At.Date == day).OrderByDescending(death => death.Fame).ToArray()
                        : Array.Empty<DeathNote>();
                    return new
                    {
                        name = Name(player.AccountId),
                        amount = player.Amount,
                        sources = player.Sources.Select(source => new { source = source.Source, amount = source.Amount }),
                        moreSources = player.MoreSources,
                        deathCount = died.Length,
                        deaths = died.Take(2).Select(death => new { @class = death.Class, level = death.Level, fame = death.Fame, killer = death.Killer, world = death.World })
                    };
                }).ToArray()
            });

            return new
            {
                historyDays = days,
                window = Flows(entries, null),
                days = entries.GroupBy(entry => entry.Day).ToDictionary(
                    group => group.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), group => Flows(group, group.Key)),
                sources = EconomyBreakdown.BySource(entries, 8).ToDictionary(source => source.Key, source => new
                {
                    total = source.Value.Total,
                    players = source.Value.Players,
                    top = source.Value.Top.Select(player => new { name = Name(player.AccountId), amount = player.Amount })
                })
            };
        }

        private sealed record DeathNote(DateTime At, string Class, int Level, int Fame, string Killer, string World);

        // An account's deaths since a day, from its graveyard (newest first).
        private List<DeathNote> DeathsSince(int accountId, DateTime start)
        {
            var notes = new List<DeathNote>();
            var account = _core.Database.GetAccount(accountId);
            if (account == null)
                return notes;
            foreach (var charId in _core.Database.GetDeadCharacters(account))
            {
                var death = new DbDeath(account, charId);
                if (death.IsNull)
                    continue;
                var at = death.DeathTime.ToUniversalTime();
                if (at < start)
                    break;
                var className = _core.Resources.GameData.ObjectDescs.TryGetValue(death.ObjectType, out var desc) ? desc.IdName : "Character";
                notes.Add(new DeathNote(at, className, death.Level, death.TotalFame, death.Killer, death.World));
            }
            return notes;
        }

        // Every guild somebody is in, for the Guilds tab (it searches and sorts them itself).
        [HttpGet("guilds")]
        public IActionResult Guilds()
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });

            var db = _core.Database.Conn;
            var active = DateTime.UtcNow - ActiveFor;
            return Ok(new
            {
                ranked = _core.Champions.Current != null,
                guilds = StaffDirectory.Guilds(db, StaffDirectory.Accounts(db)).Select(guild => new
                {
                    id = guild.Id,
                    name = guild.Name,
                    founder = Founder(guild),
                    hall = GuildHalls.HallOf(guild.Level),
                    members = guild.Members.Length,
                    online = guild.Members.Count(member => member.Online),
                    active = guild.Members.Count(member => member.PlayedSince(active)),
                    fame = guild.Fame,
                    totalFame = guild.TotalFame,
                    living = GuildPlace(ChampionTab.GuildLiving, guild.Id),
                    dead = GuildPlace(ChampionTab.GuildDead, guild.Id)
                })
            });
        }

        // One guild: its members, what they earned, spent and cleared in the window, and its vault. The
        // window's numbers are those of the members it has now, whenever they joined: joining and leaving
        // aren't recorded. Admins are listed, but as everywhere here their numbers aren't counted.
        [HttpGet("guild")]
        public IActionResult Guild([FromQuery] int id, [FromQuery] int days = 7)
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            var db = _core.Database.Conn;
            var guild = StaffDirectory.Guild(db, id, _core.Pass);
            if (guild == null)
                return NotFound(new { error = "There's no such guild, or everyone has left it." });

            days = days == 30 || days == 90 ? days : 7;
            var now = DateTime.UtcNow;
            var start = now.Date.AddDays(-days + 1);
            var counted = guild.Members.Where(member => !member.Admin).Select(member => member.Id).ToArray();
            var entries = AdminAnalytics.ReadEconomyByAccount(db, start, now, null, counted);
            var clears = AdminAnalytics.ReadDungeonsByAccount(db, start, now, counted);
            var fame = entries.Where(entry => entry.Flow == "fame.earned" || entry.Flow == "fame.spent")
                .GroupBy(entry => (entry.AccountId, entry.Flow)).ToDictionary(group => group.Key, group => group.Sum(entry => entry.Amount));
            var cleared = clears.GroupBy(entry => entry.Key.AccountId).ToDictionary(group => group.Key, group => group.Sum(entry => entry.Value));
            var living = LivingFame();
            var hall = GuildHalls.HallOf(guild.Level);
            var (dayRows, totals, sources) = EconomySums(entries, days, now);

            return Ok(new
            {
                id = guild.Id,
                name = guild.Name,
                founder = Founder(guild),
                board = guild.Board,
                hall,
                halls = GuildHalls.Levels,
                buffs = GuildHalls.BuffsOf(hall).ToString(),
                fame = guild.Fame,
                totalFame = guild.TotalFame,
                ranked = living != null,
                living = GuildPlace(ChampionTab.GuildLiving, guild.Id),
                dead = GuildPlace(ChampionTab.GuildDead, guild.Id),
                members = guild.Members.Select(member => new
                {
                    id = member.Id,
                    name = member.Name,
                    rank = GuildHalls.RankName(member.GuildRank),
                    rankOrder = member.GuildRank,
                    admin = member.Admin,
                    banned = member.Banned,
                    online = member.Online,
                    lastSeen = member.LastSeen,
                    living = Living(living, member.Id),
                    passTier = member.PassTier,
                    passXp = member.PassXp,
                    gilded = member.Gilded,
                    guildFame = member.GuildFame,
                    earned = fame.GetValueOrDefault((member.Id, "fame.earned")),
                    spent = fame.GetValueOrDefault((member.Id, "fame.spent")),
                    dungeons = cleared.GetValueOrDefault(member.Id)
                }),
                economy = new { days = dayRows, totals, sources },
                movers = Movers(entries, start, days),
                popularDungeons = clears.GroupBy(entry => entry.Key.Dungeon)
                    .Select(group => new { name = group.Key, clears = group.Sum(entry => entry.Value) })
                    .OrderByDescending(entry => entry.clears).ThenBy(entry => entry.name, StringComparer.Ordinal).Take(12),
                vault = new
                {
                    slots = GuildHalls.VaultSlots(hall),
                    used = DbGuildVault.Stored(db, guild.Id),
                    items = VaultItems(db, guild.Id),
                    log = DbGuildVault.ReadLog(db, guild.Id, DbGuildVault.LogKept).Select(move => new
                    {
                        at = DateTimeOffset.FromUnixTimeSeconds(move.Time).UtcDateTime,
                        name = move.Name,
                        put = move.Put,
                        item = move.Item
                    })
                }
            });
        }

        // The Online tab: who's in the game now and in which world, admins and hidden ones too. The count is the
        // Overview's: admins aren't in it.
        [HttpGet("online")]
        public IActionResult Online()
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });

            var db = _core.Database.Conn;
            var living = LivingFame();
            var now = DateTime.UtcNow;
            var online = StaffOnline.Of(_core.ISManager.GetServerList());
            var accounts = StaffDirectory.Accounts(db, online.Select(player => player.AccountId), _core.Pass)
                .ToDictionary(account => account.Id);
            var guilds = GuildNames(db, accounts.Values);
            var players = online.Where(player => accounts.ContainsKey(player.AccountId)).Select(player =>
            {
                var account = accounts[player.AccountId];
                return new
                {
                    id = account.Id,
                    name = account.Name,
                    server = player.Server,
                    world = player.World,
                    @class = player.Class > 0 ? ClassName(player.Class) : null,
                    level = player.Level,
                    seconds = player.Since is { } since ? (long?)Math.Max(0, (now - since).TotalSeconds) : null,
                    guildId = account.GuildId,
                    guild = account.GuildId > 0 ? guilds[account.GuildId] : null,
                    living = Living(living, account.Id),
                    passTier = account.PassTier,
                    passXp = account.PassXp,
                    gilded = account.Gilded,
                    fame = account.Fame,
                    gold = account.Gold,
                    guest = account.Guest,
                    hidden = player.Hidden,
                    admin = account.Admin
                };
            }).ToArray();
            return Ok(new { players, count = players.Count(player => !player.admin), admins = players.Count(player => player.admin) });
        }

        private static Dictionary<int, string> GuildNames(StackExchange.Redis.IDatabase db, IEnumerable<StaffAccount> accounts) =>
            accounts.Select(account => account.GuildId).Where(id => id > 0).Distinct()
                .ToDictionary(id => id, id => (string)db.HashGet($"guild.{id}", "name"));

        // The Players tab: everyone, searched, filtered and sorted, a page at a time.
        [HttpGet("players")]
        public IActionResult Players([FromQuery] string q = null, [FromQuery] string show = null, [FromQuery] string sort = null,
            [FromQuery] string dir = null, [FromQuery] int page = 1)
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            if (q?.Length > 32)
                return BadRequest(new { error = "That's longer than any name." });

            var db = _core.Database.Conn;
            var living = LivingFame();
            var (found, total, number) = StaffDirectory.Search(StaffDirectory.Accounts(db, _core.Pass), q, show, sort, dir == "asc", page, living);
            var guilds = GuildNames(db, found);
            return Ok(new
            {
                total,
                page = number,
                pageSize = StaffDirectory.PageSize,
                ranked = living != null,
                players = found.Select(account => new
                {
                    id = account.Id,
                    name = account.Name,
                    guildId = account.GuildId,
                    guild = account.GuildId > 0 ? guilds[account.GuildId] : null,
                    online = account.Online,
                    lastSeen = account.LastSeen,
                    living = Living(living, account.Id),
                    passTier = account.PassTier,
                    gilded = account.Gilded,
                    fame = account.Fame,
                    gold = account.Gold,
                    joined = account.Joined,
                    admin = account.Admin,
                    banned = account.Banned
                })
            });
        }

        // a guild member who played this recently is active, as on the Guild Living board (ChampionSweep)
        private static readonly TimeSpan ActiveFor = TimeSpan.FromDays(14);

        private static string Founder(StaffGuild guild) =>
            guild.Members.FirstOrDefault(member => member.GuildRank >= (int)GuildRank.Founder)?.Name;

        // a guild's place on one of the Hall of Champions' guild boards; null when it has none
        private object GuildPlace(ChampionTab tab, int guildId)
        {
            var place = _core.Champions.Current?.Boards[(int)tab].FirstOrDefault(entry => entry.GuildId == guildId);
            return place == null ? null : new { rank = place.Rank, fame = place.Value };
        }

        // Everyone's living characters' fame together, as the Hall of Champions last ranked it: null
        // until its first ranking, seconds after the server starts. It leaves out admins, guests, banned and
        // hidden accounts, and those with none.
        private Dictionary<int, long> LivingFame() =>
            _core.Champions.Current?.Boards[(int)ChampionTab.AccountFame].ToDictionary(entry => entry.AccountId, entry => entry.Value);

        private static long? Living(Dictionary<int, long> living, int accountId) =>
            living != null && living.TryGetValue(accountId, out var fame) ? fame : null;

        // What's in a guild's vault, the same items counted together, whichever chest they're in.
        private object VaultItems(StackExchange.Redis.IDatabase db, int guildId)
        {
            var counts = new Dictionary<(ushort Type, bool Shiny), int>();
            for (var chest = 0; chest < GuildHalls.VaultChests(GuildHalls.Levels); chest++)
            {
                var stored = new DbGuildChest(db, guildId, chest);
                var items = stored.Items;
                var datas = stored.ItemDatas;
                for (var slot = 0; slot < items.Length; slot++)
                {
                    if (items[slot] == 0xffff)
                        continue;
                    var data = slot < datas.Length ? datas[slot] : null;
                    var key = (items[slot], data?.IsShiny == true);
                    counts[key] = counts.GetValueOrDefault(key) + Math.Max(1, data?.Stack ?? 1);
                }
            }
            return counts.Select(entry => new { name = GoldItemName("item", entry.Key.Type), shiny = entry.Key.Shiny, count = entry.Value })
                .OrderBy(entry => entry.name, StringComparer.OrdinalIgnoreCase).ThenBy(entry => entry.shiny).ToArray();
        }

        // by account id (the page's links) or by exact name
        [HttpGet("player")]
        public IActionResult Player([FromQuery] string name = null, [FromQuery] int id = 0)
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            if (id <= 0)
            {
                if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 32)
                    return BadRequest(new { error = "Enter a player name." });
                if (!int.TryParse(_core.Database.Conn.HashGet("names", name.Trim().ToUpperInvariant()), out id))
                    return NotFound(new { error = "No account has that in-game name." });
            }
            var account = _core.Database.GetAccount(id);
            if (account == null || account.IsNull)
                return NotFound(new { error = "That account no longer exists." });

            var alive = _core.Database.GetAliveCharacters(account).Select(charId => Character(account, charId)).Where(c => c != null).ToArray();
            var dead = _core.Database.GetDeadCharacters(account).Select(charId => DeadCharacter(account, charId)).Where(c => c != null).ToArray();
            var now = DateTime.UtcNow;
            var db = _core.Database.Conn;
            var purchases = GoldStore.History(db, id).Select(order => new
            {
                at = (order.Credited ?? order.Created),
                order.Gold,
                order.Price,
                order.Currency,
                order.Status,
                order.TakenBack
            }).ToArray();

            return Ok(new
            {
                account = new
                {
                    id = account.AccountId,
                    name = account.Name,
                    rank = account.Rank,
                    admin = account.IsAdmin,
                    guest = account.Guest,
                    guildId = account.GuildId,
                    guild = account.GuildId > 0 ? _core.Database.GetGuild(account.GuildId)?.Name : null,
                    guildRank = account.GuildId > 0 ? GuildHalls.RankName(account.GuildRank) : null,
                    registrationCountry = account.RegistrationCountry,
                    lastSignInCountry = account.LastSignInCountry,
                    created = account.RegTime,
                    lastSeen = account.LastSeen > 0
                        ? DateTimeOffset.FromUnixTimeSeconds(account.LastSeen).UtcDateTime
                        : (DateTime?)null,
                    online = db.KeyExists($"lock:{id}"),
                    fame = account.Fame,
                    lifetimeFameEarned = account.TotalFame,
                    gold = account.Credits,
                    lifetimeGoldEarned = account.TotalCredits,
                    livingCharacters = alive.Length,
                    deadCharacters = dead.Length
                },
                pass = account.Guest ? null : PassOf(account, now),
                characters = alive,
                deadCharacters = dead,
                economy = EconomyPeriod(db, 30, id, now, account.IsAdmin ? new[] { id } : null),
                popularDungeons = DungeonPeriod(db, 30, id, now, null),
                goldPurchases = purchases
            });
        }

        // How the account's Realm Pass stands; null when no season is running. Somebody in the game
        // may be up to half a minute ahead: the world server saves it that often (PassTracker).
        private object PassOf(DbAccount account, DateTime now)
        {
            var standing = PassStanding.Of(_core.Pass, account.Pass, now);
            if (standing == null)
                return null;
            var (tiers, xp) = PassGifts.Waiting(_core.Database.Conn, account.AccountId);
            var then = tiers > 0 || xp > 0 ? PassStanding.Of(_core.Pass, account.Pass, now, tiers, xp) : null;
            return new
            {
                season = standing.Season.Name,
                endsAt = standing.Season.EndsAt,
                tier = standing.Tier,
                tiers = standing.Tiers,
                xp = standing.Xp,
                xpPerTier = _core.Pass.TierCost(standing.Season.Def),
                xpIntoTier = standing.XpIntoTier,
                xpForTier = standing.XpForTier,
                gilded = standing.Gilded,
                tiersReady = standing.TiersReady,
                cachesReady = standing.CachesReady,
                gildedSeasons = standing.GildedSeasons,
                // given by staff, and not on the pass until its player is in the game
                waiting = then == null ? null : new { tiers, xp, tier = then.Tier }
            };
        }

        // Gives an account Realm Pass tiers or XP. The world server puts them on the pass, as it alone
        // writes one: at once for somebody in the game, else as they next come in (PassGifts).
        [HttpPost("pass")]
        public IActionResult GivePass([FromForm] int accountId, [FromForm] int tiers = 0, [FromForm] int xp = 0)
        {
            NoStore();
            var admin = CurrentAdmin();
            if (admin == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            var account = accountId > 0 ? _core.Database.GetAccount(accountId) : null;
            if (account == null || account.IsNull)
                return NotFound(new { error = "That account no longer exists." });
            if (account.Guest)
                return Conflict(new { error = "A guest has no Realm Pass." });
            var data = _core.Pass;
            var db = _core.Database.Conn;
            var (tiersWaiting, xpWaiting) = PassGifts.Waiting(db, accountId);
            var standing = PassStanding.Of(data, account.Pass, DateTime.UtcNow, tiersWaiting, xpWaiting);
            if (standing == null)
                return Conflict(new { error = "There's no season running." });
            // up to a whole pass at a time: more is a slip of the hand
            var most = data.Tiers * data.TierCost(standing.Season.Def);
            if (tiers < 0 || xp < 0 || tiers + (long)xp == 0 || tiers > data.Tiers || xp > most)
                return BadRequest(new { error = $"Give 1 to {data.Tiers} tiers, or 1 to {most:N0} XP." });
            if (tiers > 0 && standing.Tier >= data.Tiers)
                return Conflict(new { error = $"They have every tier already. XP goes on, to a Wayfarer's Cache each {data.BonusXp:N0}." });

            PassGifts.Add(db, accountId, tiers, xp);
            _core.ISManager.Publish(Channel.Pass, new PassGiftMsg { AccountId = accountId });
            _core.Logger.Info($"Realm Pass: <{admin.Name}> gave <{account.Name}> {tiers} tiers and {xp} XP on the dashboard");
            return Ok(new { ok = true });
        }

        [HttpPost("revive")]
        public IActionResult Revive([FromForm] int accountId, [FromForm] int charId)
        {
            NoStore();
            var admin = CurrentAdmin();
            if (admin == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            if (accountId <= 0 || charId <= 0)
                return BadRequest(new { error = "Choose a valid character." });

            var account = _core.Database.GetAccount(accountId);
            if (account == null)
                return NotFound(new { error = "That account no longer exists." });

            RevivalTaken taken;
            using (var accountLock = _core.Database.LockAccount(account))
            {
                if (!accountLock.HasLock)
                    return Conflict(new { error = "That account is in use. The character was not changed." });

                var character = _core.Database.LoadCharacter(account, charId);
                if (character == null || !character.Dead)
                    return Conflict(new { error = "That character is no longer dead. Refresh the player record." });
                if (!_core.Database.ReviveCharacter(account, character, out taken))
                    return Conflict(new { error = "The character could not be revived. Refresh the player record and try again." });
            }

            var itemsTaken = taken.Items.Select(type => GoldItemName("item", type)).ToArray();
            _core.Logger.Info($"Revival: <{admin.Name}> revived <{account.Name}>'s character {charId} on the dashboard; taken back: {taken.Fame} fame, {(itemsTaken.Length > 0 ? string.Join(", ", itemsTaken) : "no items")}");
            return Ok(new { ok = true, fameTaken = taken.Fame, itemsTaken });
        }

        private string ClassName(ushort type) => _core.Resources.GameData.ObjectDescs.TryGetValue(type, out var desc)
            ? desc.IdName
            : type.ToString(CultureInfo.InvariantCulture);

        private object Character(DbAccount account, int charId)
        {
            var character = _core.Database.LoadCharacter(account.AccountId, charId);
            if (character == null || character.IsNull || character.Dead)
                return null;
            return new
            {
                character.CharId,
                @class = ClassName(character.ObjectType),
                character.Level,
                fame = character.Fame,
                created = character.CreateTime,
                lastSeen = character.LastSeen
            };
        }

        private object DeadCharacter(DbAccount account, int charId)
        {
            var character = _core.Database.LoadCharacter(account.AccountId, charId);
            if (character == null || character.IsNull || !character.Dead)
                return null;
            var className = _core.Resources.GameData.ObjectDescs.TryGetValue(character.ObjectType, out var desc)
                ? desc.IdName
                : character.ObjectType.ToString(CultureInfo.InvariantCulture);
            return new
            {
                character.CharId,
                @class = className,
                character.Level,
                fame = character.Fame,
                // what reviving it takes off the account (nothing the first time)
                fameOwed = CharacterRevival.FameOwed(character),
                itemsOwed = CharacterRevival.ItemsOwed(character).Select(type => GoldItemName("item", type)).ToArray(),
                prizeOwed = CharacterRevival.PrizeOwed(character) is > 0 and var prize ? GoldItemName("item", prize) : null
            };
        }

        private DbAccount CurrentAdmin()
        {
            var token = Request.Cookies[CookieName];
            if (!ValidToken(token))
                return null;
            var db = _core.Database.Conn;
            var value = db.StringGet(SessionKey(token));
            if (!int.TryParse(value, out var id))
                return null;

            var account = _core.Database.GetAccount(id);
            if (account == null || account.Banned || !account.IsAdmin)
            {
                db.KeyDelete(SessionKey(token));
                return null;
            }
            db.KeyExpire(SessionKey(token), SessionLife);
            return account;
        }

        private static string SessionKey(string token) => "admin.dashboard.session." + token;

        private static bool ValidToken(string token) =>
            token != null && token.Length == 64 && token.All(Uri.IsHexDigit);

        private CookieOptions CookieOptions(TimeSpan life) => new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/admin-dashboard",
            MaxAge = life
        };

        private void NoStore() => Response.Headers["Cache-Control"] = "no-store";

        // leaveOut: admins, whose fame and gold aren't shown (for one player's view, that player when an admin)
        private object EconomyPeriod(StackExchange.Redis.IDatabase db, int days, int accountId, DateTime now, int[] leaveOut)
        {
            var hidden = accountId > 0 && leaveOut != null && leaveOut.Contains(accountId);
            var entries = new List<EconomyEntry>();
            for (var offset = days - 1; offset >= 0 && !hidden; offset--)
            {
                var date = now.Date.AddDays(-offset);
                foreach (var (name, amount) in AdminAnalytics.ReadEconomy(db, date, accountId, leaveOut))
                {
                    var parts = name.Split('.');
                    if (parts.Length == 3)
                        entries.Add(new EconomyEntry(date, accountId, $"{parts[0]}.{parts[1]}", parts[2], amount));
                }
            }
            var (dayRows, totals, sources) = EconomySums(entries, days, now);

            var itemSpending = (hidden
                    ? Array.Empty<(string Kind, ushort Type, long Purchases, long GoldSpent)>()
                    : AdminAnalytics.ReadGoldItemSpending(db, now.Date.AddDays(-days + 1), now.Date, accountId, leaveOut))
                .Take(50)
                .Select(entry => new
                {
                    kind = entry.Kind == "skin" ? "Skin" : "Item",
                    name = GoldItemName(entry.Kind, entry.Type),
                    typeId = "0x" + entry.Type.ToString("X4", CultureInfo.InvariantCulture),
                    purchases = entry.Purchases,
                    goldSpent = entry.GoldSpent
                }).ToArray();

            return new
            {
                days = dayRows,
                totals,
                sources,
                itemSpending
            };
        }

        // The window's fame and gold: each day's, all of it, and by source, most first.
        private static (object Days, object Totals, object Sources) EconomySums(IReadOnlyCollection<EconomyEntry> entries, int days, DateTime now)
        {
            var flows = entries.GroupBy(entry => (entry.Day, entry.Flow)).ToDictionary(group => group.Key, group => group.Sum(entry => entry.Amount));
            long Of(DateTime day, string flow) => flows.GetValueOrDefault((day, flow));
            long All(string flow) => flows.Where(entry => entry.Key.Flow == flow).Sum(entry => entry.Value);
            var rows = Enumerable.Range(0, days).Select(offset => now.Date.AddDays(offset - days + 1)).Select(day => new
            {
                date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                fameEarned = Of(day, "fame.earned"),
                fameSpent = Of(day, "fame.spent"),
                goldEarned = Of(day, "gold.earned"),
                goldSpent = Of(day, "gold.spent")
            }).ToArray();
            var totals = new { fameEarned = All("fame.earned"), fameSpent = All("fame.spent"), goldEarned = All("gold.earned"), goldSpent = All("gold.spent") };
            var sources = entries.GroupBy(entry => $"{entry.Flow}.{entry.Source}")
                .Select(group => new { source = group.Key, amount = group.Sum(entry => entry.Amount) })
                .OrderByDescending(entry => entry.amount).ToArray();
            return (rows, totals, sources);
        }

        private string GoldItemName(string kind, ushort type)
        {
            var gameData = _core.Resources.GameData;
            if (kind == "skin")
            {
                if (gameData.Skins.TryGetValue(type, out var skin))
                {
                    if (!string.IsNullOrWhiteSpace(skin.ObjectId))
                        return skin.ObjectId;
                }
                return "Skin 0x" + type.ToString("X4", CultureInfo.InvariantCulture);
            }

            if (gameData.Items.TryGetValue(type, out var item))
                return item.DisplayName ?? item.ObjectId;
            return "Item 0x" + type.ToString("X4", CultureInfo.InvariantCulture);
        }

        // leaveOut: admins, whose clears logged before they stopped being logged come off the server's totals
        private static object DungeonPeriod(StackExchange.Redis.IDatabase db, int days, int accountId, DateTime now, int[] leaveOut)
        {
            var totals = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            void Add(string name, long clears) => totals[name] = totals.TryGetValue(name, out var total) ? total + clears : clears;
            for (var offset = days - 1; offset >= 0; offset--)
            {
                var day = now.Date.AddDays(-offset);
                foreach (var (name, clears) in AdminAnalytics.ReadDungeons(db, day, accountId, 100))
                    Add(name, clears);
                if (accountId <= 0 && leaveOut != null)
                    foreach (var admin in leaveOut)
                        foreach (var (name, clears) in AdminAnalytics.ReadDungeons(db, day, admin, 100))
                            if (totals.ContainsKey(name))
                                Add(name, -clears);
            }
            return totals.Where(entry => entry.Value > 0).OrderByDescending(entry => entry.Value).Take(12)
                .Select(entry => new { name = entry.Key, clears = entry.Value }).ToArray();
        }

        private object GoldSummary(StackExchange.Redis.IDatabase db, int[] admins)
        {
            var sales = db.HashGetAll(GoldStore.SalesKey).ToDictionary(entry => entry.Name.ToString(), entry =>
                long.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0L);
            // admins' own orders (tests) come off the totals as shown; the records stay as they are
            void Less(string field, long by)
            {
                if (sales.TryGetValue(field, out var value))
                    sales[field] = Math.Max(0, value - by);
            }
            foreach (var admin in admins)
                foreach (var order in GoldStore.History(db, admin, GoldStore.HistoryLength))
                {
                    if (order.Status != GoldStore.Credited && order.Status != GoldStore.Refunded)
                        continue;
                    Less("gold", order.Gold);
                    Less("orders", 1);
                    if (decimal.TryParse(order.Price, NumberStyles.Number, CultureInfo.InvariantCulture, out var price))
                        Less("cents." + order.Currency, (long)Math.Round(price * 100, MidpointRounding.AwayFromZero));
                    if (order.Status == GoldStore.Refunded)
                        Less("refunds", 1);
                }
            var recent = GoldStore.Log(db, 50).Where(entry => !admins.Contains((int)ReadLong(entry, "account"))).Take(12).Select(entry =>
            {
                var id = ReadLong(entry, "account");
                return new
                {
                    at = ReadText(entry, "at"),
                    kind = ReadText(entry, "kind"),
                    player = id > 0 ? _core.Database.ResolveIgn((int)id) ?? $"Account {id}" : "—",
                    gold = ReadLong(entry, "gold"),
                    price = ReadText(entry, "price"),
                    currency = ReadText(entry, "currency")
                };
            }).ToArray();
            return new { sales, recent };
        }

        private static string ReadText(Dictionary<string, object> values, string key) =>
            values.TryGetValue(key, out var value) ? Convert.ToString(value, CultureInfo.InvariantCulture) : "";

        private static long ReadLong(Dictionary<string, object> values, string key) =>
            long.TryParse(ReadText(values, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }
}
