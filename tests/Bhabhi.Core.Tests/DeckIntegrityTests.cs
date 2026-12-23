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
    public sealed class DeckIntegrityTests
    {
        private static List<Card> AllFaces() =>
            (from Suit s in Enum.GetValues(typeof(Suit)) from v in Enumerable.Range(2, 13) select new Card(s, (Rank)v)).ToList();

        [TestCase(0L)]
        [TestCase(1L)]
        [TestCase(-99L)]
        [TestCase(long.MaxValue)]
        [TestCase(long.MinValue)]
        public void ShuffledDeckKeepsAll52UniqueFaces(long seed)
        {
            Assert.That(CardDeck.CreateStandard52().Shuffled(new SeededRandomSource(seed)).Cards, Is.EquivalentTo(AllFaces()));
        }

        [Test]
        public void ShuffleDoesNotMutateTheSourceDeck()
        {
            CardDeck deck = CardDeck.CreateStandard52();
            Card[] before = deck.Cards.ToArray();
            deck.Shuffled(new SeededRandomSource(3));
            Assert.That(deck.Cards, Is.EqualTo(before));
        }

        [Test]
        public void MalformedDecksAreRejected()
        {
            List<Card> duplicated = AllFaces();
            duplicated[51] = duplicated[50];
            Assert.Throws<InvalidDeckException>(() => new CardDeck(duplicated));
            Assert.Throws<InvalidDeckException>(() => new CardDeck(new[] { new Card(Suit.Spades, Rank.Ace) }));
            List<Card> undefinedRank = AllFaces();
            undefinedRank[0] = new Card(Suit.Spades, (Rank)99);
            Assert.Throws<InvalidDeckException>(() => new CardDeck(undefinedRank));
            Assert.Throws<ArgumentNullException>(() => new CardDeck(null));
        }

        [Test]
        public void DealtHandsTogetherHoldTheWholeDeck([Values(4, 5, 6)] int n)
        {
            for (int dealer = 0; dealer < n; dealer++)
            {
                DealOutcome outcome = new Dealer().Deal(CardDeck.CreateStandard52().Shuffled(new SeededRandomSource(n * 7919 + dealer)), n, dealer);
                Assert.That(outcome.HandsByAbsolutePlayerIndex.SelectMany(h => h), Is.EquivalentTo(AllFaces()));
            }
        }
    }
}
