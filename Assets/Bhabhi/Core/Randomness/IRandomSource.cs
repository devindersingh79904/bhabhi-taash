namespace Bhabhi.Core.Randomness
{
    /// <summary>
    /// Abstraction over any integer RNG used for shuffling/dealing (architecture.md §1/§7:
    /// "RNG behind interface for seedable sim runs"). Implementations must return a value in
    /// [0, exclusiveMax) for every call; exclusivity is validated by callers where cheap.
    /// </summary>
    public interface IRandomSource
    {
        int NextNonNegativeBelow(int exclusiveMax);
    }
}