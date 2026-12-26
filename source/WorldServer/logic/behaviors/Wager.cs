using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl.crucible;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // Mirabel's deck. The numbers are the looks of a Dealt Card (tools/crucible/table.py `FACES`, 0
    // its back) and what the client calls them by (client-rs/app/src/wager.rs `DECK`): change all
    // three together.
    internal enum Card : byte
    {
        None = 0,
        GlassTable,      // she takes a quarter more; and does
        LoadedDice,      // she can't move; and is a third faster with her shots
        DoubleOrNothing, // a purse falls beside each of you; and a bomb on you
        ShortStack,      // she has half her shots; and the table loses its edge
        HighTide,        // you heal; and the felt runs under your feet
        Joker,           // one gain, one price, off any two of the others
        Blackjack,       // every 21st hit costs her; and she throws 21 coins at a time
        CourtCards,      // you're armored; and her knaves come
        QuickShuffle,    // you're quick; and she's never where she was
        BlindBet,        // you're berserk; and the lights are out
    }

    // What the Gilded Table is played by, apart from any world (tested in CrucibleTests)
    internal static class WagerRules
    {
        public const int Deck = 10;                    // cards in it
        public const double SpotRadius = 8, SpotReach = 2.6; // where the three are dealt, and how near is on one
        public const int Pockets = 12;                 // of the wheel
        public const double Hub = 4.6;                 // no pocket within it: it burns whatever comes up
        public const int Rail = 2;                     // squares off the edge of a Short Stack

        public static (double X, double Y) Spot(int k)
        {
            var a = (-90 + 120 * k) * Math.PI / 180;
            return (Math.Cos(a) * SpotRadius, Math.Sin(a) * SpotRadius);
        }

        // which card somebody at (x, y) from the middle stands on (-1: none)
        public static int On(double x, double y)
        {
            for (var k = 0; k < 3; k++)
            {
                var (sx, sy) = Spot(k);
                if ((x - sx) * (x - sx) + (y - sy) * (y - sy) <= SpotReach * SpotReach)
                    return k;
            }
            return -1;
        }

        // the card with the most on it, a tie drawn at random; -1 with nobody on any
        public static int Chosen(IReadOnlyList<int> votes, Random rng)
        {
            var most = votes.Max();
            if (most <= 0)
                return -1;
            var tied = Enumerable.Range(0, votes.Count).Where(k => votes[k] == most).ToList();
            return tied[rng.Next(tied.Count)];
        }

        // `count` different cards, none of them `not`
        public static List<Card> Draw(int count, ICollection<Card> not, Random rng) =>
            Enumerable.Range(1, Deck).Select(c => (Card)c).Where(c => !not.Contains(c)).OrderBy(_ => rng.Next()).Take(count).ToList();

        // what a card brings: itself, but for the Joker, which is two others' halves
        public static (Card Gain, Card Price) Faces(Card c, Random rng)
        {
            if (c != Card.Joker)
                return (c, c);
            var two = Draw(2, new[] { Card.Joker }, rng);
            return (two[0], two[1]);
        }

        // the pocket at an angle; the middle of one
        public static int Pocket(double angle)
        {
            var t = angle / (2 * Math.PI) * Pockets;
            return (((int)Math.Floor(t) % Pockets) + Pockets) % Pockets;
        }

        public static double Middle(int pocket) => (pocket + 0.5) * 2 * Math.PI / Pockets;

        // whether (x, y) from the middle is in a pocket
        public static bool In(int pocket, double x, double y) =>
            x * x + y * y > Hub * Hub && Pocket(Math.Atan2(y, x)) == pocket;

        // the squares within `deep` steps of the edge of a floor
        public static HashSet<(int X, int Y)> EdgeOf(IReadOnlyCollection<(int X, int Y)> floor, int deep)
        {
            var left = floor.ToHashSet();
            var edge = new HashSet<(int X, int Y)>();
            for (var i = 0; i < deep; i++)
            {
                var ring = left.Where(q => !left.Contains((q.X + 1, q.Y)) || !left.Contains((q.X - 1, q.Y)) || !left.Contains((q.X, q.Y + 1)) || !left.Contains((q.X, q.Y - 1))).ToList();
                foreach (var q in ring)
                {
                    left.Remove(q);
                    edge.Add(q);
                }
            }
            return edge;
        }
    }

    // The suits: Mirabel's Marked Deck (Player.CruciblePowers.cs) deals by suit
    internal enum Suit : byte { Hearts = 0, Diamonds, Clubs, Spades }

    // The Gilded Table, the Crucible's ninth floor (BehaviorDb.CrucibleUpper.cs): Mirabel deals three
    // cards onto the felt, each a gain for the climbers and a price. They pick one by standing on it,
    // and it changes the fight until the next. This is what's in play in one world, opened by the
    // Table Heart (TableFloor) for as long as the fight lasts.
    internal sealed class House
    {
        public const string Champion = "Mirabel, the Last Wager", Dealt = "Dealt Card", Knave = "Court Card";
        public const uint Gold = 0xFFFFD860, Red = 0xFFEC4048, Violet = 0xFF9A6CFF;

        // drawn by the Rust client (particles/wager.rs): its look in pos2.y, the kind in objectType. A
        // card dealt from the target to pos1; the one taken; one left, burning; a die in the air
        // (source: its pips); the ball round the wheel (source: from + 10,000 x how far, in
        // thousandths of a radian); a purse bursting; a card over a player's head (source: its suit);
        // her bluff called; her gone in a flutter of cards from pos1
        public const int Look = 135;
        public const int Deal_ = 0, Taken = 1, Left = 2, Die = 3, Ball = 4, Purse = 5, Suit = 6, Bluff = 7, Flutter = 8;

        private static readonly ConditionalWeakTable<World, House> All = new();
        public static House Of(World world) => world != null && All.TryGetValue(world, out var h) ? h : null;
        public static void Open(World world, House h) => All.AddOrUpdate(world, h);
        public static void Close(World world) => All.Remove(world);

        public readonly Position Middle;
        public int Now;                                    // ms into the fight
        public readonly List<(Card Gain, Card Price)> Hand = new(); // in play
        public readonly List<Card> Played = new();         // every one taken this fight
        public int Lucky = -1, LitFrom, StopsAt, BurnsUntil; // the wheel's pocket, and when it shows, stops, burns
        public int WheelHits;                              // times someone stood on it

        public House(Position middle) => Middle = middle;

        public bool Gain(Card c) => Hand.Any(h => h.Gain == c);
        public bool Price(Card c) => Hand.Any(h => h.Price == c);
        // how long she waits between shots, and how many of `n` she has
        public double Pace => Price(Card.LoadedDice) ? 0.75 : 1;
        public int Few(int n) => Gain(Card.ShortStack) ? Math.Max(1, (n + 1) / 2) : n;

        public (double X, double Y) Local(double x, double y) => (x - Middle.X, y - Middle.Y);
        public Position At(double x, double y) => new((float)(Middle.X + x), (float)(Middle.Y + y));

        // a card into play, the oldest out of it once there are more than `most`
        public void Play(World world, Card c, int most, bool priceOnly = false)
        {
            var (gain, price) = WagerRules.Faces(c, Random.Shared);
            Hand.Add((priceOnly ? Card.None : gain, price));
            while (Hand.Count > most)
                Hand.RemoveAt(0);
            Tell(world, 0);
        }

        // the hand, to the clients; `picked` which of the three was taken (1 to 3, 0 none)
        public void Tell(World world, int picked)
        {
            var bits = 0;
            for (var i = 0; i < Math.Min(2, Hand.Count); i++)
                bits |= ((int)Hand[i].Gain | (int)Hand[i].Price << 4) << 8 * i;
            (world as CrucibleWorld)?.Cards(CrucibleMessage.Hand, (byte)picked, (ushort)bits, 0);
        }

        public static void Fx(World world, int kind, Position at, float radius, int target, int ms = 0, uint color = Gold, int source = 0) =>
            world?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = target, Pos1 = at, Pos2 = new Position(radius, Look),
                Color = new ARGB(color), Duration = ms, ObjectType = (ushort)kind, SourceId = source,
            }, ref at);
    }

    // On the Table Heart, all through the fight: the House itself, and what's painted on the felt: the
    // pocket the ball is dropping into and the lost stakes, and the felt that runs (High Tide)
    internal class TableFloor : CrucibleFloor
    {
        public TableFloor() : base(100) { }

        protected internal override void Begin(Entity host, Run r) =>
            House.Open(host.World, new House(new Position((int)host.SpawnPoint.Value.X + 0.5f, (int)host.SpawnPoint.Value.Y + 0.5f)));

        protected internal override void Shape(Entity host, Run r)
        {
            if (House.Of(host.World) is not { } h)
                return;
            h.Now = r.Elapsed;
            var floor = ArenaForm.Of(host.World)?.Squares;
            if (floor == null)
                return;
            if (h.Lucky >= 0 && h.Now >= h.LitFrom && h.Now < h.BurnsUntil)
            {
                var burning = h.Now >= h.StopsAt;
                foreach (var (x, y) in floor)
                    if (WagerRules.In(h.Lucky, x, y))
                        r.Want[(x, y)] = Tile(host, "Lucky Pocket");
                    else if (burning)
                        r.Want[(x, y)] = Tile(host, "Burning Stake");
            }
            else if (h.Price(Card.HighTide))
                foreach (var (x, y) in floor)
                    if (WagerRules.On(x, y) < 0)
                        r.Want[(x, y)] = Tile(host, "Sliding Felt");
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            base.OnStateExit(host, time, ref state);
            // (she fell with a deal still open)
            foreach (var e in host.World.Enemies.Values.Concat(host.World.StaticObjects.Values.OfType<Entity>())
                         .Where(e => e.ObjectDesc.IdName is House.Dealt or House.Knave).ToList())
                host.World.LeaveWorld(e);
            (host.World as CrucibleWorld)?.Cards(CrucibleMessage.Hand, 0, 0, 0);
            House.Close(host.World);
        }
    }

    // On Mirabel: three cards on the felt every `everyMs`, OpenMs to stand on one. The one with the
    // most on it is taken, and settling it yourselves costs her PaysOut; with nobody on any, the house
    // picks, and it doesn't. `most` stay in play at a time. When she cheats, one card is marked: it
    // turns over just before the deal closes, and whoever is still on it has called her bluff: a
    // bigger piece of her, her guard down; but its price has to be paid.
    internal class TheDeal : Behavior
    {
        public const int OpenMs = 5500, TurnMs = 1100, CalledMs = 5000;
        public const double PaysOut = 0.012, Called = 0.035;
        private readonly int _everyMs, _firstMs, _most;
        private readonly bool _cheats;

        public TheDeal(int everyMs, int firstMs, int most = 1, bool cheats = false) => (_everyMs, _firstMs, _most, _cheats) = (everyMs, firstMs, most, cheats);

        private sealed class Table
        {
            public int Cool;
            public List<Card> Shown;
            public readonly List<Entity> Bodies = new();
            public int Marked = -1, Left, Told = -1;
            public Card True;
            public bool Turned;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Table { Cool = _firstMs };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Table t || host is not Enemy she || House.Of(host.World) is not { } h)
                return;
            if (t.Shown == null)
            {
                if ((t.Cool -= time.ElapsedMsDelta) <= 0)
                    Lay(host, h, t);
                return;
            }
            t.Left -= time.ElapsedMsDelta;
            if (t.Marked >= 0 && !t.Turned && t.Left <= TurnMs)
            {
                t.Turned = true;
                t.Shown[t.Marked] = t.True;
                t.Bodies[t.Marked].AltTextureIndex = (int)t.True;
                House.Fx(host.World, House.Bluff, new Position(t.Bodies[t.Marked].X, t.Bodies[t.Marked].Y), 1.6f, 0, 0, House.Violet);
                Tell(host, t);
            }
            var votes = new int[3];
            foreach (var p in Gallery.Climbers(host.World))
            {
                var (x, y) = h.Local(p.X, p.Y);
                var k = WagerRules.On(x, y);
                if (k >= 0)
                    votes[k]++;
            }
            var told = votes[0] | votes[1] << 8 | votes[2] << 16;
            if (told != t.Told)
            {
                t.Told = told;
                (host.World as CrucibleWorld)?.Cards(CrucibleMessage.Votes, 0, 0, told);
            }
            if (t.Left > 0)
                return;
            Settle(she, h, t, votes, ref time);
        }

        private void Lay(Entity host, House h, Table t)
        {
            var not = h.Hand.SelectMany(q => new[] { q.Gain, q.Price }).ToHashSet();
            t.Shown = WagerRules.Draw(3, not, Random);
            (t.Left, t.Told, t.Turned, t.Marked) = (OpenMs, -1, false, -1);
            if (_cheats)
            {
                t.Marked = Random.Next(3);
                t.True = WagerRules.Draw(1, not.Concat(t.Shown).Append(Card.Joker).ToHashSet(), Random)[0];
            }
            for (var k = 0; k < 3; k++)
            {
                var (x, y) = WagerRules.Spot(k);
                var at = h.At(x, y);
                var e = Entity.Resolve(host.GameServer, House.Dealt);
                e.Move(at.X, at.Y);
                host.World.EnterWorld(e);
                e.AltTextureIndex = (int)t.Shown[k];
                t.Bodies.Add(e);
                House.Fx(host.World, House.Deal_, at, (float)WagerRules.SpotReach, host.Id, 420, House.Gold, (int)t.Shown[k]);
            }
            Tell(host, t);
        }

        private static void Tell(Entity host, Table t) =>
            (host.World as CrucibleWorld)?.Cards(CrucibleMessage.Deal, (byte)(t.Marked + 1),
                (ushort)((int)t.Shown[0] | (int)t.Shown[1] << 4 | (int)t.Shown[2] << 8), t.Left);

        private void Settle(Enemy she, House h, Table t, int[] votes, ref TickTime time)
        {
            var k = WagerRules.Chosen(votes, Random);
            var house = k < 0;
            if (house)
                k = Random.Next(3);
            var card = t.Shown[k];
            var called = !house && k == t.Marked;
            var spot = new Position(t.Bodies[k].X, t.Bodies[k].Y);
            for (var i = 0; i < 3; i++)
                House.Fx(she.World, i == k ? House.Taken : House.Left, new Position(t.Bodies[i].X, t.Bodies[i].Y), 2.6f, i == k ? she.Id : 0, 700,
                    i == k ? called ? House.Violet : House.Gold : House.Red, (int)t.Shown[i]);
            Clear(she.World, t);
            t.Cool = _everyMs - OpenMs;
            h.Played.Add(card);
            h.Play(she.World, card, _most, priceOnly: called);
            if (house)
                return;
            if (called)
            {
                Gallery.Hurt(she, Called, CalledMs, House.Bluff, ref time, House.Look);
                (she.World as CrucibleWorld)?.Cue(she, 87);
            }
            else
                she.Damage(Gallery.Climbers(she.World).OrderBy(p => p.DistTo(spot.X, spot.Y)).First(), ref time, (int)(she.MaxHealth * PaysOut), true);
        }

        private static void Clear(World world, Table t)
        {
            foreach (var e in t.Bodies)
                if (e.World != null)
                    world.LeaveWorld(e);
            t.Bodies.Clear();
            t.Shown = null;
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Table { Shown: not null } t && host.World != null)
            {
                Clear(host.World, t);
                (host.World as CrucibleWorld)?.Cards(CrucibleMessage.Deal, 0, 0, 0);
            }
            state = null;
        }
    }

    // On Mirabel, All In: every card taken this fight, played over, one each `everyMs`
    internal class PlaysItAll : Behavior
    {
        private readonly int _everyMs;
        public PlaysItAll(int everyMs) => _everyMs = everyMs;

        private sealed class Deck
        {
            public int Cool = 600, Next;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Deck();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Deck d || House.Of(host.World) is not { } h || (d.Cool -= time.ElapsedMsDelta) > 0)
                return;
            d.Cool = _everyMs;
            if (h.Played.Count == 0)
                h.Played.AddRange(WagerRules.Draw(3, Array.Empty<Card>(), Random));
            var card = h.Played[d.Next++ % h.Played.Count];
            House.Fx(host.World, House.Taken, new Position(host.X, host.Y), 3, host.Id, 700, House.Gold, (int)card);
            h.Play(host.World, card, 1);
        }
    }

    // The hand swept off the table: nothing in play (a phase that isn't about it)
    internal class FoldsHand : Behavior
    {
        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (House.Of(host.World) is not { } h)
                return;
            h.Hand.Clear();
            h.Tell(host.World, 0);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // On Mirabel, all through the fight: what the cards in play do
    internal class CardsInPlay : Behavior
    {
        public const int HitsEach = 21;                 // of Blackjack, for each climber
        public const double Twenty1 = 0.007;            // what every 21st costs her
        public const int PurseHeal = 140;
        private const int BombDamage = 270, CoinsMs = 3600, PurseMs = 4600, KnaveMs = 6500, BlinkMs = 3400, FallMs = 1700;

        private sealed class Memory
        {
            public int Aura, Coins, Purse, Knaves, Blink, Hits, PaidAt;
            public string Form;
            public bool Cut;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Memory();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Memory m || host is not Enemy she || House.Of(host.World) is not { } h)
                return;
            var dt = time.ElapsedMsDelta;
            var world = host.World;
            var climbers = Gallery.Climbers(world);
            she.DamageScale = h.Price(Card.GlassTable) ? 1.25f : 1;
            Rail(world, h, m);
            if ((m.Aura -= dt) <= 0)
            {
                m.Aura = 500;
                if (h.Gain(Card.GlassTable))
                    she.ForceConditionEffect(ConditionEffectIndex.Curse, 900);
                if (h.Gain(Card.LoadedDice))
                    she.ForceConditionEffect(ConditionEffectIndex.Paralyzed, 900);
                foreach (var p in climbers)
                {
                    void Has(Card c, ConditionEffectIndex e)
                    {
                        if (h.Gain(c))
                            p.ApplyConditionEffect(e, 1100);
                    }
                    Has(Card.HighTide, ConditionEffectIndex.Healing);
                    Has(Card.CourtCards, ConditionEffectIndex.Armored);
                    Has(Card.QuickShuffle, ConditionEffectIndex.Speedy);
                    Has(Card.BlindBet, ConditionEffectIndex.Berserk);
                }
            }
            if (!h.Gain(Card.Blackjack))
                m.Hits = she.HitsTaken;
            else if (she.HitsTaken - m.Hits >= HitsEach * Math.Max(1, climbers.Count) && h.Now >= m.PaidAt)
            {
                (m.Hits, m.PaidAt) = (she.HitsTaken, h.Now + 1500);
                Gallery.Hurt(she, Twenty1, 700, House.Purse, ref time, House.Look);
            }
            if (she.HasConditionEffect(ConditionEffectIndex.Invulnerable) || climbers.Count == 0)
                return;
            if (h.Price(Card.Blackjack) && (m.Coins -= dt) <= 0)
            {
                m.Coins = CoinsMs;
                Strike.Fire(host, 5, Random.NextDouble() * Math.PI, h.Few(21), 2 * Math.PI / h.Few(21));
            }
            if ((h.Gain(Card.DoubleOrNothing) || h.Price(Card.DoubleOrNothing)) && (m.Purse -= dt) <= 0)
            {
                m.Purse = PurseMs;
                foreach (var p in climbers)
                    Drop(she, h, p);
            }
            if (h.Price(Card.CourtCards) && (m.Knaves -= dt) <= 0)
            {
                m.Knaves = KnaveMs;
                if (world.Enemies.Values.Count(e => !e.Dead && e.ObjectDesc.IdName == House.Knave) < 4)
                    foreach (var side in new[] { -1, 1 })
                        Knave(host, side);
            }
            if (h.Price(Card.QuickShuffle) && (m.Blink -= dt) <= 0)
            {
                m.Blink = BlinkMs;
                Blink(she, h, climbers);
            }
        }

        // Short Stack: the table's edge gone while it's in play
        private static void Rail(World world, House h, Memory m)
        {
            var floor = ArenaForm.Of(world);
            if (floor == null)
                return;
            if (floor.Form != m.Form)
                (m.Form, m.Cut) = (floor.Form, false); // a new form has it back
            var cut = h.Price(Card.ShortStack);
            if (cut == m.Cut || !floor.Formed && cut)
                return;
            m.Cut = cut;
            var edge = WagerRules.EdgeOf(floor.Squares, WagerRules.Rail);
            if (cut)
                floor.Cut(edge, 1700);
            else
                floor.Mend(edge, 500);
        }

        // a bomb where they stand, a purse a few steps off: both come down together
        private void Drop(Enemy she, House h, Player p)
        {
            var world = she.World;
            var here = new Position(p.X, p.Y);
            if (h.Price(Card.DoubleOrNothing))
            {
                Strike.Mark(she, here, 2.1, FallMs, House.Red);
                world.StartNewTimer(FallMs, (w, t) => Strike.Land(w, she, here, 2.1, BombDamage, House.Red));
            }
            if (!h.Gain(Card.DoubleOrNothing))
                return;
            for (var i = 0; i < 12; i++)
            {
                var a = Random.NextDouble() * 2 * Math.PI;
                var at = new Position(p.X + (float)Math.Cos(a) * 3.8f, p.Y + (float)Math.Sin(a) * 3.8f);
                if (!Strike.Walkable(she, at.X, at.Y))
                    continue;
                Strike.Mark(she, at, 1.4, FallMs, House.Gold);
                world.StartNewTimer(FallMs, (w, t) =>
                {
                    House.Fx(w, House.Purse, at, 1.8f, 0, 0);
                    foreach (var q in Gallery.Climbers(w).Where(q => q.DistTo(at.X, at.Y) <= 1.7))
                    {
                        Player.HealDiscrete(q, PurseHeal, false);
                        q.ApplyConditionEffect(ConditionEffectIndex.Damaging, 3500);
                    }
                });
                return;
            }
        }

        private static void Knave(Entity host, int side)
        {
            var e = Entity.Resolve(host.GameServer, House.Knave);
            var x = host.X + side * 2.4f;
            e.Move(Strike.Walkable(host, x, host.Y) ? x : host.X, host.Y);
            e.SummonedBy(host);
            host.World.EnterWorld(e);
            House.Fx(host.World, House.Flutter, new Position(e.X, e.Y), 1.2f, e.Id);
        }

        // gone in a flutter of cards, and back somewhere else, where a ring closes in first
        private void Blink(Enemy she, House h, List<Player> climbers)
        {
            for (var i = 0; i < 20; i++)
            {
                var (a, r) = (Random.NextDouble() * 2 * Math.PI, 2 + Random.NextDouble() * 6);
                var to = h.At(Math.Cos(a) * r, Math.Sin(a) * r);
                if (!Strike.Walkable(she, to.X, to.Y) || she.DistTo(to.X, to.Y) < 4 || climbers.Any(p => p.DistTo(to.X, to.Y) < 2.5))
                    continue;
                Strike.Arrival(she, to, 700, House.Violet);
                she.World.StartNewTimer(700, (w, t) =>
                {
                    if (she.Dead || she.World != w || she.HasConditionEffect(ConditionEffectIndex.Invulnerable))
                        return;
                    House.Fx(w, House.Flutter, new Position(she.X, she.Y), 2, she.Id);
                    Strike.Glide(she, to, 120, () => House.Fx(w, House.Flutter, to, 2, she.Id));
                });
                return;
            }
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (host is Enemy she)
                she.DamageScale = 1;
        }
    }

    // On Mirabel, The Wheel: the ball runs round the floor SpinMs, slowing, and drops into a pocket.
    // Whoever stands in it has won; the rest of the table goes up in flame. `Won` once `need` spins
    // have had a winner; it's over at `most` whatever came of them.
    internal class Roulette : Behavior
    {
        public const int SpinMs = 4400, ShowMs = 1500, RestMs = 900, BurnMs = 500;
        public const int Need = 3, Most = 6;
        private readonly int _damage;
        public Roulette(int damage = 300) => _damage = damage;

        private sealed class Spin
        {
            public int Spins, Cool = 700, Left;
            public double Ball;
            public bool Over;
        }

        public static bool Won(House h) => h.WheelHits >= Need;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Spin { Ball = Random.NextDouble() * 2 * Math.PI };
            if (House.Of(host.World) is { } h)
                h.WheelHits = 0;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Spin s || House.Of(host.World) is not { } h || s.Over)
                return;
            var dt = time.ElapsedMsDelta;
            if (s.Left > 0)
            {
                if ((s.Left -= dt) <= 0)
                    Stop(host, h, s);
                return;
            }
            if ((s.Cool -= dt) > 0 || Won(h))
                return;
            // into another pocket than where it lies, three times round and a bit
            var was = WagerRules.Pocket(s.Ball);
            h.Lucky = (was + 2 + Random.Next(WagerRules.Pockets - 3)) % WagerRules.Pockets;
            var far = WagerRules.Middle(h.Lucky) - s.Ball;
            far += 2 * Math.PI * (2 + (far < 0 ? 1 : 0));
            (h.StopsAt, h.LitFrom, h.BurnsUntil) = (h.Now + SpinMs, h.Now + SpinMs - ShowMs, h.Now + SpinMs + BurnMs);
            House.Fx(host.World, House.Ball, h.Middle, 12, host.Id, SpinMs, House.Gold,
                (int)(((s.Ball % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI) * 1000) + 10000 * (int)(far * 1000));
            s.Ball += far;
            s.Left = SpinMs;
            s.Spins++;
        }

        private void Stop(Entity host, House h, Spin s)
        {
            var won = false;
            foreach (var p in Gallery.Climbers(host.World))
            {
                var (x, y) = h.Local(p.X, p.Y);
                if (WagerRules.In(h.Lucky, x, y))
                {
                    won = true;
                    House.Fx(host.World, House.Purse, new Position(p.X, p.Y), 2, p.Id);
                    Player.HealDiscrete(p, CardsInPlay.PurseHeal, false);
                }
                else
                    p.Damage((int)(_damage * ((host as Enemy)?.DamageScale ?? 1)), host);
            }
            if (won)
                h.WheelHits++;
            Crucible.Shake(host.World);
            s.Cool = RestMs;
            s.Over = s.Spins >= Most || Won(h);
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (House.Of(host.World) is { } h)
                h.Lucky = -1;
            state = null;
        }
    }

    // The wheel's winnings: a share of her for each spin that had a winner; her guard down with them
    internal class PaysTheWheel : Behavior
    {
        public const double Each = 0.02;
        private readonly int _guardMs;
        public PaysTheWheel(int guardMs) => _guardMs = guardMs;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 300;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not int cool)
                return;
            cool -= time.ElapsedMsDelta;
            state = cool;
            if (cool > 0)
                return;
            state = null;
            if (House.Of(host.World) is { WheelHits: > 0 } h && host is Enemy she)
                Gallery.Hurt(she, Each * h.WheelHits, _guardMs, House.Purse, ref time, House.Look);
        }
    }

    // Her shots, each volley with the hand in play on it (House.Pace, House.Few): razor cards in fans,
    // rings of chips turning, hearts and spades by turns, a die that lands and bursts into as many as
    // it shows, the ball off her wheel, and all in two arms of coins
    internal class DealerShots : Behavior
    {
        public enum Game { Bets, Wheel, Stakes, AllIn }

        private const int DieMs = 1500, DieDamage = 260;
        private readonly Game _game;
        public DealerShots(Game game) => _game = game;

        private sealed class Memory
        {
            public double Fan = 900, Ring = 2200, Suits = 3100, Die = 4200, Ball = 5200, Arms = 300;
            public int Rings, Suit;
            public double Turn;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Memory();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Memory m || House.Of(host.World) is not { } h || host.HasConditionEffect(ConditionEffectIndex.Stunned))
                return;
            var climbers = Gallery.Climbers(host.World);
            if (climbers.Count == 0)
                return;
            var dt = time.ElapsedMsDelta;
            var pace = h.Pace * (_game is Game.Stakes ? 0.92 : 1);
            var at = climbers[Random.Next(climbers.Count)];
            var aim = Math.Atan2(at.Y - host.Y, at.X - host.X);

            bool Due(ref double cool, double every)
            {
                if ((cool -= dt) > 0)
                    return false;
                cool += every * pace;
                return true;
            }

            if (_game != Game.Wheel && Due(ref m.Fan, _game == Game.AllIn ? 1900 : 1550))
                Strike.Fire(host, 0, aim, h.Few(5), 11 * Math.PI / 180);
            if (_game != Game.AllIn && Due(ref m.Ring, _game == Game.Wheel ? 2300 : 3300))
            {
                var n = h.Few(_game == Game.Wheel ? 10 : 12);
                Strike.Fire(host, 1, m.Rings++ * 13 * Math.PI / 180, n, 2 * Math.PI / n);
            }
            if (_game is Game.Bets or Game.Stakes && Due(ref m.Suits, 2700))
            {
                if (m.Suit++ % 2 == 0)
                {
                    m.Turn += 0.6;
                    Strike.Fire(host, 2, m.Turn, h.Few(6), 2 * Math.PI / h.Few(6));
                }
                else
                    // three spades one behind another, each aimed again
                    for (var k = 0; k < h.Few(3); k++)
                        host.World.StartNewTimer(1 + k * 190, (w, t) =>
                        {
                            if (host.World == w && !(host as Enemy).Dead && at.World == w)
                                Strike.Fire(host, 3, Math.Atan2(at.Y - host.Y, at.X - host.X), 1, 0);
                        });
            }
            if (_game != Game.Wheel && Due(ref m.Die, 5400))
                Roll(host, h, at);
            if (_game is Game.Stakes or Game.AllIn && Due(ref m.Ball, 6200))
            {
                // the ball: shown first, down the line it will take
                host.World.StartNewTimer(700, (w, t) =>
                {
                    if (host.World == w && !(host as Enemy).Dead && at.World == w)
                        Strike.Fire(host, 6, Math.Atan2(at.Y - host.Y, at.X - host.X), 1, 0);
                });
                Strike.Mark(host, new Position(host.X, host.Y), 1.8, 700, House.Gold);
            }
            if (_game == Game.AllIn && Due(ref m.Arms, 260))
            {
                m.Turn += 0.21;
                Strike.Fire(host, 5, m.Turn, h.Few(2), Math.PI);
            }
        }

        private void Roll(Entity host, House h, Player at)
        {
            var (to, pips) = (new Position(at.X, at.Y), 1 + Random.Next(6));
            Strike.Mark(host, to, 1.7, DieMs, House.Gold);
            House.Fx(host.World, House.Die, to, 1.7f, host.Id, DieMs, House.Gold, pips);
            host.World.StartNewTimer(DieMs, (w, t) =>
            {
                if (host.World != w || (host as Enemy).Dead)
                    return;
                Strike.Land(w, host, to, 1.7, DieDamage, House.Gold);
                var n = h.Few(pips * 2);
                Strike.FireFrom(host, to.X, to.Y, 4, Random.Shared.NextDouble() * Math.PI, n, 2 * Math.PI / n);
            });
        }
    }
}

namespace WorldServer.logic.transitions
{
    // once the wheel is done with (behaviors.Roulette)
    internal class WheelTransition : Transition
    {
        private readonly bool _won;
        // `won`: when enough spins had a winner; else when the last ball has dropped without it
        public WheelTransition(string targetState, bool won) : base(targetState) => _won = won;

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            if (behaviors.House.Of(host.World) is not { } h)
                return false;
            if (_won)
                return behaviors.Roulette.Won(h) && h.Now >= h.BurnsUntil;
            var past = (state as int? ?? 0) + time.ElapsedMsDelta;
            state = past;
            return past >= 700 + behaviors.Roulette.Most * (behaviors.Roulette.SpinMs + behaviors.Roulette.RestMs);
        }
    }
}
