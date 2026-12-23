using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Dealing;
using Bhabhi.Core.Decks;
using Bhabhi.Core.Domain;
using Bhabhi.Core.Randomness;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    [TestFixture]
    public sealed class DealDistributionTests
    {
        // Rows transcribed from docs/game-rules.md §1, indexed by clockwise offset from the dealer (0 = dealer).
        [TestCase(4, new[] { 13, 13, 13, 13 })]
        [TestCase(5, new[] { 10, 11, 11, 10, 10 })]
        [TestCase(6, new[] { 8, 9, 9, 9, 9, 8 })]
        public void HandSizesMatchRulesTableForEveryDealer(int n, int[] expectedByOffset)
        {
            for (int dealer = 0; dealer < n; dealer++)
                for (long seed = 0; seed < 8; seed++)
                    Assert.That(Deal(n, dealer, seed).CountsBySeatOffsetClockwise, Is.EqualTo(expectedByOffset), $"dealer={dealer} seed={seed}");
        }

        [Test]
        public void CardsAreDealtOneAtATimeFromDealersLeft([Values(4, 5, 6)] int n)
        {
            for (int dealer = 0; dealer < n; dealer++)
            {
                CardDeck deck = CardDeck.CreateStandard52().Shuffled(new SeededRandomSource(77));
                DealOutcome outcome = new Dealer().Deal(deck, n, dealer);
                var expected = Enumerable.Range(0, n).Select(_ => new List<Card>()).ToList();
                for (int i = 0; i < deck.Count; i++) expected[(dealer + 1 + i) % n].Add(deck.Cards[i]);
                for (int seat = 0; seat < n; seat++)
                    Assert.That(outcome.HandsByAbsolutePlayerIndex[seat], Is.EqualTo(expected[seat]), $"dealer={dealer} seat={seat}");
            }
        }

        [TestCase(-5)]
        [TestCase(0)]
        [TestCase(3)]
        [TestCase(7)]
        [TestCase(99)]
        public void UnsupportedPlayerCountThrowsDomainError(int n)
        {
            Assert.Throws<InvalidPlayerCountException>(() => new Dealer().Deal(CardDeck.CreateStandard52(), n));
            Assert.That(DistributionTable.IsSupportedPlayerCount(n), Is.False);
        }

        [Test]
        public void InvalidDealerSeatOrNullDeckThrows()
        {
            Assert.Throws<InvalidPlayerCountException>(() => new Dealer().Deal(CardDeck.CreateStandard52(), 4, -1));
            Assert.Throws<InvalidPlayerCountException>(() => new Dealer().Deal(CardDeck.CreateStandard52(), 4, 4));
            Assert.Throws<ArgumentNullException>(() => new Dealer().Deal(null, 4));
        }

        private static DealOutcome Deal(int n, int dealer, long seed) =>
            new Dealer().Deal(CardDeck.CreateStandard52().Shuffled(new SeededRandomSource(seed)), n, dealer);
    }
}
