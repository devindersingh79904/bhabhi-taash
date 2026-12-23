using System;

namespace Bhabhi.Core.Cards
{
    /// <summary>
    /// Immutable playing card: one <see cref="Suit"/> + one <see cref="Rank"/> combination.
    /// Value semantics only — never mutated anywhere in the codebase (DRY/SRP contract).
    /// Natural order (<see cref="IComparable{T}"/>) is rank value ascending with suit ordinal
    /// as deterministic tie-break; trick logic compares via <see cref="RankValue"/> or this type.
    /// </summary>
    public readonly struct Card : IEquatable<Card>, IComparable<Card>
    {
        public Suit Suit { get; }

        public Rank Rank { get; }

        public Card(Suit suit, Rank rank)
        {
            Suit = suit;
            Rank = rank;
        }

        /// <summary>Numeric game value of the rank (Ace=14 … Two=2). Ace-high ordering per game-rules.md §1.</summary>
        public int RankValue => (int)Rank;

        public bool Equals(Card other) => Suit == other.Suit && Rank == other.Rank;

        public override bool Equals(object obj) => obj is Card c && Equals(c);

        public override int GetHashCode() => ((int)Suit * 397) ^ (int)Rank;

        public static bool operator ==(Card left, Card right) => left.Equals(right);

        public static bool operator !=(Card left, Card right) => !left.Equals(right);

        /// <summary>Ordering: lower rank value first… except Ace has the HIGHEST value here; compare via RankValue.</summary>
        public int CompareTo(Card other)
        {
            int byRank = RankValue.CompareTo(other.RankValue);
            return byRank != 0 ? byRank : ((int)Suit).CompareTo((int)other.Suit);
        }

        public override string ToString()
        {
            switch (Rank)
            {
                case Rank.Ace: return "A";
                case Rank.King: return "K";
                case Rank.Queen: return "Q";
                case Rank.Jack: return "J";
                default: return ((int)Rank).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        /// <summary>Human display form e.g. "AS" for Ace of Spades; logs/tests avoid suit glyphs to stay grep-safe across consoles.</summary>
        public string ToDisplayString()
        {
            string suitToken;
            switch (Suit)
            {
                case Suit.Spades: suitToken = "S"; break;
                case Suit.Hearts: suitToken = "H"; break;
                case Suit.Diamonds: suitToken = "D"; break;
                case Suit.Clubs: suitToken = "C"; break;
                default: suitToken = "?"; break;
            }
            return ToString() + suitToken;
        }
    }
}