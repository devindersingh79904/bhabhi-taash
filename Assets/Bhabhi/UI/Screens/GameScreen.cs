using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Audio;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bhabhi.UI.Screens
{
    /// <summary>
    /// The table. It replays <see cref="GameSession"/> events as animations and sends the player's choices back;
    /// every rule question is answered by the engine.
    /// </summary>
    internal sealed class GameScreen : AppScreen
    {
        private const int DealRounds = 3;
        private const float PlaySeconds = 0.24f;
        private const float ShuffleSeconds = 0.75f;
        private const float TrickPauseSeconds = 1.0f;
        private const float BannerSeconds = 1.1f;
        private const long LongPressMs = 500;
        private const long ExplainMs = 1500;
        private const float SeatHalfWidth = 42;
        private const float SeatHalfHeight = 42;
        private const float TrickHalfWidth = 24;
        private const float TrickHalfHeight = 34;
        private const float RaisedCardSpace = 22;
        private const float HandBottomSpace = 2;
        private const float ChipsHeight = 52;
        private const float ShortestTable = 260;

        private readonly GameSession _session;
        private readonly int[] _counts;
        private readonly int[] _safeRank;
        private readonly SeatView[] _seatViews;
        private readonly List<(int seat, CardView view)> _trick = new List<(int, CardView)>();
        private readonly List<CardView> _handViews = new List<CardView>();
        private readonly List<(int seat, Card card)> _lastTrick = new List<(int, Card)>();

        private VisualElement _screen;
        private VisualElement _table;
        private VisualElement _shield;
        private VisualElement _pauseMenu;
        private VisualElement _actions;
        private VisualElement _chips;
        private ScrollView _hand;
        private Label _status;
        private Label _hint;
        private Button _waste;
        private Button _last;
        private Button _play;
        private Coroutine _loop;
        private CardView _selected;
        private Label _mine;
        private float _playedSeconds;
        private int _viewer;
        private int _wasteCount;
        private int _lastTaker;
        private bool _finished;
        private bool _dealing = true;

        /// <summary>Shows the session as it stands: freshly dealt, or resumed in the middle of a trick.</summary>
        public GameScreen(App app, GameSession session, float playedSeconds = 0) : base(app)
        {
            _session = session;
            _playedSeconds = playedSeconds;
            _wasteCount = session.Engine.WasteCount;
            int n = session.Seats.Count;
            _counts = Enumerable.Range(0, n).Select(i => session.Engine.HandOf(i).Count).ToArray();
            _safeRank = new int[n];
            for (int i = 0; i < session.Engine.EscapeOrder.Count; i++) _safeRank[session.Engine.EscapeOrder[i]] = i + 1;
            _seatViews = new SeatView[n];
            _viewer = Math.Max(0, session.VisibleSeat);
        }

        internal GameSession Session => _session;
        internal bool IsDealing => _dealing;

        private GameSettings Settings => App.Data.Settings;
        private bool Paused => !App.Focused || _pauseMenu != null || App.Root.Q("dialog") != null;

        public override VisualElement Build()
        {
            _status = Ui.Text(string.Empty, "heading grow center");
            _hint = Ui.Text(string.Empty, "hint body");
            _waste = Ui.Button(string.Empty, "waste", ShowLastTrick);
            _last = Ui.Button(string.Empty, "last-trick", ShowLastTrick);
            _mine = Ui.Text(string.Empty, "header-spacer caption center mine");
            _table = Ui.Box("table", new TableFelt(App), _last, _waste);
            _table.RegisterCallback<GeometryChangedEvent>(_ => PlaceSeats());
            for (int i = 0; i < _seatViews.Length; i++)
            {
                int seat = i;
                _seatViews[i] = new SeatView(Avatar(_session.Seats[i].Name, i == 0 ? App.Data.Profile.Avatar : i), _session.Seats[i].Name, () => AskTake(seat));
                AddLongPress(_seatViews[i], () => AskTake(seat));
                _table.Add(_seatViews[i]);
            }
            foreach (PlayedCard played in _session.Engine.Trick) AddTrickCard(played.Seat, played.Card);

            _play = Ui.Button(T("play"), "btn-primary play", PlaySelected);
            _actions = Ui.Box("actions", _play);
            _chips = Ui.Box("chips");
            _hand = new ScrollView(ScrollViewMode.Horizontal) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden };
            _hand.AddToClassList("hand");
            _hand.RegisterCallback<GeometryChangedEvent>(e => 
            {
                if (Mathf.Approximately(e.oldRect.width, e.newRect.width)) return;
                if (_handViews.Count == 0) RefreshHand();
                else RedrawHand();
            });

            _screen = Ui.Box("screen game",
                Ui.Box("game-bar", Ui.Button(T("menu"), "btn-small", OnBack), _status, _mine),
                _table, _hint, _actions, _chips, _hand);
            RefreshSeats();
            RefreshTurn();
            _loop = App.StartCoroutine(Loop());
            return _screen;
        }

        public override void OnBack()
        {
            if (_finished || _session.Engine.IsOver) return;
            if (_pauseMenu != null) ClosePauseMenu();
            else OpenPauseMenu();
        }

        /// <summary>On a shared phone the cards go at once, whatever is being animated.</summary>
        public override void OnHidden()
        {
            _session.HideHands();
            if (_session.VisibleSeat >= 0) return;
            if (_pauseMenu == null) App.Root.Q("dialog")?.RemoveFromHierarchy();
            RefreshHand();
        }

        internal TimeSpan PlayedTime => TimeSpan.FromSeconds(_playedSeconds);

        public override void Tick(float seconds)
        {
            if (!_finished && !Paused) _playedSeconds += seconds;
        }

        public override void Dispose()
        {
            _finished = true;
            if (_loop != null) App.StopCoroutine(_loop);
            _pauseMenu?.RemoveFromHierarchy();
            App.Root.Q("dialog")?.RemoveFromHierarchy();
            _session.Dispose();
        }

        private IEnumerator Loop()
        {
            yield return null;
            if (!_session.HasStarted) yield return Deal();
            _dealing = false;
            RefreshTurn();
            while (true)
            {
                while (Paused) yield return null;
                switch (_session.Phase)
                {
                    case SessionPhase.Replaying:
                        _session.TryNextEvent(out GameEvent e);
                        yield return Replay(e);
                        break;
                    case SessionPhase.BotTurn:
                        RefreshTurn();
                        yield return WaitExactly(_session.BotDelayMs(Settings.FastBots) / 1000f);
                        if (!Paused) _session.PlayBotTurn();
                        break;
                    case SessionPhase.PrivacyShield:
                        yield return ShowShield();
                        break;
                    case SessionPhase.HumanTurn:
                        yield return HumanTurn();
                        break;
                    case SessionPhase.Over:
                        _finished = true;
                        yield return Wait(0.6f);
                        App.FinishMatch(_session, PlayedTime);
                        yield break;
                }
            }
        }

        private IEnumerator Deal()
        {
            if (Settings.ReduceMotion) yield break;
            _hand.style.visibility = Visibility.Hidden;
            VisualElement deck = Ui.Box("card trick-card card-back");
            _table.Add(deck);
            App.Sounds.Play(Sound.Shuffle);
            yield return null;
            PutCard(deck, Table.Centre);
            yield return Wait(ShuffleSeconds);
            for (int round = 0; round < DealRounds; round++)
            {
                VisualElement[] backs = _seatViews.Select(_ => Ui.Box("card trick-card card-back")).ToArray();
                foreach (VisualElement back in backs) _table.Add(back);
                App.Sounds.Play(Sound.Deal);
                yield return Move(backs, _ => Table.Centre, SeatPoint);
                foreach (VisualElement back in backs) back.RemoveFromHierarchy();
            }
            deck.RemoveFromHierarchy();
            _hand.style.visibility = Visibility.Visible;
        }

        private IEnumerator HumanTurn()
        {
            _viewer = _session.Engine.CurrentSeat;
            PlaceSeats();
            RefreshHand();
            RefreshTurn();
            App.Sounds.Play(Sound.Turn);
            App.Haptics.Nudge();
            while (_session.Phase == SessionPhase.HumanTurn) yield return null;
            Select(null);
            RefreshTurn();
            if (_session.VisibleSeat < 0) RefreshHand();
        }

        private IEnumerator ShowShield()
        {
            RefreshHand();
            _shield = Ui.Box("overlay shield");
            _shield.name = "shield";
            FillShield();
            _screen.Add(_shield);
            while (_session.Phase == SessionPhase.PrivacyShield) yield return null;
            _shield.RemoveFromHierarchy();
            _shield = null;
        }

        private void FillShield()
        {
            string name = _session.Seats[_session.Engine.CurrentSeat].Name;
            _shield.Clear();
            _shield.Add(Ui.Box("shield-body",
                    Ui.Text(T("passTitle"), "title").Shrink(),
                    Ui.Text(T("passTo", name), "heading gold center gap"),
                    Ui.Text(T("passBody", name), "body center gap"),
                Recap(),
                    Ui.Button(T("ready", name), "btn-primary", _session.ConfirmShield)));
        }

        /// <summary>What is already public: the cards in this trick and the size of the waste pile.</summary>
        private VisualElement Recap()
        {
            VisualElement cards = Ui.Box("recap");
            foreach ((int _, CardView view) in _trick) cards.Add(new CardView(view.Card, Settings.FourColorDeck, "recap-card"));
            return Ui.Box("gap", cards, Ui.Text(T("waste", _wasteCount), "caption center"));
        }

        private IEnumerator Replay(GameEvent e)
        {
            string name = _session.Seats[e.Seat].Name;
            switch (e.Kind)
            {
                case GameEventKind.CardPlayed:
                    yield return AnimatePlay(e.Seat, e.Cards[0]);
                    break;
                case GameEventKind.TrickClean:
                    yield return Wait(TrickPauseSeconds * 0.7f);
                    RememberTrick(-1);
                    yield return SweepTrick(WastePoint());
                    _wasteCount += e.Count;
                    break;
                case GameEventKind.Thulla:
                    App.Sounds.Play(Sound.Thulla);
                    App.Haptics.Thud();
                    yield return Banner(T("thulla", name, e.Count), "banner-thulla", TrickPauseSeconds + 0.4f);
                    RememberTrick(e.Seat);
                    yield return SweepTrick(SeatPoint(e.Seat));
                    _counts[e.Seat] += e.Count;
                    if (e.Seat == _session.VisibleSeat) RefreshHand();
                    break;
                case GameEventKind.TookFromLeft:
                    _counts[e.Seat] += e.Count;
                    _counts[e.OtherSeat] = 0;
                    if (e.Seat == _session.VisibleSeat) RefreshHand();
                    yield return Banner(T("took", name, _session.Seats[e.OtherSeat].Name), string.Empty, BannerSeconds);
                    break;
                case GameEventKind.DrewFromWaste:
                case GameEventKind.DrewFromNeighbor:
                    _counts[e.Seat]++;
                    if (e.Kind == GameEventKind.DrewFromWaste) _wasteCount--;
                    else _counts[e.OtherSeat]--;
                    if (_session.VisibleSeat >= 0) RefreshHand();
                    yield return Banner(T("drew", name), string.Empty, BannerSeconds);
                    break;
                case GameEventKind.Escaped:
                    _safeRank[e.Seat] = e.Count;
                    RefreshSeats();
                    App.Sounds.Play(Sound.Safe);
                    yield return Banner(T("escaped", name), string.Empty, BannerSeconds);
                    break;
                case GameEventKind.MatchEnded:
                    App.Sounds.Play(!_session.IsPassAndPlay && e.Seat == 0 ? Sound.Lose : Sound.Safe);
                    App.Haptics.Thud();
                    break;
            }
            ShowReactions(e);
            RefreshSeats();
        }

        private IEnumerator AnimatePlay(int seat, Card card)
        {
            _counts[seat]--;
            Vector2 from = SeatPoint(seat);
            CardView inHand = _handViews.FirstOrDefault(v => v.Card == card);
            if (seat == _viewer && inHand != null)
            {
                from = _table.WorldToLocal(inHand.worldBound.center);
                _handViews.Remove(inHand);
                inHand.RemoveFromHierarchy();
            }
            CardView view = AddTrickCard(seat, card);
            StackTrick();
            App.Sounds.Play(Sound.Slide);
            if (seat == _viewer) App.Haptics.Tick();
            if (seat == _session.VisibleSeat) ShowHand(_handViews.Select(v => v.Card).ToList());
            yield return Move(new[] { view }, _ => from, _ => TrickPoint(seat));
            App.Sounds.Play(Sound.Place);
        }

        private CardView AddTrickCard(int seat, Card card)
        {
            var view = new CardView(card, Settings.FourColorDeck, "trick-card") { pickingMode = PickingMode.Ignore };
            _trick.Add((seat, view));
            _table.Add(view);
            ShowLastTrickOnTable();
            return view;
        }

        /// <summary>Lower cards go on top, so an overlap never hides the rank in a card's top-left corner.</summary>
        private void StackTrick()
        {
            foreach ((int _, CardView placed) in _trick.OrderBy(t => TrickPoint(t.seat).y)) placed.BringToFront();
        }

        /// <summary>Kept for the player who looked away. These cards were face up on the table, so nothing secret is shown.</summary>
        private void RememberTrick(int taker)
        {
            _lastTaker = taker;
            _lastTrick.Clear();
            _lastTrick.AddRange(_trick.Select(t => (t.seat, t.view.Card)));
        }

        /// <summary>While the table is empty its centre shows the last trick, small and dimmed.</summary>
        private void ShowLastTrickOnTable()
        {
            bool show = !_dealing && _trick.Count == 0 && _lastTrick.Count > 0;
            _last.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            _waste.SetEnabled(_lastTrick.Count > 0);
            if (!show) return;
            _last.Clear();
            _last.Add(Ui.Text(T("lastTrick"), "caption center"));
            VisualElement cards = Ui.Box("row");
            foreach ((int _, Card card) in _lastTrick) cards.Add(new CardView(card, Settings.FourColorDeck, "recap-card") { pickingMode = PickingMode.Ignore });
            cards.pickingMode = PickingMode.Ignore;
            _last.Add(cards);
        }

        private void ShowLastTrick()
        {
            if (Paused || _dealing || _lastTrick.Count == 0 || _session.Phase == SessionPhase.PrivacyShield) return;
            VisualElement overlay = Ui.Box("overlay");
            overlay.name = "dialog";
            VisualElement cards = Ui.Box("last-cards");
            foreach ((int seat, Card card) in _lastTrick)
                cards.Add(Ui.Box("last-card", new CardView(card, Settings.FourColorDeck, "recap-card"), Ui.Text(_session.Seats[seat].Name, "caption center mine")));
            overlay.Add(Ui.Box("panel dialog",
                Ui.Text(T("lastTrick"), "heading"),
                Ui.Text(_lastTaker < 0 ? T("lastClean") : T("lastThulla", _session.Seats[_lastTaker].Name), "body gap"),
                cards,
                Ui.Button(T("close"), "btn-primary", overlay.RemoveFromHierarchy)));
            App.AddOverlay(overlay);
        }

        private IEnumerator SweepTrick(Vector2 target)
        {
            CardView[] cards = _trick.Select(t => t.view).ToArray();
            App.Sounds.Play(Sound.Gather);
            Vector2[] starts = _trick.Select(t => TrickPoint(t.seat)).ToArray();
            yield return Move(cards, i => starts[i], _ => target);
            foreach (CardView card in cards) card.RemoveFromHierarchy();
            _trick.Clear();
        }

        private IEnumerator Move(IReadOnlyList<VisualElement> cards, Func<int, Vector2> from, Func<int, Vector2> to)
        {
            float duration = Settings.ReduceMotion ? 0 : Settings.FastBots ? PlaySeconds / 2 : PlaySeconds;
            for (float t = 0; t < duration; t += UnpausedDeltaTime)
            {
                float eased = 1 - Mathf.Pow(1 - t / duration, 3);
                for (int i = 0; i < cards.Count; i++) PutCard(cards[i], Vector2.Lerp(from(i), to(i), eased));
                yield return null;
            }
            for (int i = 0; i < cards.Count; i++) PutCard(cards[i], to(i));
        }

        private static void PutCard(VisualElement card, Vector2 centre) =>
            card.style.translate = new Translate(centre.x - TrickHalfWidth, centre.y - TrickHalfHeight);

        private IEnumerator Banner(string text, string classes, float seconds)
        {
            Label banner = Ui.Text(text, "banner " + classes);
            _table.Add(banner);
            yield return Wait(seconds);
            banner.RemoveFromHierarchy();
        }

        private IEnumerator Wait(float seconds) => WaitExactly(Settings.FastBots ? seconds * 0.6f : seconds);

        private IEnumerator WaitExactly(float seconds)
        {
            for (float t = 0; t < seconds * App.WaitScale; t += UnpausedDeltaTime) yield return null;
        }

        /// <summary>Zero behind the pause menu or a question, so animations and bot thinking stop where they are.</summary>
        private float UnpausedDeltaTime => Paused ? 0 : Time.unscaledDeltaTime;

        private void ShowReactions(GameEvent e)
        {
            for (int seat = 0; seat < _seatViews.Length; seat++)
            {
                if (_session.Seats[seat].IsHuman) continue;
                Reaction reaction = BotReactions.For(e, seat);
                if (reaction != Reaction.None) _seatViews[seat].React(reaction);
            }
        }

        // ---- Layout ----

        private Oval Table => Oval.For(_table.layout.width, _table.layout.height);

        private Vector2 SeatPoint(int seat) => ToTable(SeatLayout.Seat(seat, _viewer, _seatViews.Length, Table.RadiusX, Table.RadiusY));

        private Vector2 TrickPoint(int seat) => ToTable(SeatLayout.TrickCard(seat, _viewer, _seatViews.Length, Table.RadiusX, Table.RadiusY));

        private Vector2 WastePoint() => new Vector2(_table.layout.width - 40, 18);

        private Vector2 ToTable(LayoutPoint p) => Table.Centre + new Vector2(p.X, p.Y);

        private void PlaceSeats()
        {
            if (float.IsNaN(_table.layout.width) || _table.layout.width <= 0) return;
            for (int i = 0; i < _seatViews.Length; i++)
            {
                Vector2 p = SeatPoint(i);
                _seatViews[i].style.left = p.x - SeatHalfWidth;
                _seatViews[i].style.top = p.y - SeatHalfHeight;
                _seatViews[i].style.display = i == _viewer && !Table.ShowsViewer ? DisplayStyle.None : DisplayStyle.Flex;
            }
            foreach ((int seat, CardView view) in _trick) PutCard(view, TrickPoint(seat));
            StackTrick();
            _last.style.left = Table.Centre.x;
            _last.style.top = Table.Centre.y;
            ShowMyStatus();
        }

        // ---- State to view ----

        private void RefreshSeats()
        {
            for (int i = 0; i < _seatViews.Length; i++)
                _seatViews[i].Show(SeatInfo(i), _safeRank[i] > 0);
            _waste.text = T("waste", _wasteCount);
            ShowMyStatus();
        }

        private string SeatInfo(int seat) => _safeRank[seat] > 0 ? T("safe", _safeRank[seat]) : _counts[seat] == 1 ? T("oneCard") : T("cards", _counts[seat]);

        /// <summary>On short tables the viewer has no seat, so the top bar shows what it would say.</summary>
        private void ShowMyStatus() => _mine.text = Table.ShowsViewer ? string.Empty : _session.Seats[_viewer].Name + "\n" + SeatInfo(_viewer);

        private void RefreshTurn()
        {
            MatchEngine engine = _session.Engine;
            bool mine = !_dealing && _session.Phase == SessionPhase.HumanTurn;
            int turn = engine.CurrentSeat;
            for (int i = 0; i < _seatViews.Length; i++) _seatViews[i].EnableInClassList("seat-turn", !engine.IsOver && i == turn);
            _status.text = engine.IsOver ? string.Empty : mine || (!_session.IsPassAndPlay && turn == _viewer) ? T("yourTurn") : T("turnOf", _session.Seats[turn].Name);
            _hint.text = mine ? Hint(engine, turn) : string.Empty;
            _play.SetEnabled(mine && _selected != null);
            int left = mine && engine.ValidateTakeFromLeft(turn) == MoveError.None ? engine.NextActive(turn) : -1;
            for (int i = 0; i < _seatViews.Length; i++) _seatViews[i].OfferTake(i == left);
            ShowLastTrickOnTable();
            foreach (string side in new[] { "left", "center", "right" }) _actions.EnableInClassList("actions-" + side, Settings.Handedness.ToString().ToLowerInvariant() == side);
        }

        private static string Hint(MatchEngine engine, int seat)
        {
            if (engine.LedSuit == null) return T(engine.LegalCards(seat).Count == 1 && engine.TrickNumber == 1 ? "leadAce" : "leadAny");
            string suit = Strings.Suit(engine.LedSuit.Value);
            if (engine.HandOf(seat).Any(c => c.Suit == engine.LedSuit)) return T("follow", suit);
            return T(engine.TrickNumber == 1 && engine.Settings.Trick1Protected ? "voidSafe" : "voidThulla", suit);
        }

        private void RefreshHand() =>
            ShowHand(_session.VisibleSeat < 0 ? Array.Empty<Card>() : HandLayout.Sort(_session.Engine.HandOf(_session.VisibleSeat)));

        /// <summary>
        /// Lays the hand out again with the same card selected. It keeps the cards on screen, not the engine's:
        /// a move that is still being animated must not show early.
        /// </summary>
        private void RedrawHand()
        {
            Card? selected = _selected?.Card;
            ShowHand(_handViews.Select(v => v.Card).ToList());
            if (selected != null) Select(_handViews.FirstOrDefault(v => v.Card == selected));
        }

        private void ShowHand(IReadOnlyList<Card> cards)
        {
            Select(null);
            _handViews.Clear();
            _hand.Clear();
            _chips.Clear();
            _chips.style.display = DisplayStyle.None;
            int seat = _session.VisibleSeat;
            float width = _hand.layout.width;
            if (cards.Count == 0 || float.IsNaN(width) || width <= 0) return;

            const float margin = 16;
            HandLayout layout = HandLayout.For(cards.Count, width - 2 * margin, MostRows(0));
            bool scrolls = layout.Width > width - 2 * margin;
            if (scrolls) layout = HandLayout.For(cards.Count, width - 2 * margin, MostRows(ChipsHeight));
            float left = scrolls ? margin : (width - layout.Width) / 2;
            VisualElement content = Ui.Box("hand-content");
            // Never lower than two rows, so the table does not change size as an ordinary hand shrinks.
            _hand.style.height = content.style.height = RaisedCardSpace + HandLayout.HeightOf(Math.Max(2, layout.Rows)) + HandBottomSpace;
            content.style.width = Mathf.Max(width, layout.Width + 2 * margin);
            bool mine = _session.Phase == SessionPhase.HumanTurn;
            for (int i = 0; i < cards.Count; i++)
            {
                var view = new CardView(cards[i], Settings.FourColorDeck, "hand-card");
                view.style.left = left + layout.Positions[i].X;
                view.style.top = RaisedCardSpace + layout.Positions[i].Y;
                bool legal = !mine || _session.Engine.ValidatePlay(seat, cards[i]) == MoveError.None;
                view.EnableInClassList("hand-card-off", Settings.ShowLegalCards && !legal);
                view.EnableInClassList("hand-card-legal", Settings.ShowLegalCards && mine && legal);
                view.RegisterCallback<ClickEvent>(_ => Tap(view));
                _handViews.Add(view);
                content.Add(view);
            }
            _hand.Add(content);
            if (scrolls) AddSuitChips(cards);
        }

        /// <summary>How many rows of cards fit once everything else on the page has its space.</summary>
        private int MostRows(float reserved)
        {
            bool wide = _table.resolvedStyle.position == Position.Absolute;
            float used = _screen.resolvedStyle.paddingTop + _screen.resolvedStyle.paddingBottom + _screen.Q(className: "game-bar").layout.height
                + _hint.resolvedStyle.minHeight.value + _actions.layout.height + _actions.resolvedStyle.marginTop + _actions.resolvedStyle.marginBottom;
            float free = _screen.layout.height - used - reserved - (wide ? 0 : ShortestTable) - RaisedCardSpace - HandBottomSpace - HandLayout.CardHeight;
            return Math.Max(2, 1 + Mathf.FloorToInt((free + 0.5f) / HandLayout.RowOffset));
        }

        private void AddSuitChips(IReadOnlyList<Card> cards)
        {
            _chips.style.display = DisplayStyle.Flex;
            foreach (IGrouping<Suit, Card> group in cards.GroupBy(c => c.Suit))
            {
                Card first = group.First();
                Button chip = Ui.Button(string.Empty, "chip", () =>
                {
                    CardView target = _handViews.FirstOrDefault(v => v.Card == first) ?? _handViews.FirstOrDefault(v => v.Card.Suit == first.Suit);
                    if (target != null) _hand.scrollOffset = new Vector2(target.layout.x - 16, 0);
                });
                chip.Add(new SuitIcon(group.Key, SuitIcon.ColorOf(group.Key, Settings.FourColorDeck), "chip-suit"));
                chip.Add(Ui.Text(group.Count().ToString(), "chip-text"));
                _chips.Add(chip);
            }
        }

        // ---- Input ----

        private void Tap(CardView view)
        {
            if (_session.Phase != SessionPhase.HumanTurn || Paused || _dealing) return;
            MoveError error = _session.Engine.ValidatePlay(_session.Engine.CurrentSeat, view.Card);
            if (error != MoveError.None)
            {
                Select(null);
                Explain(error);
            }
            else if (_selected == view) PlaySelected();
            else Select(view);
        }

        private void Select(CardView view)
        {
            _selected?.RemoveFromClassList("hand-card-on");
            _selected = view;
            _selected?.AddToClassList("hand-card-on");
            _play.SetEnabled(view != null);
            if (view != null) App.Haptics.Tick();
        }

        private void PlaySelected()
        {
            if (_selected != null && !Paused) _session.PlayCard(_selected.Card);
        }

        private void Explain(MoveError error)
        {
            App.Haptics.Tick();
            _hint.text = Strings.Explain(error, _session.Engine.LedSuit);
            _hint.AddToClassList("gold");
            _hint.schedule.Execute(() =>
            {
                _hint.RemoveFromClassList("gold");
                if (!_finished) RefreshTurn();
            }).StartingIn(ExplainMs);
        }

        /// <summary>Releasing early, leaving the seat or losing the pointer cancels the press.</summary>
        private static void AddLongPress(VisualElement target, Action onLongPress)
        {
            IVisualElementScheduledItem timer = null;
            void Cancel()
            {
                timer?.Pause();
                timer = null;
            }
            target.RegisterCallback<PointerDownEvent>(_ =>
            {
                Cancel();
                timer = target.schedule.Execute(onLongPress).StartingIn(LongPressMs);
            });
            target.RegisterCallback<PointerUpEvent>(_ => Cancel());
            target.RegisterCallback<PointerLeaveEvent>(_ => Cancel());
            target.RegisterCallback<PointerCancelEvent>(_ => Cancel());
        }

        internal void AskTake(int target)
        {
            if (Paused || _dealing || _session.Phase == SessionPhase.PrivacyShield) return;
            MoveError error = _session.ValidateTakeTarget(target);
            if (error != MoveError.None)
            {
                Explain(error);
                return;
            }
            string name = _session.Seats[target].Name;
            App.Haptics.Thud();
            Ui.Dialog(App, T("takeTitle", name), T("takeBody", name, _counts[target]), T("takeYes"), "btn-primary", () => _session.TakeFromLeft(), T("cancel"));
        }

        // ---- Pause menu ----

        private void OpenPauseMenu()
        {
            _pauseMenu = Ui.Box("overlay", Ui.Box("panel dialog stack pause",
                Ui.Text(T("paused"), "heading center"),
                Ui.Text(T("pausedInfo"), "caption center"),
                Ui.Button(T("continue"), "btn-primary", ClosePauseMenu),
                Ui.Button(T("rules"), "btn-secondary", ShowRules),
                Ui.Button(T("settings"), "btn-secondary", ShowSettings),
                Ui.Button(T("restart"), "btn-secondary", AskRestart),
                Ui.Button(T("home"), "btn-secondary", AskExit)));
            _pauseMenu.name = "pause";
            App.AddOverlay(_pauseMenu);
        }

        private void ShowRules() => ShowSheet(T("rules"), RulesScreen.Content());

        private void ShowSettings()
        {
            VisualElement sheet = null;
            sheet = ShowSheet(T("settings"), Ui.Scroll(SettingsScreen.Content(App, () =>
            {
                // The language changed: the menu underneath needs its new texts too.
                sheet.RemoveFromHierarchy();
                _pauseMenu.RemoveFromHierarchy();
                OpenPauseMenu();
                ShowSettings();
            })));
        }

        /// <summary>A full page over the pause menu. Named as a dialog so the back button closes it and returns to the menu.</summary>
        private VisualElement ShowSheet(string title, VisualElement content)
        {
            VisualElement sheet = Ui.Box("overlay shield sheet");
            sheet.name = "dialog";
            sheet.Add(Ui.Header(T("back"), title, sheet.RemoveFromHierarchy));
            sheet.Add(content);
            App.AddOverlay(sheet);
            return sheet;
        }

        /// <summary>Continues exactly where the match stopped. Everything is drawn again because settings may have changed.</summary>
        private void ClosePauseMenu()
        {
            _pauseMenu.RemoveFromHierarchy();
            _pauseMenu = null;
            _play.text = T("play");
            _screen.Q(className: "game-bar").Q<Button>().text = T("menu");
            _table.Q<TableFelt>().MarkDirtyRepaint();
            RefreshSeats();
            RedrawHand();
            RefreshTurn();
            if (_shield != null) FillShield();
        }

        private string LeaveCost => T(_session.IsPassAndPlay || _session.Engine.IsActive(0) ? "leaveBody" : "leaveSafe");

        private void AskRestart()
        {
            if (App.Root.Q("dialog") != null) return;
            Ui.Dialog(App, T("restartTitle"), LeaveCost, T("restart"), "btn-danger", () => LeaveMatch(App.Restart), T("cancel"));
        }

        /// <summary>Continue game returns straight to the cards. The back button cancels, which leaves the pause menu open.</summary>
        private void AskExit()
        {
            if (App.Root.Q("dialog") != null) return;
            Ui.Dialog(App, T("exitTitle"), LeaveCost, T("continueGame"), "btn-primary", ClosePauseMenu, T("exit"), () => LeaveMatch(App.ShowHome), "btn-danger");
        }

        private void LeaveMatch(Action next)
        {
            if (_finished) return;
            _finished = true;
            _session.Leave();
            App.RecordResult(_session);
            next();
        }

        private sealed class SeatView : VisualElement
        {
            private readonly Label _info;
            private readonly Face _reaction = new Face();

            private readonly Button _take;

            public SeatView(VisualElement avatar, string name, Action onTake)
            {
                _info = Ui.Text(string.Empty, "seat-info");
                _take = Ui.Button(string.Empty, "take", onTake).With(string.Empty, new TakeIcon());
                this.With("seat", avatar, Ui.Text(name, "seat-name"), _info, _reaction, _take);
                OfferTake(false);
            }

            /// <summary>Marks the player whose cards can be taken now. Holding the seat does the same as the icon.</summary>
            public void OfferTake(bool offer) => _take.style.display = offer ? DisplayStyle.Flex : DisplayStyle.None;

            public void Show(string info, bool safe)
            {
                _info.text = info;
                EnableInClassList("seat-safe", safe);
            }

            public void React(Reaction reaction) => _reaction.Show(reaction);
        }

        /// <summary>An arrow into a tray: take these cards.</summary>
        private sealed class TakeIcon : VisualElement
        {
            public TakeIcon()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("take-icon");
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext context)
            {
                Vector2 c = contentRect.center;
                float u = contentRect.width / 28;
                Painter2D p = context.painter2D;
                p.strokeColor = new Color32(0x07, 0x24, 0x16, 255);
                p.lineWidth = 2.4f * u;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                void Line(params (float x, float y)[] points)
                {
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(points[0].x, points[0].y) * u);
                    foreach ((float x, float y) in points.Skip(1)) p.LineTo(c + new Vector2(x, y) * u);
                    p.Stroke();
                }
                Line((0, -7), (0, 2.5f));
                Line((-3.8f, -1), (0, 2.8f), (3.8f, -1));
                Line((-6.5f, 3), (-6.5f, 6.5f), (6.5f, 6.5f), (6.5f, 3));
            }
        }

        /// <summary>A drawn emoji-style face that shows for a moment beside a bot.</summary>
        private sealed class Face : VisualElement
        {
            private const long VisibleMs = 1600;

            private Reaction _reaction;
            private IVisualElementScheduledItem _hide;

            public Face()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("face");
                style.display = DisplayStyle.None;
                generateVisualContent += Draw;
            }

            public void Show(Reaction reaction)
            {
                _reaction = reaction;
                style.display = DisplayStyle.Flex;
                MarkDirtyRepaint();
                _hide?.Pause();
                _hide = schedule.Execute(() => style.display = DisplayStyle.None);
                _hide.ExecuteLater(VisibleMs);
            }

            private void Draw(MeshGenerationContext context)
            {
                float r = contentRect.width / 2;
                Vector2 c = contentRect.center;
                Painter2D p = context.painter2D;
                var ink = new Color32(0x3B, 0x24, 0x06, 255);
                void Dot(Vector2 at, float radius, Color color)
                {
                    p.fillColor = color;
                    p.BeginPath();
                    p.Arc(at, radius, 0, 360);
                    p.Fill();
                }
                Dot(c, r, new Color32(0xFF, 0xD2, 0x4A, 255));
                Dot(c + new Vector2(-r * .35f, -r * .2f), r * .13f, ink);
                Dot(c + new Vector2(r * .35f, -r * .2f), r * .13f, ink);
                if (_reaction == Reaction.Shocked)
                {
                    Dot(c + new Vector2(0, r * .4f), r * .24f, ink);
                    return;
                }
                bool smiling = _reaction == Reaction.Happy || _reaction == Reaction.Phew;
                p.strokeColor = ink;
                p.lineWidth = r * .15f;
                p.BeginPath();
                if (smiling) p.Arc(c + new Vector2(0, r * .05f), r * .5f, 25, 155);
                else p.Arc(c + new Vector2(0, r * .8f), r * .45f, 215, 325);
                p.Stroke();
            }
        }

        /// <summary>The table's size. When it is too short, the viewer's own seat drops off the bottom to make room for the trick.</summary>
        private readonly struct Oval
        {
            private const float Margin = 4;
            private const float MaxRadiusX = 230;
            private const float MaxRadiusY = 300;
            private const float HiddenSeatOffset = 14;
            private const float RimClearance = 3;

            private Oval(Vector2 centre, float radiusX, float radiusY, bool showsViewer)
            {
                Centre = centre;
                RadiusX = radiusX;
                RadiusY = radiusY;
                ShowsViewer = showsViewer;
            }

            public Vector2 Centre { get; }
            public float RadiusX { get; }
            public float RadiusY { get; }
            public bool ShowsViewer { get; }

            public static Oval For(float width, float height)
            {
                float top = SeatHalfHeight + Margin;
                float rx = Mathf.Min(width / 2 - SeatHalfWidth - Margin, MaxRadiusX);
                float ry = Mathf.Min(height / 2 - top, MaxRadiusY);
                if (ry >= SeatLayout.MinRadiusY) return new Oval(new Vector2(width / 2, height / 2), rx, ry, true);
                ry = (height + HiddenSeatOffset - top) / 2;
                return new Oval(new Vector2(width / 2, top + ry), rx, ry, false);
            }

            /// <summary>The drawn felt, which stays above the hint text while seats and cards keep the full spacing.</summary>
            public Oval Felt(float height)
            {
                float top = Centre.y - RadiusY;
                float ry = (Mathf.Min(Centre.y + RadiusY, height - RimClearance) - top) / 2;
                return new Oval(new Vector2(Centre.x, top + ry), RadiusX, ry, ShowsViewer);
            }
        }

        private sealed class TableFelt : VisualElement
        {
            private readonly App _app;

            public TableFelt(App app)
            {
                _app = app;
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = style.right = style.top = style.bottom = 0;
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext context)
            {
                Oval oval = Oval.For(contentRect.width, contentRect.height).Felt(contentRect.height);
                if (oval.RadiusX <= 0 || oval.RadiusY <= 0) return;
                Painter2D p = context.painter2D;
                p.fillColor = App.Felt(_app.Data.Settings.Theme);
                p.strokeColor = new Color32(0xC9, 0xA2, 0x27, 255);
                p.lineWidth = 5;
                p.BeginPath();
                const int steps = 72;
                for (int i = 0; i < steps; i++)
                {
                    float angle = 2 * Mathf.PI * i / steps;
                    Vector2 point = oval.Centre + new Vector2(oval.RadiusX * Mathf.Cos(angle), oval.RadiusY * Mathf.Sin(angle));
                    if (i == 0) p.MoveTo(point);
                    else p.LineTo(point);
                }
                p.ClosePath();
                p.Fill();
                p.Stroke();
            }
        }
    }
}
