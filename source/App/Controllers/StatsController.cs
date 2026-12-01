using Microsoft.AspNetCore.Mvc;
using Shared.database;
using Shared.database.leaderboard;
using Shared.quests;
using System;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace App.Controllers
{
    [ApiController]
    [Route("stats")]
    public class StatsController : ControllerBase
    {
        private readonly CoreService _core;

        public StatsController(CoreService core)
        {
            _core = core;
        }

        /// The server's week so far (DbWeeklyStats): the Herald's window in the Nexus, in the Rust
        /// client. Each count, daily active players/dungeon clears/kills, the most-cleared dungeons,
        /// the most-killed monsters, and when the week began and starts afresh (unix seconds).
        [HttpPost("weekly")]
        public void Weekly()
        {
            var now = DateTime.UtcNow;
            var (counts, top) = DbWeeklyStats.Read(_core.Database.Conn, 5, now);
            var days = DbWeeklyStats.ReadDays(_core.Database.Conn, now);
            var dungeons = AdminAnalytics.ReadDungeons(_core.Database.Conn, DbWeeklyStats.WeekStart(now), now, 5);
            var xml = new XElement("WeeklyStats",
                new XAttribute("now", QuestPeriods.Unix(now)),
                new XAttribute("start", QuestPeriods.Unix(DbWeeklyStats.WeekStart(now))),
                new XAttribute("reset", QuestPeriods.Unix(QuestPeriods.NextReset(QuestPeriod.Weekly, now))),
                DbWeeklyStats.All.Select(s => new XElement("Stat", new XAttribute("id", s), new XAttribute("value", counts[s]))),
                days.Select(day => new XElement("Day",
                    new XAttribute("date", day.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    new XAttribute("activePlayers", day.Counts[DbWeeklyStats.ActivePlayers]),
                    new XAttribute("dungeons", day.Counts[DbWeeklyStats.Dungeons]),
                    new XAttribute("kills", day.Counts[DbWeeklyStats.Kills]))),
                dungeons.Select(dungeon => new XElement("Dungeon",
                    new XAttribute("name", dungeon.Name),
                    new XAttribute("clears", dungeon.Clears))),
                top.Select(k => new XElement("Killed", new XAttribute("type", k.Type), new XAttribute("count", k.Kills))));
            Response.CreateXml(xml.ToString());
        }
    }
}
