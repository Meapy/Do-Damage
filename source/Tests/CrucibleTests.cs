using WorldServer.logic.behaviors;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;
using Shared.crucible;
using Shared.database.leaderboard;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.objects;
using WorldServer.logic;
using WorldServer.logic.loot;
using Xunit;
using Xunit.Abstractions;

namespace Tests
{
    // The Crucible (Shared.crucible.CrucibleRules, BehaviorDb.Crucible.cs, tools/build_crucible.py).
    [Collection("BehaviorDb")]
    public class CrucibleTests
    {
        private readonly ITestOutputHelper Output;

        public CrucibleTests(ITestOutputHelper output) => Output = output;

        private static readonly Lazy<(XmlData Data, BehaviorDb Db)> Game = new Lazy<(XmlData, BehaviorDb)>(() =>
        {
            var res = new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false);
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            return (res.GameData, db);
        });

        [Theory]
        [InlineData(0, false, false, false)]
        [InlineData(49, false, false, false)]
        [InlineData(50, false, false, true)]
        [InlineData(87, false, false, true)]
        [InlineData(3, true, false, true)]
        [InlineData(0, false, true, true)]
        public void RoundFiftyGildedOrAdminOpensIt(int best, bool gilded, bool admin, bool open) =>
            Assert.Equal(open, CrucibleRules.Unlocked(best, gilded, admin));

        [Fact]
        public void TheLockedHintSaysHowToGetIn()
        {
            var hint = CrucibleRules.LockedHint(31);
            Assert.Contains("50", hint);
            Assert.Contains("31", hint);
            Assert.Contains("Gilded", hint);
        }

        [Fact]
        public void TheFloorsAreInOrderEachWithItsOwnHeartAndChampion()
        {
            var n = CrucibleRules.Floors.Count;
            Assert.True(n > CrucibleRules.ExitFloor);
            Assert.Equal(Enumerable.Range(1, n), CrucibleRules.Floors.Select(f => f.Number));
            Assert.Equal(n, CrucibleRules.Floors.Select(f => f.Heart).Distinct().Count());
            Assert.Equal(n, CrucibleRules.Champions.Distinct().Count());
        }

