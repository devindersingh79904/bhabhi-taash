using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Dealing;
using Bhabhi.Core.Decks;
using Bhabhi.Core.Domain;
using Bhabhi.Core.Logging;
using Bhabhi.Core.Randomness;

namespace Bhabhi.Core.Engine
{
    public enum MoveError
    {
        None = 0,
        MatchOver,
        NotYourTurn,
        CardNotInHand,
        MustLeadAceOfSpades,
        MustFollowSuit,
        TakeDisabled,
        TakeOnlyBeforeLead,
        TakeBlockedForLastTwo,
        MustLeadDrawnCard,
        Busy,
        NotLeftNeighbour,
    }

    /// <summary>
    /// Authoritative Bhabhi rules (game-rules.md). Every command resolves completely before returning and
    /// then reports what happened through <see cref="EventRaised"/>, so listeners always see settled state.
    /// Rejected commands change nothing, and commands sent from inside a listener are rejected as Busy.
    /// </summary>
    public sealed class MatchEngine
    {
        public const int MaxTricks = 500;

        private static readonly Card AceOfSpades = new Card(Suit.Spades, Rank.Ace);

        private readonly IRandomSource _rng;
        private readonly IScoreLogger _log;
        private readonly List<Card>[] _hands;
        private readonly IReadOnlyList<Card>[] _handViews;
        private readonly Queue<GameEvent> _pending = new Queue<GameEvent>();
        private readonly Queue<Action> _pendingLogs = new Queue<Action>();
        private readonly List<PlayedCard> _trick = new List<PlayedCard>();
        private readonly List<Card> _waste = new List<Card>();
        private readonly List<int> _escapeOrder = new List<int>();
        private readonly int _opener;
        private readonly int _totalCards;
        private int _completedTricks;
        private bool _leadIsDrawnCard;
        private bool _delivering;

        public MatchEngine(MatchSettings settings, IRandomSource rng, IScoreLogger log = null)
            : this(settings, rng, log, DealHands(settings, rng, log))
        {
        }

        /// <summary>Starts from explicit hands (scenario tests). The opener is the A♠ holder, else <paramref name="leader"/>.</summary>
        internal MatchEngine(MatchSettings settings, IRandomSource rng, IScoreLogger log, IEnumerable<IEnumerable<Card>> hands, int leader = 0, IEnumerable<Card> waste = null, int completedTricks = 0)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _log = log;
            _hands = hands.Select(h => h.ToList()).ToArray();
            _handViews = _hands.Select(h => (IReadOnlyList<Card>)h.AsReadOnly()).ToArray();
            Trick = _trick.AsReadOnly();
            EscapeOrder = _escapeOrder.AsReadOnly();
            if (waste != null) _waste.AddRange(waste);
            _completedTricks = completedTricks;
            _totalCards = CountCards();
            int aceHolder = Array.FindIndex(_hands, h => h.Contains(AceOfSpades));
            _opener = completedTricks == 0 && aceHolder >= 0 ? aceHolder : leader;
            CurrentSeat = _opener;
        }

        public event Action<GameEvent> EventRaised;

        public MatchSettings Settings { get; }
        public int CurrentSeat { get; private set; }
        public MatchResult Result { get; private set; }
        public bool IsOver => Result != null;
        public bool AwaitingLead => !IsOver && _trick.Count == 0;
        public int TrickNumber => _completedTricks + 1;
        public int WasteCount => _waste.Count;
        public IReadOnlyList<PlayedCard> Trick { get; }
        public IReadOnlyList<int> EscapeOrder { get; }
        internal IReadOnlyList<Card> Waste => _waste;
        public Suit? LedSuit => _trick.Count == 0 ? (Suit?)null : _trick[0].Card.Suit;
        public int ActiveCount => _hands.Length - _escapeOrder.Count;

        public IReadOnlyList<Card> HandOf(int seat) => _handViews[seat];

        public bool IsActive(int seat) => !_escapeOrder.Contains(seat);

        /// <summary>Next active seat clockwise, which is also the left neighbour.</summary>
        public int NextActive(int seat)
        {
            for (int step = 1; step < _hands.Length; step++)
            {
                int candidate = (seat + step) % _hands.Length;
                if (IsActive(candidate)) return candidate;
            }
            return seat;
        }

        public IReadOnlyList<Card> LegalCards(int seat) =>
            _hands[seat].Where(c => ValidatePlay(seat, c) == MoveError.None).ToList();

        public MoveError ValidatePlay(int seat, Card card)
        {
            MoveError turn = ValidateTurn(seat);
            if (turn != MoveError.None) return turn;
            List<Card> hand = _hands[seat];
            if (!hand.Contains(card)) return MoveError.CardNotInHand;
            if (_trick.Count == 0)
                return _completedTricks == 0 && Settings.StrictAceLead && hand.Contains(AceOfSpades) && card != AceOfSpades
                    ? MoveError.MustLeadAceOfSpades
                    : MoveError.None;
            Suit led = _trick[0].Card.Suit;
            return card.Suit != led && hand.Any(c => c.Suit == led) ? MoveError.MustFollowSuit : MoveError.None;
        }

