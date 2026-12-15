using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using WorldServer.core.objects;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Candyland Hunting Grounds, as Exalted Sanctum runs it (its realm/worlds/Candyland.cs,
    /// AGPL-3.0, as this repository). Laid out anew each visit (Shared.terrain.CandylandLayout).
    /// - Each glade but the spawn's and the boss's holds groups of candy creatures on its spots
    ///   (one kind a group, by weight), and every 20 s without a player in it, it adds one on a spot
    ///   out of sight, however far the players are (Exalted Sanctum's refill only glades within 50
    ///   tiles of one). Full, with one more group than spots, a glade within 50 tiles of a player
    ///   swaps its oldest group out of sight for a new one; one farther off is left as it is.
    /// - Killing a Unicorn, Wishing Troll, Big Creampuff, Rototo or Beefy Fairy brings its boss
    ///   (Gigacorn, Desire Troll, Spoiled Creampuff, MegaRototo, Swoll Fairy) 11 times in 28, once
    ///   a kind while it waits. The bosses come to the Boss glade one at a time: the gnome there
    ///   taunts, and each arrives untouchable for 6.2 s (CandyArrival).
    /// - With each kind of boss killed once, the Cupcake comes to the spawn after a taunt, taking
    ///   the Portal of Cowardice's place; its death opens a Realm Portal there.
    /// </summary>
    public sealed class CandylandWorld : World
    {
        public const string Name = "Candyland Hunting Grounds";
        public const double BringChance = 11 / 28.0;
        public const int ActiveRange = 50, RefillMs = 20000, SightRange = 15;
        public const int CallToFightMs = 6200, ArriveTicksMax = 20, TickMs = 200;
        public const int CupcakeTauntMs = 6800, CupcakeArriveMs = 2800;
        public const string Gnome = "Candyland Boss Spawner", Cupcake = "Cupcake";

        public static readonly Dictionary<string, string> Brings = new Dictionary<string, string>
        {
            { "Unicorn", "Gigacorn" }, { "Wishing Troll", "Desire Troll" }, { "Big Creampuff", "Spoiled Creampuff" },
            { "Rototo", "MegaRototo" }, { "Beefy Fairy", "Swoll Fairy" }
        };

        private static readonly Dictionary<string, string[]> Taunts = new Dictionary<string, string[]>
        {
            { "Gigacorn", new[] { "You'll taste the rainbow when this Gigacorn tramples you!", "Time for you to see what's at the end of the rainbow!" } },
            { "Desire Troll", new[] { "It's all you don't desire, and more!", "This troll will keep all your dreams just out of reach!" } },
            { "Spoiled Creampuff", new[] { "These puffs are sure to sour your mood!", "This creampuff is here to spoil your fun!" } },
            { "MegaRototo", new[] { "The MegaRototo's breath will roast you, well done!", "You really shouldn't have threatened the Rototos!" } },
            { "Swoll Fairy", new[] { "All pain, no gain is the credo of these potent pixies!", "The brawny fairies won't even break a sweat against you!" } },
            { Cupcake, new[] { "Even the happy-go-lucky Cupcake despises you!", "Your crazy hijinks even awakened the great Cupcake!" } },
        };
        public const string EndTaunt = "You're no fun! Just get out and leave us alone!";

        // the creatures a glade's groups are made of: how often each comes, and how many in a group
        private static readonly (string Name, int Weight, int[] Sizes)[] Kinds =
        {
            ("Unicorn", 17, new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2 }),
            ("Spilled Icecream", 13, new[] { 3 }),
            ("Big Creampuff", 12, new[] { 1 }),
            ("Hard Candy", 11, new[] { 4 }),
            ("Rototo", 10, new[] { 1 }),
            ("Beefy Fairy", 9, new[] { 1 }),
            ("Gumball Machine", 6, new[] { 1 }),
            ("Wishing Troll", 3, new[] { 2 }),
        };

        private sealed class Group
        {
            public string Kind;
            public readonly List<Entity> Members = new List<Entity>();
            public long Made;
            public bool Gumball => Kind == "Gumball Machine";
        }

        private sealed class Glade
        {
            public CandylandLayout.Room Room;
            public int Cap, SinceMs;
            public readonly List<Group> Groups = new List<Group>();
        }

        private CandylandLayout.Summary _layout;
        private readonly Random _random = new Random();
        private readonly List<Glade> _glades = new List<Glade>();
        private readonly List<string> _reserve = new List<string>();
        private readonly HashSet<string> _killed = new HashSet<string>();
        private readonly Dictionary<Entity, long> _fightAt = new Dictionary<Entity, long>();
        private Entity _boss, _gnome, _cupcake;
        private string _calling;
        private int _callMs, _arriveMs;
        private int _cupcakeMs = -1;
        private bool _cupcakeCame, _completed;
        private long _clock;

        public CandylandWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public long Clock => _clock;

        // a new layout; the fixed map only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = CandylandLayout.Generate(seed, out var summary);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                _layout = summary;
                Log($"seed {seed}, {(summary.Fallback ? "the fixed layout" : $"attempt {summary.Attempt}")}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Candyland layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }

        public override void Init()
        {
            base.Init();
            if (_layout == null)
                return;
            foreach (var r in _layout.Rooms)
            {
                foreach (var (x, y) in r.Butterflies)
                    CreateNewEntity("Butterfly", x, y);
                if (r.Kind == CandylandLayout.Kind.Plain)
                    _glades.Add(new Glade { Room = r, Cap = r.Spots.Count + 1 });
            }
            _gnome = CreateNewEntity(Gnome, _layout.BossX + 0.5f, _layout.BossY + 0.5f);
            foreach (var g in _glades)
                for (var i = 0; i < g.Room.Spots.Count; i++)
                    Spawn(g, i);
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            if (_layout == null)
                return;
            var dt = time.ElapsedMsDelta;
            _clock += dt;
            var seen = Players.Values.Where(p => !p.HasConditionEffect(ConditionEffectIndex.Invisible)).ToList();
            foreach (var g in _glades)
                StepGlade(g, seen, dt);
            StepBoss(dt);
        }

        private static bool Here(Entity e) => e != null && !e.Dead && e.World != null;

        private static double Dist(Entity p, double x, double y) => Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y));

        private void StepGlade(Glade g, List<Player> players, int dt)
        {
            g.Groups.RemoveAll(x => !x.Members.Any(Here));
            var inside = players.Any(p => g.Room.Inside((int)p.X, (int)p.Y));
            if (inside)
            {
                g.SinceMs = 0;
                return;
            }
            g.SinceMs += dt;
            if (g.SinceMs < RefillMs)
                return;
            g.SinceMs = 0;
            var spots = Enumerable.Range(0, g.Room.Spots.Count)
                .Where(i => !players.Any(p => Dist(p, g.Room.Spots[i].x + 0.5, g.Room.Spots[i].y + 0.5) <= SightRange + 1)).ToList();
            if (spots.Count == 0)
                return;
            if (g.Groups.Count >= g.Cap)
            {
                // swapping groups out only matters where someone may come by soon
                if (!players.Any(p => Dist(p, g.Room.X + 0.5, g.Room.Y + 0.5) <= ActiveRange))
                    return;
                var old = g.Groups.Where(x => !x.Gumball && !x.Members.Any(m => Here(m) && players.Any(p => Dist(p, m.X, m.Y) <= SightRange)))
                    .OrderBy(x => x.Made).FirstOrDefault();
                if (old == null)
                    return;
                foreach (var m in old.Members.Where(Here))
                    LeaveWorld(m);
                g.Groups.Remove(old);
            }
            Spawn(g, spots[_random.Next(spots.Count)]);
        }

        private void Spawn(Glade g, int spot)
        {
            if (g.Room.Spots.Count == 0)
                return;
            var roll = _random.Next(Kinds.Sum(k => k.Weight));
            var kind = Kinds.First(k => (roll -= k.Weight) < 0);
            var group = new Group { Kind = kind.Name, Made = _clock };
            var size = kind.Sizes[_random.Next(kind.Sizes.Length)];
            var (ax, ay) = g.Room.Spots[spot];
            for (var i = 0; i < size; i++)
            {
                int x = ax, y = ay;
                for (var tries = 0; i > 0 && tries < 12; tries++)
                {
                    int nx = ax + _random.Next(-1, 2), ny = ay + _random.Next(-1, 2);
                    if (nx >= 0 && ny >= 0 && nx < CandylandLayout.Width && ny < CandylandLayout.Height && _layout.Open[nx, ny])
                    {
                        (x, y) = (nx, ny);
                        break;
                    }
                }
                var e = CreateNewEntity(kind.Name, x + 0.5f, y + 0.5f);
                if (e != null)
                    group.Members.Add(e);
            }
            g.Groups.Add(group);
        }

        // a monster here died (CandylandKill): a boss's kin may bring it, a boss counts towards the
        // Cupcake, and the Cupcake ends it
        public void Killed(Entity host)
        {
            var id = host.ObjectDesc.IdName;
            if (Brings.TryGetValue(id, out var brings))
            {
                if (_random.NextDouble() < BringChance && !_reserve.Contains(brings))
                    _reserve.Add(brings);
            }
            else if (Brings.ContainsValue(id))
            {
                _killed.Add(id);
                _fightAt.Remove(host);
                if (host == _boss)
                {
                    _boss = null;
                    if (_reserve.Count > 0)
                        CallNext(0);
                }
                if (!_cupcakeCame && _cupcakeMs < 0 && Brings.Values.All(_killed.Contains))
                    _cupcakeMs = 0;
            }
            else if (id == Cupcake && host == _cupcake && !_completed)
            {
                _completed = true;
                Say(_gnome, EndTaunt);
                // World.BossDied sees it and adds no other
                CreateNewEntity("Realm Portal", _layout.SpawnX + 0.5f, _layout.SpawnY + 0.5f);
                Log("completed");
            }
        }

        private void CallNext(int arriveMs)
        {
            _calling = _reserve[0];
            _reserve.RemoveAt(0);
            _arriveMs = arriveMs;
            _callMs = 0;
            var lines = Taunts[_calling];
            Say(_gnome, lines[_random.Next(lines.Length)]);
            Log($"calls {_calling} (waiting: {string.Join(", ", _reserve)})");
            if (arriveMs == 0)
                Arrive();
        }

        private void Arrive()
        {
            _boss = CreateNewEntity(_calling, _layout.BossX + 0.5f, _layout.BossY + 0.5f);
            if (_boss != null)
                _fightAt[_boss] = _clock - _callMs + CallToFightMs;
            _calling = null;
        }

        // when a called boss may fight (CandyArrival), or -1
        public long FightAt(Entity host) => _fightAt.TryGetValue(host, out var at) ? at : -1;

        private void StepBoss(int dt)
        {
            if (_boss != null && !Here(_boss))
                _boss = null;
            if (_calling != null)
            {
                _callMs += dt;
                if (_callMs >= _arriveMs)
                    Arrive();
            }
            else if (_boss == null && _reserve.Count > 0)
                CallNext(_random.Next(ArriveTicksMax + 1) * TickMs);

            if (_cupcakeMs >= 0 && !_cupcakeCame)
            {
                var was = _cupcakeMs;
                _cupcakeMs += dt;
                if (was < CupcakeTauntMs && _cupcakeMs >= CupcakeTauntMs)
                    Say(_gnome, Taunts[Cupcake][0]);
                if (_cupcakeMs >= CupcakeTauntMs + CupcakeArriveMs)
                {
                    _cupcakeCame = true;
                    float px = _layout.SpawnX + 0.5f, py = _layout.SpawnY + 0.5f;
                    foreach (var p in Portals.Values.Where(o => o.ObjectDesc.IdName == CandylandLayout.Cowardice
                                 && Math.Abs(o.X - px) < 0.6f && Math.Abs(o.Y - py) < 0.6f).ToList())
                        LeaveWorld(p);
                    _cupcake = CreateNewEntity(Cupcake, px, py);
                    Log("the Cupcake came");
                }
            }
        }

        private void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Candyland {Id}] {text}");

        private void Say(Entity from, string text)
        {
            if (!Here(from))
                return;
            Broadcast(new Text
            {
                Name = "#" + (from.ObjectDesc.DisplayId ?? from.ObjectDesc.IdName),
                ObjectId = from.Id,
                NumStars = -1,
                BubbleTime = 5,
                Recipient = "",
                Txt = text
            });
        }

        // what the world is doing, for logs and tests
        public string Describe() =>
            $"boss {(_boss == null ? "-" : _boss.ObjectDesc.IdName)}, calling {_calling ?? "-"}, waiting {string.Join(", ", _reserve)}, " +
            $"killed {string.Join(", ", _killed)}, cupcake {(_cupcakeCame ? "came" : "not yet")}, {(_completed ? "completed" : "open")}; " +
            $"glades {string.Join(" ", _glades.Select(g => $"{g.Room.Prefab}:{g.Groups.Count}/{g.Cap}"))}";
    }
}
