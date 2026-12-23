using System.Collections.Generic;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;

namespace Bhabhi.Core.Bots
{
    /// <summary>The only game state a bot may read: its own hand plus public table information.</summary>
    public sealed class BotView
    {
        private readonly MatchEngine _engine;

        public BotView(MatchEngine engine, BotMemory memory, int seat)
        {
            _engine = engine;
            Memory = memory;
            Seat = seat;
            Legal = engine.LegalCards(seat);
        }

        public int Seat { get; }
        public BotMemory Memory { get; }
        public IReadOnlyList<Card> Legal { get; }
        public IReadOnlyList<Card> Hand => _engine.HandOf(Seat);
        public IReadOnlyList<PlayedCard> Trick => _engine.Trick;
        public Suit? LedSuit => _engine.LedSuit;

        /// <summary>True while thulla cannot cause a pickup.</summary>
        public bool TrickIsProtected => _engine.TrickNumber == 1 && _engine.Settings.Trick1Protected;

        public int CardCount(int seat) => _engine.HandOf(seat).Count;

        /// <summary>Active seats that act after this one in the current trick.</summary>
        public IReadOnlyList<int> SeatsStillToAct()
        {
            var seats = new List<int>();
            int remaining = _engine.ActiveCount - _engine.Trick.Count - 1;
            for (int s = _engine.NextActive(Seat); seats.Count < remaining; s = _engine.NextActive(s)) seats.Add(s);
            return seats;
        }

        /// <summary>Highest led-suit rank on the table, or 0 when leading.</summary>
        public int BestLedRank()
        {
            int best = 0;
            foreach (PlayedCard p in Trick)
                if (p.Card.Suit == LedSuit && p.Card.RankValue > best) best = p.Card.RankValue;
            return best;
        }
    }
}
