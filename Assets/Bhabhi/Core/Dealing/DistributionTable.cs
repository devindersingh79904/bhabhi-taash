using System;
using Bhabhi.Core.Domain;

namespace Bhabhi.Core.Dealing
{
    /// <summary>
    /// Normative hand-size table from docs/game-rules.md §1 ("Dealt clockwise 1 card at a time starting
    /// from dealer's left"): N=4 uniform [13,13,13,13]; N=5 extras on seats +1,+2 → [11,11,10,10,10] with
    /// Σ=52; N=6 extras on seats +1..+4 → nine cards each. The round-robin dealing in <see cref="Dealer"/>
    /// reproduces these rows exactly by construction — this class only documents and validates the supported range.
    /// </summary>
    public static class DistributionTable
    {
        private const int MinPlayers = 4;
        private const int MaxPlayers = 6;

        internal static void EnsurePlayerCountSupported(int playerCount)
        {
            if (playerCount < MinPlayers || playerCount > MaxPlayers)
                throw new InvalidPlayerCountException("player count must be within supported game range", playerCount);
        }

        internal static void EnsureDealerSeatInRing(int dealerSeatIndex, int playerCount)
        {
            if (dealerSeatIndex < 0 || dealerSeatIndex >= playerCount)
                throw new InvalidPlayerCountException("dealer seat index must lie inside the clockwise ring offset space", dealerSeatIndex);
        }

        /// <summary>True iff given count is a playable configuration per game-rules.md §1.</summary>
        public static bool IsSupportedPlayerCount(int playerCount) => playerCount >= MinPlayers && playerCount <= MaxPlayers;
    }
}