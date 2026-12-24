using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Logging;
using Bhabhi.Core.Randomness;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    [TestFixture]
    public sealed class MatchEngineTests
    {
        private static Card C(string s) => new Card(
            (Suit)"SHDC".IndexOf(s[^1]),
            (Rank)("23456789TJQKA".IndexOf(s[0]) + 2));

        private static Card[] Cs(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(C).ToArray();

        /// <summary>Hands separated by '|'. Defaults to mid-match (trick 2+).</summary>
        private static MatchEngine Game(string hands, int leader = 0, string waste = "", int completed = 5, LastCardMode mode = LastCardMode.WasteDraw, bool take = true, bool protect = true, bool strict = true, long seed = 1, IScoreLogger log = null)
        {
            List<Card[]> h = hands.Split('|').Select(Cs).ToList();
            return new MatchEngine(new MatchSettings(h.Count, 0, protect, strict, mode, take), new SeededRandomSource(seed), log, h, leader, Cs(waste), completed);
        }

        private static void Play(MatchEngine g, params string[] cards)
        {
            foreach (string c in cards) Assert.That(g.Play(g.CurrentSeat, C(c)), Is.EqualTo(MoveError.None), c);
        }

        [Test]
        public void NewMatchOpensWithOnlyAceOfSpadesLegal([Values(4, 5, 6)] int n)
        {
            var g = new MatchEngine(new MatchSettings(n), new SeededRandomSource(9));
            Assert.That(g.LegalCards(g.CurrentSeat), Is.EqualTo(Cs("AS")));
        }

        [Test]
        public void NonStrictOpenerMayLeadAnything()
        {
            MatchEngine g = Game("AS 2H|3S 3H|4S 4H|5S 5H", completed: 0, strict: false);
            Assert.That(g.LegalCards(0), Has.Count.EqualTo(2));
        }

        [Test]
        public void MustFollowSuitAndRejectionChangesNothing()
        {
            MatchEngine g = Game("5H 2C|6H 3C|7H 4C|8H 5C");
            Play(g, "5H");
            Assert.That(g.Play(1, C("3C")), Is.EqualTo(MoveError.MustFollowSuit));
            Assert.That(g.Play(2, C("7H")), Is.EqualTo(MoveError.NotYourTurn));
            Assert.That(g.Play(1, C("AD")), Is.EqualTo(MoveError.CardNotInHand));
            Assert.That(g.CurrentSeat, Is.EqualTo(1));
            Assert.That(g.HandOf(1), Has.Count.EqualTo(2));
        }

        [Test]
        public void CleanTrickGoesToWasteAndHighestLeads()
        {
            MatchEngine g = Game("5H 2C|KH 3C|7H 4C|8H 5C");
            Play(g, "5H", "KH", "7H", "8H");
            Assert.That(g.WasteCount, Is.EqualTo(4));
            Assert.That(g.CurrentSeat, Is.EqualTo(1));
            Assert.That(g.AwaitingLead);
        }

        [Test]
        public void ThullaStopsTrickAndHighestSoFarPicksUp()
        {
            MatchEngine g = Game("5H 2C|KH 3C|7D 4C|AH 5C");
            Play(g, "5H", "KH", "7D");
            Assert.That(g.HandOf(1), Is.EquivalentTo(Cs("3C 5H KH 7D")));
            Assert.That(g.HandOf(3), Has.Count.EqualTo(2), "later seat never plays");
            Assert.That(g.CurrentSeat, Is.EqualTo(1));
        }

        [Test]
        public void ProtectedFirstTrickIgnoresThulla()
        {
            MatchEngine g = Game("2C|AS 2H|3D 3H|4S 4H", completed: 0);
            Play(g, "AS", "3D", "4S", "2C");
            Assert.That(g.WasteCount, Is.EqualTo(4));
            Assert.That(g.CurrentSeat, Is.EqualTo(1));
        }

        [Test]
        public void UnprotectedFirstTrickAllowsThulla()
        {
            MatchEngine g = Game("2C 5C|AS 2H|3D 3H|4S 4H", completed: 0, protect: false);
            Play(g, "AS", "3D");
            Assert.That(g.HandOf(1), Is.EquivalentTo(Cs("AS 2H 3D")));
        }

        [Test]
        public void LeaderOnLastCardWhoIsThullaedDoesNotEscape()
        {
            MatchEngine g = Game("AH|3C 4C|7D 4D|8H 5C");
            Play(g, "AH", "3C");
            Assert.That(g.IsActive(0));
            Assert.That(g.HandOf(0), Is.EquivalentTo(Cs("AH 3C")));
        }

        [Test]
        public void SimultaneousExitsAreRankedClockwiseFromPowerHolder()
        {
            MatchEngine g = Game("5H|KH 3C|7H|8H 5C");
            Play(g, "5H", "KH", "7H", "8H");
            Assert.That(g.EscapeOrder, Is.EqualTo(new[] { 2, 0 }));
        }

        [Test]
        public void LastCardWinnerDrawsFromPriorWasteOnlyAndMustLeadIt()
        {
            MatchEngine g = Game("AH|3H 3C|7H 4C|8H 5C", waste: "2D");
            Play(g, "AH", "3H", "7H", "8H");
            Assert.That(g.HandOf(0), Is.EqualTo(Cs("2D")));
            Assert.That(g.WasteCount, Is.EqualTo(4));
            Assert.That(g.CurrentSeat, Is.EqualTo(0));
            Assert.That(g.ValidateTakeFromLeft(0), Is.EqualTo(MoveError.MustLeadDrawnCard));
        }

        [Test]
        public void EmptyWasteFallsBackToLeftNeighbour()
        {
            MatchEngine g = Game("AH|3H 3C|7H 4C|8H 5C");
            Play(g, "AH", "3H", "7H", "8H");
            Assert.That(g.HandOf(0), Is.EqualTo(Cs("3C")));
            Assert.That(g.EscapeOrder, Is.EqualTo(new[] { 1 }), "neighbour gave up their only card");
        }

        [Test]
        public void NeighbourModeIgnoresWaste()
        {
            MatchEngine g = Game("AH|3H 3C 9C|7H 4C|8H 5C", waste: "2D", mode: LastCardMode.NeighborDraw);
            Play(g, "AH", "3H", "7H", "8H");
            Assert.That(g.HandOf(1), Has.Count.EqualTo(1));
            Assert.That(g.WasteCount, Is.EqualTo(5));
        }

        [Test]
        public void FreeEscapeModePassesLeadClockwise()
        {
            MatchEngine g = Game("AH|3H 3C|7H 4C|8H 5C", waste: "2D", mode: LastCardMode.FreeEscape);
            Play(g, "AH", "3H", "7H", "8H");
            Assert.That(g.EscapeOrder, Is.EqualTo(new[] { 0 }));
            Assert.That(g.CurrentSeat, Is.EqualTo(1));
        }

        [Test]
        public void EveryoneEmptyTogetherMeansPowerHolderLoses()
        {
            MatchEngine g = Game("5H|AH|7H|8H", waste: "2D");
            Play(g, "5H", "AH", "7H", "8H");
            Assert.That(g.Result.LoserSeat, Is.EqualTo(1));
            Assert.That(g.Result.Reason, Is.EqualTo(EndReason.SimultaneousEmpty));
        }

        // Seats 2 and 3 go safe on the first trick, leaving a two-player endgame where seat 0 leads a drawn 9D.
        [Test]
        public void ThullaOnDrawnLeadWithTwoLeftLosesImmediately()
        {
            MatchEngine g = Game("AH|3H 3C 4C|7H|8H", waste: "9D");
            Play(g, "AH", "3H", "7H", "8H", "9D", "3C");
            Assert.That(g.Result.LoserSeat, Is.EqualTo(0));
            Assert.That(g.Result.Reason, Is.EqualTo(EndReason.ThullaOnDrawnLead));
            Assert.That(g.Result.EscapeOrder, Has.Count.EqualTo(3));
        }

        [Test]
        public void HigherReplyToDrawnLeadLetsTheLeaderEscape()
        {
            MatchEngine g = Game("AH|3H KD 4C|7H|8H", waste: "9D");
            Play(g, "AH", "3H", "7H", "8H", "9D", "KD");
            Assert.That(g.Result.LoserSeat, Is.EqualTo(1));
            Assert.That(g.Result.Reason, Is.EqualTo(EndReason.LastPlayerHolding));
        }

        [Test]
        public void FreeEscapeStillDrawsWhenOneOpponentIsLeft()
        {
            MatchEngine g = Game("AH|3H 3C 4C|7H|8H", waste: "9D", mode: LastCardMode.FreeEscape);
            Play(g, "AH", "3H", "7H", "8H");
            Assert.That(g.IsOver, Is.False);
            Assert.That(g.HandOf(0), Is.EqualTo(Cs("9D")));
            Assert.That(g.CurrentSeat, Is.EqualTo(0));
        }

        [TestCase("AH|3H 3D 4C|7H 4D 6C|8H 5D 7C", "3D 4D 5D")]
        [TestCase("AH|3H 3D 4C|7H|8H", "3D")]
        public void DrawnLeadThatWinsAgainDrawsAgain(string hands, string replies)
        {
            MatchEngine g = Game(hands, waste: "9D");
            Play(g, "AH", "3H", "7H", "8H", "9D");
            Play(g, replies.Split(' '));
            Assert.That(g.IsOver, Is.False);
            Assert.That(g.CurrentSeat, Is.EqualTo(0));
            Assert.That(g.HandOf(0), Has.Count.EqualTo(1));
            Assert.That(Cs("AH 3H 7H 8H"), Does.Contain(g.HandOf(0)[0]), "the trick just played is excluded");
        }

        [Test]
        public void LowerLastReplyToDrawnLeadMakesTheLeaderLose()
        {
            MatchEngine g = Game("AH|3H 3D|7H|8H", waste: "9D");
            Play(g, "AH", "3H", "7H", "8H", "9D", "3D");
            Assert.That(g.Result.LoserSeat, Is.EqualTo(0));
        }

        [Test]
        public void ThullaOnDrawnLeadWithMoreThanTwoLeftIsANormalPickup()
        {
            MatchEngine g = Game("AH|3H 3C 4C|7H 4S 5S|8H 5D 6D", waste: "9D");
            Play(g, "AH", "3H", "7H", "8H", "9D", "3C");
            Assert.That(g.IsOver, Is.False);
            Assert.That(g.HandOf(0), Is.EquivalentTo(Cs("9D 3C")));
            Assert.That(g.CurrentSeat, Is.EqualTo(0));
        }

        [Test]
        public void TakeFromLeftMovesWholeHandAndNeighbourIsSafe()
        {
            MatchEngine g = Game("5H|6H 3C|7H 4C|8H 5C");
            Assert.That(g.TakeFromLeft(0), Is.EqualTo(MoveError.None));
            Assert.That(g.HandOf(0), Is.EquivalentTo(Cs("5H 6H 3C")));
            Assert.That(g.EscapeOrder, Is.EqualTo(new[] { 1 }));
            Assert.That(g.CurrentSeat, Is.EqualTo(0));
            Assert.That(g.TakeFromLeft(0), Is.EqualTo(MoveError.None), "skips the safe seat");
            Assert.That(g.EscapeOrder, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(g.TakeFromLeft(0), Is.EqualTo(MoveError.TakeBlockedForLastTwo));
        }

        [Test]
        public void TakeFromLeftRejectedOutsideItsWindow()
        {
            MatchEngine g = Game("5H 2C|6H 3C|7H 4C|8H 5C");
            Assert.That(g.TakeFromLeft(1), Is.EqualTo(MoveError.NotYourTurn));
            Play(g, "5H");
            Assert.That(g.TakeFromLeft(1), Is.EqualTo(MoveError.TakeOnlyBeforeLead));
            Assert.That(Game("5H|6H|7H|8H", take: false).TakeFromLeft(0), Is.EqualTo(MoveError.TakeDisabled));
        }

        [Test]
        public void ConcedeEndsTheMatchOnceAndBlocksFurtherMoves()
        {
            MatchEngine g = Game("5H 2C|6H 3C|7H 4C|8H 5C");
            Assert.That(g.Concede(2), Is.EqualTo(MoveError.None));
            Assert.That(g.Result.Reason, Is.EqualTo(EndReason.Conceded));
            Assert.That(new[] { 0, 1, 2, 3 }.Select(g.Result.PointsFor), Is.EqualTo(new[] { 2, 2, 1, 2 }));
            Assert.That(g.Play(0, C("5H")), Is.EqualTo(MoveError.MatchOver));
            Assert.That(g.Concede(0), Is.EqualTo(MoveError.MatchOver));
        }

        [Test]
        public void PointsFallByOnePerPlaceAndAreNeverZero()
        {
            var r = new MatchResult(5, EndReason.LastPlayerHolding, new[] { 4, 3, 2, 1, 0 }, 9, 6);
            Assert.That(new[] { 4, 3, 2, 1, 0, 5 }.Select(r.PointsFor), Is.EqualTo(new[] { 6, 5, 4, 3, 2, 1 }));
        }

        [TestCase("2D", GameEventKind.DrewFromWaste, "2D")]
        [TestCase("", GameEventKind.DrewFromNeighbor, "3C")]
        public void PrivateDrawsAreHiddenFromEventsAndLogs(string waste, GameEventKind kind, string drawn)
        {
            using var output = new StringWriter();
            MatchEngine g = Game("AH|3H 3C|7H 4C|8H 5C", waste: waste, log: new SimpleConsoleLogger(output));
            var events = new List<GameEvent>();
            g.EventRaised += events.Add;
            Play(g, "AH", "3H", "7H", "8H");
            Assert.That(g.HandOf(0), Is.EqualTo(Cs(drawn)));
            Assert.That(events.Single(e => e.Kind == kind).Cards, Is.Empty);
            Assert.That(output.ToString(), Does.Contain("last-card draw").And.Not.Contain(C(drawn).ToDisplayString()));
        }

        [Test]
        public void TakeFromLeftHidesTheCards()
        {
            MatchEngine g = Game("5H|6H 3C|7H 4C|8H 5C");
            var events = new List<GameEvent>();
            g.EventRaised += events.Add;
            g.TakeFromLeft(0);
            GameEvent take = events.Single(e => e.Kind == GameEventKind.TookFromLeft);
            Assert.That(take.Cards, Is.Empty);
            Assert.That(take.Count, Is.EqualTo(2));
        }

        [Test]
        public void DrawnCardIsRandom()
        {
            var drawn = new HashSet<Card>();
            for (long seed = 0; seed < 60; seed++)
            {
                MatchEngine g = Game("AH|3H 3C|7H 4C|8H 5C", waste: "2D 9D QS", seed: seed);
                Play(g, "AH", "3H", "7H", "8H");
                drawn.Add(g.HandOf(0)[0]);
            }
            Assert.That(drawn, Is.EquivalentTo(Cs("2D 9D QS")));
        }

        [Test]
        public void CommandsFromInsideAListenerAreRejected()
        {
            MatchEngine g = Game("5H 6H|KH 3C|7H 4C|8H 5C");
            var errors = new List<MoveError>();
            g.EventRaised += e =>
            {
                errors.Add(g.Play(g.CurrentSeat, g.LegalCards(g.CurrentSeat)[0]));
                errors.Add(g.TakeFromLeft(g.CurrentSeat));
                errors.Add(g.Concede(0));
            };
            Play(g, "5H", "KH", "7H", "8H");
            Assert.That(errors, Is.Not.Empty.And.All.EqualTo(MoveError.Busy));
            Assert.That(g.WasteCount, Is.EqualTo(4));
        }

        [Test]
        public void ListenersSeeSettledStateInOrder()
        {
            MatchEngine g = Game("5H 2C|KH 3C|7H 4C|8H 5C");
            var first = new List<GameEventKind>();
            var second = new List<GameEventKind>();
            g.EventRaised += e => { first.Add(e.Kind); if (e.Kind == GameEventKind.TrickClean) Assert.That((g.WasteCount, g.CurrentSeat), Is.EqualTo((4, 1))); };
            g.EventRaised += e => second.Add(e.Kind);
            Play(g, "5H", "KH", "7H", "8H");
            Assert.That(first.TakeLast(3), Is.EqualTo(new[] { GameEventKind.CardPlayed, GameEventKind.TrickClean, GameEventKind.TurnChanged }));
            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void ThrowingListenerDoesNotDamageTheMatchOrOtherListeners()
        {
            MatchEngine g = Game("5H 2C|KH 3C|7H 4C|8H 5C");
            int delivered = 0;
            g.EventRaised += e => { if (e.Kind == GameEventKind.TrickClean) throw new InvalidOperationException(); };
            g.EventRaised += _ => delivered++;
            Play(g, "5H", "KH", "7H");
            delivered = 0;
            Assert.Throws<InvalidOperationException>(() => g.Play(3, C("8H")));
            Assert.That((g.WasteCount, g.CurrentSeat, delivered), Is.EqualTo((4, 1, 3)));
            Play(g, "3C");
        }

        private sealed class BrokenLogger : IScoreLogger
        {
            public void Write(LogLevel level, string message, string filePath = "", int lineNumber = 0) => throw new IOException();
        }

        [Test]
        public void ThrowingLoggerDoesNotDamageTheMatch()
        {
            MatchEngine g = Game("5H 2C|KH 3C|7H 4C|8H 5C", log: new BrokenLogger());
            Play(g, "5H", "KH", "7H");
            Assert.Throws<IOException>(() => g.Play(3, C("8H")));
            Assert.That((g.WasteCount, g.CurrentSeat), Is.EqualTo((4, 1)));
        }

        [Test]
        public void ExposedCollectionsCannotBeModified()
        {
            MatchEngine g = Game("5H 2C|KH 3C|7H 4C|8H 5C");
            Assert.That(g.HandOf(0), Is.Not.InstanceOf<List<Card>>());
            Assert.That(g.Trick, Is.Not.InstanceOf<List<PlayedCard>>());
            Assert.That(g.EscapeOrder, Is.Not.InstanceOf<List<int>>());
        }

        [Test]
        public void RandomLegalMatchesAlwaysEndWithOneLoser([Values(4, 5, 6)] int n, [Values] LastCardMode mode)
        {
            int capped = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                var rng = new SeededRandomSource(seed);
                var g = new MatchEngine(new MatchSettings(n, seed % n, lastCardMode: mode), rng);
                while (!g.IsOver)
                {
                    IReadOnlyList<Card> legal = g.LegalCards(g.CurrentSeat);
                    Assert.That(legal, Is.Not.Empty, $"stuck seed={seed}");
                    g.Play(g.CurrentSeat, legal[rng.NextNonNegativeBelow(legal.Count)]);
                }
                Assert.That(g.Result.EscapeOrder.Append(g.Result.LoserSeat).Distinct().Count(), Is.LessThanOrEqualTo(n));
                if (g.Result.Reason == EndReason.TrickCap) capped++;
                else Assert.That(g.Result.EscapeOrder, Has.Count.EqualTo(n - 1), $"seed={seed}");
            }
            TestContext.Out.WriteLine($"n={n} mode={mode} capped={capped}/400");
            Assert.That(capped, Is.Zero);
        }
    }
}
