using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Logging;
using Bhabhi.Core.Randomness;

namespace Bhabhi.Core.Session
{
    public enum SessionPhase
    {
        Replaying,
        BotTurn,
        PrivacyShield,
        HumanTurn,
        Over,
    }

    /// <summary>
    /// One match as the game screen sees it: queues events for animation, runs bots, and decides whose hand
    /// may be shown. The screen polls <see cref="Phase"/> and never contains rules itself.
    /// </summary>
    public sealed class GameSession : IDisposable
    {
        private const int Nobody = -1;

        private readonly IRandomSource _rng;
        private readonly BotMemory _memory;
        private readonly IBot[] _bots;
        private readonly Queue<GameEvent> _events = new Queue<GameEvent>();
        private int _revealedSeat = Nobody;

        public GameSession(MatchSettings settings, IReadOnlyList<SeatConfig> seats, IRandomSource rng, IScoreLogger log = null)
            : this(new MatchEngine(settings, rng, log), seats, rng)
        {
        }

        internal GameSession(MatchEngine engine, IReadOnlyList<SeatConfig> seats, IRandomSource rng)
        {
            if (seats.Count != engine.Settings.PlayerCount) throw new ArgumentException("one seat config per player is required", nameof(seats));
            if (!seats.Any(s => s.IsHuman)) throw new ArgumentException("at least one human is required", nameof(seats));
            Engine = engine;
            Seats = seats;
            _rng = rng;
            _memory = new BotMemory(engine);
            _bots = seats.Select(s => s.Bot == null ? null : BotFactory.Create(s.Bot.Value, rng)).ToArray();
            engine.EventRaised += _events.Enqueue;
        }

        public MatchEngine Engine { get; }
        public IReadOnlyList<SeatConfig> Seats { get; }
        public bool IsPassAndPlay => Seats.Count(s => s.IsHuman) > 1;

        public SessionPhase Phase
        {
            get
            {
                if (_events.Count > 0) return SessionPhase.Replaying;
                if (Engine.IsOver) return SessionPhase.Over;
                if (!Seats[Engine.CurrentSeat].IsHuman) return SessionPhase.BotTurn;
                return NeedsShield ? SessionPhase.PrivacyShield : SessionPhase.HumanTurn;
            }
        }

        /// <summary>The seat whose cards may be drawn face up, or -1 while every hand must stay hidden.</summary>
        public int VisibleSeat
        {
            get
            {
                if (!IsPassAndPlay) return FirstHuman;
                return Engine.IsOver || HumanMustReveal ? Nobody : _revealedSeat;
            }
        }

        private int FirstHuman => Seats.TakeWhile(s => !s.IsHuman).Count();
        private int ActiveHumans => Enumerable.Range(0, Seats.Count).Count(i => Seats[i].IsHuman && Engine.IsActive(i));
        private bool HumanMustReveal => Seats[Engine.CurrentSeat].IsHuman && _revealedSeat != Engine.CurrentSeat;

        private bool NeedsShield => IsPassAndPlay && HumanMustReveal;

        public bool TryNextEvent(out GameEvent e) => _events.TryDequeue(out e);

        /// <summary>The named player confirms that they are holding the phone.</summary>
        public void ConfirmShield()
        {
            if (Phase == SessionPhase.PrivacyShield) _revealedSeat = Engine.CurrentSeat;
        }

        /// <summary>Call when the app loses focus so a shared phone never resumes with cards showing.</summary>
        public void HideHands() => _revealedSeat = Nobody;

        public MoveError PlayCard(Card card) =>
            Phase == SessionPhase.HumanTurn ? Engine.Play(Engine.CurrentSeat, card) : MoveError.NotYourTurn;

        public MoveError TakeFromLeft() =>
            Phase == SessionPhase.HumanTurn ? Engine.TakeFromLeft(Engine.CurrentSeat) : MoveError.NotYourTurn;

        /// <summary>Why long-pressing <paramref name="targetSeat"/> is not allowed now, or None.</summary>
        public MoveError ValidateTakeTarget(int targetSeat)
        {
            if (Phase != SessionPhase.HumanTurn) return MoveError.NotYourTurn;
            if (targetSeat != Engine.NextActive(Engine.CurrentSeat)) return MoveError.NotLeftNeighbour;
            return Engine.ValidateTakeFromLeft(Engine.CurrentSeat);
        }

        public int BotDelayMs(bool fast) =>
            BotPacing.DelayMs(Engine.LegalCards(Engine.CurrentSeat).Count, ActiveHumans == 0, _rng, fast ? 2 : 1);

        public void PlayBotTurn()
        {
            if (Phase != SessionPhase.BotTurn) return;
            int seat = Engine.CurrentSeat;
            Engine.Play(seat, _bots[seat].Choose(new BotView(Engine, _memory, seat)));
        }

        /// <summary>
        /// Leaving early. A solo player concedes only if still in the match; on a shared phone the human whose
        /// turn it is concedes, or the first human still playing. Pending animations are dropped.
        /// </summary>
        public bool Concede()
        {
            int seat = Seats[Engine.CurrentSeat].IsHuman ? Engine.CurrentSeat
                : Enumerable.Range(0, Seats.Count).Where(i => Seats[i].IsHuman && Engine.IsActive(i)).DefaultIfEmpty(Nobody).First();
            if (seat == Nobody || Engine.Concede(seat) != MoveError.None) return false;
            _events.Clear();
            return true;
        }

        /// <summary>Settles the match when the player leaves: they concede, or if already safe the bots play it out.</summary>
        public void Leave()
        {
            _events.Clear();
            if (Engine.IsOver) return;
            if (ActiveHumans > 0)
            {
                Concede();
                return;
            }
            while (!Engine.IsOver)
            {
                PlayBotTurn();
                _events.Clear();
            }
        }

        public void Dispose()
        {
            Engine.EventRaised -= _events.Enqueue;
            _memory.Dispose();
            _events.Clear();
        }
    }
}
