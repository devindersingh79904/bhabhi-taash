using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;

namespace Bhabhi.Core.Session
{
    /// <summary>
    /// An unfinished match as its deal plus everything that happened since. Replaying it rebuilds the exact state,
    /// including what the bots remember, and closing the app can never change a card that was already drawn.
    /// </summary>
    public sealed class SavedMatch
    {
        public SavedMatch(MatchSettings settings, IEnumerable<SeatConfig> seats, IEnumerable<IReadOnlyList<Card>> hands, IEnumerable<Card?> moves, IEnumerable<int> draws, int playedSeconds)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Seats = seats.ToArray();
            Hands = hands.ToArray();
            Moves = moves.ToArray();
            Draws = draws.ToArray();
            PlayedSeconds = Math.Max(0, playedSeconds);
        }

        public MatchSettings Settings { get; }
        public IReadOnlyList<SeatConfig> Seats { get; }

        /// <summary>The hands as dealt, by seat.</summary>
        public IReadOnlyList<IReadOnlyList<Card>> Hands { get; }

        /// <summary>Cards in the order they were played; null is a take-from-left. The seat follows from the rules.</summary>
        public IReadOnlyList<Card?> Moves { get; }

        /// <summary>Random numbers used by last-chance draws.</summary>
        public IReadOnlyList<int> Draws { get; }

        public int PlayedSeconds { get; }
    }
}
