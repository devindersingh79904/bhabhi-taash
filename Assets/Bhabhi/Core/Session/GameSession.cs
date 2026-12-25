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
        private const int DeckSize = 52;

        private readonly IRandomSource _rng;
        private readonly BotMemory _memory;
        private readonly IBot[] _bots;
        private readonly Queue<GameEvent> _events = new Queue<GameEvent>();
        private readonly List<Card?> _moves = new List<Card?>();
        private readonly IReadOnlyList<Card>[] _dealt;
        private readonly RecordedRandom _draws;
        private int _revealedSeat = Nobody;

        public GameSession(MatchSettings settings, IReadOnlyList<SeatConfig> seats, IRandomSource rng, IScoreLogger log = null)
            : this(settings, seats, rng, log, new RecordedRandom(rng))
        {
        }

        private GameSession(MatchSettings settings, IReadOnlyList<SeatConfig> seats, IRandomSource rng, IScoreLogger log, RecordedRandom draws)
            : this(new MatchEngine(settings, draws, log), seats, rng, draws)
        {
            draws.Clear();
        }

        internal GameSession(MatchEngine engine, IReadOnlyList<SeatConfig> seats, IRandomSource rng, RecordedRandom draws = null)
        {
            if (seats.Count != engine.Settings.PlayerCount) throw new ArgumentException("one seat config per player is required", nameof(seats));
            if (!seats.Any(s => s.IsHuman)) throw new ArgumentException("at least one human is required", nameof(seats));
            Engine = engine;
            Seats = seats;
            _rng = rng;
            _memory = new BotMemory(engine);
            _bots = seats.Select(s => s.Bot == null ? null : BotFactory.Create(s.Bot.Value, rng)).ToArray();
            _draws = draws;
            _dealt = seats.Select((_, i) => (IReadOnlyList<Card>)engine.HandOf(i).ToArray()).ToArray();
            engine.EventRaised += OnEvent;
        }

        /// <summary>Raised after every accepted move, when the match is ready to be saved.</summary>
        public event Action Moved;

        public MatchEngine Engine { get; }
        public IReadOnlyList<SeatConfig> Seats { get; }
        internal BotMemory Memory => _memory;

        /// <summary>Whether any card has been played or taken since the deal.</summary>
        public bool HasStarted => _moves.Count > 0;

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

        /// <summary>Every human is safe and only bots are left, so the rest changes nothing for the players' own result.</summary>
        public bool OnlyBotsLeft => ActiveHumans == 0 && !Engine.IsOver;

        /// <summary>
        /// The last human still playing is sure to get out on this trick, whatever anybody plays: they face one bot,
        /// hold one card and do not lead, and that card cannot win the trick. Everything used here is known to that
        /// player: their own card, the card on the table and that a two is the lowest card.
        /// </summary>
        public bool HumanCannotLose
        {
            get
            {
                if (!LastHumanFacesOneBot(out int human, out int bot) || Engine.HandOf(human).Count != 1) return false;
                Card card = Engine.HandOf(human)[0];
                if (Engine.Trick.Count == 0) return Engine.CurrentSeat == bot && card.Rank == Rank.Two;
                return Engine.Trick[0].Seat == bot && GetsOut(card, Engine.Trick[0].Card);
            }
        }

        /// <summary>
        /// The last human still playing is sure to lose on this trick, whatever they play: the bot's single card gets
        /// it out against every card they may lead. This reads the bot's card, but only tells the player a result
        /// that nothing can change any more.
        /// </summary>
        public bool HumanCannotWin
        {
            get
            {
                if (!LastHumanFacesOneBot(out int human, out int bot) || Engine.HandOf(bot).Count != 1) return false;
                Card card = Engine.HandOf(bot)[0];
                if (Engine.Trick.Count == 0) return Engine.CurrentSeat == human && Engine.LegalCards(human).All(led => GetsOut(card, led));
                return Engine.Trick[0].Seat == human && GetsOut(card, Engine.Trick[0].Card);
            }
        }

        /// <summary>Whether leaving now counts as giving up.</summary>
        public bool LeavingConcedes => ActiveHumans > 0 && !HumanCannotLose && !HumanCannotWin;

        private bool LastHumanFacesOneBot(out int human, out int bot)
        {
            human = bot = Nobody;
            if (Engine.IsOver || Engine.ActiveCount != 2 || ActiveHumans != 1) return false;
            human = Enumerable.Range(0, Seats.Count).First(i => Seats[i].IsHuman && Engine.IsActive(i));
            bot = Engine.NextActive(human);
            return true;
        }

        /// <summary>A last card that does not win the trick leaves its player with nothing: it is thrown off suit, or it is lower.</summary>
        private static bool GetsOut(Card last, Card led) => last.Suit != led.Suit || last.RankValue < led.RankValue;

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
            Phase == SessionPhase.HumanTurn ? Report(Engine.Play(Engine.CurrentSeat, card)) : MoveError.NotYourTurn;

        public MoveError TakeFromLeft() =>
            Phase == SessionPhase.HumanTurn ? Report(Engine.TakeFromLeft(Engine.CurrentSeat)) : MoveError.NotYourTurn;

        /// <summary>
        /// A good legal card for the player whose turn it is, or null. It comes from the strongest bot, which sees
        /// only this player's own hand and what everybody saw on the table.
        /// </summary>
        public Card? Suggest() =>
            Phase == SessionPhase.HumanTurn ? new HardBot().Choose(new BotView(Engine, _memory, Engine.CurrentSeat)) : (Card?)null;

        /// <summary>The only move the player has, or null when there is a choice, which includes taking from the left.</summary>
        public Card? OnlyMove()
        {
            if (Phase != SessionPhase.HumanTurn || Engine.ValidateTakeFromLeft(Engine.CurrentSeat) == MoveError.None) return null;
            IReadOnlyList<Card> legal = Engine.LegalCards(Engine.CurrentSeat);
            return legal.Count == 1 ? legal[0] : (Card?)null;
        }

        /// <summary>Why long-pressing <paramref name="targetSeat"/> is not allowed now, or None.</summary>
        public MoveError ValidateTakeTarget(int targetSeat)
        {
            if (Phase != SessionPhase.HumanTurn) return MoveError.NotYourTurn;
            if (targetSeat != Engine.NextActive(Engine.CurrentSeat)) return MoveError.NotLeftNeighbour;
            return Engine.ValidateTakeFromLeft(Engine.CurrentSeat);
        }

        public int BotDelayMs(bool fast) =>
            BotPacing.DelayMs(Engine.LegalCards(Engine.CurrentSeat).Count, OnlyBotsLeft, _rng, fast ? 2 : 1);

        public void PlayBotTurn()
        {
            if (Phase == SessionPhase.BotTurn) Report(MoveBot());
        }

        /// <summary>Everything needed to continue later with <see cref="TryResume"/>.</summary>
        public SavedMatch Save(int playedSeconds) =>
            new SavedMatch(Engine.Settings, Seats, _dealt, _moves, _draws?.Numbers ?? Array.Empty<int>(), playedSeconds);

        /// <summary>Rebuilds a saved match by replaying it through the rules. False when it does not fit them, for example after damage.</summary>
        public static bool TryResume(SavedMatch saved, IReadOnlyList<SeatConfig> seats, IRandomSource rng, IScoreLogger log, out GameSession session)
        {
            session = null;
            if (seats.Count != saved.Settings.PlayerCount || saved.Hands.Count != seats.Count || !seats.Any(s => s.IsHuman)) return false;
            List<Card> cards = saved.Hands.SelectMany(h => h).ToList();
            if (cards.Count != DeckSize || cards.Distinct().Count() != DeckSize || saved.Hands.Any(h => h.Count == 0)) return false;

            var draws = new RecordedRandom(rng, saved.Draws);
            var resumed = new GameSession(new MatchEngine(saved.Settings, draws, log, saved.Hands), seats, rng, draws);
            if (!resumed.Replay(saved.Moves) || !draws.FinishReplay())
            {
                resumed.Dispose();
                return false;
            }
            resumed._events.Clear();
            session = resumed;
            return true;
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

        /// <summary>Settles the match when the player leaves: they concede, or if the result is already certain, it is played out.</summary>
        public void Leave()
        {
            _events.Clear();
            if (Engine.IsOver) return;
            if (LeavingConcedes)
            {
                Concede();
                return;
            }
            while (!Engine.IsOver)
            {
                int seat = Engine.CurrentSeat;
                // A human still here cannot change the result, whichever card it is.
                if (Seats[seat].IsHuman) Engine.Play(seat, Engine.LegalCards(seat)[0]);
                else MoveBot();
                _events.Clear();
            }
        }

        public void Dispose()
        {
            Engine.EventRaised -= OnEvent;
            _memory.Dispose();
            _events.Clear();
        }

        private MoveError MoveBot()
        {
            int seat = Engine.CurrentSeat;
            return Engine.Play(seat, _bots[seat].Choose(new BotView(Engine, _memory, seat)));
        }

        private MoveError Report(MoveError error)
        {
            if (error == MoveError.None) Moved?.Invoke();
            return error;
        }

        private bool Replay(IEnumerable<Card?> moves)
        {
            try
            {
                return moves.All(m => (m == null ? Engine.TakeFromLeft(Engine.CurrentSeat) : Engine.Play(Engine.CurrentSeat, m.Value)) == MoveError.None);
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private void OnEvent(GameEvent e)
        {
            if (e.Kind == GameEventKind.CardPlayed) _moves.Add(e.Cards[0]);
            else if (e.Kind == GameEventKind.TookFromLeft) _moves.Add(null);
            _events.Enqueue(e);
        }
    }
}
