using System.Linq;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Dealing;
using Bhabhi.Core.Decks;
using Bhabhi.Core.Randomness;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    [TestFixture]
    public sealed class LeaderAndDeterminismTests
    {
        private static CardDeck Shuffle(long seed) => CardDeck.CreateStandard52().Shuffled(new SeededRandomSource(seed));

        [Test]
        public void FirstLeaderHoldsAceOfSpades([Values(4, 5, 6)] int n, [Values(1L, -2L, 987654321L)] long seed)
        {
            for (int dealer = 0; dealer < n; dealer++)
            {
                DealOutcome o = new Dealer().Deal(Shuffle(seed), n, dealer);
                Assert.That(o.HandsByAbsolutePlayerIndex[o.FirstLeaderAbsolutePlayerIndex], Does.Contain(new Card(Suit.Spades, Rank.Ace)));
                Assert.That((o.DealerSeatIndex + o.FirstLeaderSeatOffsetFromDealer) % n, Is.EqualTo(o.FirstLeaderAbsolutePlayerIndex));
            }
        }

        [TestCase(42L)]
        [TestCase(-7L)]
        public void SameSeedGivesSameOrder(long seed) => Assert.That(Shuffle(seed).Cards, Is.EqualTo(Shuffle(seed).Cards));

        [TestCase(1L, 2L)]
        [TestCase(-5L, -6L)]
        public void DifferentSeedsGiveDifferentOrder(long a, long b) => Assert.That(Shuffle(a).Cards.SequenceEqual(Shuffle(b).Cards), Is.False);

        [Test]
        public void AceIsHighAndCardsUseValueEquality()
        {
            var ace = new Card(Suit.Hearts, Rank.Ace);
            Assert.That(ace.RankValue, Is.EqualTo(14));
            Assert.That(ace.CompareTo(new Card(Suit.Spades, Rank.King)), Is.GreaterThan(0));
            Assert.That(ace, Is.EqualTo(new Card(Suit.Hearts, Rank.Ace)));
            Assert.That(ace.ToDisplayString(), Is.EqualTo("AH"));
        }
    }
}
