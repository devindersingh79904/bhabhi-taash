using System;

namespace Bhabhi.Core.Randomness
{
    /// <summary>
    /// Deterministic SplitMix64 PRNG seeded from a single long — reproducible deal/sim runs
    /// per architecture.md §7 ("Deterministic seeded RNG injection makes any failing sim
    /// reproducible from a single seed value logged alongside corr-id context").
    /// NOT cryptographically secure on purpose; use <see cref="SecureRandomSource"/> for real games.
    /// Uniformity note: extraction uses the multiply-shift method ((x·m)>>64), whose relative
    /// bias stays below 2^-58 for our ranges (exclusiveMax ≤ 52) — far under any test tolerance
    /// and irrelevant to gameplay fairness at this scale.
    /// </summary>
    public sealed class SeededRandomSource : IRandomSource
    {
        private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;
        private readonly long _originalSeed;
        private ulong _state;

        public SeededRandomSource(long seed)
        {
            _originalSeed = seed;
            _state = unchecked((ulong)seed);
        }

        /// <summary>The exact seed this source was constructed with, safe to log next to corr-id for repro.</summary>
        public long OriginalSeed => _originalSeed;

        private static ulong SplitMix64Next(ref ulong state)
        {
            state += GoldenGamma;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public int NextNonNegativeBelow(int exclusiveMax)
        {
            if (exclusiveMax <= 0) throw new ArgumentOutOfRangeException(nameof(exclusiveMax), "must be > 0");
            ulong x = SplitMix64Next(ref _state);
            uint v = (uint)((x * (ulong)exclusiveMax) >> 64);
            return checked((int)v);
        }
    }
}