        // the numbers the clients are sent: 10 and 11 are the encounters outside the Crucible
        /// each champion's own music, with its file
        [Fact]
        public void EveryFloorHasItsMusic()
        {
            var tracks = CrucibleRules.Floors.Select(f => CrucibleRules.Music(f.Number)).ToList();
            Assert.All(tracks, t => Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "resources", "web", "music", t + ".mp3")), t));
            Assert.DoesNotContain(CrucibleRules.TowerMusic, tracks);
            Assert.Equal(tracks.Count, tracks.Distinct().Count());
        }

        [Fact]
        public void NoFloorIsSentAsAnEncounter()
        {
            var sent = Enumerable.Range(0, 11).Select(CrucibleRules.WireFloor).ToList();
            Assert.Equal(11, sent.Distinct().Count());
            Assert.DoesNotContain((byte)CrucibleCues.IceTombFloor, sent);
            Assert.DoesNotContain((byte)CrucibleCues.DuatFloor, sent);
            Assert.Equal(6, CrucibleRules.WireFloor(6));
        }

        // a climb's entries on the board: those there for its last floor who never fell share one;
        // from the fifth floor up, whoever left by the portal or fell higher keeps the floor they
        // cleared, beside everyone who cleared it with them
        [Fact]
        public void ClearedFloorsAreKeptFromTheFifth()
        {
            static string Show(IEnumerable<CrucibleStanding> s) => string.Join("; ", s.Select(e => $"{e.Floor} {e.Seconds} {string.Join(",", e.Players)}"));
            var none = new HashSet<string>();
            Assert.Equal("3 300 A,B", Show(CrucibleRules.Standings(new Dictionary<string, (int, int)> { ["B"] = (3, 300), ["A"] = (3, 300) }, 3, none)));
            // fell on the way below the fifth: nothing, whoever goes on
            Assert.Equal("4 400 A", Show(CrucibleRules.Standings(new Dictionary<string, (int, int)> { ["A"] = (4, 400), ["B"] = (2, 200) }, 4, new HashSet<string> { "B" })));
            Assert.Equal("", Show(CrucibleRules.Standings(new Dictionary<string, (int, int)> { ["A"] = (4, 400) }, 4, new HashSet<string> { "A" })));
            // left at the fifth, fell on the seventh, and climbed on
            Assert.Equal("7 900 A; 6 700 A,C; 5 500 A,B,C", Show(CrucibleRules.Standings(
                new Dictionary<string, (int, int)> { ["A"] = (7, 900), ["B"] = (5, 500), ["C"] = (6, 700) }, 7, new HashSet<string> { "C" })));
        }

        // a place on the board needs a player no better one has: repeats go, and everyone's best stays
        [Fact]
        public void EveryPlaceOnTheBoardBringsSomebodyNew()
        {
            static string Show(params string[] climbs) => string.Join(" ", CrucibleRules.Places(climbs, c => c.Split(','), StringComparer.OrdinalIgnoreCase));
            Assert.Equal("Ann Bo Cy", Show("Ann", "Ann", "Bo", "ann", "Bo", "Cy"));
            // a pair of the best three has no place of its own; one with somebody new does
            Assert.Equal("Ann,Bo,Cy Ann,Di", Show("Ann,Bo,Cy", "Bo,Ann", "Cy,Bo,Ann", "Ann,Di", "Di"));
            // a climb that split up: the conquerors, then the floors others left at
            Assert.Equal("Ann,Bo Ann,Bo,Cy", Show("Ann,Bo", "Ann,Bo,Cy", "Ann,Bo"));
        }

        [Fact]
        public void AClimbIsToldWithTheTowersHeight()
        {
            Assert.Equal("floor 5 of 10", CrucibleRules.Reached(5));
            Assert.Equal("conquered", CrucibleRules.Reached(10));
        }

        // the Blackout: every kind of sweep leaves at least two fifths of the floor safe, and no
        // square further than a few steps from it
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void EveryFlashLeavesSomewhereToStand(int kind)
        {
            const int reach = 17;
            for (var turn = 0.0; turn < 6.2; turn += 0.37)
                for (var shift = 0; shift < 2; shift++)
                {
                    var squares = (from x in Enumerable.Range(-reach, 2 * reach + 1) from y in Enumerable.Range(-reach, 2 * reach + 1)
                                   where x * x + y * y <= reach * reach select (x, y)).ToList();
                    var safe = squares.Where(q => !WorldServer.logic.behaviors.FlashSweeps.Struck(kind, q.x, q.y, turn, shift)).ToList();
                    Assert.InRange(safe.Count / (double)squares.Count, 0.35, 0.65);
                    foreach (var (x, y) in squares)
                        Assert.True(safe.Min(s => (s.x - x) * (s.x - x) + (s.y - y) * (s.y - y)) <= 49, $"kind {kind}, turn {turn}: ({x}, {y})");
                }
        }

        private static WorldServer.logic.behaviors.InkCanvas NewCanvas(int reach = 17) => new(
            from x in Enumerable.Range(-reach, 2 * reach + 1) from y in Enumerable.Range(-reach, 2 * reach + 1)
            where x * x + y * y <= 16.8 * 16.8 select (x, y));

        // Nocthul's canvas: one climber at a run lights two thirds of it within a climb's patience,
        // and four don't do it four times as fast
        [Theory]
        [InlineData(1, 10, 35)]
        [InlineData(4, 4, 20)]
        public void TheCanvasCanBeLit(int climbers, int fastest, int slowest)
        {
            var canvas = NewCanvas();
            var (now, reach) = (0, WorldServer.logic.behaviors.InkCanvas.Reach(climbers));
            while (canvas.Lit < 0.66 && now < 120000)
            {
                now += 100;
                for (var k = 0; k < climbers; k++)
                {
                    // out along a spiral at 8 tiles a second, a turn every twice their reach
                    var pitch = 2 * reach * climbers / (2 * Math.PI);
                    var a = Math.Sqrt(2 * 8 * now / 1000.0 / pitch);
                    canvas.Walk(Math.Cos(a + k * 2 * Math.PI / climbers) * pitch * a, Math.Sin(a + k * 2 * Math.PI / climbers) * pitch * a, reach, now, 100);
                }
            }
            Assert.InRange(now / 1000, fastest, slowest);
        }

        // Negative: whatever is lit when it turns burns, so there is always ink a few steps from
        // everyone, even with the whole canvas lit; then the two change places
        [Fact]
        public void TheNegativeAlwaysLeavesARefuge()
        {
            for (var seed = 0; seed < 60; seed++)
            {
                var (canvas, rng) = (NewCanvas(), new Random(seed));
                canvas.Fill(WorldServer.logic.behaviors.InkCanvas.Paint.Light, 0);
                var (a, d) = (rng.NextDouble() * 6.28, rng.NextDouble() * 16);
                var at = (X: Math.Cos(a) * d, Y: Math.Sin(a) * d);
                var burning = canvas.Omen(new[] { at }, rng.NextDouble, 0).ToHashSet();
                Assert.Contains(canvas.Squares.Keys, q => !burning.Contains(q) && Math.Sqrt((q.X - at.X) * (q.X - at.X) + (q.Y - at.Y) * (q.Y - at.Y)) <= 5);
                var lit = canvas.Lit;
                canvas.Swap(100);
                Assert.Equal(1 - lit, canvas.Lit, 6);
                Assert.All(burning, q => Assert.True(canvas.Is(q, WorldServer.logic.behaviors.InkCanvas.Paint.Ink)));
            }
        }

        // and a turn never unveils him by itself, however dark the canvas was left
        [Theory]
        [InlineData(0.0)]
        [InlineData(0.3)]
        [InlineData(1.0)]
        public void ATurnNeverUnveilsByItself(double lit)
        {
            var canvas = NewCanvas();
            canvas.SetAll(canvas.Squares.Keys.OrderBy(q => q.X).Take((int)(canvas.Count * lit)).ToList(), WorldServer.logic.behaviors.InkCanvas.Paint.Light, 0);
            canvas.Swap(100);
            canvas.WellUp(3, 2, WorldServer.logic.behaviors.TurnOver.LeavesLit, 100);
            Assert.InRange(canvas.Lit, 0, WorldServer.logic.behaviors.TurnOver.LeavesLit);
            Assert.True(WorldServer.logic.behaviors.TurnOver.LeavesLit < WorldServer.logic.behaviors.InkFloor.NeededInBlot);
        }

        // Blot: the pools show before they devour, stop at their share, never open under anyone, and
        // are cut back by standing beside them
        [Fact]
        public void ThePoolsKeepTheirShare()
        {
            var (canvas, rng) = (NewCanvas(), new Random(4));
            var climber = new List<(double X, double Y)> { (0, 0) };
            var seeds = new[] { (10, 0), (-5, 9), (-5, -9) };
            for (var now = 0; now < 60000; now += 350)
            {
                var before = canvas.Squares.Where(e => e.Value < WorldServer.logic.behaviors.InkCanvas.Paint.Omen).Select(e => e.Key).ToList();
                canvas.Spread(9, 0.40, climber, seeds, rng, now, 1200);
                Assert.DoesNotContain(before, q => canvas.Is(q, WorldServer.logic.behaviors.InkCanvas.Paint.Devouring));
                Assert.True(canvas.Near(0, 0, 2.5).All(q => canvas.Squares[q] < WorldServer.logic.behaviors.InkCanvas.Paint.Omen));
            }
            Assert.InRange(canvas.Share(WorldServer.logic.behaviors.InkCanvas.Paint.Devouring), 0.30, 0.43);
            var pool = canvas.Squares.First(e => e.Value == WorldServer.logic.behaviors.InkCanvas.Paint.Devouring).Key;
            canvas.Walk(pool.X, pool.Y, 0.5, 60000, 100);
            Assert.True(canvas.Is(pool, WorldServer.logic.behaviors.InkCanvas.Paint.Devouring));
            for (var i = 0; i < 4; i++)
                canvas.Walk(pool.X, pool.Y, 0.5, 60100 + i * 100, 100);
            Assert.True(canvas.Is(pool, WorldServer.logic.behaviors.InkCanvas.Paint.Light));
        }

        // Lights Out: a trail walked right round him burns him, one with a gap in it doesn't, and one
        // climber can close it before it fades
        [Theory]
        [InlineData(360, true)]
        [InlineData(290, false)]
        public void ARingOfLightClosesRoundHim(int degrees, bool closed)
        {
            var canvas = NewCanvas();
            var now = 0;
            const double ring = 5, speed = 7;
            for (var a = 0.0; a <= degrees * Math.PI / 180; a += speed / ring * 0.1)
            {
                canvas.Walk(Math.Cos(a) * ring, Math.Sin(a) * ring, WorldServer.logic.behaviors.InkCanvas.Reach(1), now += 100, 100);
                canvas.Fade(now, 5500);
            }
            var inside = canvas.Ringed(0, 0);
            Assert.Equal(closed, inside != null);
            if (closed)
                Assert.InRange(inside.Count, 5, 60);
            canvas.Fade(now + 6000, 5500);
            Assert.Equal(0, canvas.Lit);
        }

        // Every form of Nocthul's floor holds the whole canvas, but for his palette's thumb hole
        [Theory]
        [InlineData("palette")]
        [InlineData("blot")]
        [InlineData("iris")]
        public void EveryGalleryFormHoldsTheCanvas(string form)
        {
            var layout = WorldServer.logic.behaviors.ArenaForms.Layout(form, 0, 32, out _);
            Assert.InRange(NewCanvas().Squares.Keys.Count(q => !layout.ContainsKey(q)), 0, 12);
        }

        // Tavrex's rods stand on every form of his floor they're used on, wherever they've turned to
        [Theory]
        [InlineData("dynamo")]
        [InlineData("thunderhead")]
        public void TheRodsAlwaysHaveFloorBeside(string form)
        {
            foreach (var ms in new[] { 0, 7300, 23900, 41700 })
            {
                var layout = WorldServer.logic.behaviors.ArenaForms.Layout(form, ms, 32, out _);
                for (var deg = 0; deg < 360; deg += 5)
                {
                    var (x, y) = (Math.Cos(deg * Math.PI / 180) * 8.5 * WorldServer.logic.behaviors.ArenaForms.Grow, Math.Sin(deg * Math.PI / 180) * 8.5 * WorldServer.logic.behaviors.ArenaForms.Grow);
                    Assert.True(layout.ContainsKey(((int)Math.Floor(x), (int)Math.Floor(y))), $"{form} at {ms} ms, {deg} degrees");
                }
            }
        }

        // Ouroveth's bites: whatever he's eaten, never more than three slices nor two together, and
        // what's left is most of the floor, in one piece
        [Fact]
        public void TheWyrmcoilIsNeverBittenInTwo()
        {
            const int r = 18;
            var floor = (from x in Enumerable.Range(-r, 2 * r + 1) from y in Enumerable.Range(-r, 2 * r + 1) where x * x + y * y <= r * r select (x, y)).ToHashSet();
            for (var seed = 0; seed < 40; seed++)
            {
                var rng = new Random(seed);
                var eaten = new HashSet<int>();
                foreach (var slice in Enumerable.Range(0, WyrmRules.Slices).OrderBy(_ => rng.Next()))
                    if (WyrmRules.MayEat(slice, eaten))
                        eaten.Add(slice);
                Assert.InRange(eaten.Count, 2, WyrmRules.MostEaten);
                foreach (var e in eaten)
                    Assert.DoesNotContain((e + 1) % WyrmRules.Slices, eaten);
                var left = floor.Where(q => !eaten.Any(e => WyrmRules.InSlice(e, q.x, q.y))).ToHashSet();
                Assert.True(left.Count >= floor.Count * 0.7, $"{left.Count} of {floor.Count}");
                Assert.Equal(left.Count, Reached(left, (0, 0)));
            }
        }

        private static int Reached(HashSet<(int x, int y)> floor, (int x, int y) from)
        {
            var (seen, next) = (new HashSet<(int, int)> { from }, new Queue<(int x, int y)>());
            next.Enqueue(from);
            while (next.Count > 0)
            {
                var (x, y) = next.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (floor.Contains(q) && seen.Add(q))
                        next.Enqueue(q);
            }
            return seen.Count;
        }

        // his body lies along the way his head came, evenly, and on in a line past where it began
        [Fact]
        public void HisBodyFollowsHisHead()
        {
            var trail = Enumerable.Range(0, 200).Select(i => (Math.Cos(i * 0.02) * 12, Math.Sin(i * 0.02) * 12)).ToList();
            var body = WyrmRules.Along(trail, 1.6, 40);
            Assert.Equal(40, body.Count);
            for (var i = 0; i < 28; i++)
                Assert.InRange(Math.Sqrt(body[i].X * body[i].X + body[i].Y * body[i].Y), 11.9, 12.1);
            for (var i = 1; i < 40; i++)
                Assert.InRange(Math.Sqrt(Math.Pow(body[i].X - body[i - 1].X, 2) + Math.Pow(body[i].Y - body[i - 1].Y, 2)), 1.55, 1.61);
        }

        // a tide of acid always has a way through it, and is seen coming for over a second
        [Fact]
        public void EveryTideHasAWayThrough()
        {
            for (var front = -20.0; front < 20; front += 0.5)
                for (var across = -12; across <= 12; across++)
                {
                    var wet = WyrmRules.Tide(front - 1, across, front, 4);
                    Assert.Equal(Math.Abs(across - 4) <= WyrmRules.Gap ? 0 : 2, wet);
                }
            Assert.True(WyrmRules.Froth / WyrmRules.Speed >= 1.2);
        }

        // Mirabel's deals: the card with most on it wins, nobody on any leaves it to the house, a tie
        // is drawn among the tied; each spot is its own, with floor under it wherever she deals
        [Fact]
        public void TheCardWithMostOnItIsTaken()
        {
            var rng = new Random(9);
            Assert.Equal(-1, WagerRules.Chosen(new[] { 0, 0, 0 }, rng));
            Assert.Equal(1, WagerRules.Chosen(new[] { 1, 3, 2 }, rng));
            Assert.Equal(new[] { 0, 2 }, Enumerable.Range(0, 60).Select(_ => WagerRules.Chosen(new[] { 2, 1, 2 }, rng)).Distinct().OrderBy(k => k));
            for (var k = 0; k < 3; k++)
            {
                var (x, y) = WagerRules.Spot(k);
                Assert.Equal(k, WagerRules.On(x, y));
                var club = ArenaForms.Layout("club", 0, 32, out _);
                for (var a = 0.0; a < 6.28; a += 0.3)
                    Assert.True(club.ContainsKey(((int)Math.Round(x + Math.Cos(a) * WagerRules.SpotReach), (int)Math.Round(y + Math.Sin(a) * WagerRules.SpotReach))));
            }
            Assert.Equal(-1, WagerRules.On(0, 0));
        }

        // a deal is three different cards, none already in play; the Joker is two others' halves
        [Fact]
        public void EveryDealIsThreeNewCards()
        {
            var rng = new Random(3);
            for (var i = 0; i < 200; i++)
            {
                var hand = WagerRules.Draw(2, Array.Empty<Card>(), rng);
                var three = WagerRules.Draw(3, hand, rng);
                Assert.Equal(3, three.Distinct().Count());
                Assert.Empty(three.Intersect(hand));
                var (gain, price) = WagerRules.Faces(Card.Joker, rng);
                Assert.True(gain != price && gain != Card.Joker && price != Card.Joker);
            }
            Assert.Equal((Card.HighTide, Card.HighTide), WagerRules.Faces(Card.HighTide, rng));
            // the look of each is its picture on the Dealt Card
            var data = Game.Value.Item1;
            Assert.Equal(WagerRules.Deck, Enum.GetValues<Card>().Length - 1);
            Assert.True(data.IdToObjectType.ContainsKey(House.Dealt) && data.IdToObjectType.ContainsKey(House.Knave));
        }

        // every square of the wheel past its hub is in one pocket, as big as the others and all in
        // reach of the next in the time it shows; a Short Stack leaves the table in one piece
        [Fact]
        public void TheWheelAndTheTableAreFair()
        {
            var wheel = ArenaForms.Layout("roulette", 0, 32, out _).Keys.ToList();
            var sizes = Enumerable.Range(0, WagerRules.Pockets).Select(p => wheel.Count(q => WagerRules.In(p, q.Item1, q.Item2))).ToList();
            Assert.True(sizes.Min() >= 60 && sizes.Max() <= sizes.Min() * 1.35, string.Join(" ", sizes));
            for (var p = 0; p < WagerRules.Pockets; p++)
                Assert.Equal(p, WagerRules.Pocket(WagerRules.Middle(p)));
            foreach (var form in new[] { "club", "chip" })
            {
                var floor = ArenaForms.Layout(form, 0, 32, out _).Keys.Select(q => (x: q.Item1, y: q.Item2)).ToHashSet();
                var left = floor.Except(WagerRules.EdgeOf(floor, WagerRules.Rail)).Select(q => (x: q.Item1, y: q.Item2)).ToHashSet();
                Assert.True(left.Count > floor.Count / 2 && Reached(left, (0, 0)) == left.Count, form);
            }
        }

        // the Marked Deck deals all four suits before it shuffles, and never one twice running
        [Fact]
        public void TheMarkedDeckDealsEverySuit()
        {
            var rng = new Random(5);
            Suit? last = null;
            for (var i = 0; i < 100; i++)
            {
                var four = Player.MarkedShuffle(rng, last);
                Assert.Equal(4, four.Distinct().Count());
                Assert.NotEqual(last, four[0]);
                last = four[3];
            }
        }

        // Caedryn calls a craft of the party's more often than not, never the same twice running, and
        // everyone's ability is somebody's craft
        [Fact]
        public void HeKnowsTheirCraft()
        {
            var rng = new Random(9);
            Craft? last = null;
            var theirs = 0;
            for (var i = 0; i < 4000; i++)
            {
                var next = SummitRules.Next(new[] { Craft.Bow, Craft.Faith }, last, rng);
                Assert.NotEqual(last, next);
                theirs += next is Craft.Bow or Craft.Faith ? 1 : 0;
                last = next;
            }
            Assert.InRange(theirs, 2800, 3700);
            // alone, with one craft, the others still get their turn
            Assert.Contains(Craft.Arcane, Enumerable.Range(0, 200).Select(_ => SummitRules.Next(new[] { Craft.Blade }, Craft.Blade, rng)));
            var crafts = Game.Value.Item1.Classes.Values.Select(c => SummitRules.Of(c.SlotTypes[1])).ToList();
            Assert.All(Enum.GetValues<Craft>(), c => Assert.Contains(c, crafts));
            Assert.True(SummitRules.Beaten(0, 1) && !SummitRules.Beaten(1, 1) && !SummitRules.Beaten(1, 2) && SummitRules.Beaten(1, 3) && !SummitRules.Beaten(2, 4));
        }

        // the last stair: somewhere to stand on every step of it, a way across at least two squares
        // wide past each gap, its lights on it, and only one turn of it there at a time
        [Fact]
        public void TheLastStairCanBeClimbed()
        {
            Assert.InRange(SummitRules.Length, 130, 200);
            var squares = ArenaForms.Layout("ascent", 0, 32, out _).Keys.Select(q => (x: q.Item1, y: q.Item2))
                .Select(q => (q.x, q.y, on: SummitRules.On(q.x / ArenaForms.Grow, q.y / ArenaForms.Grow))).Where(q => q.on != null).ToList();
            for (var s = 0; s + 3 < SummitRules.Length; s++)
            {
                var row = squares.Where(q => q.on.Value.S >= s && q.on.Value.S < s + 3).Select(q => (q.x, q.y)).ToHashSet();
                Assert.True(row.Count >= 6, $"{row.Count} squares at {s}");
            }
            // any window of it is one piece
            for (var s = 0.0; s + 42 < SummitRules.Length; s += 5)
            {
                var part = squares.Where(q => q.on.Value.S >= s && q.on.Value.S < s + 42).Select(q => (q.x, q.y)).ToHashSet();
                Assert.InRange(part.Count - Reached(part, part.First()), 0, 4);
            }
            foreach (var (s, off) in SummitRules.Lights())
            {
                var (x, y, _) = SummitRules.At(s, off);
                Assert.Contains(squares, q => q.x == (int)Math.Floor(x + 0.5) && q.y == (int)Math.Floor(y + 0.5));
            }
            var (ex, ey, _) = SummitRules.At(SummitRules.Length);
            Assert.True(Math.Sqrt(ex * ex + ey * ey) < 12);
        }

        // a lane strikes along it and no further
        [Theory]
        [InlineData(5, 0.9, true)]
        [InlineData(5, 1.1, false)]
        [InlineData(-0.5, 0, true)]
        [InlineData(-1.5, 0, false)]
        [InlineData(10.9, 0, true)]
        [InlineData(11.1, 0, false)]
        public void ALaneStrikesAlongIt(double along, double off, bool struck)
        {
            foreach (var a in new[] { 0, 1.1, 2.9, -2 })
                Assert.Equal(struck, SummitRules.OnLane(3 + along * Math.Cos(a) - off * Math.Sin(a), 4 + along * Math.Sin(a) + off * Math.Cos(a), 3, 4, a, 10, 1));
        }

        // the change to his throat and back is behind his jaws, so it's there at once
        [Fact]
        public void HisThroatIsThereAtOnce()
        {
            Assert.True(FloorMorph.AtOnce("gullet"));
            Assert.False(FloorMorph.AtOnce("bitten"));
            Assert.False(FloorMorph.AtOnce(null));
        }

        // his heart's arteries stand in his throat, wherever they've grown back
        [Fact]
        public void TheArteriesStandInHisThroat()
        {
            var layout = ArenaForms.Layout("gullet", 0, 32, out _);
            for (var deg = 0; deg < 360; deg += 30)
            {
                var (x, y) = (Math.Cos(deg * Math.PI / 180) * 6.4 * ArenaForms.Grow, Math.Sin(deg * Math.PI / 180) * 6.4 * ArenaForms.Grow);
                Assert.True(layout.ContainsKey(((int)Math.Floor(x), (int)Math.Floor(y))), $"{deg} degrees");
            }
        }

        [Fact]
        public void EveryChampionIsABossWithABehaviour()
        {
            var (data, db) = Game.Value;
            foreach (var name in CrucibleRules.Champions)
            {
                Assert.True(data.IdToObjectType.TryGetValue(name, out var type), name + ": no object");
                Assert.True(db.Definitions.ContainsKey(type), name + ": no behaviour");
                var desc = data.ObjectDescs[type];
                Assert.True(desc.Enemy && desc.Quest, name + ": not a boss");
            }
        }

        [Fact]
        public void CrucibleProjectilesDoNotShadowExistingObjects()
        {
            var (data, _) = Game.Value;
            Assert.NotEqual(data.IdToObjectType["Bubble"], data.IdToObjectType["Crucible Bubble"]);
            Assert.NotEqual(data.IdToObjectType["Undertow"], data.IdToObjectType["Crucible Undertow"]);
        }

        // CrucibleWorld puts a floor's Heart back to Idle when its champion falls: each needs one
        [Fact]
        public void EveryHeartStartsIdle()
        {
            var (data, db) = Game.Value;
            foreach (var f in CrucibleRules.Floors)
            {
                Assert.True(data.IdToObjectType.TryGetValue(f.Heart, out var type), f.Heart + ": no object");
                Assert.True(db.Definitions.TryGetValue(type, out var def), f.Heart + ": no behaviour");
                Assert.Equal("Idle", def.Item1.States.First().Name);
            }
        }

        public static IEnumerable<object[]> ArenaFormMoments() =>
            WorldServer.logic.behaviors.ArenaForms.All.SelectMany(f =>
                (WorldServer.logic.behaviors.ArenaForms.Moves(f) ? new[] { 0, 7300, 23900, 41700, 66100 } : new[] { 0 })
                .Select(ms => new object[] { f, ms }));

        // Every floor reshapes itself through its champion's fight (ArenaForms): each form's ground
        // and pillars are in the game, it stays within the floor's reach, and everything that isn't
        // only to be looked at is one piece, so nobody is ever cut off (at the size they're grown to)
        [Theory]
        [MemberData(nameof(ArenaFormMoments))]
        public void EveryArenaFormIsWholeAndInTheGame(string form, int ms)
        {
            var (data, _) = Game.Value;
            const int reach = 36;
            var farthest = (int)Math.Ceiling(22 * WorldServer.logic.behaviors.ArenaForms.Grow);
            var layout = WorldServer.logic.behaviors.ArenaForms.Layout(form, ms, reach, out var dropped);
            Assert.True(dropped <= 16, $"{form} at {ms} ms: {dropped} squares can't be walked to");
            var floor = new HashSet<(int, int)>();
            var picture = new System.Text.StringBuilder();
            for (var dy = -reach; dy <= reach; dy++)
            {
                for (var dx = -reach; dx <= reach; dx++)
                {
                    if (!layout.TryGetValue((dx, dy), out var look))
                    {
                        picture.Append(' ');
                        continue;
                    }
                    Assert.True(data.IdToTileType.ContainsKey(look.Ground), $"{form}: no ground {look.Ground}");
                    Assert.True(look.Obj == null || data.IdToObjectType.ContainsKey(look.Obj), $"{form}: no object {look.Obj}");
                    Assert.True(Math.Max(Math.Abs(dx), Math.Abs(dy)) <= farthest, $"{form}: ({dx}, {dy}) is past the floor's reach");
                    picture.Append(look.Obj != null ? 'P' : look.Decor ? '+' : look.Ground[0]);
                    if (!look.Decor && look.Obj == null)
                        floor.Add((dx, dy));
                }
                picture.Append('\n');
            }
            Output.WriteLine(picture.ToString());
            Assert.NotEmpty(floor);
            var seen = new HashSet<(int, int)> { floor.First() };
            var todo = new Queue<(int, int)>(seen);
            while (todo.Count > 0)
            {
                var (x, y) = todo.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (floor.Contains(q) && seen.Add(q))
                        todo.Enqueue(q);
            }
            Assert.True(seen.Count == floor.Count, $"{form} at {ms} ms: {floor.Count - seen.Count} squares cut off");
        }

        // every state a champion orders its Heart into is one the Heart has
        [Fact]
        public void EveryOrderedHeartStateExists()
        {
            var (data, db) = Game.Value;
            static IEnumerable<WorldServer.logic.State> All(WorldServer.logic.State s) => new[] { s }.Concat(s.States.SelectMany(All));
            foreach (var f in CrucibleRules.Floors)
            {
                var heart = db.Definitions[data.IdToObjectType[f.Heart]].Item1;
                var names = All(heart).Select(s => s.Name).ToHashSet();
                foreach (var formed in WorldServer.logic.behaviors.ArenaForms.ByHeart[f.Heart].Keys)
                    Assert.True(names.Contains(formed), $"{f.Heart} has a form for {formed}, a state it hasn't");
                var champion = db.Definitions[data.IdToObjectType[f.Champion]].Item1;
                foreach (var state in All(champion))
                    foreach (var order in state.Behaviors.Where(b => b.GetType().Name == "Order"))
                    {
                        var target = (string)order.GetType()
                            .GetField("_targetStateName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                            .GetValue(order);
                        Assert.True(names.Contains(target), $"{f.Champion} orders {f.Heart} into {target}, which it hasn't");
                    }
            }
        }

        [Fact]
        public void TheWorldAndItsPiecesAreThere()
        {
            var (data, _) = Game.Value;
            Assert.NotNull(data.GetWorld(CrucibleRules.WorldName));
            foreach (var name in new[] { CrucibleRules.PortalName, "Ascension Sigil", "Bastion Grate", "Nexus Portal" })
                Assert.True(data.IdToObjectType.ContainsKey(name), name);
            foreach (var tile in new[] { "Grinding Blade", "Molten Grate", "Surging Tide", "Deep Tide", "Forge Lava", "Cooling Slag",
                "Chime Light", "Hour Hand", "Sovereign Flame", "Live Wire", "Storm Omen", "Lit Thunderhead", "Living Ink", "Devouring Ink", "Gallery Light", "Ink Omen", "Ink Turning", "Fang Mark", "Throat Flesh", "Throat Rib", "Stomach Acid", "Acid Froth", "Crumbling Floor", "Crucible Warning", "Empty" })
                Assert.True(data.IdToTileType.ContainsKey(tile), tile);
        }

        [Fact]
        public void EveryCueHasAName()
        {
            foreach (var c in Enumerable.Range(1, 28).Concat(Enumerable.Range(64, 19)).Select(c => (byte)c))
                Assert.False(string.IsNullOrEmpty(CrucibleCues.Name(c)), "cue " + c);
            Assert.Equal(CrucibleCues.Names.Count, CrucibleCues.Names.Values.Distinct().Count());
        }

        // one climb a day, two with a Gilded Realm Pass, counted by the UTC day; admins unlimited
        [Theory]
        [InlineData(100, 99, 1, false, false, 1)]
        [InlineData(100, 100, 1, false, false, 0)]
        [InlineData(100, 100, 1, true, false, 1)]
        [InlineData(100, 100, 2, true, false, 0)]
        [InlineData(100, 100, 5, false, true, int.MaxValue)]
        public void ClimbsADay(int today, int lastDay, int climbs, bool gilded, bool admin, int left) =>
            Assert.Equal(left, CrucibleRules.ClimbsLeft(today, lastDay, climbs, gilded, admin));

        // an event that doubles the climbs (ServerEvent.crucibleClimbs): two a day, four Gilded
        [Theory]
        [InlineData(100, 100, 1, false, 1)]
        [InlineData(100, 100, 2, false, 0)]
        [InlineData(100, 100, 2, true, 2)]
        [InlineData(100, 100, 4, true, 0)]
        [InlineData(100, 99, 4, true, 4)]
        public void AnEventMultipliesTheClimbs(int today, int lastDay, int climbs, bool gilded, int left)
        {
            Assert.Equal(left, CrucibleRules.ClimbsLeft(today, lastDay, climbs, gilded, false, 2));
            Assert.Equal(gilded ? 4 : 2, CrucibleRules.DailyClimbs(gilded, 2));
        }

        [Fact]
        public void TheSpentHintCountsTheEventsClimbs()
        {
            Assert.StartsWith("You've climbed the Crucible once today", CrucibleRules.SpentHint(false, TimeSpan.FromHours(3)));
            Assert.StartsWith("You've climbed the Crucible twice today", CrucibleRules.SpentHint(false, TimeSpan.FromHours(3), 2));
            Assert.StartsWith("You've climbed the Crucible 4 times today", CrucibleRules.SpentHint(true, TimeSpan.FromHours(3), 2));
        }

        [Fact]
        public void ADayIsAUtcDay()
        {
            Assert.Equal(CrucibleRules.Day(new DateTime(2026, 11, 21, 0, 0, 0, DateTimeKind.Utc)), CrucibleRules.Day(new DateTime(2026, 11, 21, 23, 59, 59, DateTimeKind.Utc)));
            Assert.Equal(CrucibleRules.Day(new DateTime(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc)) + 1, CrucibleRules.Day(new DateTime(2026, 11, 22, 0, 0, 1, DateTimeKind.Utc)));
            Assert.Contains("Gilded", CrucibleRules.SpentHint(false, TimeSpan.FromHours(3)));
        }

        // the white bags: each its class's ability, with its power, from its floor's champion
        [Theory]
        [InlineData("Ferrogrim's Bastion Turret", 32, "BastionTurret", "Ferrogrim, the Iron Warden")]
        [InlineData("Nerissa's Tidepearl", 30, "Tidepearl", "Nerissa, the Tidecaller")]
        [InlineData("Pyrrhax's Meteor Mortar", 5005, "MeteorMortar", "Pyrrhax, the Forge Tyrant")]
        [InlineData("Chronarch's Coat of Stolen Hours", 37, "StolenHours", "Chronarch, the Hour Thief")]
        [InlineData("Vaelith's Final Aria", 28, "FinalAria", "Vaelith, the Crucible Sovereign")]
        [InlineData("Tavrex's Conductor", 23, "Conductor", "Tavrex, the Storm Warden")]
        [InlineData("Nocthul's Brush", 25, "Brush", "Nocthul, the Unlit")]
        [InlineData("Ouroveth's Fang", 128, "Wyrmling", "Ouroveth, the Sky-Eater")]
        [InlineData("Mirabel's Marked Deck", 22, "MarkedDeck", "Mirabel, the Last Wager")]
        [InlineData("The First Climber's Band", 9, "FirstClimb", "Caedryn, the First Climber")]
        public void EachChampionHasItsWhiteBag(string item, int slot, string power, string champion)
        {
            var (data, db) = Game.Value;
            Assert.True(data.IdToObjectType.TryGetValue(item, out var type), item);
            var it = data.Items[type];
            Assert.Equal(slot, it.SlotType);
            Assert.Equal(power, it.RelicPower);
            Assert.Equal(6, it.BagType);
            Assert.True(it.Soulbound);
            var loot = db.Definitions[data.IdToObjectType[champion]].Item2;
            Assert.Contains(item, string.Join("|", AllLoot(loot)));
            // the rules know it as its champion's (an event's crucibleWhiteChance covers it)
            Assert.Equal(item, CrucibleRules.Floors.Single(f => f.Champion == champion).WhiteBag);
            Assert.True(CrucibleRules.IsWhiteBag(item));
        }

        // the vault's Collection has them all, under the Crucible, bottom floor to top; if not, run
        // python tools/build_collection.py
        [Fact]
        public void TheCollectionHasEveryWhiteBag()
        {
            var json = JObject.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "data", "collection.json")));
            var whites = CrucibleRules.Floors.Select(f => f.WhiteBag).ToList();
            Assert.Empty(whites.Except(json["all"].Select(i => (string)i)));
            var group = json["groups"].Single(g => (string)g["name"] == CrucibleRules.WorldName);
            Assert.Equal(whites, group["items"].Select(i => (string)i));
            Assert.True(Game.Value.Data.IdToObjectType.ContainsKey((string)group["icon"]));
        }

        // every champion drops the little copy of itself: 1 in 200 (Loot.PetDropRate halves a pet's chance)
        [Fact]
        public void EveryChampionDropsItsLittlePet()
        {
            var (data, db) = Game.Value;
            Assert.All(CrucibleRules.Floors, floor =>
            {
                var pet = $"Lil' {floor.Champion.Split(',')[0]}";
                var drops = new List<LootDef>();
                foreach (var loot in db.Definitions[data.IdToObjectType[floor.Champion]].Item2)
                    loot.Populate(drops);
                var drop = Assert.Single(drops.Where(d => d.Item == $"{pet} Generator"));
                Assert.Equal(0.005, drop.Probabilty * Loot.PetDropRate, 6);
                Assert.Contains($"{pet} Generator", data.Items.Values.Select(i => i.ObjectId));
                Assert.Contains(pet, data.IdToObjectType.Keys);
            });
        }

        [Fact]
        public void EachFloorHasAWhiteBagOfItsOwn()
        {
            Assert.Equal(CrucibleRules.Floors.Count, CrucibleRules.Floors.Select(f => f.WhiteBag).Distinct().Count());
            Assert.False(CrucibleRules.IsWhiteBag("Lil' Ferrogrim Generator"));
            Assert.False(CrucibleRules.IsWhiteBag("Potion of Life"));
            Assert.False(CrucibleRules.IsWhiteBag(null));
        }

        // a recalled pearl strikes what's within its width of its way home, sooner the nearer the
        // pool, and nothing behind the pool or the Druid past that width
        [Theory]
        [InlineData(5, 0.5f, true, 0.5f)]      // halfway, half a tile off
        [InlineData(1, -1f, true, 0.1f)]       // near the pool, a tile off
        [InlineData(5, 1.5f, false, 0.5f)]     // too far off the way
        [InlineData(-1.5f, 0, false, 0f)]      // behind the pool
        [InlineData(10.8f, 0, true, 1f)]       // just past the Druid, still in reach
        public void ARecalledPearlStrikesAlongItsWay(float x, float y, bool struck, float along)
        {
            Assert.Equal(struck, TidePearl.OnWay(0, 0, 10, 0, x, y, 1.1f, out var u));
            Assert.Equal(along, u, 2);
        }

        // every Druid pearl, Nerissa's too, is a pearl thrown into a tide pool (TidePearl.cs,
        // Player.TidePearls.cs), each tier's at least as strong as the one before, and its
        // tooltip's numbers there (the Rust client reads the same attributes)
        [Fact]
        public void EveryPearlIsATidePearl()
        {
            var (data, db) = Game.Value;
            // the Hermit God's line (RealmLines.cs) is a Tide Pearl of its own, checked below
            var pearls = data.Items.Values.Where(i => i.SlotType == 30 && RealmLines.OfItem(i.ObjectId) == null).ToList();
            Assert.Equal(10, pearls.Count);
            foreach (var line in data.Items.Values.Where(i => i.SlotType == 30 && RealmLines.OfItem(i.ObjectId) != null))
                Assert.Single(line.ActivateEffects, e => e.Effect == ActivateEffects.TidePearl);
            ActivateEffect before = null;
            foreach (var pearl in pearls.Where(i => i.RelicPower == null).OrderBy(i => i.Tier))
            {
                var eff = Assert.Single(pearl.ActivateEffects, e => e.Effect == ActivateEffects.TidePearl);
                Assert.True(eff.Radius > 0 && eff.DurationMS >= 2000 && eff.Range > 0, pearl.ObjectId);
                Assert.True(eff.ImpactDamage > 0 && eff.PulseDamage > 0 && eff.TotalDamage > 0 && eff.Amount > 0, pearl.ObjectId);
                Assert.InRange(eff.MaxPearls, 1, 3);
                Assert.Empty(pearl.Projectiles);
                if (before != null)
                    Assert.True(eff.TotalDamage > before.TotalDamage && eff.PulseDamage > before.PulseDamage
                        && eff.MaxPearls >= before.MaxPearls, pearl.ObjectId);
                before = eff;
            }
            var nerissa = data.Items[data.IdToObjectType["Nerissa's Tidepearl"]];
            var tide = Assert.Single(nerissa.ActivateEffects, e => e.Effect == ActivateEffects.TidePearl);
            Assert.True(tide.TotalDamage >= before.TotalDamage && tide.PulseDamage >= before.PulseDamage);
            Assert.Equal(TidePearl.NERISSA, TidePearl.TierOf(nerissa));
            Assert.False(data.IdToObjectType.ContainsKey("Tidal Substitute"));
        }

        // Ferrogrim's Bastion Turret is a Mechanic's turret (Turret.cs, Player.Turrets.cs): thrown
        // where aimed, its shots its own and no behaviour to fight it
        [Fact]
        public void TheBastionTurretIsAMechanicsTurret()
        {
            var (data, db) = Game.Value;
            var item = data.Items[data.IdToObjectType["Ferrogrim's Bastion Turret"]];
            var build = Assert.Single(item.ActivateEffects, e => e.Effect == ActivateEffects.BuildTower);
            Assert.Equal("Bastion Turret", build.ObjectId);
            Assert.True(build.AllyMs > 0);
            Assert.Equal(3, build.AllyShots);
            Assert.True(item.Cooldown >= 1);
            var turret = data.IdToObjectType["Bastion Turret"];
            Assert.False(db.Definitions.ContainsKey(turret));
            Assert.True(data.ObjectDescs[turret].Projectiles.ContainsKey(0));
        }

        // every Mechanic's blueprint gives its turret health to wear down over its duration, and a
        // reach past the old 9 tiles for its falloff to run over (Turret.cs)
        [Fact]
        public void EveryTurretHasHealthAndReach()
        {
            var (data, _) = Game.Value;
            var blueprints = data.Items.Values
                .SelectMany(i => i.ActivateEffects.Where(e => e.Effect == ActivateEffects.BuildTower && e.AllyMs > 0))
                .ToList();
            Assert.True(blueprints.Count >= 11);
            foreach (var b in blueprints)
            {
                Assert.True(b.TurretHp > 0, $"{b.ObjectId} has no hp");
                Assert.True(b.DurationMS > 0, $"{b.ObjectId} has no duration");
                var shot = data.ObjectDescs[data.IdToObjectType[b.ObjectId]].Projectiles[0];
                Assert.True(shot.Speed * shot.LifetimeMS / 10000f > 10, $"{b.ObjectId}'s reach");
            }
        }

        // a turret's shot: in full up close, half at the end of its reach (the Rust client's
        // combat.rs turret_falloff gives the same)
        [Fact]
        public void ATurretsShotWeakensOverItsReach()
        {
            Assert.Equal(100, Turret.Falloff(100, 0.5f, 10.88f));
            Assert.Equal(100, Turret.Falloff(100, 3f, 10.88f));
            Assert.Equal(50, Turret.Falloff(100, 10.88f, 10.88f));
            Assert.Equal(50, Turret.Falloff(100, 12f, 10.88f));
            Assert.Equal(750, Turret.Falloff(1000, 7f, 11f));
        }

        // every item name a loot table could drop, by reflection (the loot classes keep them private)
        private static IEnumerable<string> AllLoot(object loot)
        {
            if (loot == null)
                yield break;
            if (loot is string s)
            {
                yield return s;
                yield break;
            }
            if (loot is System.Collections.IEnumerable list)
            {
                foreach (var o in list)
                    foreach (var n in AllLoot(o))
                        yield return n;
                yield break;
            }
            var t = loot.GetType();
            if (!t.Namespace?.StartsWith("WorldServer.logic") ?? true)
                yield break;
            foreach (var f in t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                foreach (var n in AllLoot(f.GetValue(loot)))
                    yield return n;
        }

        [Fact]
        public void HigherFloorsThenQuickerClimbsRankFirst()
        {
            Assert.True(DbCrucibleRuns.Score(5, 3000) > DbCrucibleRuns.Score(4, 100));
            Assert.True(DbCrucibleRuns.Score(5, 600) > DbCrucibleRuns.Score(5, 900));
            var run = DbCrucibleRuns.Parse("1763700000000|734|Alpha, Beta", DbCrucibleRuns.Score(5, 734));
            Assert.Equal((5, 734), (run.Floors, run.Seconds));
            Assert.Equal(new[] { "Alpha", "Beta" }, run.Players);
            Assert.False(run.Solo);
            Assert.True(DbCrucibleRuns.Parse("1|60|Alpha", DbCrucibleRuns.Score(5, 60)).Solo);
            // from 2.6.5 a climb says whether it began as a group: one left of a group stays a group's
            var lone = DbCrucibleRuns.Parse(DbCrucibleRuns.Member(1, 900, new[] { "Alpha" }, group: true), DbCrucibleRuns.Score(3, 900));
            Assert.Equal((3, 900, true), (lone.Floors, lone.Seconds, lone.Group));
            Assert.Equal(new[] { "Alpha" }, lone.Players);
            var solo = DbCrucibleRuns.Parse(DbCrucibleRuns.Member(1, 60, new[] { "Beta" }, group: false), DbCrucibleRuns.Score(5, 60));
            Assert.True(solo.Solo && solo.Players.Single() == "Beta");
        }
    }
}
