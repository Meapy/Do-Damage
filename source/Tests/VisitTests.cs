using Shared;
using Xunit;

namespace Tests
{
    public class VisitTests
    {
        private static VisitRules.Place Dungeon() => new VisitRules.Place { Kind = VisitRules.Kind.Instance, Name = "Snake Pit" };

        private static string Ask(VisitBook book, int visitor, int target, long now, out VisitBook.Request r) =>
            book.Ask(visitor, $"V{visitor}", target, $"T{target}", 1000, now, out r);

        [Fact]
        public void DungeonsAndTheArenaCanBeVisited()
        {
            Assert.Null(VisitRules.Refusal(Dungeon(), "Bob"));
        }

        [Theory]
        [InlineData(VisitRules.Kind.Nexus)]
        [InlineData(VisitRules.Kind.Realm)]
        [InlineData(VisitRules.Kind.Vault)]
        [InlineData(VisitRules.Kind.GuildHall)]
        [InlineData(VisitRules.Kind.Test)]
        [InlineData(VisitRules.Kind.Shared)]
        [InlineData(VisitRules.Kind.Gone)]
        public void OtherPlacesAreRefused(VisitRules.Kind kind)
        {
            var p = Dungeon();
            p.Kind = kind;
            Assert.NotNull(VisitRules.Refusal(p, "Bob"));
        }

        [Fact]
        public void TheGlassReachesRealmsButNotTheRest()
        {
            var p = new VisitRules.Place { Kind = VisitRules.Kind.Realm, Name = "Realm", BeenIn = true, Trips = 3, Allowed = 1 };
            Assert.Null(VisitRules.Refusal(p, "Bob", realm: true));
            p.Closed = true;
            Assert.Contains("closing", VisitRules.Refusal(p, "Bob", realm: true));
            p.Closed = false;
            p.Full = true;
            Assert.Contains("full", VisitRules.Refusal(p, "Bob", realm: true));
            p.Full = false;
            p.Same = true;
            Assert.Contains("already with", VisitRules.Refusal(p, "Bob", realm: true));
            // the rest as /visit
            var v = Dungeon();
            v.Kind = VisitRules.Kind.Vault;
            Assert.NotNull(VisitRules.Refusal(v, "Bob", realm: true));
            Assert.Null(VisitRules.Refusal(Dungeon(), "Bob", realm: true));
        }

        // a new player's own Sprite World (First Steps): refused as it's asked, by /visit, /summon,
        // /help and the Scrying Glass, not at its door
        [Fact]
        public void NobodyIsAskedIntoSomebodysOwnDungeon()
        {
            var p = Dungeon();
            p.Private = true;
            Assert.Contains("of their own", VisitRules.Refusal(p, "Bob"));
            Assert.Contains("of their own", VisitRules.Refusal(p, "Bob", realm: true));
            Assert.Contains("yours alone", VisitRules.Refusal(p, "Bob", summon: true));
        }

        // a Crucible climb once it has begun: nobody new, by /visit, /summon or /help (a summon
        // request is a help call's too), the Scrying Glass's Ask to join included
        [Fact]
        public void NoJoiningAClimbThatHasBegun()
        {
            var p = new VisitRules.Place { Kind = VisitRules.Kind.Instance, Name = "The Crucible", Begun = true };
            Assert.Contains("has begun", VisitRules.Refusal(p, "Bob"));
            Assert.Contains("has begun", VisitRules.Refusal(p, "Bob", summon: true));
            Assert.Contains("has begun", VisitRules.Refusal(p, "Bob", realm: true));
            p.Begun = false;
            Assert.Null(VisitRules.Refusal(p, "Bob"));
            Assert.Null(VisitRules.Refusal(p, "Bob", summon: true));
        }

        [Fact]
        public void NeverBackIntoAnInstanceYouveBeenIn()
        {
            var p = Dungeon();
            p.BeenIn = true;
            Assert.Contains("already been in", VisitRules.Refusal(p, "Bob"));
        }

        [Fact]
        public void FullSingleAndSameAreRefused()
        {
            var p = Dungeon();
            p.Full = true;
            Assert.Contains("full", VisitRules.Refusal(p, "Bob"));
            p = Dungeon();
            p.SinglePlayer = true;
            Assert.NotNull(VisitRules.Refusal(p, "Bob"));
            p = Dungeon();
            p.Same = true;
            Assert.Contains("already with", VisitRules.Refusal(p, "Bob"));
        }

        [Fact]
        public void OneRequestPerVisitorAndACooldown()
        {
            var book = new VisitBook();
            Assert.Null(Ask(book, 1, 2, 0, out var r));
            Assert.NotNull(r);
            Assert.Contains("already waiting", Ask(book, 1, 3, 1000, out _));
            // answered: still the cooldown before the next
            Assert.Same(r, book.Answer(2, r.Id, true, 2000));
            Assert.Contains("before asking again", Ask(book, 1, 3, 5000, out _));
            Assert.Null(Ask(book, 1, 3, VisitBook.CooldownMs, out _));
        }

