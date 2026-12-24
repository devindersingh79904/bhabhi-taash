using System.Collections.Generic;

namespace Bhabhi.Core.Engine
{
    public enum EndReason
    {
        LastPlayerHolding,
        SimultaneousEmpty,
        ThullaOnDrawnLead,
        Conceded,
        TrickCap,
    }

    /// <summary>Final standing. Points follow game-rules.md §5: first safe gets one point per player, each next one less, Bhabhi 1.</summary>
    public sealed class MatchResult
    {
        internal MatchResult(int loserSeat, EndReason reason, int[] escapeOrder, int tricksPlayed, int playerCount)
        {
            LoserSeat = loserSeat;
            Reason = reason;
            EscapeOrder = System.Array.AsReadOnly(escapeOrder);
            TricksPlayed = tricksPlayed;
            PlayerCount = playerCount;
        }

        public int LoserSeat { get; }
        public EndReason Reason { get; }
        public IReadOnlyList<int> EscapeOrder { get; }
        public int TricksPlayed { get; }
        public int PlayerCount { get; }

        /// <summary>Never 0. Players still in when someone gives up share the place just above them.</summary>
        public int PointsFor(int seat)
        {
            for (int i = 0; i < EscapeOrder.Count; i++)
                if (EscapeOrder[i] == seat) return PlayerCount - i;
            return seat == LoserSeat ? 1 : 2;
        }
    }
}
