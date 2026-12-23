using System;
using System.Collections.Generic;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Decks;
using Bhabhi.Core.Domain;
using Bhabhi.Core.Logging;

namespace Bhabhi.Core.Dealing
{
    /// <summary>
    /// Dealing engine for BHABI-6 scope only: shuffled deck → exact per-seat distribution matching the
    /// docs/game-rules.md §1 table via round-robin dealing starting at the dealer's LEFT neighbor, plus
    /// identification of the Ace-of-Spades holder as first leader. Trick/thulla logic is intentionally NOT
    /// implemented here (BHABI-7); this class is a clean public seam — it consumes an already-shuffled
    /// <see cref="CardDeck"/> and returns immutable <see cref="DealOutcome"/> data.
    /// </summary>
    public sealed class Dealer
    {
        private readonly IScoreLogger _logger;

        /// <param name="logger">Optional structured logger bound to one match lifetime (corr-id/user-id live on the instance, architecture.md §2).</param>
        public Dealer(IScoreLogger logger = null)
        {
            _logger = logger;
        }

        /// <summary>
        /// Deals exactly 52 cards clockwise one-by-one from the dealer's left across N∈{4,5,6} players so hand sizes
        /// match game-rules.md §1 by construction. Validates inputs with typed domain exceptions before mutating anything.
        /// </summary>
        /// <param name="deck">Already shuffled deck holding all unique faces.</param>
        /// <param name="playerCount">N in [4..6] per game-rules.md §1.</param>
        /// <param name="dealerSeatIndex">Absolute ring index 0..N-1 of current dealer seat (UI maps physical seating to this value).</param>
        public DealOutcome Deal(CardDeck deck, int playerCount, int dealerSeatIndex = 0)
        {
            DistributionTable.EnsurePlayerCountSupported(playerCount);
            DistributionTable.EnsureDealerSeatInRing(dealerSeatIndex, playerCount);
            if (deck == null) throw new ArgumentNullException(nameof(deck));
            EnsureStandardComposition(deck); // defense-in-depth: conservation I1 prerequisite check even though CardDeck ctor already validates

            var hands = AllocateEmptyHands(playerCount);
            IReadOnlyList<Card> sourceCards = deck.Cards;

            // Round-robin visitation starts at offset +1 (the dealer's LEFT neighbor) and wraps back through the dealer (+0) last each cycle.
            // One card per visit until exhausted ⇒ remainder extras land on early visits of that cyclic prefix:
            // N=5 remainder=2 → seats +1,+2 receive eleven cards; N=6 remainder=4 → seats +1..+4 nine cards — matching docs/game-rules.md §1 rows exactly.
            int cursor = 0;
            while (cursor < sourceCards.Count)
            {
                foreach (int offsetFromDealer in VisitOrderOffsets(playerCount))
                {
                    if (cursor >= sourceCards.Count) break;
                    int absoluteIndex = AbsoluteIndexOfOffset(offsetFromDealer, dealerSeatIndex, playerCount);
                    hands[absoluteIndex].Add(sourceCards[cursor]);
                    cursor++;
                }
            }

            VerifyConservation(hands); // raises DealIntegrityException + FATAL log on any impossible state here
            int firstLeaderAbsoluteIndex = FindAceOfSpadesHolder(hands);
            var countsByOffsetClockwise = BuildCountsBySeatOffsetClockwise(hands, dealerSeatIndex, playerCount);

            LogDealSummary(playerCount, countsByOffsetClockwise, firstLeaderAbsoluteIndex, dealerSeatIndex);
            return new DealOutcome(hands, countsByOffsetClockwise, firstLeaderAbsoluteIndex, playerCount, dealerSeatIndex);
        }

        private static List<List<Card>> AllocateEmptyHands(int n)
        {
            var list = new List<List<Card>>(n);
            for (int i = 0; i < n; i++) list.Add(new List<Card>());
            return list;
        }

        /// <summary>Clockwise visitation offsets per dealing cycle: [+1,+2,…,+N−1,+0] starting at the dealer's left neighbor.</summary>
        internal IEnumerable<int> VisitOrderOffsets(int playerCount)
        {
            var offsets = new List<int>(playerCount);
            for (int k = 1; k < playerCount; k++) offsets.Add(k);
            offsets.Add(0); // dealer seat visited last in each clockwise cycle
            return offsets;
        }

        private static int AbsoluteIndexOfOffset(int offsetFromDealer, int dealerSeatIndex, int playerCount) =>
            ((dealerSeatIndex + offsetFromDealer) % playerCount + playerCount) % playerCount;

        private void VerifyConservation(List<List<Card>> hands)
        {
            long total = 0;
            foreach (var h in hands) total += h.Count;
            if (total != 52) FailInvariant(I1ConservationBreachedText($"sum of all hand sizes={total}, expected 52"));
            var union = new HashSet<Card>();
            foreach (var h in hands)
                foreach (Card c in h)
                    if (!union.Add(c)) FailInvariant(I1ConservationBreachedText("duplicate card across hands"));
        }

        private string I1ConservationBreachedText(string detail) => $"deal invariant breach (docs/game-rules.md §7 I1): {detail}";

        private void FailInvariant(string message)
        {
            _logger?.Write(LogLevel.FATAL, message); // logging.md levels: invariant breach == FATAL before abort boundary
            throw new DealIntegrityException(message);
        }

        private static int FindAceOfSpadesHolder(List<List<Card>> hands)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                foreach (Card c in hands[i])
                {
                    if (c.Suit == Suit.Spades && c.Rank == Rank.Ace) return i;
                }
            }
            throw new DealIntegrityException("missing ace-of-spades after complete standard deal — impossible under validated deck composition");
        }

        private static void EnsureStandardComposition(CardDeck deck)
        {
            var seen = new HashSet<Card>();
            foreach (Card c in deck.Cards)
            {
                if (!seen.Add(c))
                    throw new InvalidPlayerCountException("deck contains duplicate faces", seen.Count);
            }
        }

        private int[] BuildCountsBySeatOffsetClockwise(List<List<Card>> hands, int dealerSeatIndex, int playerCount)
        {
            var counts = new int[playerCount];
            for (int k = 0; k < playerCount; k++)
            {
                int absoluteIndex = AbsoluteIndexOfOffset(k, dealerSeatIndex, playerCount);
                counts[k] = hands[absoluteIndex].Count;
            }
            return counts;
        }

        private void LogDealSummary(int playerCount, IReadOnlyList<int> countsByOffsetClockwise, int firstLeaderAbsoluteIndex, int dealerSeatIndex)
        {
            _logger?.Write(LogLevel.INFO, FormatDealSummaryMessage(playerCount, countsByOffsetClockwise, firstLeaderAbsoluteIndex, dealerSeatIndex));
        }

        internal string FormatDealSummaryMessage(int playerCount, IReadOnlyList<int> countsByOffsetClockwise, int firstLeaderAbsoluteIndex, int dealerSeatIndex)
        {
            var parts = new List<string>(countsByOffsetClockwise.Count);
            foreach (var count in countsByOffsetClockwise) parts.Add(count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            string joined = string.Join(" ", parts.ToArray());
            // Single-line summary ≤240 chars guaranteed by formatter truncation anyway; keep concise per logging.md INFO examples.
            int leaderOffsetFromDealer = ((firstLeaderAbsoluteIndex - dealerSeatIndex) % playerCount + playerCount) % playerCount;
            return $"deal done P={playerCount} counts=[{joined}] total=52 A-spades-leader=A(S)@seat+{leaderOffsetFromDealer}";
        }
    }
}