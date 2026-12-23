using Bhabhi.Core.Cards;

namespace Bhabhi.Core.Engine
{
    public readonly struct PlayedCard
    {
        public PlayedCard(int seat, Card card)
        {
            Seat = seat;
            Card = card;
        }

        public int Seat { get; }
        public Card Card { get; }
    }
}
