using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // The Duat, the Black Between: Part II (tools/build_duat.py, BehaviorDb.Duat.cs): Kheperu, the
    // Many-Formed, in his own universe, a web of platforms on three floors. The map's layout (each
    // platform, and the squares of each stair and bridge) is DuatLayout.cs, written by the build.

    internal static partial class DuatLayout
    {
        public const string Dais = "Dais";
        public static readonly string[] Trials = { "Trial North", "Trial East", "Trial South", "Trial West" };
        // each keeper's platform, who keeps it, and the trial platform its open way runs from
        public static readonly (string Platform, string Keeper, string From)[] Keepers =
        {
            ("The Broken Wall", "The Warden of the Seal", "Trial North"),
            ("The Hall of Weighing", "The Weigher of Stars", "Trial East"),
            ("The Nebula Shoals", "Apepheth, the Coil Unending", "Trial South"),
            ("The Orrery", "The Hour Keeper", "Trial West"),
            ("The Forge of Stars", "The Starwright", "Trial North"),
        };

        private static Dictionary<string, HashSet<(int X, int Y, int Floor)>> _routes;
        private static Dictionary<(int, int, int), string> _routeAt;

        public static Dictionary<string, HashSet<(int X, int Y, int Floor)>> RouteSquares
        {
            get
            {
                if (_routes == null)
                {
                    var routes = new Dictionary<string, HashSet<(int, int, int)>>();
                    var at = new Dictionary<(int, int, int), string>();
                    foreach (var (name, squares) in Routes)
                    {
                        var set = new HashSet<(int, int, int)>();
                        foreach (var s in squares.Split(';'))
                        {
                            var p = s.Split(',');
                            var sq = (int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]));
                            set.Add(sq);
                            at[sq] = name;
                        }
                        routes[name] = set;
                    }
                    _routeAt = at;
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

        public static (string Name, float X, float Y, float R, int Floor) Platform(string name) =>
            Platforms.First(p => p.Name == name);

        public static float Height(int floor) => floor * FloorHeight;

        // the floor someone at height z stands on (a stair's squares belong to the floor below)
        public static int FloorOf(float z) => Math.Clamp((int)MathF.Floor((z + 0.05f) / FloorHeight), 0, 2);

        // the way out from the dais to a platform: its stair, and for a keeper its bridge too
        public static string[] WayTo(string platform)
        {
            if (Trials.Contains(platform))
                return new[] { "Stair " + platform };
            var k = Keepers.First(k => k.Platform == platform);
            return new[] { "Stair " + k.From, "Bridge " + k.From + "|" + platform };
        }

        // a trial platform's outward direction from the dais (unit vector)
        public static (float X, float Y) Outward(string platform)
        {
            var p = Platform(platform);
            var (dx, dy) = (p.X - CentreX, p.Y - CentreY);
            var d = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy));
            return (dx / d, dy / d);
        }

        // where players land on a trial platform when sent there: just past its middle (the stair
        // comes down on its near side)
        public static (float X, float Y) Landing(string platform)
        {
            var p = Platform(platform);
            var (ox, oy) = Outward(platform);
            return (p.X + ox * 1.5f, p.Y + oy * 1.5f);
        }

        public static bool OnPlatform(Entity e, string platform, float margin = 0)
        {
            var p = Platform(platform);
            var (dx, dy) = (e.X - p.X, e.Y - p.Y);
            return FloorOf(e.Z) == p.Floor && dx * dx + dy * dy <= (p.R + margin) * (p.R + margin);
        }
    }

    // One run of the Duat: the order of keepers and cycles (random each run), which way is open,
    // and how the survivals went.
    internal class DuatRun
    {
        private static readonly ConditionalWeakTable<World, DuatRun> Runs = new();

        public static DuatRun Of(World world) => Runs.GetValue(world, _ => new DuatRun());

        public readonly List<(string Platform, string Keeper)> Keepers;
        public readonly List<string> Cycles;
        public readonly List<string> CyclePlatforms;
        public int Step;                                    // 0..8: keeper, cycle, keeper, ... keeper; 9 the finale
        public string Platform;                             // where the current keeper or survival is
        public readonly HashSet<string> Open = new();
        public bool Objective;                              // the last survival's
        public int Survivals;                               // done so far: what each one takes from you grows
        public readonly HashSet<int> CrawlDone = new();     // players whose opening crawl is over (/skipcrawl)

        public DuatRun()
        {
            var rnd = new Random();
            Keepers = DuatLayout.Keepers.Select(k => (k.Platform, k.Keeper)).OrderBy(_ => rnd.Next()).ToList();
            Cycles = new List<string> { "Blade", "Scales", "Stones", "Echo" }.OrderBy(_ => rnd.Next()).ToList();
            CyclePlatforms = DuatLayout.Trials.OrderBy(_ => rnd.Next()).ToList();
        }

        public string CurrentCycle => Step % 2 == 1 && Step < 9 ? Cycles[Step / 2] : null;
    }

    internal static class DuatUtil
    {
        public const uint Cyan = 0xFF27C6E4;
        public const uint Lime = 0xFF97DE26;
        public const uint Gold = 0xFFF2C14E;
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

        public static void Say(World world, Entity speaker, string name, string text) =>
            world.Broadcast(new Text { Name = "#" + name, ObjectId = speaker?.Id ?? -1, NumStars = -1, BubbleTime = 0, Recipient = "", Txt = text });

        public static void Place(Entity e, float x, float y, float z)
        {
            e.Move(x, y);
            e.Z = z;
        }

        public static IEnumerable<Player> Living(World world) => world.Players.Values.Where(p => p.Health > 0 && p.Client != null);

        public static void Flash(Entity e, uint color) =>
            e.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Flashing,
                TargetObjectId = e.Id,
                Pos1 = new Position(0.25f, 3),
                Color = new ARGB(color),
            }, e);
    }

    // The Duat Heart (invisible, on the dais) runs the run: Kheperu's show of force, then keeper,
    // cycle, keeper, cycle, keeper, cycle, keeper, cycle, keeper (which keeper and which cycle at
    // random), then the finale. It opens the way to wherever he sends the players and seals every
    // other stair and bridge (whoever steps onto a sealed one is put back where they came from),
    // brings them home to the dais after each, and tells Kheperu what comes next (his states,
    // BehaviorDb.Duat.cs).
    internal class DuatConductor : Behavior
    {
        private enum Phase { Spawn, Waiting, Force, KeeperGo, KeeperFight, KeeperDone, Cycle, Finale, End }

        private class Run
        {
            public Phase Phase = Phase.Spawn;
            public int Ms;                  // in this phase
            public int SealMs;
            public readonly Dictionary<int, (float X, float Y, float Z)> Safe = new();
            public readonly List<Entity> Seals = new();
            public string SealedFor = "";
            public bool Named;
            public bool Sent;
            // the opening crawl: who has come in, and how long each still held has been
            public readonly HashSet<int> Seen = new();
            public readonly Dictionary<int, int> Held = new();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Run();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var world = host.World;
            if (world == null || state is not Run run)
                return;
            var duat = DuatRun.Of(world);
            run.Ms += time.ElapsedMsDelta;
            Guard(world, time, run, duat);
            var k = DuatUtil.Find(world, DuatUtil.Kheperu);
            Crawl(world, time, run, duat, k);

            switch (run.Phase)
            {
                case Phase.Spawn:
                    world.CreateNewEntity(DuatUtil.Kheperu, DuatLayout.CentreX, DuatLayout.CentreY, DuatLayout.Height(2));
                    Go(run, Phase.Waiting);
                    break;

                case Phase.Waiting:
                    // someone has come in: a moment, then his show of force
                    if (k != null && DuatUtil.Living(world).Any(p => DuatLayout.OnPlatform(p, DuatLayout.Dais)) && run.Ms > 1000)
                    {
                        DuatUtil.Switch(k, "Force");
                        Go(run, Phase.Force);
                    }
                    break;

                case Phase.Force:
                    if (k != null && k.CurrentState?.Name == "Rest")
                        Next(world, run, duat, k);
                    break;

                case Phase.KeeperGo:
                {
                    var (platform, keeper) = duat.Keepers[duat.Step / 2];
                    if (run.Ms < 300)
                        break;
                    var p = DuatLayout.Platform(platform);
                    world.CreateNewEntity(keeper, p.X, p.Y, DuatLayout.Height(p.Floor));
                    Go(run, Phase.KeeperFight);
                    break;
                }

                case Phase.KeeperFight:
                {
                    var (_, keeper) = duat.Keepers[duat.Step / 2];
                    if (run.Ms > 2000 && DuatUtil.Find(world, keeper) == null)
                    {
                        if (k != null)
                            DuatUtil.Say(world, k, "Kheperu, the Many-Formed", KeeperFallen[Math.Min(duat.Step / 2, KeeperFallen.Length - 1)]);
                        Go(run, Phase.KeeperDone);
                    }
                    break;
                }

                case Phase.KeeperDone:
                    // a few seconds to gather themselves, then home to the dais
                    if (run.Ms > 8000)
                    {
                        Home(world, time);
                        duat.Step++;
                        Next(world, run, duat, k);
                    }
                    break;

                case Phase.Cycle:
                    if (k == null)
                        break;
                    var st = k.CurrentState?.Name ?? "";
                    // he names the platform: its stair opens, and a few seconds later anyone still on
                    // the dais is sent down after him
                    if (st.EndsWith(" Send"))
                    {
                        duat.Open.Clear();
                        foreach (var w in DuatLayout.WayTo(duat.Platform))
                            duat.Open.Add(w);
                        if (!run.Named)
                        {
                            run.Named = true;
                            run.Ms = 0;
                            DuatUtil.Say(world, k, "Kheperu, the Many-Formed", "Go down. " + PlatformWords(duat.Platform));
                        }
                        else if (run.Ms > 5000 && !run.Sent)
                        {
                            run.Sent = true;
                            SendDown(world, time, duat.Platform);
                        }
                    }
                    else if (st == "Rest" && run.Ms > 1500)
                    {
                        // the cycle is over: home, and on
                        Home(world, time);
                        duat.Step++;
                        Next(world, run, duat, k);
                    }
                    break;

                case Phase.Finale:
                    if (k == null || k.CurrentState?.Name == "Gone")
                    {
                        var c = (X: DuatLayout.CentreX, Y: DuatLayout.CentreY - 6);
                        world.CreateNewEntity("Rift of the Duat: Part III", c.X, c.Y, DuatLayout.Height(2));
                        Go(run, Phase.End);
                    }
                    break;
            }
        }

        private static readonly string[] KeeperFallen =
        {
            "One gate. Come back to me.",
            "Two. You learn.",
            "Three of five. Come.",
            "Four. Only one left between us.",
            "The last of my keepers. Then come, and let us finish this.",
        };

        private static string PlatformWords(string platform) => platform switch
        {
            "Trial North" => "North.",
            "Trial East" => "East.",
            "Trial South" => "South.",
            _ => "West.",
        };

        private static void Go(Run run, Phase phase)
        {
            run.Phase = phase;
            run.Ms = 0;
            run.Named = false;
            run.Sent = false;
        }

        // the next step of the run
        private static void Next(World world, Run run, DuatRun duat, Enemy k)
        {
            duat.Open.Clear();
            if (duat.Step >= 9)
            {
                if (k != null)
                    DuatUtil.Switch(k, "Unbound");
                Go(run, Phase.Finale);
                return;
            }
            if (duat.Step % 2 == 0)
            {
                var (platform, keeper) = duat.Keepers[duat.Step / 2];
                duat.Platform = platform;
                foreach (var w in DuatLayout.WayTo(platform))
                    duat.Open.Add(w);
                if (k != null)
                {
                    DuatUtil.Switch(k, "Rest");
                    DuatUtil.Say(world, k, "Kheperu, the Many-Formed", KeeperCall(keeper, duat.Step == 0));
                }
                Go(run, Phase.KeeperGo);
            }
            else
            {
                var cycle = duat.Cycles[duat.Step / 2];
                duat.Platform = duat.CyclePlatforms[duat.Step / 2];
                if (k != null)
                    DuatUtil.Switch(k, cycle + " Trial");
                Go(run, Phase.Cycle);
            }
        }

        private static string KeeperCall(string keeper, bool first) =>
            (first ? "Five keep my gates. Show me you can pass one. " : "") + keeper switch
            {
                "The Warden of the Seal" => "The Warden of the Broken Wall. Oryx made it; it should feel like home.",
                "The Weigher of Stars" => "Go to the Hall of Weighing. Let the Weigher see what you are worth.",
                "Apepheth, the Coil Unending" => "The Nebula Shoals. Mind the coil.",
                "The Hour Keeper" => "The Orrery. The Hour Keeper counts your time.",
                _ => "The Forge of Stars. The Starwright is waiting with its hammer.",
            };

        // everyone back to the middle of the dais
        private static void Home(World world, TickTime time)
        {
            var i = 0;
            foreach (var p in DuatUtil.Living(world).Where(p => !DuatLayout.OnPlatform(p, "Antechamber", 2)))
            {
                var a = i++ * 0.9;
                p.TeleportPosition(time, DuatLayout.CentreX + (float)Math.Cos(a) * 2.5f, DuatLayout.CentreY + 3 + (float)Math.Sin(a) * 1.5f, true, DuatLayout.Height(2));
            }
        }

        // everyone still on the dais down to the trial platform he named
        private static void SendDown(World world, TickTime time, string platform)
        {
            var (lx, ly) = DuatLayout.Landing(platform);
            var i = 0;
            foreach (var p in DuatUtil.Living(world).Where(p => DuatLayout.OnPlatform(p, DuatLayout.Dais, 1)))
            {
                var a = i++ * 1.1;
                p.TeleportPosition(time, lx + (float)Math.Cos(a) * 1.5f, ly + (float)Math.Sin(a) * 1.5f, true, DuatLayout.Height(1));
            }
        }

        // The opening crawl. Everyone arrives on the Antechamber, joined to nothing, and is shown
        // the crawl (ShowEffect 42 on them, the Rust client's crawl.rs) and held there meanwhile:
        // paralysed, silenced and invincible, their pets in stasis. When their client says it's
        // over (/skipcrawl: played out or skipped), or after CrawlHoldMs whatever it says (older
        // clients say nothing), they're sent on to wherever the others are, invincible for 3 s.
        private const int CrawlHoldMs = 37500;
        private const int CrawlStartMs = 1500;
        private const short CrawlEffect = 42;

        private static void Crawl(World world, TickTime time, Run run, DuatRun duat, Enemy k)
        {
            foreach (var p in DuatUtil.Living(world))
            {
                if (run.Seen.Add(p.Id))
                    run.Held[p.Id] = 0;
                if (!run.Held.TryGetValue(p.Id, out var held))
                    continue;
                held += time.ElapsedMsDelta;
                run.Held[p.Id] = held;
                // a moment in, once their client has them in the world, the crawl starts
                if (held >= CrawlStartMs && held - time.ElapsedMsDelta < CrawlStartMs)
                {
                    p.Client.SendPacket(new ShowEffect
                    {
                        EffectType = (EffectType)CrawlEffect,
                        TargetObjectId = p.Id,
                        Pos1 = new Position(p.X, p.Y),
                        Pos2 = new Position(0, 0),
                        Color = new ARGB(0xFFFFFFFF),
                    });
                }
                if (held > CrawlStartMs && duat.CrawlDone.Remove(p.Id) || held >= CrawlHoldMs)
                {
                    run.Held.Remove(p.Id);
                    var (x, y, z) = Rally(run, duat, k);
                    p.TeleportPosition(time, x + (float)(Random.NextDouble() - 0.5) * 2, y + (float)(Random.NextDouble() - 0.5) * 2, true, z);
                    p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Invincible, 3000));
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

        // Where someone coming out of the crawl joins the others: at a keeper's fight, on its
        // platform by the bridge's head; in a survival or an open stretch, on that trial platform;
        // otherwise on the dais.
        private static (float X, float Y, float Z) Rally(Run run, DuatRun duat, Enemy k)
        {
            var dais = (DuatLayout.CentreX, DuatLayout.CentreY + 3, DuatLayout.Height(2));
            if (run.Phase is Phase.KeeperGo or Phase.KeeperFight && duat.Platform != null)
            {
                var keeper = DuatLayout.Platform(duat.Platform);
                var from = DuatLayout.Platform(DuatLayout.Keepers.First(kp => kp.Platform == duat.Platform).From);
                var (dx, dy) = (from.X - keeper.X, from.Y - keeper.Y);
                var d = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy));
                return (keeper.X + dx / d * (keeper.R - 4), keeper.Y + dy / d * (keeper.R - 4), DuatLayout.Height(keeper.Floor));
            }
            var st = k?.CurrentState?.Name ?? "";
            if (run.Phase == Phase.Cycle && duat.Platform != null &&
                (st.EndsWith(" Survive") || st.EndsWith(" Judge") || st.StartsWith("Open") || st.EndsWith(" Send") && run.Sent))
            {
                var (lx, ly) = DuatLayout.Landing(duat.Platform);
                return (lx, ly, DuatLayout.Height(1));
            }
            return dais;
        }

        // the seals: a shimmer at both ends of every way that isn't open, and whoever steps onto a
        // sealed stair or bridge put back on the platform they came from
        private static void Guard(World world, TickTime time, Run run, DuatRun duat)
        {
            run.SealMs -= time.ElapsedMsDelta;
            if (run.SealMs > 0)
                return;
            run.SealMs = 200;

            var key = string.Join(",", duat.Open.OrderBy(s => s));
            if (key != run.SealedFor)
            {
                run.SealedFor = key;
                foreach (var s in run.Seals)
                    if (s.World == world)
                        world.LeaveWorld(s);
                run.Seals.Clear();
                foreach (var (name, squares) in DuatLayout.RouteSquares)
                {
                    if (duat.Open.Contains(name))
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
                var floor = DuatLayout.FloorOf(p.Z);
                var route = DuatLayout.RouteAt((int)p.X, (int)p.Y, floor);
                if (route == null)
                    run.Safe[p.Id] = (p.X, p.Y, p.Z);
                else if (!duat.Open.Contains(route) && run.Safe.TryGetValue(p.Id, out var back))
                {
                    p.TeleportPosition(time, back.X, back.Y, true, back.Z);
                    p.SendInfo("The way is sealed. He hasn't opened it.");
                }
            }
        }

        // a way's two ends: its squares furthest along its length each way
        private static IEnumerable<(int X, int Y, int F)> Ends(HashSet<(int X, int Y, int Floor)> squares)
        {
            var (minX, maxX) = (squares.Min(s => s.X), squares.Max(s => s.X));
            var (minY, maxY) = (squares.Min(s => s.Y), squares.Max(s => s.Y));
            var alongX = maxX - minX >= maxY - minY;
            foreach (var s in squares)
                if (alongX ? s.X == minX || s.X == maxX : s.Y == minY || s.Y == maxY)
                    yield return (s.X, s.Y, s.Floor);
        }
    }

    // Moves the host, as the state begins, to a place on the run's current platform (or the dais),
    // on that platform's floor: `where` is "Dais" (the middle of the dais), "Hover" (over the void
    // just past the platform's far rim, out of reach) or "Land" (on the platform, its far side).
    internal class DuatGoTo : Behavior
    {
        private readonly string _where;

        public DuatGoTo(string where) => _where = where;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var world = host.World;
            if (world == null)
                return;
            if (_where == "Dais")
            {
                DuatUtil.Place(host, DuatLayout.CentreX, DuatLayout.CentreY, DuatLayout.Height(2));
                DuatUtil.Flash(host, 0xFFFFFFFF);
                return;
            }
            var duat = DuatRun.Of(world);
            if (duat.Platform == null)
                return;
            var p = DuatLayout.Platform(duat.Platform);
            var (ox, oy) = DuatLayout.Outward(duat.Platform);
            var d = _where == "Hover" ? p.R + 2 : p.R - 4;
            DuatUtil.Place(host, p.X + ox * d, p.Y + oy * d, DuatLayout.Height(p.Floor));
            DuatUtil.Flash(host, 0xFFFFFFFF);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // Switches to `target` once the host has lost `fraction` of its health since the state began
    // (a trial, or an open stretch: 10% each).
    internal class HpDropSwitch : Behavior
    {
        private readonly double _fraction;
        private readonly string _target;

        public HpDropSwitch(double fraction, string target)
        {
            _fraction = fraction;
            _target = target;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = (host as Enemy)?.Health ?? 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host is not Enemy e || state is not int start)
                return;
            if (start - e.Health >= e.MaxHealth * _fraction)
                DuatUtil.Switch(host, _target);
        }
    }

    // The toll of a survival, for everyone on the run's platform: the first silences and puts pets
    // in stasis, the second sickens as well, the third darkens as well, the fourth adds Unstable.
    internal class SurvivalToll : Behavior
    {
        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            state = 500;
            var world = host.World;
            var duat = DuatRun.Of(world);
            var n = duat.Survivals;
            foreach (var p in DuatUtil.Living(world))
            {
                if (duat.Platform == null || !DuatLayout.OnPlatform(p, duat.Platform, 3))
                    continue;
                p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Silenced, 1000));
                if (n >= 1)
                    p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Sick, 1000));
                if (n >= 2)
                    p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Darkness, 1000));
                if (n >= 3)
                    p.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Unstable, 1000));
            }
            foreach (var pet in world.Pets.Values)
                pet.ApplyConditionEffect(new ConditionEffect(ConditionEffectIndex.Stasis, 1000));
        }
    }

    // As a survival ends: how it went. Met, he's open with his armour broken and cursed ("Open
    // Won"); failed, everyone in the Duat is Unmade once more ("Open Lost").
    internal class Judge : Behavior
    {
        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var world = host.World;
            var duat = DuatRun.Of(world);
            duat.Survivals++;
            if (duat.Objective)
            {
                DuatUtil.Say(world, host, "Kheperu, the Many-Formed", "...So. It holds me. For now.");
                state = "Open Won";
                return;
            }
            foreach (var p in DuatUtil.Living(world))
            {
                p.AddUnmade();
                p.SendInfo($"Unmade: every stat {p.Unmade * 10}% lower while you are in the Duat.");
            }
            DuatUtil.Say(world, host, "Kheperu, the Many-Formed", "You failed it. I take a little of what you are.");
            state = "Open Lost";
        }

        // (on the next tick: a state can't be left while it's being entered)
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is string next)
                DuatUtil.Switch(host, next);
        }
    }

    // ---- Kheperu's patterns --------------------------------------------------------------------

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
            if (s.Cool > 0)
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
                    world.StartNewTimer(830, (w, t) =>
                    {
                        if (host.World != w)
                            return;
                        Strike.FireFrom(host, ex, ey, 3, a);
                        w.StartNewTimer(600, (w2, t2) =>
                        {
                            if (host.World == w2)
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
                            if (host.World == w)
                                Strike.FireFrom(host, ex, ey, 5, a + Math.PI);
                        });
                    }
                }
            }
        }
    }

    // Djet, the Stillness: every `coolDown` ms `count` shots go out a little way and hang there
    // (projectile `still`, refreshed while they hang); every `pulseMs` the lime pulse sets them all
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
                // the still shots last a little over a second: put them there again
                s.Refresh = 1100;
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

    // ---- the four survivals' objectives --------------------------------------------------------
    // Each runs while its survival state lasts, on the run's current platform, and says how it went
    // (DuatRun.Objective) as the state ends.

    internal abstract class Objective : Behavior
    {
        // ground marks that neither fill nor flash (clients from this release; older ones draw
        // plain circles): a tint of colour, and a ring
        protected const int Tint = -2, Ring = -3;

        protected static (string Name, float X, float Y, float R, int Floor) P(Entity host) =>
            DuatLayout.Platform(DuatRun.Of(host.World).Platform);

        protected static List<Player> On(Entity host) =>
            DuatUtil.Living(host.World).Where(p => DuatLayout.OnPlatform(p, DuatRun.Of(host.World).Platform, 3)).ToList();

        protected static void Mark(Entity host, float x, float y, double r, int ms, uint color, int style = 0) =>
            Strike.Mark(host, new Position(x, y), r, ms, color, style);

        protected static Entity Make(Entity host, string id, float x, float y) =>
            host.World.CreateNewEntity(id, x, y, DuatLayout.Height(P(host).Floor));

        protected static void Remove(Entity e)
        {
            if (e?.World != null)
                e.World.LeaveWorld(e);
        }
    }

    // Oryx's Wardblade: it falls into the platform somewhere; stand in its ring (two tiles) to
    // charge it, `needMs` from anyone in all. Charged, it flies into him.
    internal class WardbladeObjective : Objective
    {
        private readonly int _needMs;

        public WardbladeObjective(int needMs = 8000) => _needMs = needMs;

        private class S { public Entity Blade; public int Charge; public int MarkMs; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var p = P(host);
            var a = Random.NextDouble() * Math.PI * 2;
            var d = Random.NextDouble() * (p.R - 5);
            var s = new S { Blade = Make(host, "Oryx's Wardblade", p.X + (float)(Math.Cos(a) * d), p.Y + (float)(Math.Sin(a) * d)) };
            DuatRun.Of(host.World).Objective = false;
            DuatUtil.Say(host.World, host, "Kheperu, the Many-Formed", "Oryx's own blade. He sealed the wall with it. See if it remembers you.");
            state = s;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || s.Blade?.World == null)
                return;
            var b = s.Blade;
            if (s.Charge < _needMs && On(host).Any(pl => pl.DistTo(b.X, b.Y) <= 2))
            {
                s.Charge += time.ElapsedMsDelta;
                b.AltTextureIndex = s.Charge >= _needMs ? 2 : s.Charge >= _needMs / 2 ? 1 : 0;
                if (s.Charge >= _needMs)
                {
                    DuatRun.Of(host.World).Objective = true;
                    DuatUtil.Flash(b, DuatUtil.Gold);
                }
            }
            s.MarkMs -= time.ElapsedMsDelta;
            if (s.MarkMs <= 0)
            {
                s.MarkMs = 600;
                // the ring, and how far it has filled
                Mark(host, b.X, b.Y, 2, 650, s.Charge >= _needMs ? DuatUtil.Gold : 0xFFF2E6B0, Ring);
                if (s.Charge > 0)
                    Mark(host, b.X, b.Y, 2.0 * Math.Min(1, s.Charge / (double)_needMs), 650, DuatUtil.Gold, Tint);
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s)
                Remove(s.Blade);
        }
    }

    // The Scales: the platform's floor in two halves, cyan and lime, the line between them turning;
    // each player has a flame of one colour, changing every `swapMs`. Standing on the other colour
    // burns. Each change with everyone on their own colour levels the scales a step; `needed` steps
    // and they come down on him.
    internal class ScalesObjective : Objective
    {
        private readonly int _swapMs, _needed;

        public ScalesObjective(int swapMs = 4000, int needed = 4)
        {
            _swapMs = swapMs;
            _needed = needed;
        }

        private class S { public Entity Scales; public double A; public int Swap; public int Turn; public int Level; public int Tick; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var p = P(host);
            state = new S { Scales = Make(host, "The Scales", p.X, p.Y - 1), Swap = _swapMs, A = Random.NextDouble() * Math.PI };
            DuatRun.Of(host.World).Objective = false;
            DuatUtil.Say(host.World, host, "Kheperu, the Many-Formed", "Be weighed. Stand where your flame says, when it says.");
        }

        // a player's colour this turn: 0 cyan, 1 lime
        private static int Colour(Player pl, int turn) => (pl.Id + turn) % 2;

        private static int Side(Player pl, float cx, float cy, double a) =>
            Math.Cos(a) * (pl.X - cx) + Math.Sin(a) * (pl.Y - cy) < 0 ? 0 : 1;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s)
                return;
            var p = P(host);
            var dt = time.ElapsedMsDelta;
            s.A += 0.22 * dt / 1000.0;
            s.Swap -= dt;
            s.Tick -= dt;
            var players = On(host);
            if (s.Swap <= 0)
            {
                s.Swap = _swapMs;
                if (players.Count > 0 && players.All(pl => Side(pl, p.X, p.Y, s.A) == Colour(pl, s.Turn)))
                {
                    s.Level++;
                    if (s.Level >= _needed)
                        DuatRun.Of(host.World).Objective = true;
                }
                s.Turn++;
                foreach (var pl in players)
                    DuatUtil.Flash(pl, Colour(pl, s.Turn) == 0 ? DuatUtil.Cyan : DuatUtil.Lime);
            }
            if (s.Tick > 0)
                return;
            s.Tick = 500;
            // the halves washed in their colours, the line between them, each player's flame
            for (var i = 0; i < 2; i++)
            {
                var r = Random.NextDouble() * (p.R - 1);
                var side = Random.Next(2);
                var a = s.A + (side == 0 ? Math.PI / 2 : -Math.PI / 2) + (Random.NextDouble() - 0.5) * 2.6;
                var ang = side == 0 ? s.A + Math.PI : s.A;
                var (x, y) = ((float)(p.X + Math.Cos(ang) * r * 0.5 + Math.Cos(a) * r * 0.5), (float)(p.Y + Math.Sin(ang) * r * 0.5 + Math.Sin(a) * r * 0.5));
                Mark(host, x, y, 3.2, 1600, side == 0 ? DuatUtil.Cyan : DuatUtil.Lime, Tint);
            }
            for (var t = -3; t <= 3; t++)
            {
                var (x, y) = ((float)(p.X - Math.Sin(s.A) * t * 4), (float)(p.Y + Math.Cos(s.A) * t * 4));
                Mark(host, x, y, 0.45, 600, 0xFFFFFFFF, Tint);
            }
            foreach (var pl in players)
            {
                var c = Colour(pl, s.Turn);
                Mark(host, pl.X, pl.Y, 0.9, 600, c == 0 ? DuatUtil.Cyan : DuatUtil.Lime, Ring);
                if (Side(pl, p.X, p.Y, s.A) != c && !pl.HasConditionEffect(ConditionEffectIndex.Invincible))
                    pl.Damage((int)(90 * ((host as Enemy)?.DamageScale ?? 1)), host);
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s)
                Remove(s.Scales);
        }
    }

    // Oryx's Wardstones: four round the platform; every `everyMs` he turns a beam on one, its line
    // filling over two seconds; someone standing on it shields it, else it breaks. `needed` still
    // standing at the end, and they chain him.
    internal class WardstoneObjective : Objective
    {
        private readonly int _everyMs, _needed;

        public WardstoneObjective(int everyMs = 3200, int needed = 3)
        {
            _everyMs = everyMs;
            _needed = needed;
        }

        private class S { public readonly List<Entity> Stones = new(); public int Cool = 1500; public Entity Target; public int Fill; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var p = P(host);
            var s = new S();
            for (var i = 0; i < 4; i++)
            {
                var a = Math.PI / 4 + i * Math.PI / 2;
                var st = Make(host, "Oryx's Wardstone", p.X + (float)(Math.Cos(a) * (p.R - 4)), p.Y + (float)(Math.Sin(a) * (p.R - 4)));
                if (st != null)
                    s.Stones.Add(st);
            }
            state = s;
            DuatRun.Of(host.World).Objective = true;
            DuatUtil.Say(host.World, host, "Kheperu, the Many-Formed", "His wardstones, still. Let us see how many survive me.");
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s)
                return;
            var dt = time.ElapsedMsDelta;
            if (s.Target == null)
            {
                s.Cool -= dt;
                if (s.Cool > 0 || s.Stones.Count == 0)
                    return;
                s.Cool = _everyMs - 2000;
                s.Target = s.Stones[Random.Next(s.Stones.Count)];
                s.Fill = 0;
                // the beam's line, filling from him to the stone, and the stone's ring
                for (var t = 1; t <= 8; t++)
                {
                    var k = t / 8f;
                    Mark(host, host.X + (s.Target.X - host.X) * k, host.Y + (s.Target.Y - host.Y) * k, 0.6, 2000, DuatUtil.Gold);
                }
                Mark(host, s.Target.X, s.Target.Y, 1.4, 2000, DuatUtil.Gold);
                return;
            }
            s.Fill += dt;
            if (s.Fill < 2000)
                return;
            var stone = s.Target;
            s.Target = null;
            if (On(host).Any(pl => pl.DistTo(stone.X, stone.Y) <= 1.5))
            {
                stone.AltTextureIndex = 1;
                DuatUtil.Flash(stone, DuatUtil.Gold);
                host.World.StartNewTimer(800, (w, t) => stone.AltTextureIndex = 0);
            }
            else
            {
                var at = new Position(stone.X, stone.Y);
                Strike.Land(host.World, host, at, 1.8, 300, DuatUtil.Gold);
                s.Stones.Remove(stone);
                Remove(stone);
            }
            DuatRun.Of(host.World).Objective = s.Stones.Count >= _needed;
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s)
                foreach (var st in s.Stones)
                    Remove(st);
        }
    }

    // Oryx's Echo: the Ascended Oryx, see-through and gold, chains him and walks slowly round the
    // platform; anyone inside his aura (three tiles) lends him strength, filling his hold over
    // `needMs`. Filled, the echo holds Kheperu.
    internal class EchoObjective : Objective
    {
        private readonly int _needMs;

        public EchoObjective(int needMs = 12000) => _needMs = needMs;

        private class S { public Entity Echo; public double A; public int Hold; public int MarkMs; public bool Said; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var p = P(host);
            var a = Random.NextDouble() * Math.PI * 2;
            var e = Make(host, "Echo of Oryx", p.X + (float)(Math.Cos(a) * p.R * 0.5), p.Y + (float)(Math.Sin(a) * p.R * 0.5));
            state = new S { Echo = e, A = a };
            DuatRun.Of(host.World).Objective = false;
            if (e != null)
                DuatUtil.Say(host.World, e, "Oryx the Ascended God", "I held you for an age, Many-Formed. I can hold you a moment more.");
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not S s || s.Echo?.World == null)
                return;
            var p = P(host);
            var dt = time.ElapsedMsDelta;
            s.A += 0.12 * dt / 1000.0;
            s.Echo.Move(p.X + (float)(Math.Cos(s.A) * p.R * 0.5), p.Y + (float)(Math.Sin(s.A) * p.R * 0.5));
            if (s.Hold < _needMs && On(host).Any(pl => pl.DistTo(s.Echo.X, s.Echo.Y) <= 3))
            {
                s.Hold += dt;
                if (s.Hold >= _needMs)
                {
                    DuatRun.Of(host.World).Objective = true;
                    if (!s.Said)
                    {
                        s.Said = true;
                        DuatUtil.Say(host.World, s.Echo, "Oryx the Ascended God", "Now, heroes. Strike.");
                    }
                }
            }
            s.MarkMs -= dt;
            if (s.MarkMs <= 0)
            {
                s.MarkMs = 600;
                Mark(host, s.Echo.X, s.Echo.Y, 3, 650, DuatUtil.Gold, Ring);
                if (s.Hold > 0)
                    Mark(host, s.Echo.X, s.Echo.Y, 3.0 * Math.Min(1, s.Hold / (double)_needMs), 650, DuatUtil.Gold, Tint);
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is S s)
                Remove(s.Echo);
        }
    }
}
