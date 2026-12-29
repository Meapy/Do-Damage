using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.structures;
using WorldServer.networking;

namespace WorldServer.core.worlds.impl.doomed
{
    // Sheep Herding: two minutes to herd sheep into the pen; black sheep empty the fame pot.
    public sealed class DoomedHerding : DoomedMinigame
    {
        private static readonly string[] SpawningSheep = Enumerable.Repeat("Herding Sheep", 14)
            .Concat(new[] { "Black Herding Sheep", "Giant Herding Sheep" }).ToArray();
        private List<IntPoint> _sheepSpawns;
        private bool _started, _counting, _finished;
        private int _famePot, _herdedSheep;

        public DoomedHerding(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent) { }

        public override bool AllowedAccess(Client client) => base.AllowedAccess(client) && (Joinable || client.Account.Admin);
        public override bool Joinable => !_started;

        public override void Init()
        {
            base.Init();
            _sheepSpawns = RegionPoints(TileRegion.Defender);
        }

        public override void BehaviorEvent(string type)
        {
            if (_finished)
                return;
            if (type.StartsWith("sheep"))
            {
                var giant = type.EndsWith("-g");
                var inc = (giant ? 100 : 10) * Players.Count + 10 * _herdedSheep;
                NotifyAll(0xFFFFFF00, "+" + inc + " Fame in Pot");
                _herdedSheep += giant ? 2 : 1;
                _famePot += inc;
            }
            else if (type == "blackSheep")
            {
                NotifyAll(0xFF777700, "Oh no! A black sheep stole all the fame!");
                _famePot = 0;
            }
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            if (Players.Count == 0 || _finished)
                return;

            if (!_started && !_counting)
            {
                GameServer.ChatManager.ServerAnnounce("A sheep herding minigame has been started. Closing in 1 minute!");
                _counting = true;
                Countdown(60, s => NotifyAll(0xffffff00, s + " Second" + (s == 1 ? "" : "s")), () =>
                {
                    DoomedWorlds.Say(this, "#Sheep Herding", "You have 2 minutes to herd sheep! Watch out for black sheep!");
                    _started = true;
                    Countdown(120, null, () => _counting = false);
                });
                return;
            }

            if (_started && _counting)
            {
                if (Hostiles.Count() < 15 && _sheepSpawns.Count > 0)
                {
                    var p = _sheepSpawns[Random.Shared.Next(_sheepSpawns.Count)];
                    Spawn(SpawningSheep[Random.Shared.Next(SpawningSheep.Length)], p.X, p.Y);
                }
            }
            else if (_started)
            {
                var share = _famePot / Players.Count;
                DoomedWorlds.Say(this, "#Sheep Herding", $"Time's up! You each win {share} fame!");
                foreach (var p in Players.Values)
                {
                    DoomedWorlds.GiveFame(p, share, "Sheep Herding", "sheepHerding");
                    DoomedWorlds.Notify(p, 0xFFFF6600, "+" + share + " Fame");
                }
                foreach (var e in Hostiles.ToList())
                    LeaveWorld(e);
                _finished = true;
            }
        }
    }
}
