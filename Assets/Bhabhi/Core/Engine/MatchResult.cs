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

    /// <summary>Final standing. Points follow game-rules.md §5: +3/+2/+1, later ranks 0, Bhabhi -3.</summary>
    public sealed class MatchResult
    {
        public const int LoserPoints = -3;

        internal MatchResult(int loserSeat, EndReason reason, int[] escapeOrder, int tricksPlayed)
        {
            LoserSeat = loserSeat;
            Reason = reason;
            EscapeOrder = System.Array.AsReadOnly(escapeOrder);
            TricksPlayed = tricksPlayed;
        }

        public int LoserSeat { get; }
        public EndReason Reason { get; }
        public IReadOnlyList<int> EscapeOrder { get; }
        public int TricksPlayed { get; }

        public int PointsFor(int seat)
        {
            if (seat == LoserSeat) return LoserPoints;
            for (int i = 0; i < EscapeOrder.Count; i++)
                if (EscapeOrder[i] == seat) return i < 3 ? 3 - i : 0;
            return 0;
        }
    }
}
