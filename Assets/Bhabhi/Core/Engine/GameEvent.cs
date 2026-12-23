using System;
using System.Collections.Generic;
using Bhabhi.Core.Cards;

namespace Bhabhi.Core.Engine
{
    public enum GameEventKind
    {
        CardPlayed,
        TrickClean,
        Thulla,
        TookFromLeft,
        DrewFromWaste,
        DrewFromNeighbor,
        Escaped,
        TurnChanged,
        MatchEnded,
    }

    /// <summary>
    /// One ordered engine fact. The UI replays these as animations; bots use them as public memory.
    /// Cards is empty for private draws, so a listener can never leak a hidden card.
    /// </summary>
    public sealed class GameEvent
    {
        private static readonly IReadOnlyList<Card> NoCards = Array.Empty<Card>();

        internal GameEvent(GameEventKind kind, int seat, int otherSeat = -1, Card[] cards = null, int count = 0)
        {
            Kind = kind;
            Seat = seat;
            OtherSeat = otherSeat;
            Cards = cards == null ? NoCards : Array.AsReadOnly(cards);
            Count = count;
        }

        public GameEventKind Kind { get; }

        /// <summary>Acting seat: player, trick winner, pile receiver, taker, drawer, escapee or loser.</summary>
        public int Seat { get; }

        /// <summary>Thulla: who threw it. Take/neighbour draw: who gave cards. Otherwise -1.</summary>
        public int OtherSeat { get; }

        public IReadOnlyList<Card> Cards { get; }

        /// <summary>Cards moved, or finish rank for Escaped.</summary>
        public int Count { get; }
    }
}
