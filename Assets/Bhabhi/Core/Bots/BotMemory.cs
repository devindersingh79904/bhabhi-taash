using System;
using System.Collections.Generic;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;

namespace Bhabhi.Core.Bots
{
    /// <summary>
    /// What an attentive player could remember from public events: discarded cards, known voids and picked-up
    /// cards. It listens only to <see cref="GameEvent"/>, which never carries hidden cards.
    /// </summary>
    public sealed class BotMemory : IDisposable
    {
        private readonly MatchEngine _engine;
        private readonly HashSet<Card> _discarded = new HashSet<Card>();
        private readonly HashSet<Card>[] _known;
        private readonly bool[,] _void;
        private Suit? _led;

        public BotMemory(MatchEngine engine)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            int seats = engine.Settings.PlayerCount;
            _known = new HashSet<Card>[seats];
            for (int i = 0; i < seats; i++) _known[i] = new HashSet<Card>();
            _void = new bool[seats, 4];
            _engine.EventRaised += OnEvent;
        }

        public bool IsDiscarded(Card card) => _discarded.Contains(card);

        public bool IsKnownVoid(int seat, Suit suit) => _void[seat, (int)suit];

        public IReadOnlyCollection<Card> KnownCards(int seat) => _known[seat];

        public void Dispose() => _engine.EventRaised -= OnEvent;

        private void OnEvent(GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.CardPlayed:
                    Card card = e.Cards[0];
                    _known[e.Seat].Remove(card);
                    if (_led == null) _led = card.Suit;
                    else if (card.Suit != _led) _void[e.Seat, (int)_led.Value] = true;
                    break;
                case GameEventKind.TrickClean:
                    _discarded.UnionWith(e.Cards);
                    _led = null;
                    break;
                case GameEventKind.Thulla:
                    _led = null;
                    foreach (Card c in e.Cards) Learn(e.Seat, c);
                    break;
                case GameEventKind.TookFromLeft:
                    _known[e.Seat].UnionWith(_known[e.OtherSeat]);
                    _known[e.OtherSeat].Clear();
                    for (int s = 0; s < 4; s++) _void[e.Seat, s] &= _void[e.OtherSeat, s];
                    break;
                case GameEventKind.DrewFromWaste:
                    // Some discarded card is back in play and nobody saw which, so earlier discards are uncertain.
                    _discarded.Clear();
                    ForgetVoids(e.Seat);
                    break;
                case GameEventKind.DrewFromNeighbor:
                    _known[e.OtherSeat].Clear();
                    ForgetVoids(e.Seat);
                    break;
            }
        }

        private void Learn(int seat, Card card)
        {
            _known[seat].Add(card);
            _void[seat, (int)card.Suit] = false;
        }

        private void ForgetVoids(int seat)
        {
            for (int s = 0; s < 4; s++) _void[seat, s] = false;
        }
    }
}