        [Fact]
        public void HelpCallCanAskSeveralPlayersAndEachCanAccept()
        {
            var book = new VisitBook();
            Assert.Null(book.AskMany(1, "V1", new[] { (2, "T2"), (3, "T3") }, 1000, 0, out var requests, summon: true));
            Assert.Equal(2, requests.Count);
            Assert.All(requests, request => Assert.True(request.Summon));
            Assert.Contains("already waiting", Ask(book, 1, 4, 1000, out _));
            Assert.Contains("another request", Ask(book, 4, 2, 1000, out _));

            Assert.Same(requests[0], book.Answer(2, requests[0].Id, true, 1000));
            Assert.Same(requests[1], book.WaitingFor(3, 1000));
            Assert.True(book.Any);
        }

        [Fact]
        public void HelpCommandHasOneMinuteCooldownWithoutChangingOtherHelpCalls()
        {
            var book = new VisitBook();
            Assert.Null(book.AskMany(1, "V1", new[] { (2, "T2") }, 1000, 0, out _, summon: true, helpCall: true));
            Assert.Contains("Wait 30 s", book.AskMany(1, "V1", new[] { (3, "T3") }, 1000, 30000, out _, summon: true, helpCall: true));

            Assert.Null(book.AskMany(1, "V1", new[] { (3, "T3") }, 1000, 30000, out var otherRequests, summon: true));
            Assert.Same(otherRequests[0], book.Answer(3, otherRequests[0].Id, true, 31000));
            Assert.Contains("Wait 20 s", book.AskMany(1, "V1", new[] { (4, "T4") }, 1000, 40000, out _, summon: true, helpCall: true));
            Assert.Null(book.AskMany(1, "V1", new[] { (5, "T5") }, 1000, VisitBook.HelpCooldownMs, out _, summon: true, helpCall: true));
        }

        [Fact]
        public void HelpCommandCooldownAppliesWhenNoOneCanBeAsked()
        {
            var book = new VisitBook();
            Assert.Null(book.AskMany(1, "V1", System.Array.Empty<(int, string)>(), 1000, 0, out _, summon: true, helpCall: true));
            Assert.Contains("Wait 30 s", book.AskMany(1, "V1", System.Array.Empty<(int, string)>(), 1000, 30000, out _, summon: true, helpCall: true));
        }

        [Fact]
        public void TakingBackAHelpCallRemovesEveryRequest()
        {
            var book = new VisitBook();
            Assert.Null(book.AskMany(1, "V1", new[] { (2, "T2"), (3, "T3") }, 1000, 0, out _, summon: true));

            var withdrawn = book.WithdrawAll(1);

            Assert.Equal(2, withdrawn.Count);
            Assert.Null(book.WaitingFor(2, 1));
            Assert.Null(book.WaitingFor(3, 1));
            Assert.False(book.Any);
        }

        [Fact]
        public void APlayerIsAskedByOneAtATime()
        {
            var book = new VisitBook();
            Assert.Null(Ask(book, 1, 9, 0, out _));
            Assert.Contains("another request", Ask(book, 2, 9, 100, out _));
        }

        [Fact]
        public void ANoKeepsThatVisitorAwayForAWhile()
        {
            var book = new VisitBook();
            Ask(book, 1, 2, 0, out var r);
            Assert.Same(r, book.Answer(2, r.Id, false, 1000));
            Assert.Contains("said no", Ask(book, 1, 2, 1000 + VisitBook.CooldownMs, out _));
            Assert.Null(Ask(book, 1, 2, 1000 + VisitBook.DeclinedMs, out _));
        }

        [Fact]
        public void OnlyTheOneAskedCanAnswerAndOnlyOnce()
        {
            var book = new VisitBook();
            Ask(book, 1, 2, 0, out var r);
            Assert.Null(book.Answer(3, r.Id, true, 10));
            Assert.Same(r, book.Answer(2, r.Id, true, 10));
            Assert.Null(book.Answer(2, r.Id, true, 20));
            Assert.False(book.Any);
        }

        [Fact]
        public void ARequestTimesOutAsANoToldToBothSidesOnce()
        {
            var book = new VisitBook();
            Ask(book, 1, 2, 0, out var r);
            Assert.Empty(book.TakeTimedOut(2, VisitBook.TimeoutMs - 1));
            Assert.Null(book.Answer(2, r.Id, true, VisitBook.TimeoutMs));

            var target = book.TakeTimedOut(2, VisitBook.TimeoutMs + 100);
            Assert.Single(target);
            Assert.False(target[0].AsVisitor);
            Assert.Empty(book.TakeTimedOut(2, VisitBook.TimeoutMs + 200));
            var visitor = book.TakeTimedOut(1, VisitBook.TimeoutMs + 300);
            Assert.Single(visitor);
            Assert.True(visitor[0].AsVisitor);
            Assert.False(book.Any);
            Assert.Contains("said no", Ask(book, 1, 2, VisitBook.TimeoutMs + VisitBook.CooldownMs, out _));
        }

