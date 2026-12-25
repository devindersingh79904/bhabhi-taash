using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Randomness;
using Bhabhi.Core.Session;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    [TestFixture]
    public sealed class SessionTests
    {
        private static GameSession Session(string kinds, long seed)
        {
            SeatConfig[] seats = kinds.Select((k, i) => k == 'H' ? SeatConfig.Human("P" + i) : SeatConfig.Computer("B" + i, BotLevel.Medium)).ToArray();
            return new GameSession(new MatchSettings(kinds.Length), seats, new SeededRandomSource(seed));
        }

        private static void Drain(GameSession s)
        {
            while (s.TryNextEvent(out _)) { }
        }

        [TestCase("HBBB")]
        [TestCase("HHBB")]
        [TestCase("HBHBH")]
        [TestCase("HHHHHH")]
        public void SessionsFinishAndNeverShowTheWrongHand(string kinds)
        {
            bool shared = kinds.Count(k => k == 'H') > 1;
            int shields = 0;
            for (long seed = 0; seed < 100; seed++)
            {
                using GameSession s = Session(kinds, seed);
                for (int guard = 0; s.Phase != SessionPhase.Over; guard++)
                {
                    Assert.That(guard, Is.LessThan(20_000));
                    int turn = s.Engine.CurrentSeat;
                    if (shared && !s.Engine.IsOver && kinds[turn] == 'H') Assert.That(s.VisibleSeat, Is.EqualTo(turn).Or.EqualTo(-1));
                    if (!shared) Assert.That(s.VisibleSeat, Is.Zero);
                    switch (s.Phase)
                    {
                        case SessionPhase.Replaying: s.TryNextEvent(out _); break;
                        case SessionPhase.BotTurn: s.PlayBotTurn(); break;
                        case SessionPhase.PrivacyShield:
                            shields++;
                            Assert.That(s.VisibleSeat, Is.EqualTo(-1));
                            Assert.That(s.PlayCard(s.Engine.LegalCards(turn)[0]), Is.EqualTo(MoveError.NotYourTurn));
                            s.ConfirmShield();
                            break;
                        case SessionPhase.HumanTurn:
                            Assert.That(s.VisibleSeat, Is.EqualTo(turn));
                            Assert.That(s.PlayCard(s.Engine.LegalCards(turn)[0]), Is.EqualTo(MoveError.None));
                            break;
                    }
                }
            }
            Assert.That(shields > 0, Is.EqualTo(shared));
        }

        [Test]
        public void SecondTapBeforeAnimationsFinishIsIgnored()
        {
            using GameSession s = Session("HHHH", 1);
            s.ConfirmShield();
            Card ace = new Card(Suit.Spades, Rank.Ace);
            Assert.That(s.PlayCard(ace), Is.EqualTo(MoveError.None));
            Assert.That(s.PlayCard(ace), Is.EqualTo(MoveError.NotYourTurn));
            Assert.That(s.Engine.Trick, Has.Count.EqualTo(1));
        }

        [Test]
        public void ReturningToASharedPhoneShowsTheShieldAgain()
        {
            using GameSession s = Session("HHHH", 1);
            s.ConfirmShield();
            Assert.That(s.Phase, Is.EqualTo(SessionPhase.HumanTurn));
            s.HideHands();
            Assert.That(s.Phase, Is.EqualTo(SessionPhase.PrivacyShield));
            Assert.That(s.VisibleSeat, Is.EqualTo(-1));
        }

        [Test]
        public void LastHumanGetsOneHandoverShieldAndThenNoneUnlessThePhoneWasPutAway()
        {
            int turnsAlone = 0;
            for (long seed = 0; seed < 200; seed++)
            {
                using GameSession s = Session("HHBB", seed);
                int shieldsAlone = 0;
                while (s.Phase != SessionPhase.Over)
                {
                    bool alone = s.Engine.IsActive(0) != s.Engine.IsActive(1);
                    switch (s.Phase)
                    {
                        case SessionPhase.Replaying: s.TryNextEvent(out _); break;
                        case SessionPhase.BotTurn: s.PlayBotTurn(); break;
                        case SessionPhase.PrivacyShield:
                            if (alone) Assert.That(++shieldsAlone, Is.EqualTo(1), $"seed={seed}");
                            s.ConfirmShield();
                            break;
                        case SessionPhase.HumanTurn:
                            int me = s.Engine.CurrentSeat;
                            Assert.That(s.VisibleSeat, Is.EqualTo(me));
                            if (alone && ++turnsAlone % 3 == 0)
                            {
                                s.HideHands();
                                Assert.That((s.Phase, s.VisibleSeat), Is.EqualTo((SessionPhase.PrivacyShield, -1)));
                                s.ConfirmShield();
                            }
                            s.PlayCard(s.Engine.LegalCards(me)[0]);
                            break;
                    }
                }
            }
            Assert.That(turnsAlone, Is.GreaterThan(100));
        }

        [Test]
        public void OnlyTheLeftNeighbourCanBeTaken()
        {
            using GameSession s = Session("HHHH", 1);
            s.ConfirmShield();
            int me = s.Engine.CurrentSeat;
            Assert.That(s.ValidateTakeTarget((me + 1) % 4), Is.EqualTo(MoveError.None));
            Assert.That(s.ValidateTakeTarget((me + 2) % 4), Is.EqualTo(MoveError.NotLeftNeighbour));
        }

        [Test]
        public void ConcedingDropsAnimationsAndHappensOnce()
        {
            using GameSession s = Session("HBBB", 1);
            Assert.That(s.Concede(), Is.True);
            Assert.That(s.Phase, Is.EqualTo(SessionPhase.Over));
            Assert.That(s.Engine.Result.LoserSeat, Is.Zero);
            Assert.That(s.Concede(), Is.False);
        }

        [Test]
        public void SessionNeedsAHumanAndMatchingSeats()
        {
            Assert.Throws<ArgumentException>(() => Session("BBBB", 1));
            Assert.Throws<ArgumentException>(() => new GameSession(new MatchSettings(4), new[] { SeatConfig.Human("A") }, new SeededRandomSource(1)));
        }

        [Test]
        public void LeftNeighbourSitsOnTheLeftAndViewerAtTheBottom([Values(4, 5, 6)] int n, [Values(0, 3)] int viewer)
        {
            LayoutPoint me = SeatLayout.Seat(viewer, viewer, n, 100, 150);
            Assert.That((me.X, me.Y), Is.EqualTo((0f, 150f)));
            Assert.That(SeatLayout.Seat((viewer + 1) % n, viewer, n, 100, 150).X, Is.LessThan(-50));
        }

        // Half sizes in dp: seat 42x42, trick card 24x34. Trick cards may overlap slightly but must stay readable.
        [TestCase(SeatLayout.MinRadiusX, SeatLayout.MinRadiusY)]
        [TestCase(150, 210)]
        [TestCase(230, 300)]
        public void TrickCardsClearSeatsAndStayReadable(float rx, float ry)
        {
            foreach (int n in new[] { 4, 5, 6 })
            {
                LayoutPoint[] seats = Enumerable.Range(0, n).Select(i => SeatLayout.Seat(i, 0, n, rx, ry)).ToArray();
                LayoutPoint[] cards = Enumerable.Range(0, n).Select(i => SeatLayout.TrickCard(i, 0, n, rx, ry)).ToArray();
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        Assert.That(Overlap(cards[i], seats[j], 24 + 41.9f, 34 + 41.9f), Is.False, $"seat n={n} {i}/{j}");
                        if (i != j) Assert.That(Overlap(cards[i], cards[j], 40, 50), Is.False, $"card n={n} {i}/{j}");
                    }
                }
            }
        }

        [Test]
        public void LeavingSettlesTheMatchWhetherTheHumanIsPlayingOrSafe()
        {
            int conceded = 0, safe = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                foreach (bool leaveWhenSafe in new[] { false, true })
                {
                    var rng = new SeededRandomSource(seed);
                    var seats = new[] { SeatConfig.Human("A"), SeatConfig.Computer("B", BotLevel.Easy), SeatConfig.Computer("C", BotLevel.Easy), SeatConfig.Computer("D", BotLevel.Easy) };
                    using var session = new GameSession(new MatchSettings(4), seats, rng);
                    while (!session.Engine.IsOver && (session.Engine.IsActive(0) && leaveWhenSafe))
                    {
                        while (session.TryNextEvent(out _)) { }
                        if (session.Phase == SessionPhase.HumanTurn) session.PlayCard(session.Engine.LegalCards(0)[0]);
                        else session.PlayBotTurn();
                    }
                    bool wasSafe = !session.Engine.IsOver && !session.Engine.IsActive(0);
                    session.Leave();
                    Assert.That(session.Phase, Is.EqualTo(SessionPhase.Over));
                    if (wasSafe)
                    {
                        safe++;
                        Assert.That(session.Engine.Result.EscapeOrder, Does.Contain(0));
                    }
                    else if (!leaveWhenSafe)
                    {
                        conceded++;
                        Assert.That((session.Engine.Result.LoserSeat, session.Engine.Result.Reason), Is.EqualTo((0, EndReason.Conceded)));
                    }
                }
            }
            Assert.That((conceded, safe > 5), Is.EqualTo((40, true)));
        }

        /// <summary>The human plays their highest card, which often leaves a two for last.</summary>
        private static void PlayHigh(GameSession s) => s.PlayCard(s.Engine.LegalCards(s.Engine.CurrentSeat).OrderByDescending(c => c.RankValue).First());

        [TestCase("HBBB", true)]
        [TestCase("HBBBBB", false)]
        [TestCase("HHBB", true)]
        public void AHumanWhoCannotLoseNeverLosesAndMayEndAtOnce(string kinds, bool end)
        {
            int sure = 0;
            for (long seed = 0; seed < 400; seed++)
            {
                using GameSession s = Session(kinds, seed);
                int safeSeat = -1;
                while (s.Phase != SessionPhase.Over)
                {
                    Drain(s);
                    if (s.HumanCannotLose && safeSeat < 0)
                    {
                        sure++;
                        safeSeat = Enumerable.Range(0, kinds.Length).Single(i => kinds[i] == 'H' && s.Engine.IsActive(i));
                        Assert.That(s.LeavingConcedes, Is.False);
                        if (end) s.Leave();
                    }
                    if (s.Phase == SessionPhase.PrivacyShield) s.ConfirmShield();
                    if (s.Phase == SessionPhase.HumanTurn) PlayHigh(s);
                    else if (s.Phase == SessionPhase.BotTurn) s.PlayBotTurn();
                }
                if (safeSeat < 0) continue;
                Assert.That((s.Engine.Result.Reason == EndReason.Conceded, s.Engine.Result.EscapeOrder.Contains(safeSeat)), Is.EqualTo((false, true)), $"seed {seed}");
                Assert.That(s.Engine.Result.LoserSeat, Is.Not.EqualTo(safeSeat));
            }
            Assert.That(sure, Is.GreaterThan(10));
        }

        [TestCase("HBBB", true)]
        [TestCase("HBBBBB", false)]
        [TestCase("HHBB", true)]
        public void AHumanWhoCannotWinAlwaysLosesAndMayEndAtOnceWithoutConceding(string kinds, bool end)
        {
            int sure = 0;
            for (long seed = 0; seed < 400; seed++)
            {
                using GameSession s = Session(kinds, seed);
                int lost = -1;
                while (s.Phase != SessionPhase.Over)
                {
                    Drain(s);
                    if (s.HumanCannotWin && lost < 0)
                    {
                        sure++;
                        lost = Enumerable.Range(0, kinds.Length).Single(i => kinds[i] == 'H' && s.Engine.IsActive(i));
                        Assert.That((s.LeavingConcedes, s.HumanCannotLose), Is.EqualTo((false, false)));
                        if (end) s.Leave();
                    }
                    if (s.Phase == SessionPhase.PrivacyShield) s.ConfirmShield();
                    // The lowest card first, so the high ones stay and the human often loses.
                    if (s.Phase == SessionPhase.HumanTurn) s.PlayCard(s.Engine.LegalCards(s.Engine.CurrentSeat).OrderBy(c => c.RankValue).ThenBy(_ => seed % 3).First());
                    else if (s.Phase == SessionPhase.BotTurn) s.PlayBotTurn();
                }
                if (lost >= 0) Assert.That((s.Engine.Result.LoserSeat, s.Engine.Result.Reason == EndReason.Conceded), Is.EqualTo((lost, false)), $"seed {seed}");
            }
            Assert.That(sure, Is.GreaterThan(10));
        }

        [TestCase("HBBB")]
        [TestCase("HHBBB")]
        public void TheHintIsAlwaysAllowedAndChangesNothing(string kinds)
        {
            int only = 0, watching = 0;
            for (long seed = 0; seed < 60; seed++)
            {
                using GameSession s = Session(kinds, seed);
                while (s.Phase != SessionPhase.Over)
                {
                    Drain(s);
                    bool humans = Enumerable.Range(0, kinds.Length).Any(i => kinds[i] == 'H' && s.Engine.IsActive(i));
                    Assert.That(s.OnlyBotsLeft, Is.EqualTo(!humans && !s.Engine.IsOver));
                    if (s.OnlyBotsLeft) watching++;
                    if (s.Phase == SessionPhase.PrivacyShield)
                    {
                        Assert.That((s.Suggest(), s.OnlyMove()), Is.EqualTo(((Card?)null, (Card?)null)), "nothing before the phone was handed over");
                        s.ConfirmShield();
                    }
                    if (s.Phase == SessionPhase.HumanTurn)
                    {
                        int seat = s.Engine.CurrentSeat;
                        Card[] before = s.Engine.HandOf(seat).ToArray();
                        Card hint = s.Suggest().Value;
                        Assert.That((s.Suggest(), s.Engine.ValidatePlay(seat, hint)), Is.EqualTo(((Card?)hint, MoveError.None)));
                        Assert.That(s.Engine.HandOf(seat), Is.EqualTo(before));
                        if (s.OnlyMove() is Card move)
                        {
                            only++;
                            Assert.That(s.Engine.LegalCards(seat), Is.EqualTo(new[] { move }));
                            Assert.That(s.Engine.ValidateTakeFromLeft(seat), Is.Not.EqualTo(MoveError.None), "taking from the left is a choice too");
                        }
                        s.PlayCard(hint);
                    }
                    else if (s.Phase == SessionPhase.BotTurn) s.PlayBotTurn();
                }
            }
            Assert.That((only > 20, watching > 20), Is.EqualTo((true, true)));
        }

        private static bool Overlap(LayoutPoint a, LayoutPoint b, float w, float h) => Math.Abs(a.X - b.X) < w && Math.Abs(a.Y - b.Y) < h;

        [Test]
        public void EveryHandCardKeepsATappableStrip([Values(328f, 358f, 760f)] float width, [Values(2, 3, 6)] int maxRows)
        {
            for (int count = 1; count <= 48; count++)
            {
                HandLayout layout = HandLayout.For(count, width, maxRows);
                Assert.That(layout.Rows, Is.LessThanOrEqualTo(maxRows));
                if (layout.Rows < maxRows) Assert.That(layout.Width, Is.LessThanOrEqualTo(width + 0.01), "it scrolls only when no more rows are allowed");
                Assert.That(layout.Positions.Max(p => p.Y) + HandLayout.CardHeight, Is.EqualTo(HandLayout.HeightOf(layout.Rows)));
                Assert.That(layout.Positions, Has.Count.EqualTo(count));
                foreach (IGrouping<float, LayoutPoint> row in layout.Positions.GroupBy(p => p.Y))
                {
                    List<float> xs = row.Select(p => p.X).ToList();
                    for (int i = 1; i < xs.Count; i++) Assert.That(xs[i] - xs[i - 1], Is.GreaterThanOrEqualTo(48).Within(0.01));
                    Assert.That(xs[0], Is.GreaterThanOrEqualTo(0));
                    Assert.That(xs[^1] + HandLayout.CardWidth, Is.LessThanOrEqualTo(layout.Width + 0.01));
                }
            }
        }

        [Test]
        public void HandIsSortedBySuitThenHighToLow()
        {
            var cards = new[] { new Card(Suit.Clubs, Rank.Ace), new Card(Suit.Spades, Rank.Two), new Card(Suit.Spades, Rank.King), new Card(Suit.Hearts, Rank.Ten) };
            Assert.That(HandLayout.Sort(cards).Select(c => c.ToDisplayString()), Is.EqualTo(new[] { "KS", "2S", "10H", "AC" }));
        }
    }
}
