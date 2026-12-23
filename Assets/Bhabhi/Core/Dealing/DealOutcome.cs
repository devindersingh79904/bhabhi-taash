using System.Collections.Generic;
using Bhabhi.Core.Cards;

namespace Bhabhi.Core.Dealing
{
    /// <summary>
    /// Immutable result of one completed deal phase (BHABI-6 scope): hands indexed by ABSOLUTE player index
    /// 0..N-1 around the ring, plus first-leader resolution for A♠ per game-rules.md §1 opening lead rule.
    /// Future engine stages consume this via properties only — no mutation surface beyond construction.
    /// </summary>
    public sealed class DealOutcome
    {
        private readonly IReadOnlyList<IReadOnlyList<Card>> _handsByAbsolutePlayerIndex;
        private readonly int[] _countsBySeatOffsetClockwise; // [k] = hand size at seat offset +k clockwise from dealer (k==0 → dealer's own absolute seat)
        private readonly int _firstLeaderAbsolutePlayerIndex;
        private readonly int _playerCount;
        private readonly int _dealerSeatIndex;

        internal DealOutcome(
            IReadOnlyList<IReadOnlyList<Card>> handsByAbsolutePlayerIndex,
            int[] countsBySeatOffsetClockwise,
            int firstLeaderAbsolutePlayerIndex,
            int playerCount,
            int dealerSeatIndex)
        {
            _handsByAbsolutePlayerIndex = handsByAbsolutePlayerIndex;
            _countsBySeatOffsetClockwise = countsBySeatOffsetClockwise;
            _firstLeaderAbsolutePlayerIndex = firstLeaderAbsolutePlayerIndex;
            _playerCount = playerCount;
            _dealerSeatIndex = dealerSeatIndex;
        }

        public int PlayerCount => _playerCount;

        public int DealerSeatIndex => _dealerSeatIndex;

        /// <summary>Hands indexed by absolute player index around the ring.</summary>
        public IReadOnlyList<IReadOnlyList<Card>> HandsByAbsolutePlayerIndex => _handsByAbsolutePlayerIndex;

        /// <summary>Convenience: count map keyed by seat OFFSET clockwise from dealer (+k per game-rules.md §1 convention).</summary>
        public IReadOnlyList<int> CountsBySeatOffsetClockwise => _countsBySeatOffsetClockwise;

        public int FirstLeaderAbsolutePlayerIndex => _firstLeaderAbsolutePlayerIndex;

        /// <summary>First leader expressed as offset +k clockwise from dealer (always matches A♠ holder’s hand position).</summary>
        public int FirstLeaderSeatOffsetFromDealer
        {
            get
            {
                int delta = ((_firstLeaderAbsolutePlayerIndex - _dealerSeatIndex) % _playerCount + _playerCount) % _playerCount;
                return delta;
            }
        }
    }
}