using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Randomness;
using Bhabhi.Core.Session;
using Bhabhi.Persistence;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    [TestFixture]
    public sealed class SavedMatchTests
    {
        private static SeatConfig[] Seats(string kinds) =>
            kinds.Select((k, i) => k == 'H' ? SeatConfig.Human("P" + i) : SeatConfig.Computer("B" + i, (BotLevel)(i % 3))).ToArray();

        private static SavedMatch ThroughFile(SavedMatch match)
        {
            var data = new SaveData { Match = match };
            data.Profile.Score(ScoreMode.Offline).Points = 7;
            Assert.That(SaveCodec.TryDecode(SaveCodec.Encode(data), out SaveData loaded), Is.True);
            Assert.That(loaded.Profile.Score(ScoreMode.Offline).Points, Is.EqualTo(7));
            Assert.That(loaded.Match, Is.Not.Null);
            return loaded.Match;
        }

        private static GameSession Resume(SavedMatch saved, long seed = 99)
        {
            Assert.That(GameSession.TryResume(saved, saved.Seats, new SeededRandomSource(seed), null, out GameSession session), Is.True);
            return session;
        }

        /// <summary>Everything that decides how the match goes on, including what the bots know.</summary>
        private static string State(GameSession s)
        {
            MatchEngine e = s.Engine;
            IEnumerable<int> seats = Enumerable.Range(0, s.Seats.Count);
            string Cards(IEnumerable<Card> cards) => string.Join(" ", cards.Select(c => c.ToDisplayString()));
            string Known(int seat) => Cards(s.Memory.KnownCards(seat).OrderBy(c => c)) + string.Concat(Enumerable.Range(0, 4).Select(v => s.Memory.IsKnownVoid(seat, (Suit)v) ? "1" : "0"));
            return string.Join("\n",
                string.Join("|", seats.Select(i => Cards(e.HandOf(i)))),
                string.Join("|", e.Trick.Select(p => p.Seat + p.Card.ToDisplayString())),
                Cards(e.Waste), string.Join(",", e.EscapeOrder),
                $"{e.CurrentSeat} {e.TrickNumber} {e.IsOver} {e.Result?.LoserSeat} {e.Result?.Reason} {e.ValidateTakeFromLeft(e.CurrentSeat)}",
                string.Join("|", seats.Select(Known)),
                Cards(Enumerable.Range(0, 4).SelectMany(v => Enumerable.Range(2, 13).Select(r => new Card((Suit)v, (Rank)r))).Where(s.Memory.IsDiscarded)),
                string.Join("|", s.Seats.Select(c => c.Name + c.Bot)));
        }

        private static void Step(GameSession s, IRandomSource choice)
        {
            while (s.TryNextEvent(out _)) { }
            if (s.Phase == SessionPhase.PrivacyShield) s.ConfirmShield();
            if (s.Phase == SessionPhase.BotTurn) s.PlayBotTurn();
            else if (s.Phase == SessionPhase.HumanTurn)
            {
                IReadOnlyList<Card> legal = s.Engine.LegalCards(s.Engine.CurrentSeat);
                bool take = choice.NextNonNegativeBelow(12) == 0 && s.TakeFromLeft() == MoveError.None;
                if (!take) Assert.That(s.PlayCard(legal[choice.NextNonNegativeBelow(legal.Count)]), Is.EqualTo(MoveError.None));
            }
        }

        [Test]
        public void EveryMomentOfAMatchComesBackExactly(
            [Values("HBBB", "HHBBB", "HBHBHB")] string kinds, [Values] LastCardMode mode)
        {
            int draws = 0, takes = 0;
            for (long seed = 0; seed < 25; seed++)
            {
                var settings = new MatchSettings(kinds.Length, (int)(seed % kinds.Length), seed % 2 == 0, seed % 3 != 0, mode);
                using var s = new GameSession(settings, Seats(kinds), new SeededRandomSource(seed));
                var choice = new SeededRandomSource(seed + 1000);
                while (true)
                {
                    using (GameSession back = Resume(ThroughFile(s.Save(12))))
                    {
                        Assert.That(State(back), Is.EqualTo(State(s)), $"{kinds} seed {seed} trick {s.Engine.TrickNumber}");
                        Assert.That(back.TryNextEvent(out _), Is.False, "nothing old is shown again");
                        Assert.That(back.HasStarted, Is.EqualTo(s.HasStarted));
                    }
                    if (s.Engine.IsOver) break;
                    Step(s, choice);
                }
                draws += s.Save(0).Draws.Count;
                takes += s.Save(0).Moves.Count(m => m == null);
            }
            if (mode != LastCardMode.FreeEscape) Assert.That(draws, Is.Positive, "last-chance draws were covered");
            Assert.That(takes, Is.Positive, "take-from-left was covered");
        }

        [Test]
        public void AResumedMatchCanBeSavedAgainAndFinished()
        {
            for (long seed = 0; seed < 50; seed++)
            {
                GameSession s = new GameSession(new MatchSettings(4), Seats("HBBB"), new SeededRandomSource(seed));
                var choice = new SeededRandomSource(seed);
                for (int guard = 0; !s.Engine.IsOver; guard++)
                {
                    Assert.That(guard, Is.LessThan(20_000));
                    Step(s, choice);
                    if (guard % 7 != 0) continue;
                    GameSession next = Resume(ThroughFile(s.Save(guard)), seed + guard);
                    s.Dispose();
                    s = next;
                }
                s.Dispose();
            }
        }

        [Test]
        public void ClosingTheAppCannotChangeADrawnCard()
        {
            for (long seed = 0; seed < 200; seed++)
            {
                using var s = new GameSession(new MatchSettings(4), Seats("HBBB"), new SeededRandomSource(seed));
                var choice = new SeededRandomSource(seed);
                while (!s.Engine.IsOver && s.Save(0).Draws.Count == 0) Step(s, choice);
                if (s.Save(0).Draws.Count == 0) continue;
                string[] tries = Enumerable.Range(0, 20).Select(i => { using GameSession back = Resume(s.Save(0), i); return State(back); }).Distinct().ToArray();
                Assert.That(tries, Is.EqualTo(new[] { State(s) }));
                return;
            }
            Assert.Fail("no draw happened");
        }

        [Test]
        public void EveryMoveIsReportedOnceAndRefusedMovesAreNot()
        {
            using var s = new GameSession(new MatchSettings(4), Seats("HBBB"), new SeededRandomSource(1));
            int moved = 0;
            s.Moved += () => moved++;
            var choice = new SeededRandomSource(1);
            while (!s.Engine.IsOver)
            {
                while (s.TryNextEvent(out _)) { }
                int before = moved;
                if (s.Phase == SessionPhase.HumanTurn && s.Engine.LedSuit != null)
                {
                    Card notMine = s.Engine.Trick[0].Card;
                    Assert.That(s.PlayCard(notMine), Is.EqualTo(MoveError.CardNotInHand));
                    Assert.That(moved, Is.EqualTo(before));
                }
                Step(s, choice);
                Assert.That(moved, Is.EqualTo(before + 1));
            }
            Assert.That(s.Save(0).Moves.Count, Is.EqualTo(moved));
        }

        [TestCase("match.players=4", "match.players=3")]
        [TestCase("match.dealer=0", "match.dealer=4")]
        [TestCase("match.dealer=0", "match.dealer=-1")]
        [TestCase("match.kind1=Medium", "match.kind1=7")]
        [TestCase("match.kind1=Medium", "match.kind1=Robot")]
        [TestCase("match.name0=P0", "match.name0=")]
        [TestCase("match.lastCard=WasteDraw", "match.lastCard=9")]
        [TestCase("match.moves=", "match.moves=1X ")]
        [TestCase("match.draws=", "match.draws=x ")]
        [TestCase("match.seconds=5", "match.seconds=")]
        [TestCase("match.hand0=", "match.hand9=")]
        public void ABadMatchIsDroppedButTheScoreStays(string from, string to)
        {
            using var s = new GameSession(new MatchSettings(4), Seats("HBBB"), new SeededRandomSource(1));
            Step(s, new SeededRandomSource(1));
            var data = new SaveData { Match = s.Save(5) };
            data.Profile.Score(ScoreMode.Offline).Points = 9;
            string text = SaveCodec.Encode(data);
            Assert.That(text, Does.Contain(from));
            var ignored = new List<string>();
            Assert.That(SaveCodec.TryDecode(Resign(text.Replace(from, to)), out SaveData loaded, ignored), Is.True);
            Assert.That((loaded.Match, loaded.Profile.Score(ScoreMode.Offline).Points), Is.EqualTo(((SavedMatch)null, 9)));
            Assert.That(ignored, Is.EqualTo(new[] { "match" }));
        }

        [Test]
        public void AMatchThatBreaksTheRulesIsRefused()
        {
            using var s = new GameSession(new MatchSettings(4), Seats("HBBB"), new SeededRandomSource(1));
            var choice = new SeededRandomSource(1);
            for (int i = 0; i < 9; i++) Step(s, choice);
            SavedMatch m = s.Save(0);
            bool Accepted(IEnumerable<IReadOnlyList<Card>> hands = null, IEnumerable<Card?> moves = null, IEnumerable<int> draws = null, IReadOnlyList<SeatConfig> seats = null) =>
                GameSession.TryResume(new SavedMatch(m.Settings, m.Seats, hands ?? m.Hands, moves ?? m.Moves, draws ?? m.Draws, 0), seats ?? m.Seats, new SeededRandomSource(1), null, out _);

            Assert.That(Accepted(), Is.True);
            Assert.That(Accepted(moves: m.Moves.Reverse()), Is.False, "moves out of order");
            Assert.That(Accepted(moves: m.Moves.Append(m.Moves[0])), Is.False, "a card played twice");
            Assert.That(Accepted(draws: new[] { 3 }), Is.False, "a draw that never happened");
            Assert.That(Accepted(hands: m.Hands.Take(3)), Is.False, "a missing hand");
            Assert.That(Accepted(hands: m.Hands.Take(3).Append(m.Hands[0])), Is.False, "a repeated hand");
            Assert.That(Accepted(hands: new[] { m.Hands[0].Concat(m.Hands[1]).ToArray(), Array.Empty<Card>(), m.Hands[2], m.Hands[3] }), Is.False, "an empty hand");
            Assert.That(Accepted(seats: Seats("BBBB")), Is.False, "nobody to play");
            Assert.That(Accepted(seats: Seats("HBBBB")), Is.False, "too many seats");
        }

        [Test]
        public void NamesWithSignsAndHindiSurvive()
        {
            SeatConfig[] seats = Seats("HHBB");
            seats[0] = SeatConfig.Human("a=b checksum=1");
            seats[1] = SeatConfig.Human("देविका");
            using var s = new GameSession(new MatchSettings(4), seats, new SeededRandomSource(1));
            Assert.That(ThroughFile(s.Save(0)).Seats.Select(x => x.Name), Is.EqualTo(seats.Select(x => x.Name)));
        }

        /// <summary>Recomputes the checksum the way the codec does (FNV-1a), so the edited values themselves are tested.</summary>
        private static string Resign(string text)
        {
            string body = text.Substring(0, text.LastIndexOf("checksum=", StringComparison.Ordinal));
            uint hash = 2166136261;
            foreach (byte b in System.Text.Encoding.UTF8.GetBytes(body)) hash = unchecked((hash ^ b) * 16777619);
            return body + "checksum=" + hash.ToString("x8") + "\n";
        }
    }
}
