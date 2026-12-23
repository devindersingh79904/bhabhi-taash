using System.Collections.Generic;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Decks;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    /// <summary>Ace-of-Spades leader identification + seeded determinism/reproducibility AC.</summary>
    [TestFixture]
    public sealed class LeaderAndDeterminismTests
    {
        private static readonly Card AceOfSpades = new Card(Suit.Spades, Rank.Ace);

        [Test]
        public void FirstLeaderIsAlwaysTheAbsoluteSeatHoldingAceOfSpades_VerifiedDirectlyFromHandContentsAcrossSeedsAndCounts()
        {
            foreach (var n in new[] { 4, 5, 6 })
                for (long seed : new long[] { 1L, -2L, long.MaxValue / 3 })
                    for (var d = 0; d < n; d++)
                    {
                        var deck = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seed));
                        var outcome = new Dealing.Dealer().Deal(deck, n, /*dealer seat*/ d);
                        int independentHolderSearch = LocateAceInProducedHands(outcome.HandsByAbsolutePlayerIndex);
                        Assert.Multiple(() =>
                        {
                            Assert.That(independentHolderSearch, Is.GreaterThanOrEqualTo(0), "A♠ must exist exactly once somewhere");
                            Assert.That(outcome.FirstLeaderAbsolutePlayerIndex, Is.EqualTo(independentHolderSearch), $"N={n},seed={seed}: leader != A♠ holder");
                            Assert.That(((outcome.FirstLeaderAbsolutePlayerIndex - outcome.DealerSeatIndex) % n + n) % n,
                                Is.EqualTo(outcome.FirstLeaderSeatOffsetFromDealer), "offset accessor consistent with absolute/relative mapping");
                        });
                    }
        }

        private static int LocateAceInProducedHands(IReadOnlyList<IReadOnlyList<Card>> hands)
        {
            for (int i = 0; i < hands.Count; i++)
                foreach (Card c in hands[i])
                    if (c.Suit == Suit.Spades && c.Rank == Rank.Ace) return i;
            return -1;
        }

        [Test]
        public void SameSeedTwice_ProducesByteIdenticalSequencesPerAbsoluteHand_EverySupportedCountAndRotation()
        {
            foreach (var n in new[] { 4, 5, 6 })
                foreach (long seed in new long[] { 42L, unchecked((long)ulong.MaxValue / 7)})
                {
                    var deckA = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seed));
                    var firstRun = new Dealing.Dealer().Deal(deckA, n);
                    // Re-create source & shuffle again from identical seed value — must reproduce same order exactly.
                    var deckB = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seed));
                    var secondRun = new Dealing.Dealer().Deal(deckB, n);
                    AssertSequenceEquivalence(firstRun, secondRun, $"N={n},seed={seed}: same-seed reproducibility broken");
                }
        }

        private static void AssertSequenceEquivalence(in Bhabhi.Core.Dealing.DealOutcome left, in Bhabhi.Core.Dealing.DealOutcome right, string ctx)
        {
            Assert.Multiple(() =>
            {
                Assert.That(left.PlayerCount, Is.EqualTo(right.PlayerCount), ctx + " player count parity");
                for (int seat = 0; seat < left.HandsByAbsolutePlayerIndex.Count; seat++)
                {
                    var a = left.HandsByAbsolutePlayerIndex[seat];
                    var b = right.HandsByAbsolutePlayerIndex[seat];
                    Assert.That(a.Count, Is.EqualTo(b.Count), $"{ctx} hand[{seat}] size");
                    for (int j = 0; j < a.Count; j++) Assert.That(a[j], Is.EqualTo(b[j]), $"{ctx} card order elem {j} at absolute seat index {seat}");
                }
                Assert.That(left.FirstLeaderAbsolutePlayerIndex, Is.EqualTo(right.FirstLeaderAbsolutePlayerIndex), ctx + " leader identity stable under repeat");
            });
        }

        [Test]
        public void DifferentSeeds_YieldDifferentGlobalOrderingWithinFirstTwentyPositions_SampleSanityCheck()
        {
            // Not an exhaustive uniqueness claim; guards against accidentally constant RNG streams leaking through production paths.
            var distinctPairsChecked = 0; const int compareWindow = 20;
            var seedsPairwiseToTry = new[] { (1L, 2L), (-5L, -6L), (long.MaxValue / 4, long.MaxValue / 8) };
            foreach (var (seedX, seedY) in seedsPairwiseToTry)
            {
                var xs = CaptureDealSequence(new Randomness.SeededRandomSource(seedX));
                var ys = CaptureDealSequence(new Randomness.SeededRandomSource(seedY));
                bool differsSomewhereInFront = false;
                for (int i = 0; i < Math.Min(compareWindow, Math.Min(xs.Length, ys.Length)) && !differsSomewhereInFront; i++) differsSomewhereInFront = xs[i] != ys[i];
                Assert.That(differsSomewhereInFront, Is.True, $"seeds {seedX} and {seedY} unexpectedly produced identical fronts — check SeededRandomSource seeding path");
                distinctPairsChecked++;
            }
            Assert.That(distinctPairsChecked, Is.EqualTo(seedsPairwiseToTry.Length));
        }

        private Card[] CaptureDealSequence(Randomness.IRandomSource rng) => System.Linq.Enumerable.ToArray(CardDeck.CreateStandard52().Shuffled(rng).Cards);

        [Test]
        public void AceHighRankEncodingDocumentedMappingRoundTripsThroughEnumCasts_AceFourteenDownToTwo()
        {
            int expectedAceValue = 14;
            foreach (var rank in new[] { Rank.Ace, Rank.King, Rank.Queen, Rank.Jack })
                Assert.Multiple(() => { Assert.That((int)rank, Is.GreaterThanOrEqualTo(10)); }); // high ranks occupy upper band per game-rules.md §1 A..K ordering
            for (int v = 14; v >= 2; v--) Assert.That((int)(Rank)v, Is.EqualTo(v), $"cast round-trip broken at value {v}");
            var aceCard = new Card(Suit.Hearts, Rank.Ace);
            var twoOfSpades = new Card(Suit.Spades, Rank.Two);
            Assert.Multiple(() =>
            {
                Assert.That(aceCard.RankValue, Is.EqualTo(expectedAceValue));
                Assert.That(twoOfSpades.RankValue, Is.EqualTo(2));
                Assert.That(aceCard.CompareTo(twoOfSpades), Is.Not.EqualTo(0), "comparable total order exists between extreme values");
                Assert.That(new Card(Suit.Clubs, Rank.Seven).CompareTo(new Card(Suit.Diamonds, Rank.Five)), Is.GreaterThan(0)); // higher rank wins tie-break direction documented on Card.cs
            });
        }
    }
}