        public MoveError ValidateTakeFromLeft(int seat)
        {
            MoveError turn = ValidateTurn(seat);
            if (turn != MoveError.None) return turn;
            if (!Settings.TakeFromLeft) return MoveError.TakeDisabled;
            if (_trick.Count > 0) return MoveError.TakeOnlyBeforeLead;
            if (ActiveCount <= 2) return MoveError.TakeBlockedForLastTwo;
            return _leadIsDrawnCard ? MoveError.MustLeadDrawnCard : MoveError.None;
        }

        public MoveError Play(int seat, Card card)
        {
            MoveError error = _delivering ? MoveError.Busy : ValidatePlay(seat, card);
            if (error != MoveError.None) return Reject(seat, error);

            _hands[seat].Remove(card);
            _trick.Add(new PlayedCard(seat, card));
            Raise(new GameEvent(GameEventKind.CardPlayed, seat, cards: new[] { card }, count: 1));

            bool offSuit = card.Suit != _trick[0].Card.Suit;
            bool isProtected = _completedTricks == 0 && Settings.Trick1Protected;
            if (offSuit && !isProtected) ResolveThulla(seat);
            else if (_trick.Count == ActiveCount) ResolveCleanTrick(isProtected);
            else SetTurn(NextActive(seat));

            Commit();
            return MoveError.None;
        }

        public MoveError TakeFromLeft(int seat)
        {
            MoveError error = _delivering ? MoveError.Busy : ValidateTakeFromLeft(seat);
            if (error != MoveError.None) return Reject(seat, error);

            int left = NextActive(seat);
            List<Card> taken = _hands[left];
            int count = taken.Count;
            _hands[seat].AddRange(taken);
            taken.Clear();
            Log(LogLevel.INFO, $"take-from-left seat={seat} from={left} cards={count}");
            Raise(new GameEvent(GameEventKind.TookFromLeft, seat, left, count: count));
            Escape(left);
            Commit();
            return MoveError.None;
        }

        public MoveError Concede(int seat)
        {
            if (_delivering) return Reject(seat, MoveError.Busy);
            if (IsOver) return MoveError.MatchOver;
            if (seat < 0 || seat >= _hands.Length || !IsActive(seat)) return Reject(seat, MoveError.NotYourTurn);
            End(seat, EndReason.Conceded);
            Commit();
            return MoveError.None;
        }

