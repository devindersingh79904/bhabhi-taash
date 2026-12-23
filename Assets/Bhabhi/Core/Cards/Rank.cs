namespace Bhabhi.Core.Cards
{
    /// <summary>
    /// Card rank encoded with its game value: Ace is HIGH (=14), down to Two (=2).
    /// This matches docs/game-rules.md §1 "Rank high→low: A K Q J 10 9 8 7 6 5 4 3 2" —
    /// an Ace-high ordering; numeric value of a Rank is therefore directly comparable and
    /// usable for trick resolution later (BHABI-7) without conversion helpers.
    /// </summary>
    public enum Rank
    {
        Ace = 14,
        King = 13,
        Queen = 12,
        Jack = 11,
        Ten = 10,
        Nine = 9,
        Eight = 8,
        Seven = 7,
        Six = 6,
        Five = 5,
        Four = 4,
        Three = 3,
        Two = 2,
    }
}