using System;
using System.Collections.Generic;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Randomness;

namespace Bhabhi.Core.Decks
{
    /// <summary>
    /// Immutable standard 52-card deck (no jokers, per docs/game-rules.md §1). Construction validates
    /// completeness/uniqueness once; every shuffle returns a NEW independently ordered deck instance
    /// (Fisher–Yates over an array copy). Pure C# — identical source compiles under Unity asmdef or plain dotnet
    /// per architecture.md §1/§7.
    /// </summary>
    public sealed class CardDeck
    {
        private readonly Card[] _cards;

        public CardDeck(IEnumerable<Card> cards)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            var materialized = new List<Card>(52);
            foreach (Card c in cards) materialized.Add(c);
            if (!AreAllUniqueStandard(materialized))
                throw new Domain.InvalidDeckException("deck must contain exactly the 52 unique standard card faces", materialized.Count);
            _cards = materialized.ToArray();
        }

        /// <summary>Snapshot view of the deck in current order (read-only usage contract for engine code).</summary>
        public IReadOnlyList<Card> Cards => Array.AsReadOnly(_cards);

        public int Count => _cards.Length;

        private static bool AreAllUniqueStandard(List<Card> cards)
        {
            if (cards == null || cards.Count != 52) return false;
            var seen = new HashSet<Card>(52);
            foreach (Card c in cards)
            {
                if (!seen.Add(c) || !Enum.IsDefined(typeof(Suit), c.Suit) || !Enum.IsDefined(typeof(Rank), c.Rank)) return false;
            }
            return true;
        }

        /// <summary>Fisher–Yates shuffle producing an independent shuffled copy.</summary>
        public CardDeck Shuffled(IRandomSource rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var shuffled = (Card[])_cards.Clone();
            for (int i = shuffled.Length - 1; i > 0; i--)
            {
                int j = rng.NextNonNegativeBelow(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
            return new CardDeck(shuffled);
        }

        /// <summary>Canonical base ordering: rank-descending A→2 within each suit block, suits ordered Spades→Clubs. Deterministic but irrelevant post-shuffle.</summary>
        public static CardDeck CreateStandard52()
        {
            var cards = new List<Card>(52);
            foreach (Suit s in Enum.GetValues(typeof(Suit)))
            {
                AddRanksDescendingAtoTwo(cards, s);
            }
            return new CardDeck(cards);
        }

        private static void AddRanksDescendingAtoTwo(List<Card> into, Suit suit)
        {
            // Ace=14 … Two=2 maps cleanly onto the enum values (see Rank.cs docs).
            for (int value = (int)Rank.Ace; value >= (int)Rank.Two; value--)
            {
                into.Add(new Card(suit, (Rank)value));
            }
        }
    }
}