        private static IEnumerable<IEnumerable<Card>> DealHands(MatchSettings settings, IRandomSource rng, IScoreLogger log)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            CardDeck deck = CardDeck.CreateStandard52().Shuffled(rng);
            return new Dealer(log).Deal(deck, settings.PlayerCount, settings.DealerSeat).HandsByAbsolutePlayerIndex;
        }

        private MoveError ValidateTurn(int seat)
        {
            if (IsOver) return MoveError.MatchOver;
            return seat == CurrentSeat ? MoveError.None : MoveError.NotYourTurn;
        }

        private MoveError Reject(int seat, MoveError error)
        {
            _log?.Write(LogLevel.WARN, $"move rejected seat={seat} reason={error}");
            return error;
        }

        private void ResolveThulla(int thrower)
        {
            int receiver = HighestOfLedSuit();
            Card[] pile = _trick.Select(p => p.Card).ToArray();
            bool drawnLead = _leadIsDrawnCard;
            int activeBefore = ActiveCount;
            FinishTrick();
            _hands[receiver].AddRange(pile);
            Log(LogLevel.INFO, $"thulla by={thrower} pickup={receiver} cards={pile.Length} trick={_completedTricks}");
            Raise(new GameEvent(GameEventKind.Thulla, receiver, thrower, pile, pile.Length));

            if (drawnLead && activeBefore == 2)
            {
                Escape(thrower);
                End(receiver, EndReason.ThullaOnDrawnLead);
                return;
            }
            EscapeEmptyHands(receiver, except: receiver);
            StartNextTrick(receiver);
        }

        private void ResolveCleanTrick(bool isProtected)
        {
            int winner = isProtected ? _opener : HighestOfLedSuit();
            Card[] cards = _trick.Select(p => p.Card).ToArray();
            FinishTrick();
            Log(LogLevel.INFO, $"trick clean winner={winner} trick={_completedTricks}");
            Raise(new GameEvent(GameEventKind.TrickClean, winner, cards: cards, count: cards.Length));
            EscapeEmptyHands(winner, except: winner);

            if (_hands[winner].Count > 0)
            {
                _waste.AddRange(cards);
                StartNextTrick(winner);
                return;
            }
            if (ActiveCount == 1)
            {
                _waste.AddRange(cards);
                End(winner, EndReason.SimultaneousEmpty);
                return;
            }

            // Free escape needs at least two opponents left; against one, the winner must still draw.
            bool mustDraw = Settings.LastCardMode != LastCardMode.FreeEscape || ActiveCount == 2;
            bool drew = mustDraw && DrawLastChanceCard(winner);
            _waste.AddRange(cards);
            int leader = winner;
            if (!drew)
            {
                leader = NextActive(winner);
                Escape(winner);
            }
            _leadIsDrawnCard = drew;
            StartNextTrick(leader);
        }

        /// <summary>Draws from the prior waste (current trick excluded), falling back to the left neighbour.</summary>
        private bool DrawLastChanceCard(int seat)
        {
            if (Settings.LastCardMode != LastCardMode.NeighborDraw && _waste.Count > 0)
            {
                MoveRandomCard(_waste, _hands[seat]);
                Log(LogLevel.INFO, $"last-card draw seat={seat} source=waste");
                Raise(new GameEvent(GameEventKind.DrewFromWaste, seat, count: 1));
                return true;
            }
            int left = NextActive(seat);
            if (left == seat || _hands[left].Count == 0) return false;
            MoveRandomCard(_hands[left], _hands[seat]);
            Log(LogLevel.INFO, $"last-card draw seat={seat} source=seat{left}");
            Raise(new GameEvent(GameEventKind.DrewFromNeighbor, seat, left, count: 1));
            if (_hands[left].Count == 0) Escape(left);
            return true;
        }

        private void MoveRandomCard(List<Card> from, List<Card> to)
        {
            int index = _rng.NextNonNegativeBelow(from.Count);
            to.Add(from[index]);
            from.RemoveAt(index);
        }

        private void FinishTrick()
        {
            _trick.Clear();
            _completedTricks++;
            _leadIsDrawnCard = false;
        }

        private void StartNextTrick(int leader)
        {
            if (ActiveCount == 1) End(leader, EndReason.LastPlayerHolding);
            else if (_completedTricks >= MaxTricks) End(LargestHand(), EndReason.TrickCap);
            else SetTurn(leader);
        }

        private int HighestOfLedSuit()
        {
            PlayedCard best = _trick[0];
            foreach (PlayedCard p in _trick)
                if (p.Card.Suit == best.Card.Suit && p.Card.RankValue > best.Card.RankValue) best = p;
            return best.Seat;
        }

        private int LargestHand()
        {
            int best = CurrentSeat;
            for (int s = 0; s < _hands.Length; s++)
                if (IsActive(s) && _hands[s].Count > _hands[best].Count) best = s;
            return best;
        }

        /// <summary>Safe order for simultaneous exits is clockwise from <paramref name="from"/>.</summary>
        private void EscapeEmptyHands(int from, int except)
        {
            for (int step = 0; step < _hands.Length; step++)
            {
                int seat = (from + step) % _hands.Length;
                if (seat != except && IsActive(seat) && _hands[seat].Count == 0) Escape(seat);
            }
        }

        private void Escape(int seat)
        {
            _escapeOrder.Add(seat);
            Log(LogLevel.INFO, $"SAFE#{_escapeOrder.Count} seat={seat}");
            Raise(new GameEvent(GameEventKind.Escaped, seat, count: _escapeOrder.Count));
        }

        private void SetTurn(int seat)
        {
            CurrentSeat = seat;
            Raise(new GameEvent(GameEventKind.TurnChanged, seat));
        }

        private void End(int loser, EndReason reason)
        {
            CurrentSeat = loser;
            Result = new MatchResult(loser, reason, _escapeOrder.ToArray(), _completedTricks, _hands.Length);
            Log(reason == EndReason.TrickCap ? LogLevel.FATAL : LogLevel.INFO, $"match over loser={loser} reason={reason} tricks={_completedTricks}");
            Raise(new GameEvent(GameEventKind.MatchEnded, loser));
        }

        private void VerifyConservation()
        {
            int total = CountCards();
            int unique = _hands.SelectMany(h => h).Concat(_waste).Concat(_trick.Select(p => p.Card)).Distinct().Count();
            if (total == _totalCards && unique == total) return;
            string message = $"card conservation broken total={total} unique={unique} expected={_totalCards}";
            _log?.Write(LogLevel.FATAL, message);
            throw new DealIntegrityException(message);
        }

        private int CountCards() => _waste.Count + _trick.Count + _hands.Sum(h => h.Count);

        private void Raise(GameEvent e) => _pending.Enqueue(e);

        private void Log(LogLevel level, string message, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            if (_log != null) _pendingLogs.Enqueue(() => _log.Write(level, message, file, line));
        }

        /// <summary>Checks the finished command, then writes its logs and delivers its events. A throwing listener or logger cannot stop the others.</summary>
        private void Commit()
        {
            VerifyConservation();
            ExceptionDispatchInfo failure = null;
            _delivering = true;
            while (_pendingLogs.Count > 0) Guard(_pendingLogs.Dequeue(), ref failure);
            while (_pending.Count > 0)
            {
                GameEvent e = _pending.Dequeue();
                if (EventRaised == null) continue;
                foreach (Action<GameEvent> listener in EventRaised.GetInvocationList())
                    Guard(() => listener(e), ref failure);
            }
            _delivering = false;
            failure?.Throw();
        }

        private static void Guard(Action action, ref ExceptionDispatchInfo failure)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = failure ?? ExceptionDispatchInfo.Capture(ex);
            }
        }
    }
}
