using System.Collections.Generic;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Decks;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    /// <summary>Distribution AC: hand-size rows per N must equal docs/game-rules.md §1 exactly, structurally AND numerically.</summary>
    [TestFixture]
    public sealed class DealDistributionTests
    {
        // Literal transcriptions of the normative table rows from docs/game-rules.md §1 into THIS test file,
        // indexed directly by clockwise seat offset +k from dealer (offset 0 == dealer themselves).
        private static readonly int[] RowFourByOffset = { 13, 13, 13, 13 };                 // uniform row, all offsets thirteen
        private static readonly int[] RowFiveByOffset = { 10, 11, 11, 10, 10 };             // "+1","+2" get eleven per doc note
        private static readonly int[] RowSixByOffset = { 8, 9, 9, 9, 9, 8 };                // "+1".."+4" nine each per doc note

        [Test]
        public void FourPlayers_AllThirteen_ForEveryAbsoluteDealerPositionAroundRing() => AssertCountsAgainstLiteralRow(n:4, literalRowFromDocs:RowFourByOffset, seedBase:101L);

        [Test]
        public void FivePlayers_SeatMathMatchesTableNote_ExactlyOnNamedOffsetsPlusOneAndPlus2Only_ForAllRotationsSeeds() => AssertCountsAgainstLiteralRow(5, RowFiveByOffset, 233L);

        [Test]
        public void SixPlayers_OffsetsOneThroughFourNineRemainingTwoEight_MatchesTableExactly_ForAllRotationsSeeds() => AssertCountsAgainstLiteralRow(6, RowSixByOffset, 379L);

        private void AssertCountsAgainstLiteralRow(int n, int[] literalRowFromDocs, long seedBase)
        {
            foreach (var dealerRotation in RangeOfSeats(n))
                for (int s = 0; s < 8; s++)
                {
                    var deck = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seedBase * 1009 + s));
                    var outcome = new Dealing.Dealer().Deal(deck, n, /*dealer seat*/ dealerRotation);
                    long sumActual = 0;
                    foreach (int c in outcome.CountsBySeatOffsetClockwise) sumActual += c;
                    Assert.That(sumActual, Is.EqualTo(52), $"I2 totals conservation failed N={n}");
                    for (int offset = 0; offset < n; offset++)
                        Assert.That(outcome.CountsBySeatOffsetClockwise[offset], Is.EqualTo(literalRowFromDocs[offset]),
                            $"offset +{offset} hand size mismatch vs docs/game-rules.md §1 row for N={n}, dealer seat index {dealerRotation}");
                }
        }

        [Test]
        public void FirstCardDealtGlobally_GoesToDealersLeftNeighbor_SentenceLevelProofAcrossSupportedCounts()
        {
            foreach (var n in new[] { 4, 5, 6 })
                for (long seed : new long[] { 7L, -13L })
                {
                    var deck = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seed));
                    foreach (var d in RangeOfSeats(n))
                    {
                        var firstDealtBaseOrderIndexZero = deck.Cards[0]; // capture BEFORE any dealing consumes nothing mutable — order guaranteed stable through Deal call anyway
                        var outcome = new Dealing.Dealer().Deal(deck, n, d);
                        int leftNeighborAbsolute = AbsoluteIndexFor(d, 1, n);
                        Assert.That(outcome.HandsByAbsolutePlayerIndex[leftNeighborAbsolute][0], Is.EqualTo(firstDealtBaseOrderIndexZero),
                            $"dealing must start at dealer's LEFT neighbor per game-rules.md §1 (N={n})");
                    }
                }
        }

        [Test]
        public void StructuralRoundRobinModel_IndependentReimplementation_MatchesProductionSequenceIdentityExactly()
        {
            // Independent model derived ONLY from the doc sentence "dealt clockwise 1 card at a time starting from dealer's left":
            // global cursor t visits offsets [+1,+2,…,+N−1,+0] cyclically; extra cards land on earliest visited prefixes.
            foreach (var n in new[] { 4, 5, 6 })
                foreach (long seed in new long[] { 5L, 77L, -999L })
                    foreach (var d in RangeOfSeats(n))
                    {
                        var deck = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seed));
                        IReadOnlyList<Card> baseCards = deck.Cards;
                        var modelHands = new List<List<Card>>(); for (int i=0;i<n;i++)modelHands.Add(new List<Card>());
                        int cursor = 0;
                        while (cursor < baseCards.Count)
                            foreach (var pos in SequencePositionsForCycle(n))
                            {
                                if (cursor >= baseCards.Count) break;
                                int offset = OffsetForCyclePosition(pos, n);
                                int abs = AbsoluteIndexFor(d, offset, n);
                                modelHands[abs].Add(baseCards[cursor]);
                                cursor++;
                            }
                        var production = new Dealing.Dealer().Deal(deck, n, d).HandsByAbsolutePlayerIndex;
                        CompareSequencesValueByIdentity(production, modelHands, $"N={n},seed={seed}");
                    }
        }

        private static IEnumerable<int> SequencePositionsForCycle(int n){for(var p=0;p<n;p++)yield return p;}
        private static int OffsetForCyclePosition(int posWithinZeroBasedCycle,int cycleLength)=>posWithinZeroBasedCycle<cycleLength-1?posWithinZeroBasedCycle+1:0;
        private static int AbsoluteIndexFor(int dealerSeatIdx,int offsetFromDealer,int ringSize)=>((dealerSeatIdx+offsetFromDealer)%ringSize+ringSize)%ringSize;
        private static void CompareSequencesValueByIdentity(IReadOnlyList<IReadOnlyList<Card>> actual,IReadOnlyList<List<Card>> expected,string ctx)
        {
            Assert.That(actual.Count,Is.EqualTo(expected.Count),ctx+" container count");
            for(int seat=0;seat<expected.Count;seat++){Assert.Multiple(()=>{var a=actual[seat];var e=expected[seat];Assert.That(a.Count,Is.EqualTo(e.Count),$"{ctx} hand[{seat}] length");for(var j=0;j<e.Count;j++)Assert.That(a[j],Is.EqualTo(e[j]),$"{ctx} card t-order elem {j} seat abs {seat}");});}
        }

        [Test]
        public void InvalidPlayerCount_BelowFourOrAboveSix_ThrowsTypedDomainError_AlsoInvalidDealerSeatAndNullDeckContractHold()
        {
            foreach (var bad in new[] { -5, 0, 3 })
                Assert.Throws<Bhabhi.Core.Domain.InvalidPlayerCountException>(() => new Dealing.Dealer().Deal(CardDeck.CreateStandard52(), bad));
            foreach (var bad in new[] { 7, 99 })
                Assert.Throws<Bhabhi.Core.Domain.InvalidPlayerCountException>(() => new Dealing.Dealer().Deal(CardDeck.CreateStandard52(), bad));
            // Typed base catchability check: domain errors share BhabhiRuleException ancestry so sims filter cleanly.
            var ex = Assert.Throws<Bhabhi.Core.Domain.BhabhiRuleException>(() => new Dealing.Dealer().Deal(CardDeck.CreateStandard52(), 12));
            Assert.That(ex is Bhabhi.Core.Domain.InvalidPlayerCountException);
            // Dealer-seat-out-of-ring also typed, not raw ArgumentOutOfRangeException leaking to callers expecting domain semantics only where documented.
            Assert.Throws<Bhabhi.Core.Domain.InvalidPlayerCountException>(() => new Dealing.Dealer().Deal(CardDeck.CreateStandard52(), n:4, /*bad seat*/-1));
            Assert.Throws<System.ArgumentNullException>(() => new Dealing.Dealer().Deal(null!, n:4));
            // Public predicate agrees with exception boundaries on both sides.
            Assert.Multiple(() =>
            {
                Assert.That(Dealing.DistributionTable.IsSupportedPlayerCount(3), Is.False);
                Assert.That(Dealing.DistributionTable.IsSupportedPlayerCount(4), Is.True);
                Assert.That(Dealing.DistributionTable.IsSupportedPlayerCount(6), Is.True);
                Assert.That(Dealing.DistributionTable.IsSupportedPlayerCount(7), Is.False);
            });
        }

        private static IEnumerable<int> RangeOfSeats(int seatCount){for(var i=0;i<seatCount;i++)yield return i;}
    }
}