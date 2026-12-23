namespace Bhabhi.Core.Cards
{
    /// <summary>
    /// Standard French playing-card suits. Ordinal order (Spades first) defines the
    /// deterministic tie-break ordering used by <see cref="Card"/> comparisons so that
    /// every layer renders identical orders from identical data.
    /// </summary>
    public enum Suit
    {
        Spades = 0,
        Hearts = 1,
        Diamonds = 2,
        Clubs = 3,
    }
}