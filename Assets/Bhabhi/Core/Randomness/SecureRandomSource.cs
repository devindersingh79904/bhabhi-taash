using System;
using System.Security.Cryptography;

namespace Bhabhi.Core.Randomness
{
    /// <summary>
    /// Cryptographically secure RNG source wrapping <see cref="RandomNumberGenerator"/>
    /// for production shuffles. Pure C#, no engine dependency, so it also runs headless in CI sims.
    /// </summary>
    public sealed class SecureRandomSource : IRandomSource
    {
        private readonly RandomNumberGenerator _rng = RandomNumberGenerator.Create();

        public int NextNonNegativeBelow(int exclusiveMax)
        {
            if (exclusiveMax <= 0) throw new ArgumentOutOfRangeException(nameof(exclusiveMax), "must be > 0");
            // Rejection sampling from full 32-bit space keeps the distribution exactly uniform.
            ulong limit = unchecked(((ulong)uint.MaxValue / (ulong)exclusiveMax) * (ulong)exclusiveMax);
            while (true)
            {
                byte[] buffer = new byte[4];
                _rng.GetBytes(buffer);
                uint candidate = ((uint)buffer[0] << 24) | ((uint)buffer[1] << 16) | ((uint)buffer[2] << 8) | buffer[3];
                if (candidate < limit) return checked((int)(candidate % (uint)exclusiveMax));
            }
        }
    }
}