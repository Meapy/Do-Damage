using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.crucible;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.objects.containers;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.logic.loot;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // The Duat, the Black Between: Part II (tools/build_duat.py, BehaviorDb.Duat.cs): Kheperu, the
    // Many-Formed, in his own universe, a web of floating platforms joined by winding ways. The
    // map's layout (each platform, and the squares of each way) is DuatLayout.cs, written by the
    // build.

    internal static partial class DuatLayout
    {
        public const string Dais = "Dais";
        // each keeper's platform, who keeps it, and the landing its way branches from (a way runs
        // from the dais to each landing)
        public static readonly (string Platform, string Keeper, string From)[] Keepers =
        {
            ("The Broken Wall", "The Warden of the Seal", "The North Landing"),
            ("The Hall of Weighing", "The Weigher of Stars", "The East Landing"),
            ("The Nebula Shoals", "The Mirror of the Ka", "The East Landing"),
            ("The Orrery", "The Hour Keeper", "The West Landing"),
            ("The Forge of Stars", "The Starwright", "The West Landing"),
        };

        private static Dictionary<string, HashSet<(int X, int Y, int Floor)>> _routes;
        private static Dictionary<(int, int, int), string> _routeAt;
        private static Dictionary<(int, int, int), int> _routeStep;

        public static Dictionary<string, HashSet<(int X, int Y, int Floor)>> RouteSquares
        {
            get
            {
                if (_routes == null)
                {
                    var routes = new Dictionary<string, HashSet<(int, int, int)>>();
                    var at = new Dictionary<(int, int, int), string>();
                    var step = new Dictionary<(int, int, int), int>();
                    foreach (var (name, squares) in Routes)
                    {
                        var set = new HashSet<(int, int, int)>();
                        foreach (var s in squares.Split(';'))
                        {
                            var p = s.Split(',');
                            var sq = (int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]));
                            set.Add(sq);
                            at[sq] = name;
                            step[sq] = p.Length > 3 ? int.Parse(p[3]) : 0;
                        }
                        routes[name] = set;
                    }
                    _routeAt = at;
                    _routeStep = step;
                    _routes = routes;
                }
                return _routes;
            }
        }

        public static string RouteAt(int x, int y, int floor)
        {
            _ = RouteSquares;
            return _routeAt.TryGetValue((x, y, floor), out var name) ? name : null;
        }

        // how far along its way ("Way <from>|<to>") a square is, from <from>
        public static int RouteStep(int x, int y, int floor)
        {
            _ = RouteSquares;
            return _routeStep.TryGetValue((x, y, floor), out var step) ? step : 0;
        }

        // the way between two platforms, whichever way round it's named
        public static string Way(string a, string b) =>
            RouteSquares.ContainsKey("Way " + a + "|" + b) ? "Way " + a + "|" + b : "Way " + b + "|" + a;

        public static (string Name, float X, float Y, float R, int Floor) Platform(string name) =>
            Platforms.First(p => p.Name == name);

        public static float Height(int floor) => floor * FloorHeight;

        // where the dais is, and he stands
        public static float DaisHeight => Height(Platform(Dais).Floor);

        // the floor someone at height z stands on
        public static int FloorOf(float z) => Math.Clamp((int)MathF.Floor((z + 0.05f) / FloorHeight), 0, 2);

        // the ways out from the dais to a keeper's arena: to its landing, and on from there
        public static string[] WayTo(string platform)
        {
            var k = Keepers.First(k => k.Platform == platform);
            return new[] { Way(Dais, k.From), Way(k.From, platform) };
        }

        // the pieces of the map between the dais and a keeper's arena, in order (DuatMap.Lead)
        public static string[] PathTo(string platform)
        {
            var k = Keepers.First(k => k.Platform == platform);
            return new[] { Way(Dais, k.From), k.From, Way(k.From, platform), platform };
        }

        public static bool OnPlatform(Entity e, string platform, float margin = 0)
        {
            var p = Platform(platform);
            var (dx, dy) = (e.X - p.X, e.Y - p.Y);
            return FloorOf(e.Z) == p.Floor && dx * dx + dy * dy <= (p.R + margin) * (p.R + margin);
        }
    }

    // One run of the Duat: the order of his boss phases and his keepers (random each run), which
    // way is open, and how the keepers' trials went.
    internal class DuatRun
    {
        private static readonly ConditionalWeakTable<World, DuatRun> Runs = new();

        public static DuatRun Of(World world) => Runs.GetValue(world, _ => new DuatRun());

        // Kheperu's boss phases (his states, BehaviorDb.Duat.cs): first the Veil (his old finale's
        // pattern, still in the Mysterious One's shape, which falls away after it), then the Two
        // Lights, then the Narrow Way, then one of the four others at random, then the Many Forms,
        // all four at once
        public readonly List<string> Patterns;
        // every boss phase he has (/duat phase)
        public static readonly string[] AllPatterns = { "Veiled", "Lights", "Narrow", "Spiral", "Flames", "Stillness", "Shadows", "Forms" };
        public readonly List<(string Platform, string Keeper)> Keepers;
        public int Round;                                   // 0..4: a boss phase, then a keeper
        public string Platform;                             // the current keeper's
        public readonly HashSet<string> Open = new();
        public bool Passed;                                 // the last keeper's trial
        public bool Failed;                                 // the current keeper's trial, lost before the clock ran out
        public int Failures;                                // trials failed: each Unmades everyone once more
        public double Until;                                // the health his current stretch ends at (a fraction)
        public bool Cancelled;                              // three trials failed: the run is over
        public readonly HashSet<int> CrawlDone = new();     // players whose opening crawl is over (/skipcrawl)
        public bool Gathering;                              // everyone still coming to the fight (DuatConductor's Gather)
        public bool FinaleNow;                              // `/duat phase rebirth`: the conductor starts his finale
        public bool HoldFire;                               // the Two Lights' pools have just come: his patterns wait (TwoLights)
        // what the current keeper's trial has put in the world, and the squares it has changed:
        // all gone, and the floor back as it was, when the trial ends (DuatConductor.EndKeeper)
        public readonly List<Entity> Things = new();
        public readonly List<(int X, int Y, ushort Ground)> Painted = new();
        public readonly HashSet<(int X, int Y)> Kept = new();
        // the keeper DuatConductor brought (any other is one spawned by hand: KeeperArena)
        public int KeeperId;
        // the map, built as the run gets there (DuatMap.cs)
        public DuatMap Map;

        public DuatRun()
        {
            var rnd = new Random();
            Patterns = new List<string> { "Veiled", "Lights", "Narrow" }
                .Concat(new[] { "Spiral", "Flames", "Stillness", "Shadows" }.OrderBy(_ => rnd.Next()).Take(1))
                .Append("Forms").ToList();
            Keepers = DuatLayout.Keepers.Select(k => (k.Platform, k.Keeper)).OrderBy(_ => rnd.Next()).ToList();
        }

        // whatever the current trial made goes with it, and its floor comes back
        public void ClearTrial(World world)
        {
            foreach (var e in Things)
                if (e?.World == world)
                    world.LeaveWorld(e);
            Things.Clear();
            Restore(world, Painted);
            Kept.Clear();
        }

        // the floor a trial painted back as it was: last painted first, so a square painted more
        // than once ends as it began
        public static void Restore(World world, List<(int X, int Y, ushort Ground)> painted)
        {
            if (painted.Count == 0)
                return;
            var map = world.Map;
            for (var i = painted.Count - 1; i >= 0; i--)
            {
                var (x, y, ground) = painted[i];
                var tile = map[x, y];
                tile.TileId = ground;
                tile.UpdateCount++;
            }
            painted.Clear();
            foreach (var player in world.Players.Values)
                player.UpdateTiles();
        }
    }

    // The Duat's banners on everyone's screens (the Crucible's: CrucibleMessage, the Rust client's
    // crucible.rs, which shows FloorNumber DuatFloor as the Duat's own encounter): the run's title
    // card, each boss phase and each keeper as it comes, and the strike counter (the trials failed,
    // and how weak pets are here).
    internal static class DuatBanner
    {
        public static void Title(World world, Entity k) =>
            Send(world, new CrucibleMessage { Kind = CrucibleMessage.Floor, FloorNumber = CrucibleCues.DuatFloor, Champion = k.ObjectType, Text = "The Duat" });

        public static void Cue(World world, byte cue, ushort champion) =>
            Send(world, new CrucibleMessage { Kind = CrucibleMessage.Cue, FloorNumber = CrucibleCues.DuatFloor, CueId = cue, Champion = champion, Text = CrucibleCues.Name(cue) });

        // the strike counter: to everyone, or to `only` (just arrived)
        public static void Trials(World world, DuatRun duat, Player only = null)
        {
            var m = new CrucibleMessage
            {
                Kind = CrucibleMessage.Trials,
                FloorNumber = CrucibleCues.DuatFloor,
                CueId = (byte)Math.Min(duat.Failures, 255),
                Seconds = DuatConductor.FailuresToCancel,
                Champion = (ushort)Math.Round(DuatConductor.PetRate * 100),
            };
            if (only != null)
                only.Client?.SendPacket(m);
            else
                Send(world, m);
        }

        // the finale's banner (Dawn's, 63, comes from Rebirth)
        public const byte RebirthCue = 62;

        // his boss phases' banners (CrucibleCues 47 to 53, and 61)
        public static byte PhaseCue(string pattern) => pattern switch
        {
            "Veiled" => 47,
            "Lights" => 48,
            "Narrow" => 61,
            "Spiral" => 49,
            "Flames" => 50,
            "Stillness" => 51,
            "Shadows" => 52,
            "Forms" => 53,
            _ => 0,
        };

        // each keeper's objective (CrucibleCues 56 to 60)
        public static byte KeeperCue(string keeper) => keeper switch
        {
            "The Warden of the Seal" => 56,
            "The Weigher of Stars" => 57,
            "The Mirror of the Ka" => 58,
            "The Hour Keeper" => 59,
            "The Starwright" => 60,
            _ => 0,
        };

        public static ushort TypeOf(World world, string id) =>
            world.GameServer.Resources.GameData.IdToObjectType.TryGetValue(id, out var t) ? t : (ushort)0;

        private static void Send(World world, CrucibleMessage m)
        {
            foreach (var p in world.Players.Values)
                p.Client?.SendPacket(m);
        }
    }

    // The Duat's drops, each player's own: Infernal Potions (never of Life or Mana), each one a
    // chance (PotionChance); the white-bag gear, each 1 in 100 (WhiteChance, times an event's,
    // ServerEvents.WhiteChance: a keeper's own for its trial passed, Kheperu's bow and dagger from
    // him); from Kheperu, his Unstable Essence, three or four Greater Potions (never of Life or
    // Mana) and, once for each account, the Essence Stabilizer. Each kind of bag on its own (white,
    // cyan, potions), eight to a bag.
    internal static class DuatLoot
    {
        public const string Essence = "Unstable Essence", Stabilizer = Player.DuatStabilizer;
        public const double PotionChance = 0.5, WhiteChance = 1 / 100.0;

        private static readonly string[] Potions =
        {
            "Infernal Potion of Attack", "Infernal Potion of Defense", "Infernal Potion of Speed",
            "Infernal Potion of Dexterity", "Infernal Potion of Vitality", "Infernal Potion of Wisdom",
        };
        private static readonly string[] Greater =
        {
            "Greater Potion of Attack", "Greater Potion of Defense", "Greater Potion of Speed",
            "Greater Potion of Dexterity", "Greater Potion of Vitality", "Greater Potion of Wisdom",
        };

        // each keeper's white (Player.DuatPowers.cs), and Kheperu's two
        public static readonly Dictionary<string, string> KeeperWhite = new Dictionary<string, string>
        {
            ["The Warden of the Seal"] = "Shield of the Broken Wall",
            ["The Weigher of Stars"] = "Seal of the Weighing",
            ["The Mirror of the Ka"] = "Scroll of the Ka",
            ["The Hour Keeper"] = "Star of the Turning Hours",
            ["The Starwright"] = "Cannon of the Star-Forge",
        };
        public static readonly string[] KheperuWhites = { "Bow of the Rolling Sun", "Dagger of the Two Eternities" };

        // what one Give drops for each player
        public sealed class Spoils
        {
            // chances at an Infernal Potion (each PotionChance)
            public int Potions;
            // so many of an item, sure
            public (string Id, int Count)[] Also = Array.Empty<(string, int)>();
            // white-bag gear, each WhiteChance
            public string[] Whites = Array.Empty<string>();
            // three or four Greater Potions, and the account's Stabilizer if it's never had one
            public bool Greater, Stabilizer;
        }

        // the spoils for everyone in the Duat, by (x, y)
        public static void Give(World world, float x, float y, float z, Spoils spoils)
        {
            var data = world.GameServer.Resources.GameData;
            Item Find(string id) => data.IdToObjectType.TryGetValue(id, out var t) && data.Items.TryGetValue(t, out var item) ? item : null;
            var whiteChance = WhiteChance * Shared.resources.ServerEvents.WhiteChance(world.GameServer.Configuration.serverSettings.events, DateTime.UtcNow);
            foreach (var p in DuatUtil.Living(world))
            {
                var items = new List<Item>();
                for (var i = 0; i < spoils.Potions; i++)
                    if (Random.Shared.NextDouble() < PotionChance)
                        items.Add(Find(Potions[Random.Shared.Next(Potions.Length)]));
                foreach (var (id, n) in spoils.Also)
                    for (var i = 0; i < n; i++)
                        items.Add(Find(id));
                if (spoils.Greater)
                    for (var i = Random.Shared.Next(3, 5); i > 0; i--)
                        items.Add(Find(Greater[Random.Shared.Next(Greater.Length)]));
                foreach (var id in spoils.Whites)
                    if (Random.Shared.NextDouble() < whiteChance)
                        items.Add(Find(id));
                var account = p.Client?.Account;
                if (spoils.Stabilizer && account != null && !account.StabilizerDropped && !account.AnvilStable && Find(Stabilizer) is Item stabilizer)
                {
                    items.Add(stabilizer);
                    account.StabilizerDropped = true;
                    account.FlushAsync();
                }
                items.RemoveAll(i => i == null);
                var dropped = 0;
                // the whites may come out Shiny, as any monster's loot (ShinyDrops)
                var rolled = items.Select(i => (Item: i, Shiny: ShinyDrops.Roll(p, i))).ToList();
                foreach (var (item, shiny) in rolled.Where(r => r.Shiny != null))
                    ShinyDrops.Announce(p, item, shiny, null);
                foreach (var kind in rolled.GroupBy(r => r.Item.BagType).OrderByDescending(g => g.Key))
                    foreach (var bagful in kind.Chunk(8))
                    {
                        if (!data.IdToObjectType.TryGetValue(Loot.GetBagType(bagful.Select(r => r.Item), false, bagful.Any(r => r.Shiny != null)), out var bag))
                            continue;
                        var c = new Container(world.GameServer, bag, 120000, true) { BagOwners = new[] { p.AccountId }, BagChar = WorldServer.core.HardModeRules.BagCharFor(p) };
                        for (var i = 0; i < bagful.Length; i++)
                        {
                            c.Inventory.Data[i] = bagful[i].Shiny;
                            c.Inventory[i] = bagful[i].Item;
                        }
                        // side by side, a little scattered
                        c.Move(x + (dropped - 1) * 0.9f + (float)(Random.Shared.NextDouble() - 0.5) * 0.6f, y + (float)(Random.Shared.NextDouble() - 0.5));
                        c.Z = z;
                        world.EnterWorld(c);
                        dropped++;
                    }
            }
        }
    }

    internal static class DuatUtil
    {
        public const uint Cyan = 0xFF27C6E4;
        public const uint Lime = 0xFF97DE26;
        public const uint Gold = 0xFFF2C14E;
        public const uint Turquoise = 0xFF4AE0D0;
        public const string Kheperu = "Kheperu, the Many-Formed";

        public static State FindState(Entity host, string name)
        {
            if (!host.GameServer.BehaviorDb.Definitions.TryGetValue(host.ObjectType, out var def))
                return null;
            return Find(def.Item1, name);

            static State Find(State s, string n) => s.Name == n ? s : s.States.Select(c => Find(c, n)).FirstOrDefault(c => c != null);
        }

        public static void Switch(Entity e, string name)
        {
            var s = FindState(e, name);
            if (s != null && (e.CurrentState == null || !e.CurrentState.Is(s)))
                e.SwitchTo(s);
        }

        public static Enemy Find(World world, string idName) =>
            world.Enemies.Values.FirstOrDefault(e => e.ObjectDesc.IdName == idName && !e.Dead);

        // a hit the server works out on a player, shown to them too (Player.Damage tells only the
        // others), unless nothing can hurt them now
        public static void Hurt(Player p, int damage, Entity src, bool pierce = false)
        {
            if (p.HasConditionEffect(ConditionEffectIndex.Invincible) || p.HasConditionEffect(ConditionEffectIndex.Stasis))
                return;
            var before = p.Health;
            p.Damage(damage, src, pierce);
            var dealt = Math.Max(0, before - p.Health);
            p.Client?.SendPacket(new DamageMessage { TargetId = p.Id, DamageAmount = dealt, Kill = p.Health <= 0, ObjectId = src.Id });
        }

        public static void Say(World world, Entity speaker, string name, string text) =>
            world.Broadcast(new Text { Name = "#" + name, ObjectId = speaker?.Id ?? -1, NumStars = -1, BubbleTime = 0, Recipient = "", Txt = text });

        public static void Place(Entity e, float x, float y, float z)
        {
            e.Move(x, y);
            e.Z = z;
        }

        // everyone in the run: not the dead, nor a ghost waiting by its grave (Player.Grave.cs)
        public static IEnumerable<Player> Living(World world) => world.Players.Values.Where(p => p.Health > 0 && p.Client != null && !p.Ghost);

        public static void Flash(Entity e, uint color) =>
            e.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Flashing,
                TargetObjectId = e.Id,
                Pos1 = new Position(0.25f, 3),
                Color = new ARGB(color),
            }, e);

        public static void Blast(World world, Entity at, float radius, uint color)
        {
            var pos = new Position(at.X, at.Y);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.BlastWave,
                TargetObjectId = at.Id,
                Pos1 = pos,
                Pos2 = new Position(radius, 0),
                Color = new ARGB(color),
            }, ref pos);
        }
    }

    // The Duat Heart (invisible, on the dais) runs the run: the map, built as the run gets there
    // (DuatMap: the way in as players walk it, the dais, where he arrives; each keeper's way and
    // arena when he's called), Kheperu's show of force, then five
    // rounds of a boss phase on the dais (a pattern, until he is down to the round's mark) and a
    // keeper (its way opens; the keeper is the trial: its own objective, on its own platform,
    // against the clock); then the Rebirth and his last form. Which pattern and which keeper come
    // when is random. Every failed trial Unmades everyone once more, a fifth off every stat; the
    // fourth cancels the run: every monster is gone, and the players are left to wander. It seals
    // every stair and bridge that isn't open (whoever steps onto a sealed one is put back where
    // they came from) and tells Kheperu what comes next (his states, BehaviorDb.Duat.cs).
    internal class DuatConductor : Behavior
    {
        private enum Phase { Spawn, Waiting, Force, Boss, KeeperGo, KeeperFight, KeeperDone, Finale, End, Cancelled }

        // his health: each round's boss phase takes 16% (five rounds: down to 20%), and the Rebirth
        // the rest, down to 3% and his ending
        public const double BossShare = 0.16;
        // a keeper's trial: from everyone gathering at it, meet its objective (the Hour Keeper's
        // and the Mirror's: kill it) within its time, about as long as it needs and not much
        // more: the Starwright's four castings take under a minute, the Warden's slams at most
        // six (about 80 s); the Weigher, the Hour Keeper and the Mirror are worn down (the
        // Mirror out of reach a third of the time)
        public static int TrialMsFor(string keeper) => keeper switch
        {
            "The Starwright" => 90000,
            "The Warden of the Seal" => 120000,
            "The Weigher of Stars" or "The Hour Keeper" => 150000,
            _ => 180000,
        };

        // the time, as Kheperu says it
        private static string Spoken(int ms) => ms switch
        {
            90000 => "Ninety seconds",
            120000 => "Two minutes",
            150000 => "Two and a half minutes",
            _ => "Three minutes",
        };
        // after a keeper falls: anyone not back on the dais by then is brought back
        private const int WalkBackMs = 60000;
        public const int FailuresToCancel = 3;
        // Pet Impairment: pets do a tenth of what they do elsewhere, all through the Duat
        public const float PetRate = 0.1f;
        private static readonly int[] Warnings = { 60000, 30000, 10000 };
        // Gathering: a boss phase (or the Rebirth) begins as the first player reaches the dais, a
        // keeper's trial as the first reaches its arena; he (or it) fights at once but can't be
        // hurt, and the trial's clock doesn't run, until everyone in the Duat is there. Anyone
        // still on the way after this long is brought there, and it begins.
        private const int GatherMs = 10000;
        // Nobody walking a keeper's way (all of them waiting on the dais) mustn't stall the run:
        // after this long its way and arena come up by themselves, and once the keeper has been
        // there this long with nobody on its platform, the gathering begins anyway and brings
        // them all, a few seconds after he says so (BringMs before GatherMs is up).
        private const int BuildItselfMs = 10000;
        private const int ComeMs = 10000;
        private const int BringMs = 4000;

        private class Run
        {
            public Phase Phase = Phase.Spawn;
            public int Ms;                  // in this phase
            public int SealMs;
            public readonly Dictionary<int, (float X, float Y, float Z)> Safe = new();
            // players the run has just moved (Send), left alone by the seals meanwhile: the server
            // has them where they were until their client says it has arrived
            public readonly Dictionary<int, int> Moving = new();
            public readonly List<Entity> Seals = new();
            public string SealedFor = "";
            // a platform has come, and what's to arrive on it is on its way (its mark shown)
            public bool Arriving;
            // everyone coming to the fight (Gather); the current keeper's trial
            public bool Gathering;
            public int GatheredMs;
            public bool Started;
            public bool Judged;
            public int TrialMs;
            public int Warned;
            // the opening crawl: the accounts that have been in, who is held and for how long, and
            // whether each may skip it
            public readonly HashSet<int> Accounts = new();
            public readonly HashSet<int> Seen = new();
            public readonly Dictionary<int, int> Held = new();
            public readonly Dictionary<int, bool> Skippable = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Run();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var world = host.World;
            if (world == null || state is not Run run)
                return;
            var duat = DuatRun.Of(world);
            run.Ms += time.ElapsedMsDelta;
            duat.Gathering = run.Gathering;
            Guard(world, time, run, duat);
            duat.Map?.Tick(time.ElapsedMsDelta);
            var k = DuatUtil.Find(world, DuatUtil.Kheperu);
            Crawl(world, time, run, duat, k);
            var st = k?.CurrentState?.Name ?? "";
            // `/duat phase rebirth` (testing): his finale now, as after the last keeper, so the
            // run's own end comes after it
            if (duat.FinaleNow)
            {
                duat.FinaleNow = false;
                if (k != null && run.Phase is Phase.Force or Phase.Boss or Phase.KeeperGo or Phase.KeeperFight or Phase.KeeperDone)
                {
                    duat.Map?.EndSwirl(k);
                    DuatUtil.Switch(k, "Rebirth");
                    DuatBanner.Cue(world, DuatBanner.RebirthCue, k.ObjectType);
                    Go(run, Phase.Finale);
                    run.Gathering = false;
                    st = k.CurrentState?.Name ?? "";
                }
            }

            switch (run.Phase)
            {
                case Phase.Spawn:
                    // the Duat opens: nothing but the Antechamber, and the way in builds itself as
                    // they walk it; once the dais has come, he arrives on it
                    if (duat.Map == null)
                    {
                        world.PetRate = PetRate;
                        duat.Map = new DuatMap(world, host);
                        duat.Map.Hide();
                        duat.Open.Add(DuatMap.WayIn);
                        duat.Open.Add(DuatMap.WayOn);
                        duat.Map.Lead(DuatMap.Antechamber, DuatMap.PathIn);
                    }
                    if (!duat.Map.Shown(DuatLayout.Dais))
                        break;
                    if (Arrive(host, time, run, new Position(DuatLayout.CentreX, DuatLayout.CentreY), DuatUtil.Lime, 3))
                    {
                        world.CreateNewEntity(DuatUtil.Kheperu, DuatLayout.CentreX, DuatLayout.CentreY, DuatLayout.DaisHeight);
                        Go(run, Phase.Waiting);
                    }
                    break;

                case Phase.Waiting:
                    // someone has come in: a moment, then his show of force
                    if (k != null && DuatUtil.Living(world).Any(p => DuatLayout.OnPlatform(p, DuatLayout.Dais)) && run.Ms > 1000)
                    {
                        DuatUtil.Switch(k, "Force");
                        DuatBanner.Title(world, k);
                        Go(run, Phase.Force);
                    }
                    break;

                case Phase.Force:
                    if (k != null && st == "Rest")
                        Boss(world, time, run, duat, k);
                    else if (k != null)
                        duat.Map?.Swirl(k, time.ElapsedMsDelta);
                    break;

                case Phase.Boss:
                    // everyone to the dais first; then down to the round's mark: he calls a keeper
                    if (k != null && run.Gathering && Gather(world, time, run, k, DuatLayout.Dais))
                        duat.Open.Clear();
                    else if (k != null && !run.Gathering && st == "Rest" && run.Ms > 500)
                        Keeper(world, run, duat, k);
                    break;

                case Phase.KeeperGo:
                {
                    // its arena has come together: the keeper arrives in the middle (and if nobody
                    // walks the way, it comes together by itself)
                    if (!run.Arriving && run.Ms > BuildItselfMs && duat.Map?.Shown(duat.Platform) == false)
                        duat.Map.ShowNow();
                    if (run.Ms < 300 || duat.Map != null && !duat.Map.Shown(duat.Platform))
                        break;
                    var p = DuatLayout.Platform(duat.Platform);
                    if (Arrive(host, time, run, new Position(p.X, p.Y), DuatUtil.Gold, 2.5))
                    {
                        var keeper = world.CreateNewEntity(duat.Keepers[duat.Round].Keeper, p.X, p.Y, DuatLayout.Height(p.Floor));
                        duat.KeeperId = keeper?.Id ?? 0;
                        Go(run, Phase.KeeperFight);
                    }
                    break;
                }

                case Phase.KeeperFight:
                    Fight(world, time, run, duat, k);
                    break;

                case Phase.KeeperDone:
                    // they walk back to him; his next boss phase starts as the first of them
                    // reaches the dais (anyone left behind is brought back in the end)
                    if (run.Ms > 1500 && DuatUtil.Living(world).Any(p => DuatLayout.OnPlatform(p, DuatLayout.Dais)) || run.Ms > WalkBackMs)
                    {
                        duat.Round++;
                        if (k == null)
                            break;
                        if (duat.Round < duat.Keepers.Count)
                            Boss(world, time, run, duat, k);
                        else
                        {
                            DuatUtil.Switch(k, "Rebirth");
                            DuatBanner.Cue(world, DuatBanner.RebirthCue, k.ObjectType);
                            Go(run, Phase.Finale);
                            run.Gathering = true;
                        }
                    }
                    break;

                case Phase.Finale:
                    if (k != null && run.Gathering && Gather(world, time, run, k, DuatLayout.Dais))
                        duat.Open.Clear();
                    if (k == null || st == "Gone")
                    {
                        // the dais as it was built, whatever any of his phases left on it
                        duat.Map?.ResetDais();
                        // the way home, north of the middle, and the Cosmic Anvil south of it, for
                        // the Unstable Essence he leaves (CorruptHandler finds it near)
                        world.CreateNewEntity("Nexus Portal", DuatLayout.CentreX, DuatLayout.CentreY - 6, DuatLayout.DaisHeight);
                        world.CreateNewEntity("Cosmic Anvil", DuatLayout.CentreX, DuatLayout.CentreY + 5, DuatLayout.DaisHeight);
                        // his spoils for everyone who saw him off: two chances at an Infernal
                        // Potion, five Unstable Essence, three or four Greater Potions, a chance at
                        // his bow and his dagger, and an account's first time, its Stabilizer
                        DuatLoot.Give(world, DuatLayout.CentreX, DuatLayout.CentreY + 2, DuatLayout.DaisHeight, new DuatLoot.Spoils
                        {
                            Potions = 2,
                            Also = new[] { (DuatLoot.Essence, 5) },
                            Whites = DuatLoot.KheperuWhites,
                            Greater = true,
                            Stabilizer = true,
                        });
                        // it's over: the whole Duat is theirs to walk
                        OpenAll(duat);
                        Go(run, Phase.End);
                    }
                    break;
            }
        }

        // a boss phase: his next pattern until he's down to the round's mark, once everyone has
        // gathered on the dais (the ways stay open until then, so nobody on one is turned back)
        private static void Boss(World world, TickTime time, Run run, DuatRun duat, Enemy k)
        {
            duat.Map?.EndSwirl(k);
            duat.Until = 1 - (duat.Round + 1) * BossShare;
            var pattern = duat.Patterns[duat.Round];
            DuatUtil.Switch(k, pattern);
            if (DuatBanner.PhaseCue(pattern) is var cue and > 0)
                DuatBanner.Cue(world, cue, k.ObjectType);
            Go(run, Phase.Boss);
            run.Gathering = true;
        }

        // Everyone coming to the fight on `platform`: meanwhile `foe` fights but can't be hurt.
        // True once they're all there, or once GatherMs has passed and the rest have been brought
        // (and then `foe` can be hurt again).
        private static bool Gather(World world, TickTime time, Run run, Enemy foe, string platform)
        {
            run.GatheredMs += time.ElapsedMsDelta;
            var away = DuatUtil.Living(world).Where(p => !run.Held.ContainsKey(p.Id) && !DuatLayout.OnPlatform(p, platform, 1)).ToList();
            if (away.Count > 0 && run.GatheredMs < GatherMs)
            {
                foe.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 400));
                return false;
            }
            if (away.Count > 0)
            {
                if (platform == DuatLayout.Dais)
                    Home(world, time, run);
                else
                {
                    var (x, y, z) = Gathering(platform);
                    var i = 0;
                    foreach (var p in away)
                    {
                        var a = i++ * 0.9;
                        Send(run, p, time, x + (float)Math.Cos(a) * 1.5f, y + (float)Math.Sin(a) * 1.5f, z);
                    }
                }
                foreach (var p in away)
                    p.SendInfo("You were brought to the fight.");
            }
            foe.RemoveCondition(ConditionEffectIndex.Invulnerable);
            run.Gathering = false;
            run.GatheredMs = 0;
            return true;
        }

        // he calls the round's keeper, and its way opens
        private static void Keeper(World world, Run run, DuatRun duat, Enemy k)
        {
            var (platform, keeper) = duat.Keepers[duat.Round];
            duat.Platform = platform;
            duat.Failed = false;
            duat.Open.Clear();
            foreach (var w in DuatLayout.WayTo(platform))
                duat.Open.Add(w);
            duat.Map?.Lead(DuatLayout.Dais, DuatLayout.PathTo(platform));
            DuatUtil.Say(world, k, DuatUtil.Kheperu, KeeperCall(keeper, duat.Round == 0));
            if (DuatBanner.KeeperCue(keeper) is var cue and > 0)
                DuatBanner.Cue(world, cue, DuatBanner.TypeOf(world, keeper));
            Go(run, Phase.KeeperGo);
        }

        // A keeper's trial. It waits, out of reach, until the first player reaches its platform;
        // then it fights (its "Gather" state, out of reach) until everyone is there (Gather), and
        // then its trial starts (its "Trial" state) and the clock runs. Passed when it falls (its
        // objective met, or the Hour Keeper or the Mirror killed); failed when the clock runs out or
        // its trial is lost (DuatRun.Failed), and then it leaves.
        private static void Fight(World world, TickTime time, Run run, DuatRun duat, Enemy k)
        {
            var (platform, keeper) = duat.Keepers[duat.Round];
            var foe = DuatUtil.Find(world, keeper);
            if (!run.Started && !run.Gathering && foe != null && DuatUtil.Living(world).Any(p => DuatLayout.OnPlatform(p, platform)))
            {
                run.Gathering = true;
                DuatUtil.Switch(foe, "Gather");
            }
            // nobody has come (they wait on the dais, or lost the way): they're brought (not while
            // all of them still watch the crawl: it would start with no one there)
            else if (!run.Started && !run.Gathering && foe != null && run.Ms > ComeMs && DuatUtil.Living(world).Any(p => !run.Held.ContainsKey(p.Id)))
            {
                run.Gathering = true;
                run.GatheredMs = GatherMs - BringMs;
                DuatUtil.Switch(foe, "Gather");
                DuatUtil.Say(world, k, DuatUtil.Kheperu, "You keep my keeper waiting. Then I will take you to it.");
            }
            if (!run.Started && run.Gathering && foe != null && Gather(world, time, run, foe, platform))
            {
                run.Started = true;
                run.TrialMs = 0;
                DuatUtil.Switch(foe, "Trial");
                DuatUtil.Say(world, k, DuatUtil.Kheperu, Spoken(TrialMsFor(keeper)) + keeper switch
                {
                    "The Hour Keeper" => ". Kill my Hour Keeper before its hours run out.",
                    "The Mirror of the Ka" => ". Break my Mirror, and mind your ka: what strikes it, strikes you.",
                    _ => ". Pass my keeper's trial.",
                });
            }
            if (run.Started && !run.Judged)
            {
                run.TrialMs += time.ElapsedMsDelta;
                var left = TrialMsFor(keeper) - run.TrialMs;
                if (run.Warned < Warnings.Length && left <= Warnings[run.Warned])
                {
                    DuatUtil.Say(world, k, DuatUtil.Kheperu, Warnings[run.Warned] switch
                    {
                        60000 => "One minute.",
                        30000 => "Thirty seconds.",
                        _ => "Ten.",
                    });
                    run.Warned++;
                }
                if (left <= 0 || duat.Failed)
                {
                    Judge(world, run, duat, k, false, left <= 0 ? "Too slow. " : "");
                    if (foe != null)
                        DuatUtil.Switch(foe, "Leave");
                    if (duat.Cancelled)
                        return;
                }
            }
            if (run.Ms > 2000 && foe == null)
            {
                if (!run.Judged)
                    Judge(world, run, duat, k, true, "");
                if (duat.Cancelled)
                    return;
                duat.ClearTrial(world);
                duat.Map?.Settle(platform, duat.Passed);
                DuatUtil.Say(world, k, DuatUtil.Kheperu, KeeperFallen[Math.Min(duat.Round, KeeperFallen.Length - 1)]);
                Go(run, Phase.KeeperDone);
            }
        }

        // how the trial went: failed, everyone in the Duat is Unmade once more, and the third
        // failure ends the run
        private static void Judge(World world, Run run, DuatRun duat, Enemy k, bool passed, string why)
        {
            run.Judged = true;
            duat.Passed = passed;
            if (passed)
            {
                DuatUtil.Say(world, k, DuatUtil.Kheperu, "...So. You passed my keeper's trial. Come back to me.");
                // its spoils for everyone there: a chance at an Infernal Potion, and at the
                // keeper's own white
                if (duat.Platform != null)
                {
                    var at = DuatLayout.Platform(duat.Platform);
                    var keeper = DuatLayout.Keepers.FirstOrDefault(kp => kp.Platform == duat.Platform).Keeper;
                    DuatLoot.Give(world, at.X, at.Y + 1.5f, DuatLayout.Height(at.Floor), new DuatLoot.Spoils
                    {
                        Potions = 1,
                        Whites = keeper != null && DuatLoot.KeeperWhite.TryGetValue(keeper, out var white) ? new[] { white } : Array.Empty<string>(),
                    });
                }
                return;
            }
            duat.Failures++;
            DuatBanner.Trials(world, duat);
            if (duat.Failures >= FailuresToCancel)
            {
                Cancel(world, run, duat, k);
                return;
            }
            foreach (var p in DuatUtil.Living(world))
            {
                p.SetUnmade(duat.Failures);
                p.SendInfo($"Unmade: every stat {p.Unmade * Player.UnmadePercent}% lower while you are in the Duat. Fail {FailuresToCancel - duat.Failures} more and it is over.");
            }
            DuatUtil.Say(world, k, DuatUtil.Kheperu, why + "You failed my keeper's trial. I take a little of what you are.");
        }

        // The third failure: the run is over. He and every monster are gone, every way opens, and
        // the players can only wander the platforms (or leave).
        private static void Cancel(World world, Run run, DuatRun duat, Enemy k)
        {
            duat.Cancelled = true;
            DuatUtil.Say(world, k, DuatUtil.Kheperu, "Three times you have failed me. There is nothing here for you. Wander my Duat, little things, for as long as you like.");
            duat.ClearTrial(world);
            duat.Map?.ShowAll();
            duat.Map?.Settle(duat.Platform, false);
            foreach (var e in world.Enemies.Values.ToList())
            {
                if (e.World != world)
                    continue;
                DuatUtil.Blast(world, e, 2, 0xFFFFFFFF);
                world.LeaveWorld(e);
            }
            OpenAll(duat);
            foreach (var p in DuatUtil.Living(world))
                p.SendInfo("The Duat is undone. Nothing here will fight you now.");
            Go(run, Phase.Cancelled);
        }

        // every platform shown and every way open: the run is over, won or undone
        private static void OpenAll(DuatRun duat)
        {
            duat.Map?.ShowAll();
            duat.Open.Clear();
            foreach (var name in DuatLayout.RouteSquares.Keys)
                duat.Open.Add(name);
        }

        private static readonly string[] KeeperFallen =
        {
            "One gate. Come back to me.",
            "Two. You learn.",
            "Three of five. Come.",
            "Four. Only one left between us.",
            "The last of my keepers. Then come, and let us finish this.",
        };

        private static void Go(Run run, Phase phase)
        {
            run.Phase = phase;
            run.Ms = 0;
            run.Started = false;
            run.Judged = false;
            run.TrialMs = 0;
            run.Warned = 0;
            run.Arriving = false;
            run.Gathering = false;
            run.GatheredMs = 0;
        }

        // something about to arrive at `at` (he on the dais, a keeper in its arena): a mark closing
        // in on the spot first, and true once it's time
        private const int ArriveMs = 1200;

        private static bool Arrive(Entity host, TickTime time, Run run, Position at, uint color, double radius)
        {
            if (!run.Arriving)
            {
                run.Arriving = true;
                run.Ms = 0;
                Strike.Arrival(host, at, ArriveMs, color, radius);
                return false;
            }
            return run.Ms >= ArriveMs;
        }

        private static string KeeperCall(string keeper, bool first) =>
            (first ? "Five keep my gates, and each one is a trial of mine. " : "") + keeper switch
            {
                "The Warden of the Seal" => "The Warden of the Broken Wall. Oryx made it; let it chain you as he chained me.",
                "The Weigher of Stars" => "Go to the Hall of Weighing. Bring the Weigher a feather, and a heart.",
                "The Mirror of the Ka" => "The Nebula Shoals. My Mirror will show you who you are.",
                "The Hour Keeper" => "The Orrery. The Hour Keeper counts your time.",
                _ => "The Forge of Stars. The Starwright needs hands at its anvil.",
            };

        // everyone not already there back to the middle of the dais (but not anyone watching the crawl)
        private static void Home(World world, TickTime time, Run run)
        {
            var i = 0;
            foreach (var p in DuatUtil.Living(world).Where(p => !run.Held.ContainsKey(p.Id) && !DuatLayout.OnPlatform(p, DuatLayout.Dais)))
            {
                var a = i++ * 0.9;
                Send(run, p, time, DuatLayout.CentreX + (float)Math.Cos(a) * 2.5f, DuatLayout.CentreY + 3 + (float)Math.Sin(a) * 1.5f, DuatLayout.DaisHeight);
            }
        }

        // Moves someone for the run. Their server position stays where it was until their client
        // has arrived, so the seals leave them alone meanwhile, and where they're sent is where a
        // seal would put them back: else bringing someone off a way just as it closes (the next
        // boss phase starting while they walk back) had the seals send them back where they'd
        // come from, the keeper's landing, every way sealed.
        private const int MovingMs = 2500;

        private static void Send(Run run, Player p, TickTime time, float x, float y, float z)
        {
            p.TeleportPosition(time, x, y, true, z);
            run.Safe[p.Id] = (x, y, z);
            run.Moving[p.Id] = MovingMs;
        }

        // The opening crawl. Everyone arrives on the Antechamber, joined to nothing, and is shown
        // the crawl (ShowEffect 42 on them, the Rust client's crawl.rs) and held there meanwhile:
        // paralysed, silenced and invincible, their pets in stasis. The first time an account sees
        // it in this Duat it plays out, unless the fight has already begun: only then may it be
        // skipped (pos2.x 1). When their client says it's over (/skipcrawl: played out, or skipped
        // where it may be), or after CrawlHoldMs whatever it says (older clients say nothing),
        // they're let go, invincible for 3 s: before the fight, where they stand, to walk the way
        // in; once it has begun, sent on to wherever the others are.
        private const int CrawlHoldMs = 22500;
        private const int CrawlStartMs = 1500;
        // how long it plays (crawl.rs CRAWL_MS), less a little for the client's clock
        private const int CrawlPlayMs = 18000;
        private const short CrawlEffect = 42;

        private static void Crawl(World world, TickTime time, Run run, DuatRun duat, Enemy k)
        {
            foreach (var p in DuatUtil.Living(world))
            {
                if (run.Seen.Add(p.Id))
                {
                    run.Held[p.Id] = 0;
                    var before = !run.Accounts.Add(p.AccountId);
                    run.Skippable[p.Id] = before || run.Phase is not (Phase.Spawn or Phase.Waiting);
                }
                if (!run.Held.TryGetValue(p.Id, out var held))
                    continue;
                held += time.ElapsedMsDelta;
                run.Held[p.Id] = held;
                var skippable = run.Skippable.GetValueOrDefault(p.Id);
                // a moment in, once their client has them in the world, the crawl starts
                if (held >= CrawlStartMs && held - time.ElapsedMsDelta < CrawlStartMs)
                {
                    p.Client.SendPacket(new ShowEffect
                    {
                        EffectType = (EffectType)CrawlEffect,
                        TargetObjectId = p.Id,
                        Pos1 = new Position(p.X, p.Y),
                        Pos2 = new Position(skippable ? 1 : 0, 0),
                        Color = new ARGB(0xFFFFFFFF),
                    });
                }
                // their client says it's over: believed when it may be skipped, or once it has
                // had time to play out
                var said = held > CrawlStartMs && duat.CrawlDone.Contains(p.Id) && (skippable || held >= CrawlStartMs + CrawlPlayMs);
                if (said || held >= CrawlHoldMs)
                {
                    duat.CrawlDone.Remove(p.Id);
                    run.Held.Remove(p.Id);
                    if (Rally(run, duat) is { } at)
                        Send(run, p, time, at.X + (float)(Random.NextDouble() - 0.5) * 2, at.Y + (float)(Random.NextDouble() - 0.5) * 2, at.Z);
                    p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invincible, 3000));
                    if (duat.Failures > 0 && !duat.Cancelled)
                        p.SetUnmade(duat.Failures);
                    DuatBanner.Trials(world, duat, p);
                    if (p.Pet != null)
                        p.SendInfo($"Pet Impairment: your pet can barely reach you here. It does {Math.Round(PetRate * 100)}% of what it does elsewhere while you are in the Duat.");
                    continue;
                }
                if (held % 400 < time.ElapsedMsDelta)
                {
                    p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Paralyzed, 700));
                    p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Silenced, 700));
                    p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invincible, 700));
                    foreach (var pet in world.Pets.Values)
                        if (DuatLayout.OnPlatform(pet, "Antechamber", 3))
                            pet.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Stasis, 700));
                }
            }
        }

        // where those still on their way to a keeper's arena are brought: on it, by where its way
        // comes in
        private static (float X, float Y, float Z) Gathering(string platform)
        {
            var keeper = DuatLayout.Platform(platform);
            var way = DuatLayout.Way(DuatLayout.Keepers.First(kp => kp.Platform == platform).From, platform);
            var head = DuatLayout.RouteSquares[way]
                .OrderBy(s => (s.X + 0.5f - keeper.X) * (s.X + 0.5f - keeper.X) + (s.Y + 0.5f - keeper.Y) * (s.Y + 0.5f - keeper.Y)).First();
            var (dx, dy) = (head.X + 0.5f - keeper.X, head.Y + 0.5f - keeper.Y);
            var d = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy));
            return (keeper.X + dx / d * (keeper.R - 4), keeper.Y + dy / d * (keeper.R - 4), DuatLayout.Height(keeper.Floor));
        }

        // Where someone coming out of the crawl joins the others: before the fight, nowhere (they
        // walk the way in from the Antechamber); at a keeper's trial, on its platform by where its
        // way comes in, once it's there; otherwise on the dais.
        private static (float X, float Y, float Z)? Rally(Run run, DuatRun duat)
        {
            if (run.Phase is Phase.Spawn or Phase.Waiting)
                return null;
            if (run.Phase is Phase.KeeperGo or Phase.KeeperFight && duat.Platform != null && duat.Map?.Shown(duat.Platform) != false)
                return Gathering(duat.Platform);
            return (DuatLayout.CentreX, DuatLayout.CentreY + 3, DuatLayout.DaisHeight);
        }

        // the seals: a shimmer at both ends of every way that isn't open, and whoever steps onto a
        // sealed way put back on the platform they came from
        private static void Guard(World world, TickTime time, Run run, DuatRun duat)
        {
            foreach (var id in run.Moving.Keys.ToList())
                if ((run.Moving[id] -= time.ElapsedMsDelta) <= 0)
                    run.Moving.Remove(id);
            run.SealMs -= time.ElapsedMsDelta;
            if (run.SealMs > 0)
                return;
            run.SealMs = 200;

            // only on ways that have come (DuatMap)
            var key = string.Join(",", duat.Open.OrderBy(s => s)) + "|" + string.Join(",", duat.Map?.ShownPieces.OrderBy(s => s) ?? Enumerable.Empty<string>());
            if (key != run.SealedFor)
            {
                run.SealedFor = key;
                foreach (var s in run.Seals)
                    if (s.World == world)
                        world.LeaveWorld(s);
                run.Seals.Clear();
                foreach (var (name, squares) in DuatLayout.RouteSquares)
                {
                    if (duat.Open.Contains(name) || duat.Map?.Shown(name) == false)
                        continue;
                    foreach (var (x, y, f) in Ends(squares))
                    {
                        var seal = world.CreateNewEntity("Duat Seal", x + 0.5f, y + 0.5f, DuatLayout.Height(f));
                        if (seal != null)
                            run.Seals.Add(seal);
                    }
                }
            }

            foreach (var p in DuatUtil.Living(world))
            {
                if (run.Moving.ContainsKey(p.Id))
                    continue;
                var floor = DuatLayout.FloorOf(p.Z);
                var route = DuatLayout.RouteAt((int)p.X, (int)p.Y, floor);
                if (route == null)
                    run.Safe[p.Id] = (p.X, p.Y, p.Z);
                else if (!duat.Open.Contains(route))
                {
                    // A way's ends lie within the platforms they join, so it can close under
                    // someone who has all but arrived (on the dais as far as the fight is
                    // concerned): they step on onto that platform. Anyone else goes back where
                    // they came from.
                    if (Onto(p, floor) is { } on)
                        Send(run, p, time, on.X, on.Y, on.Z);
                    else if (run.Safe.TryGetValue(p.Id, out var back))
                    {
                        Send(run, p, time, back.X, back.Y, back.Z);
                        p.SendInfo("The way is sealed. He hasn't opened it.");
                    }
                }
            }
        }

        // the nearest square off the ways, inward, of the platform `p` is at the edge of (on a way)
        private static (float X, float Y, float Z)? Onto(Player p, int floor)
        {
            foreach (var pl in DuatLayout.Platforms)
            {
                if (pl.Floor != floor || !DuatLayout.OnPlatform(p, pl.Name, 1))
                    continue;
                var (dx, dy) = (pl.X - p.X, pl.Y - p.Y);
                var d = MathF.Sqrt(dx * dx + dy * dy);
                if (d < 0.01f)
                    continue;
                for (var step = 0.5f; step < d; step += 0.5f)
                {
                    var (x, y) = (p.X + dx / d * step, p.Y + dy / d * step);
                    if (DuatLayout.RouteAt((int)x, (int)y, floor) == null)
                    {
                        var k = Math.Min(d, step + 1);
                        return (p.X + dx / d * k, p.Y + dy / d * k, DuatLayout.Height(floor));
                    }
                }
            }
            return null;
        }

        // a way's two ends: its first and last squares along it
        private static IEnumerable<(int X, int Y, int F)> Ends(HashSet<(int X, int Y, int Floor)> squares)
        {
            var steps = squares.Select(s => DuatLayout.RouteStep(s.X, s.Y, s.Floor)).ToList();
            var (first, last) = (steps.Min(), steps.Max());
            foreach (var s in squares)
            {
                var step = DuatLayout.RouteStep(s.X, s.Y, s.Floor);
                if (step == first || step == last)
                    yield return (s.X, s.Y, s.Floor);
            }
        }
    }

    // Switches to `target` once the host is down to the health the run's current stretch ends at
    // (DuatRun.Until: a boss phase, or free damage).
    internal class HpToSwitch : Behavior
    {
        private readonly string _target;

        public HpToSwitch(string target) => _target = target;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host is Enemy e && host.World != null && e.Health <= e.MaxHealth * DuatRun.Of(host.World).Until)
                DuatUtil.Switch(host, _target);
        }
    }

    // ---- Kheperu's patterns --------------------------------------------------------------------

    // A banner on everyone's screens as the state begins: Kheperu's phase, or his veil falling
    // (DuatBanner, CrucibleCues 47 on).
    internal class DuatCue : Behavior
    {
        private readonly byte _cue;

        public DuatCue(byte cue) => _cue = cue;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host.World != null)
                DuatBanner.Cue(host.World, _cue, host.ObjectType);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // The Two Lights (his second boss phase), between his own pattern (the behaviours beside it):
    // every so often two pools of light are inlaid in the dais, lime and cyan, opposite each other
    // across him, and he glows one of the two colours. The rest of the dais goes red-hot for its
    // last two seconds; then all of it but the pool of his colour explodes, and whoever isn't
    // standing in that pool takes `damage`, through armour. The other pool is a lie. From the
    // pools' coming until the dais goes red-hot he holds his fire (DuatRun.HoldFire: his spiral
    // waits, and so does his aimed shard, projectile `aim` every `aimEvery`, fired from here), so
    // everyone can walk to the right one.
    internal class TwoLights : Behavior
    {
        private const int CycleMs = 9500, WarnMs = 4500, DangerAt = 2500, GlowMs = 420, AfterMs = 700;
        // the pools: this big, this far out from the dais's middle
        private const float PoolR = 2.6f, PoolFrom = 7.5f;
        private const string LimeTile = "Duat Light Lime", CyanTile = "Duat Light Cyan", DangerTile = "Duat Dais Danger";
        private readonly int _damage, _aim, _aimEvery;

        public TwoLights(int damage = 400, int aim = -1, int aimEvery = 3000)
        {
            _damage = damage;
            _aim = aim;
            _aimEvery = aimEvery;
        }

        private class S
        {
            public int Cool = 4500, Ms = -1, GlowCool, Rounds, AimCool = 1500;
            public bool Lime, Hot;
            public float GoodX, GoodY, BadX, BadY;
            public readonly List<(int X, int Y, ushort Ground)> Painted = new();
            public readonly HashSet<(int X, int Y)> Pools = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S();

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s && host.World != null)
            {
                Floor.Restore(host, s.Painted);
                s.Pools.Clear();
                DuatRun.Of(host.World).HoldFire = false;
            }
        }

        private static ushort Ground(Entity host, string id) =>
            host.GameServer.Resources.GameData.IdToTileType.TryGetValue(id, out var t) ? t : (ushort)0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            var dais = DuatLayout.Platform(DuatLayout.Dais);
            var hold = s.Ms >= 0 && s.Ms < DangerAt;
            DuatRun.Of(host.World).HoldFire = hold;
            // his aimed shard, at the nearest on the dais, but not while he holds his fire
            if (_aim >= 0 && (s.AimCool -= dt) <= 0 && !hold)
            {
                s.AimCool = _aimEvery;
                var target = DuatUtil.Living(host.World).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 1))
                    .OrderBy(p => (p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y)).FirstOrDefault();
                if (target != null)
                    Strike.Fire(host, _aim, Math.Atan2(target.Y - host.Y, target.X - host.X), 1, 0);
            }
            if (s.Ms < 0)
            {
                if ((s.Cool -= dt) > 0)
                    return;
                Begin(host, s, dais);
                return;
            }
            s.Ms += dt;
            var color = s.Lime ? DuatUtil.Lime : DuatUtil.Cyan;
            // he glows his colour
            if ((s.GlowCool -= dt) <= 0 && s.Ms < WarnMs)
            {
                s.GlowCool = GlowMs;
                DuatUtil.Flash(host, color);
            }
            // the rest of the dais goes red-hot
            if (!s.Hot && s.Ms >= DangerAt)
            {
                s.Hot = true;
                var danger = Ground(host, DangerTile);
                foreach (var (x, y) in Squares(dais))
                    if (!s.Pools.Contains((x, y)))
                        Floor.Set(host, x, y, danger, s.Painted);
                Floor.Refresh(host);
            }
            if (s.Ms >= WarnMs && s.Ms - dt < WarnMs)
                Explode(host, s, dais);
            if (s.Ms >= WarnMs + AfterMs)
            {
                Floor.Restore(host, s.Painted);
                s.Pools.Clear();
                s.Ms = -1;
                s.Cool = CycleMs - WarnMs - AfterMs;
            }
        }

        // two pools, opposite each other across him; he takes one colour
        private void Begin(Entity host, S s, (string Name, float X, float Y, float R, int Floor) dais)
        {
            s.Ms = 0;
            s.Hot = false;
            s.GlowCool = 0;
            s.Lime = Random.Next(2) == 0;
            var a = Random.NextDouble() * Math.PI * 2;
            var (lx, ly) = (dais.X + (float)Math.Cos(a) * PoolFrom, dais.Y + (float)Math.Sin(a) * PoolFrom);
            var (cx, cy) = (dais.X - (float)Math.Cos(a) * PoolFrom, dais.Y - (float)Math.Sin(a) * PoolFrom);
            (s.GoodX, s.GoodY, s.BadX, s.BadY) = s.Lime ? (lx, ly, cx, cy) : (cx, cy, lx, ly);
            foreach (var (px, py, tile) in new[] { (lx, ly, LimeTile), (cx, cy, CyanTile) })
            {
                var ground = Ground(host, tile);
                for (var y = (int)(py - PoolR); y <= (int)(py + PoolR); y++)
                    for (var x = (int)(px - PoolR); x <= (int)(px + PoolR); x++)
                        if ((x + 0.5f - px) * (x + 0.5f - px) + (y + 0.5f - py) * (y + 0.5f - py) <= PoolR * PoolR)
                        {
                            Floor.Set(host, x, y, ground, s.Painted);
                            s.Pools.Add((x, y));
                        }
            }
            Floor.Refresh(host);
            var color = s.Lime ? DuatUtil.Lime : DuatUtil.Cyan;
            var at = new Position(host.X, host.Y);
            host.World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.BlastWave,
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position(PoolFrom, 0),
                Color = new ARGB(color),
            }, ref at);
            if (s.Rounds++ == 0)
                DuatUtil.Say(host.World, host, DuatUtil.Kheperu, "Two lights. Stand in the one I wear. The other is a lie.");
        }

        // everything but the pool of his colour explodes
        private void Explode(Entity host, S s, (string Name, float X, float Y, float R, int Floor) dais)
        {
            var world = host.World;
            world.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
            var color = s.Lime ? DuatUtil.Lime : DuatUtil.Cyan;
            // fire all over the dais, and the false pool going up with it
            for (var k = 0; k < 28; k++)
            {
                var a = Random.NextDouble() * Math.PI * 2;
                var d = Math.Sqrt(Random.NextDouble()) * (dais.R - 1);
                var (x, y) = (dais.X + (float)(Math.Cos(a) * d), dais.Y + (float)(Math.Sin(a) * d));
                if ((x - s.GoodX) * (x - s.GoodX) + (y - s.GoodY) * (y - s.GoodY) < (PoolR + 1) * (PoolR + 1))
                    continue;
                Burst(world, host, x, y, 2.2f, 0xFFFF6A1A);
            }
            Burst(world, host, s.BadX, s.BadY, PoolR + 1, s.Lime ? DuatUtil.Cyan : DuatUtil.Lime);
            Burst(world, host, s.GoodX, s.GoodY, PoolR, color);
            foreach (var p in DuatUtil.Living(world))
            {
                if (!DuatLayout.OnPlatform(p, DuatLayout.Dais, 1))
                    continue;
                var (dx, dy) = (p.X - s.GoodX, p.Y - s.GoodY);
                if (dx * dx + dy * dy <= (PoolR + 0.3f) * (PoolR + 0.3f))
                    continue;
                DuatUtil.Hurt(p, (int)(_damage * ((host as Enemy)?.DamageScale ?? 1)), host, pierce: true);
            }
        }

        private static void Burst(World world, Entity host, float x, float y, float r, uint color)
        {
            var at = new Position(x, y);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.BlastWave,
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position(r, 0),
                Color = new ARGB(color),
            }, ref at);
        }

        // the dais's squares, rim and all
        private static IEnumerable<(int X, int Y)> Squares((string Name, float X, float Y, float R, int Floor) dais)
        {
            for (var y = (int)(dais.Y - dais.R); y <= (int)(dais.Y + dais.R); y++)
                for (var x = (int)(dais.X - dais.R); x <= (int)(dais.X + dais.R); x++)
                    if ((x + 0.5f - dais.X) * (x + 0.5f - dais.X) + (y + 0.5f - dais.Y) * (y + 0.5f - dais.Y) <= dais.R * dais.R)
                        yield return (x, y);
        }
    }

    // The Narrow Way (his third boss phase). First, while everyone gathers and gets ready, slow
    // rings of orbs out of him and aimed orbs (ReadyMs, once all are on the dais). Then the dais
    // burns from both sides inward in three bands, each flashing before it turns to the Lake of
    // Fire, until only a way 2 * Half wide is left down its middle, north to south, and he has
    // moved to its north end. Down it he fires rows of lapis beads, side to side and out over the
    // fire, all but a gap that swings from one side to the other as the rows go: the rows fall
    // into walls either side of a narrow way winding down towards everyone, who must keep in it.
    // Wisps of twilight weave down it too, to dodge within it: one to three at a time, every second
    // or so, each from anywhere across the way, a little off straight down, and weaving tight and
    // slow, wide and fast, or between. Everyone on the dais is Silenced all through, and the
    // beads break armour. Until he's down to the round's mark (HpToSwitch beside it); until the
    // way is laid he can't be hurt, so it lasts as long however hard he's hit before. When it ends
    // the floor comes back as it was and he returns to the middle.
    internal class NarrowWay : Behavior
    {
        private enum Step { Ready, Closing, Way }

        private const int ReadyMs = 7000;
        // each band flashes WarnMs, then burns; the next starts flashing BandEvery after it began
        private const int WarnMs = 2400, BandEvery = 2600, GlowMs = 450, DarkMs = 200;
        // the bands burn beyond these distances from the dais's middle line, outermost first; the
        // last also takes the way's north end, behind him (squares north of TopY)
        private const float Half = 3f, TopY = 84f, HeY = 86f, Walk = 6f;
        private static readonly float[] Bands = { 11f, 7f, Half };
        // a row every RowMs from RowY (behind him, over the fire at the way's north end, so no one
        // stands north of where the rows begin; the beads last until they're past its south end), a
        // bead every Spacing (under a player's width: no slipping between), Over beyond the way on
        // each side; its gap Gap either side of its middle, from GapStart as the way begins
        private const int RowMs = 200, EaseMs = 1800;
        private const float Spacing = 0.95f, Over = 1.6f, RowY = 83.3f, Gap = 1.25f, GapStart = 2.8f, BeadSpeed = 4.5f;
        // how far the gap's middle keeps from the way's edges, and how fast it swings, tiles a second
        private const float Edge = 0.15f, Leeway = 0.8f, SwingMin = 1.7f, SwingMax = 2.3f;
        private const int WispMin = 700, WispMax = 1700, WispFirst = 2500;
        private const double WispSlant = 0.18;
        private const int RingEvery = 1400, RingEveryClosing = 1900, AimEvery = 2100;
        // the dais's own fire, hotter than the Weigher's lake (standing in it is no way round the walls)
        private const string Lake = "Duat Dais Fire", Warning = "Duat Lake Warning";
        // his projectiles (BehaviorDb.Duat.cs, tools/build_duat.py)
        private const int Aim = 0, Bead = 8, Ring = 10;
        private static readonly int[] Wisps = { 9, 11, 12 };

        private class S
        {
            public Step Step;
            public int Ms, RingCool = 600, AimCool = 1500, RowCool, WispCool = WispFirst, FlashCool, Rings, Band = -1, Burnt, SilenceCool;
            public bool Lit;
            public float GapX, GapTo, Swing;
            public readonly Dictionary<(int X, int Y), ushort> Before = new();
            public readonly List<List<(int X, int Y)>> Squares = new();     // each band's
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new S();
            if (host.World != null)
                host.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 300));
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s && host.World != null)
            {
                var world = host.World;
                var map = world.Map;
                var lake = Ground(host, Lake);
                foreach (var ((x, y), was) in s.Before)
                {
                    var tile = map[x, y];
                    if (tile.TileId == lake)
                        world.GroundPaintedOver(x, y, lake);
                    tile.TileId = was;
                    tile.UpdateCount++;
                }
                s.Before.Clear();
                Floor.Refresh(host);
                // back to the middle of the dais
                var home = new Position(DuatLayout.CentreX, DuatLayout.CentreY);
                if (host.DistTo(home.X, home.Y) > 0.5f)
                    Strike.Glide(host, home, 1200, () => { });
            }
            state = null;
        }

        private static ushort Ground(Entity host, string id) =>
            host.GameServer.Resources.GameData.IdToTileType.TryGetValue(id, out var t) ? t : (ushort)0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null || host is not Enemy e)
                return;
            var world = host.World;
            var dt = time.ElapsedMsDelta;
            var dais = DuatLayout.Platform(DuatLayout.Dais);
            // he can't be hurt until the way is laid (Open)
            if (s.Step != Step.Way)
                e.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invulnerable, 300));
            // everyone on the dais Silenced: no healing or teleporting out of the way's walls
            if ((s.SilenceCool -= dt) <= 0)
            {
                s.SilenceCool = 500;
                DaisFloor.Silence(world, 1200);
            }

            switch (s.Step)
            {
                case Step.Ready:
                    Rings(host, s, dt, RingEvery);
                    // the clock waits while they're still coming (DuatConductor's Gather)
                    if (!DuatRun.Of(world).Gathering)
                        s.Ms += dt;
                    if (s.Ms >= ReadyMs)
                        Close(host, s, dais);
                    break;

                case Step.Closing:
                {
                    s.Ms += dt;
                    Rings(host, s, dt, RingEveryClosing);
                    // he walks to the north end of what will be left
                    var (tx, ty) = (dais.X, HeY);
                    var (dx, dy) = (tx - host.X, ty - host.Y);
                    var far = MathF.Sqrt(dx * dx + dy * dy);
                    if (far > 0.05f)
                    {
                        var step = Math.Min(far, Walk * dt / 1000f);
                        host.Move(host.X + dx / far * step, host.Y + dy / far * step);
                    }
                    // every band whose warning is over burns (more than one, after a slow tick)
                    while (s.Burnt < Bands.Length && s.Ms >= s.Burnt * BandEvery + WarnMs)
                    {
                        Paint(host, s, s.Squares[s.Burnt++], Ground(host, Lake));
                        world.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Earthquake, TargetObjectId = host.Id, Pos1 = new Position(0, 0), Pos2 = new Position(0, 0) }, host);
                    }
                    if (s.Burnt == Bands.Length)
                    {
                        Open(host, s, dais);
                        break;
                    }
                    // the band to burn next flashes, glowing longer than not
                    var band = s.Ms / BandEvery;
                    if (band >= s.Burnt && band < Bands.Length && s.Ms - band * BandEvery < WarnMs)
                    {
                        if (band != s.Band)
                        {
                            s.Band = band;
                            s.Lit = false;
                            s.FlashCool = 0;
                            DuatUtil.Flash(host, 0xFFE04A1A);
                        }
                        if ((s.FlashCool -= dt) <= 0)
                        {
                            s.Lit = !s.Lit;
                            s.FlashCool = s.Lit ? GlowMs : DarkMs;
                            Paint(host, s, s.Squares[band], s.Lit ? Ground(host, Warning) : (ushort)0);
                        }
                    }
                    break;
                }

                case Step.Way:
                    s.Ms += dt;
                    Swing(s, dais.X, dt);
                    s.RowCool -= dt;
                    while (s.RowCool <= 0)
                    {
                        // a row a tick late is fired as far down as it would have come
                        Row(host, s, dais.X, RowY + BeadSpeed * -s.RowCool / 1000f);
                        s.RowCool += RowMs;
                    }
                    if ((s.WispCool -= dt) <= 0)
                    {
                        s.WispCool = Random.Next(WispMin, WispMax + 1);
                        for (var n = Random.Next(1, 4); n > 0; n--)
                        {
                            var x = dais.X - Half + 0.5f + (float)Random.NextDouble() * (Half * 2 - 1);
                            var slant = (Random.NextDouble() * 2 - 1) * WispSlant;
                            Strike.FireFrom(host, x, RowY, Wisps[Random.Next(Wisps.Length)], Math.PI / 2 + slant);
                        }
                    }
                    break;
            }
        }

        // while the way is laid: slow rings out of him, each turned half a gap from the last, and
        // three orbs at someone now and then
        private static void Rings(Entity host, S s, int dt, int every)
        {
            if ((s.RingCool -= dt) <= 0)
            {
                s.RingCool = every;
                const int n = 16;
                Strike.Fire(host, Ring, (s.Rings++ % 2) * Math.PI / n + s.Rings * 0.07, n, Math.PI * 2 / n);
            }
            if ((s.AimCool -= dt) <= 0)
            {
                s.AimCool = AimEvery;
                var on = DuatUtil.Living(host.World).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 1)).ToList();
                if (on.Count > 0)
                {
                    var p = on[Random.Next(on.Count)];
                    Strike.Fire(host, Aim, Math.Atan2(p.Y - host.Y, p.X - host.X), 3, 0.2);
                }
            }
        }

        // the floor starts to burn: each band's squares, outermost first
        private void Close(Entity host, S s, (string Name, float X, float Y, float R, int Floor) dais)
        {
            s.Step = Step.Closing;
            s.Ms = 0;
            for (var k = 0; k < Bands.Length; k++)
                s.Squares.Add(new List<(int, int)>());
            for (var y = (int)(dais.Y - dais.R); y <= (int)(dais.Y + dais.R); y++)
                for (var x = (int)(dais.X - dais.R); x <= (int)(dais.X + dais.R); x++)
                {
                    var (dx, dy) = (x + 0.5f - dais.X, y + 0.5f - dais.Y);
                    if (dx * dx + dy * dy > dais.R * dais.R)
                        continue;
                    var side = Math.Abs(dx);
                    var band = Array.FindIndex(Bands, b => side > b);
                    if (band < 0 && y < TopY)
                        band = Bands.Length - 1;
                    if (band >= 0)
                        s.Squares[band].Add((x, y));
                }
            DuatUtil.Say(host.World, host, DuatUtil.Kheperu, "My Duat is wide. My way through it is not.");
        }

        // only the way is left: he begins
        private void Open(Entity host, S s, (string Name, float X, float Y, float R, int Floor) dais)
        {
            s.Step = Step.Way;
            s.Ms = 0;
            s.RowCool = 0;
            s.GapX = dais.X;
            s.GapTo = Turn(dais.X, Random.Next(2) == 0);
            s.Swing = SwingMin + (float)Random.NextDouble() * (SwingMax - SwingMin);
            host.Move(dais.X, HeY);
            host.RemoveCondition(ConditionEffectIndex.Invulnerable);
            DuatUtil.Say(host.World, host, DuatUtil.Kheperu, "One way through. Keep to it, if you can.");
        }

        // where the gap turns next: on the left of the way or its right, a little in from its edge
        private static float Turn(float mid, bool left)
        {
            var reach = Half - Gap - Edge - (float)Random.NextDouble() * Leeway;
            return left ? mid - reach : mid + reach;
        }

        // the gap swings towards where it turns; there it turns back the other way, at a new pace
        private static void Swing(S s, float mid, int dt)
        {
            var step = s.Swing * dt / 1000f;
            if (Math.Abs(s.GapTo - s.GapX) <= step)
            {
                s.GapX = s.GapTo;
                s.GapTo = Turn(mid, s.GapTo > mid);
                s.Swing = SwingMin + (float)Random.NextDouble() * (SwingMax - SwingMin);
            }
            else
                s.GapX += Math.Sign(s.GapTo - s.GapX) * step;
        }

        // a row of beads falling south from `y`, side to side but for the gap (wider as the way begins)
        private static void Row(Entity host, S s, float mid, float y)
        {
            var gap = s.Ms < EaseMs ? GapStart + (Gap - GapStart) * s.Ms / EaseMs : Gap;
            var (from, to) = (mid - Half - Over, mid + Half + Over);
            for (var x = s.GapX - gap; x >= from; x -= Spacing)
                Strike.FireFrom(host, x, y, Bead, Math.PI / 2);
            for (var x = s.GapX + gap; x <= to; x += Spacing)
                Strike.FireFrom(host, x, y, Bead, Math.PI / 2);
        }

        // `squares` of the dais to `ground` (0: back to what they were), what each was kept once;
        // not void, ground no one walks on, nor under a solid object
        private static void Paint(Entity host, S s, List<(int X, int Y)> squares, ushort ground)
        {
            var world = host.World;
            var map = world.Map;
            var data = host.GameServer.Resources.GameData;
            foreach (var (x, y) in squares)
            {
                if (!map.Contains(x, y))
                    continue;
                var tile = map[x, y];
                if (!s.Before.TryGetValue((x, y), out var was))
                {
                    if (ground == 0 || tile.TileId == 0xFF || !data.Tiles.TryGetValue(tile.TileId, out var desc) || desc.NoWalk
                        || tile.ObjType != 0 && tile.ObjDesc?.FullOccupy == true)
                        continue;
                    s.Before[(x, y)] = was = tile.TileId;
                }
                var to = ground == 0 ? was : ground;
                if (tile.TileId == to)
                    continue;
                tile.TileId = to;
                tile.UpdateCount++;
            }
            Floor.Refresh(host);
        }
    }

    // The Twin Spiral: eight arms of shots turning round him, cyan and lime by turns. The cyan arms
    // turn one way and each shot stops for a moment five tiles out (its first leg, projectile 4;
    // hanging, 3) before going on (1). The lime arms (5) turn the other way, and every fifth
    // volley comes back to him from where it went. `cyanEvery` volleys between cyan arms' shots.
    internal class TwinSpiral : Behavior
    {
        private readonly int _coolDown;
        private readonly double _turn;

        public TwinSpiral(int coolDown = 180, double turnDegrees = 7)
        {
            _coolDown = coolDown;
            _turn = turnDegrees * Math.PI / 180;
        }

        private class S { public int Cool; public int Volley; public double A; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            s.Cool -= time.ElapsedMsDelta;
            // the Two Lights' pools have just come: he holds his fire (TwoLights)
            if (s.Cool > 0 || DuatRun.Of(host.World).HoldFire)
                return;
            s.Cool = _coolDown;
            s.Volley++;
            s.A += _turn;
            var world = host.World;
            var (hx, hy) = (host.X, host.Y);
            for (var k = 0; k < 8; k++)
            {
                if (k % 2 == 0)
                {
                    if (s.Volley % 2 != 0)
                        continue;
                    var a = s.A + k * Math.PI / 4;
                    Strike.FireFrom(host, hx, hy, 4, a);
                    var (ex, ey) = ((float)(hx + Math.Cos(a) * 5), (float)(hy + Math.Sin(a) * 5));
                    // (what's still on its way waits too while he holds his fire: TwoLights)
                    world.StartNewTimer(830, (w, t) =>
                    {
                        if (host.World != w || DuatRun.Of(w).HoldFire)
                            return;
                        Strike.FireFrom(host, ex, ey, 3, a);
                        w.StartNewTimer(600, (w2, t2) =>
                        {
                            if (host.World == w2 && !DuatRun.Of(w2).HoldFire)
                                Strike.FireFrom(host, ex, ey, 1, a);
                        });
                    });
                }
                else
                {
                    var a = -s.A * 1.3 + k * Math.PI / 4;
                    Strike.FireFrom(host, hx, hy, 5, a);
                    if (s.Volley % 5 == 0)
                    {
                        var (ex, ey) = ((float)(hx + Math.Cos(a) * 9), (float)(hy + Math.Sin(a) * 9));
                        world.StartNewTimer(950, (w, t) =>
                        {
                            if (host.World == w && !DuatRun.Of(w).HoldFire)
                                Strike.FireFrom(host, ex, ey, 5, a + Math.PI);
                        });
                    }
                }
            }
        }
    }

    // Djet, the Stillness: every `coolDown` ms `count` shots go out a little way and hang there
    // (projectile `still`, refreshed while they hang: in the Duat it is harmless, an arrow showing the
    // way it will go, so only a moving shard hurts); every `pulseMs` the lime pulse sets them all
    // moving again at once, each the way it was going (projectile `moving`), and a ring of light
    // goes out from the host.
    internal class HangField : Behavior
    {
        private readonly int _coolDown, _count, _pulseMs, _still, _moving;
        private readonly double _min, _max;

        public HangField(int coolDown = 500, int count = 3, int pulseMs = 6000, int still = 3, int moving = 1, double min = 1.5, double max = 9)
        {
            _coolDown = coolDown;
            _count = count;
            _pulseMs = pulseMs;
            _still = still;
            _moving = moving;
            _min = min;
            _max = max;
        }

        private class S { public int Cool; public int Pulse; public int Refresh; public readonly List<(float X, float Y, double A)> Hang = new(); }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S { Pulse = _pulseMs };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            s.Cool -= dt;
            s.Pulse -= dt;
            s.Refresh -= dt;
            if (s.Cool <= 0)
            {
                s.Cool = _coolDown;
                var b = Random.NextDouble() * Math.PI * 2;
                for (var i = 0; i < _count; i++)
                {
                    var a = b + i * Math.PI * 2 / _count;
                    var d = _min + Random.NextDouble() * (_max - _min);
                    var (x, y) = ((float)(host.X + Math.Cos(a) * d), (float)(host.Y + Math.Sin(a) * d));
                    s.Hang.Add((x, y, a));
                    Strike.FireFrom(host, x, y, _still, a);
                }
            }
            if (s.Refresh <= 0)
            {
                // the still shots last 0.7 s: put them there again just before they go
                s.Refresh = 650;
                foreach (var (x, y, a) in s.Hang)
                    Strike.FireFrom(host, x, y, _still, a);
            }
            if (s.Pulse <= 0)
            {
                s.Pulse = _pulseMs;
                foreach (var (x, y, a) in s.Hang)
                    Strike.FireFrom(host, x, y, _moving, a);
                s.Hang.Clear();
                var at = new Position(host.X, host.Y);
                host.World.BroadcastIfVisible(new ShowEffect
                {
                    EffectType = EffectType.BlastWave,
                    TargetObjectId = host.Id,
                    Pos1 = at,
                    Pos2 = new Position(10, 0),
                    Color = new ARGB(DuatUtil.Lime),
                }, ref at);
            }
        }
    }

    // A clock's hands: `hands` streams of the host's projectile `index`, turning round it
    // `degreesPerSecond`, a shot every `everyMs` (the Hour Keeper).
    internal class ClockHands : Behavior
    {
        private readonly int _hands, _index, _everyMs;
        private readonly double _speed;

        public ClockHands(int hands, int index, double degreesPerSecond, int everyMs)
        {
            _hands = hands;
            _index = index;
            _speed = degreesPerSecond * Math.PI / 180;
            _everyMs = everyMs;
        }

        private class S { public double A; public int Cool; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S { A = Random.NextDouble() * Math.PI * 2 };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s)
                return;
            s.A += _speed * time.ElapsedMsDelta / 1000.0;
            s.Cool -= time.ElapsedMsDelta;
            if (s.Cool > 0)
                return;
            s.Cool = _everyMs;
            for (var h = 0; h < _hands; h++)
                Strike.FireFrom(host, host.X, host.Y, _index, s.A + h * Math.PI * 2 / _hands);
        }
    }

    // Leaves the host's projectile `index` hanging where it goes, every `everyMs` (Apepheth's tail).
    internal class Trail : Behavior
    {
        private readonly int _index, _everyMs;

        public Trail(int index, int everyMs)
        {
            _index = index;
            _everyMs = everyMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            state = _everyMs;
            Strike.FireFrom(host, host.X, host.Y, _index, 0);
        }
    }

    // His show of force: copies walk out of him, `count` over `outMs` (cyan and lime by turns),
    // wander the dais; when the state ends they walk back into him (ReturnInto, theirs).
    internal class ShowOfForce : Behavior
    {
        private readonly int _count, _outMs;

        public ShowOfForce(int count, int outMs)
        {
            _count = count;
            _outMs = outMs;
        }

        private class S { public int Ms; public int Made; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || host.World == null)
                return;
            s.Ms += time.ElapsedMsDelta;
            var due = Math.Min(_count, _count * s.Ms / _outMs);
            while (s.Made < due)
            {
                var name = s.Made % 2 == 0 ? "Copy of the Many-Formed" : "Copy of the Many-Formed (Lime)";
                var copy = host.World.CreateNewEntity(name, host.X, host.Y, host.Z);
                if (copy != null)
                {
                    // out of him, across the dais, then they wander where they stopped
                    var a = Random.NextDouble() * Math.PI * 2;
                    var d = 2.5 + Math.Sqrt(Random.NextDouble()) * 9.5;
                    Strike.Glide(copy, new Position(host.X + (float)(Math.Cos(a) * d), host.Y + (float)(Math.Sin(a) * d)), 1600, () => { });
                }
                s.Made++;
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (host.World == null)
                return;
            foreach (var e in host.World.Enemies.Values.Cast<Entity>().Concat(host.World.StaticObjects.Values).ToList())
                if (e.ObjectDesc.IdName.StartsWith("Copy of the Many-Formed"))
                    DuatUtil.Switch(e, "Return");
        }
    }

    // A copy walks back into him and is gone.
    internal class ReturnInto : Behavior
    {
        private readonly float _speed;

        public ReturnInto(double tilesPerSecond) => _speed = (float)tilesPerSecond;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var k = DuatUtil.Find(host.World, DuatUtil.Kheperu);
            if (k == null)
            {
                host.World.LeaveWorld(host);
                return;
            }
            var (dx, dy) = (k.X - host.X, k.Y - host.Y);
            var d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < 0.6f)
            {
                host.World.LeaveWorld(host);
                return;
            }
            var step = Math.Min(d, _speed * time.ElapsedMsDelta / 1000f);
            host.Move(host.X + dx / d * step, host.Y + dy / d * step);
        }
    }
}