        [Theory]
        [InlineData(VisitRules.Kind.Nexus)]
        [InlineData(VisitRules.Kind.Realm)]
        [InlineData(VisitRules.Kind.Vault)]
        [InlineData(VisitRules.Kind.GuildHall)]
        [InlineData(VisitRules.Kind.Shared)]
        [InlineData(VisitRules.Kind.Gone)]
        public void SummonsOnlyIntoInstances(VisitRules.Kind kind)
        {
            var p = Dungeon();
            Assert.Null(VisitRules.Refusal(p, "Bob", summon: true));
            p.Kind = kind;
            Assert.NotNull(VisitRules.Refusal(p, "Bob", summon: true));
        }

        [Fact]
        public void NeverSummonedBackIntoAnInstanceTheyveBeenIn()
        {
            var p = Dungeon();
            p.BeenIn = true;
            Assert.Contains("can't bring them back", VisitRules.Refusal(p, "Bob", summon: true));
            p = Dungeon();
            p.Full = true;
            Assert.Contains("Your Snake Pit is full", VisitRules.Refusal(p, "Bob", summon: true));
        }

        [Fact]
        public void GildedPassAllowsASecondTripAndNoMore()
        {
            var p = Dungeon();
            p.Allowed = VisitRules.GildedTrips;
            p.Trips = 1;
            Assert.Null(VisitRules.Refusal(p, "Bob"));
            Assert.Null(VisitRules.Refusal(p, "Bob", summon: true));
            p.Trips = 2;
            Assert.Contains("already been in", VisitRules.Refusal(p, "Bob"));
            Assert.Contains("can't bring them back", VisitRules.Refusal(p, "Bob", summon: true));
            p.Allowed = VisitRules.Trips;
            p.Trips = 1;
            Assert.Contains("already been in", VisitRules.Refusal(p, "Bob"));
        }

        [Fact]
        public void SummonsShareTheVisitorsLimits()
        {
            var book = new VisitBook();
            Assert.Null(book.Ask(1, "V1", 2, "T2", 1000, 0, out var r, summon: true));
            Assert.True(r.Summon);
            Assert.Contains("already waiting", Ask(book, 1, 3, 100, out _));
            Assert.Contains("another request", Ask(book, 4, 2, 100, out _));
        }

        [Fact]
        public void YesAndNoFindTheRequestWaiting()
        {
            var book = new VisitBook();
            Assert.Null(book.WaitingFor(2, 0));
            Ask(book, 1, 2, 0, out var r);
            Assert.Same(r, book.WaitingFor(2, 10));
            Assert.Null(book.WaitingFor(1, 10));
            Assert.Null(book.WaitingFor(2, VisitBook.TimeoutMs));
        }

        [Fact]
        public void TakingBackFreesTheVisitor()
        {
            var book = new VisitBook();
            Ask(book, 1, 2, 0, out var r);
            Assert.Same(r, book.Withdraw(1));
            Assert.Null(book.Withdraw(1));
            Assert.Null(book.Answer(2, r.Id, true, 10));
            Assert.False(book.Any);
        }
        [Fact]
        public void BackIsGildedOnceADungeonAndApartFromTrips()
        {
            var p = Dungeon();
            Assert.Contains("Gilded", VisitRules.BackRefusal(p, gilded: false, used: false));
            Assert.Null(VisitRules.BackRefusal(p, gilded: true, used: false));
            Assert.Contains("once a dungeon", VisitRules.BackRefusal(p, gilded: true, used: true));
            // trips used up don't stop it
            p.Trips = 2;
            p.Allowed = VisitRules.GildedTrips;
            p.BeenIn = true;
            Assert.Null(VisitRules.BackRefusal(p, gilded: true, used: false));
            p.Same = true;
            Assert.Contains("already", VisitRules.BackRefusal(p, gilded: true, used: false));
        }

        [Theory]
        [InlineData(VisitRules.Kind.Gone)]
        [InlineData(VisitRules.Kind.Nexus)]
        [InlineData(VisitRules.Kind.Realm)]
        [InlineData(VisitRules.Kind.Shared)]
        public void BackOnlyReachesInstances(VisitRules.Kind kind)
        {
            var p = Dungeon();
            p.Kind = kind;
            Assert.NotNull(VisitRules.BackRefusal(p, gilded: true, used: false));
        }

        [Fact]
        public void BackRespectsBegunAndFull()
        {
            var p = Dungeon();
            p.Begun = true;
            Assert.Contains("begun", VisitRules.BackRefusal(p, gilded: true, used: false));
            p.Begun = false;
            p.Full = true;
            Assert.Contains("full", VisitRules.BackRefusal(p, gilded: true, used: false));
        }
    }
}
