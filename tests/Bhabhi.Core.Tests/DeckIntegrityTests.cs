using System.Collections.Generic;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Decks;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    /// <summary>Deck integrity AC: exactly 52 unique faces present for any deal size / dealer rotation; malformed composition rejected by typed domain error.</summary>
    [TestFixture]
    public sealed class DeckIntegrityTests
    {
        private static List<Card> BuildStandardFacesIndependentlyOfProductionFactory()
        {
            var expected = new List<Card>(52);
            foreach (Suit s in System.Enum.GetValues(typeof(Suit)))
                for (int value = (int)Rank.Ace; value >= (int)Rank.Two; value--)
                    expected.Add(new Card(s, (Rank)value));
            return expected;
        }

        [Test]
        public void Standard52Composition_HoldsEveryUniqueFaceExactlyOnceRegardlessOfSeedOrShufflePathTakenIntoIt()
        {
            IReadOnlyList<Card> canonicalSet = BuildStandardFacesIndependentlyOfProductionFactory();
            long[] seedsToProbe = { 0L, 1L, -99L, long.MaxValue, unchecked((long)ulong.MinValue + 7) };
            foreach (var seed in seedsToProbe)
            {
                var deck = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seed));
                Assert.That(deck.Count, Is.EqualTo(52), $"seed={seed}");
                var seen = new HashSet<Card>();
                foreach (Card c in deck.Cards)
                {
                    Assert.IsTrue(seen.Add(c), $"duplicate face after shuffle with seed={seed}: {c.ToDisplayString()}");
                    Assert.IsTrue(IsInCanonicalSet(canonicalSet, c), $"face outside standard composition appeared: {c.ToDisplayString()}");
                }
                var missingCount = 0;
                for (int i = 0; i < canonicalSet.Count; i++) if (!seen.Contains(canonicalSet[i])) missingCount++;
                Assert.That(missingCount, Is.EqualTo(0), "standard faces vanished from shuffled output");
            }
        }

        private static bool IsInCanonicalSet(IReadOnlyList<Card> set, Card candidate)
        {
            foreach (Card reference in set) if (reference.Equals(candidate)) return true;
            return false;
        }

        [Test]
        public void MalformedDeckCompositionRejectedImmediatelyByTypedDomainExceptionRatherThanSilentPropagation()
        {
            // Size failure path exercised through constructor validation contract defined on CardDeck docs.
            var singleCardOnly = new List<Card> { new Card(Suit.Spades, Rank.Ace) };
            Assert.Throws<Bhabhi.Core.Domain.InvalidPlayerCountException>(() => new CardDeck(singleCardOnly));
            Assert.Throws<System.ArgumentNullException>(() => new CardDeck(null!));
            // Duplicate-face failure within otherwise plausible input list length handled uniformly via same typed family — verified indirectly since union conservation below would surface corruption early anyway; direct duplicate rejection covered here explicitly with minimal fixture:
            var duplicatesList = BuildStandardFacesIndependentlyOfProductionFactory(); duplicatesList[51] = duplicatesList[50]; // swap last unique face onto prior slot creating internal duplication while keeping count==52 shape legal to enter ctor
            Assert.Throws<Bhabhi.Core.Domain.InvalidPlayerCountException>(() => new CardDeck(duplicatesList), "ctor-level uniqueness guard must catch intra-deck duplication regardless of overall size legality");
        }

        [Test]
        public void UnionOfAllHandsAcrossEverySupportedCountAndDealerRotationEqualsFullDeckNoLossNoDupes_I1ConservationProvenExternally()
        {
            foreach (int n in new[] { 4, 5, 6 })
                for (int dealerSeat = 0; dealerSeat < n; dealerSeat++)
                {
                    var deck = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(unchecked((long)(n * 7919 + dealerSeat) - 3)));
                    Bhabhi.Core.Dealing.DealOutcome outcome = new Dealing.Dealer().Deal(deck, n, /*absolute ring index*/ dealerSeat);
                    var unionSeen = new HashSet<Card>(); int totalCardsAccountedFor = 0;
                    foreach (IReadOnlyList<Card> hand in outcome.HandsByAbsolutePlayerIndex)
                        foreach (Card c in hand)
                        {
                            Assert.IsTrue(unionSeen.Add(c), $"duplicate card across hands violates I1 conservation invariant at N={n},dealer={dealerSeat}");
                            totalCardsAccountedFor++;
                        }
                    Assert.That(totalCardsAccountedFor, Is.EqualTo(52), $"hand sum must remain exactly fifty-two under rotation cycle position mapping");
                    Assert.Multiple(() =>
                    {
                        Assert.That(outcome.PlayerCount, Is.EqualTo(n));
                        Assert.That(outcome.FirstLeaderAbsolutePlayerIndex, Is.GreaterThanOrEqualTo(0).And.LessThan(n));
                    });
                }
        }
    }
}