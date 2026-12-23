using Bhabhi.Core.Dealing;

namespace Bhabhi.Core.Engine
{
    /// <summary>What happens when a player wins a clean trick with their final card (game-rules.md §4.1).</summary>
    public enum LastCardMode
    {
        WasteDraw = 0,
        NeighborDraw = 1,
        FreeEscape = 2,
    }

    /// <summary>Immutable rule options for one match (game-rules.md §6).</summary>
    public sealed class MatchSettings
    {
        public MatchSettings(
            int playerCount,
            int dealerSeat = 0,
            bool trick1Protected = true,
            bool strictAceLead = true,
            LastCardMode lastCardMode = LastCardMode.WasteDraw,
            bool takeFromLeft = true)
        {
            DistributionTable.EnsurePlayerCountSupported(playerCount);
            DistributionTable.EnsureDealerSeatInRing(dealerSeat, playerCount);
            PlayerCount = playerCount;
            DealerSeat = dealerSeat;
            Trick1Protected = trick1Protected;
            StrictAceLead = strictAceLead;
            LastCardMode = lastCardMode;
            TakeFromLeft = takeFromLeft;
        }

        public int PlayerCount { get; }
        public int DealerSeat { get; }
        public bool Trick1Protected { get; }
        public bool StrictAceLead { get; }
        public LastCardMode LastCardMode { get; }
        public bool TakeFromLeft { get; }
    }
}
