using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bhabhi.UI.Screens
{
    internal sealed class HomeScreen : AppScreen
    {
        public HomeScreen(App app) : base(app) { }

        public override VisualElement Build()
        {
            PlayerProfile p = App.Data.Profile;
            ScoreCard score = p.Score(ScoreMode.Offline);
            bool four = App.Data.Settings.FourColorDeck;
            var king = new CardView(new Card(Suit.Hearts, Rank.King), four, "home-card");
            var ace = new CardView(new Card(Suit.Spades, Rank.Ace), four, "home-card");
            var queen = new CardView(new Card(Suit.Diamonds, Rank.Queen), four, "home-card");
            king.style.rotate = new Rotate(-10);
            queen.style.rotate = new Rotate(10);
            ace.style.translate = new Translate(0, -12);
            VisualElement cards = Ui.Box("home-cards", king, ace, queen);
            return Ui.Box("screen split",
                Ui.Box("split-main",
                    Ui.Text("BHABHI TAASH", "title").Shrink(),
                    Ui.Text(T("tagline"), "body center"),
                    cards),
                Ui.Box("split-side",
                    Ui.Box("panel row",
                        Avatar(p.Avatar),
                        Ui.Box("profile-text", Ui.Text(App.PlayerName, "heading"), Ui.Text(T("winRate", ScoreScreen.WinPercent(score)), "caption")),
                        Ui.Text(T("points", score.Points), "heading gold")),
                    Ui.Box("stack",
                        Ui.Button(T("playSolo"), "btn-primary", () => App.Play(false)),
                        Ui.Button(T("playFamily"), "btn-light", () => App.Play(true)),
                        Ui.Box("pills gap",
                            Ui.Button(T("rules"), "pill", App.ShowRules),
                            Ui.Button(T("score"), "pill", App.ShowScore),
                            Ui.Button(T("settings"), "pill", App.ShowSettings)))));
        }

        /// <summary>Back must not close the app by accident.</summary>
        public override void OnBack() =>
            Ui.Dialog(App, T("quitTitle"), T("quitBody"), T("stay"), "btn-primary", null, T("exit"), () => App.Quit(), "btn-danger");
    }

    /// <summary>Three short cards shown on first launch.</summary>
    internal sealed class IntroScreen : AppScreen
    {
        private const int Pages = 3;

        private VisualElement _screen;
        private int _page = 1;

        public IntroScreen(App app) : base(app) { }

        public override VisualElement Build()
        {
            _screen = Ui.Box("screen split");
            Fill();
            return _screen;
        }

        public override void OnBack() => Done();

        private void Fill()
        {
            _screen.Clear();
            Card[] shown = _page == 1 ? new[] { new Card(Suit.Spades, Rank.Ace) }
                : _page == 2 ? new[] { new Card(Suit.Hearts, Rank.Nine), new Card(Suit.Hearts, Rank.King) }
                : new[] { new Card(Suit.Hearts, Rank.King), new Card(Suit.Clubs, Rank.Four) };
            VisualElement cards = Ui.Box("home-cards");
            foreach (Card c in shown)
            {
                var view = new CardView(c, App.Data.Settings.FourColorDeck, "home-card");
                view.style.marginLeft = view.style.marginRight = 8;
                cards.Add(view);
            }
            bool last = _page == Pages;
            _screen.Add(Ui.Box("split-main", Ui.Text(_page + " / " + Pages, "caption center"), cards));
            _screen.Add(Ui.Box("split-side",
                Ui.Box("panel", Ui.Text(T("r" + _page + "t"), "heading gold"), Ui.Text(T("r" + _page + "b"), "body gap")),
                Ui.Box("stack",
                    Ui.Button(T(last ? "letsPlay" : "next"), "btn-primary", () => { if (last) Done(); else { _page++; Fill(); } }),
                    Ui.Button(T("skip"), "btn-secondary", Done))));
        }

        private void Done()
        {
            App.Data.Settings.SeenIntro = true;
            App.Save();
            App.ShowHome();
        }
    }

    internal sealed class SetupScreen : AppScreen
    {
        private static readonly string[] Kinds = { "Human", "Easy", "Medium", "Hard" };

        private readonly bool _family;
        private readonly string[] _names = new string[6];
        private readonly int[] _kinds = { 0, 0, 2, 2, 2, 2 };
        private readonly IReadOnlyList<string> _botNames;
        private int _players;
        private BotLevel _level = BotLevel.Medium;
        private VisualElement _options;
        private Label _message;

        public SetupScreen(App app, bool family) : base(app)
        {
            _family = family;
            _players = app.DefaultPlayers;
            _names[0] = app.PlayerName;
            _botNames = app.RandomNames(_names.Length);
        }

        public override VisualElement Build()
        {
            _options = Ui.Box("");
            _message = Ui.Text(string.Empty, "body gold center gap");
            FillOptions();
            return Ui.Box("screen",
                Ui.Header(T("back"), T(_family ? "playFamily" : "playSolo"), OnBack),
                Ui.Box("split grow",
                    Ui.Scroll(Ui.Box("panel",
                        Ui.Text(T("howMany"), "label"),
                        Ui.Pills(new[] { 4, 5, 6 }, _players, n => n.ToString(), n => { _players = n; FillOptions(); }),
                        _options)),
                    Ui.Box("setup-start", _message, Ui.Button(T("start"), "btn-primary", Start))));
        }

        private void FillOptions()
        {
            _options.Clear();
            if (_family) FillSeats();
            else FillDifficulty();
        }

        private void FillDifficulty()
        {
            Label info = Ui.Text(T(_level + "Info"), "caption gap");
            _options.Add(Ui.Text(T("difficulty"), "label"));
            _options.Add(Ui.Pills(new[] { BotLevel.Easy, BotLevel.Medium, BotLevel.Hard }, _level, l => T(l.ToString()), l =>
            {
                _level = l;
                info.text = T(l + "Info");
            }));
            _options.Add(info);
        }

        private void FillSeats()
        {
            _options.Add(Ui.Box("seat-row names-row",
                Ui.Text(T("names"), "label grow"),
                Ui.Button(T("randomNames"), "btn-small btn-secondary", PickNames)));
            for (int i = 0; i < _players; i++)
            {
                int seat = i;
                var field = new TextField { value = _names[seat] ?? string.Empty, maxLength = PlayerProfile.MaxNameLength }.With("field");
                field.textEdition.placeholder = DefaultName(seat);
                field.RegisterValueChangedCallback(e => _names[seat] = e.newValue);
                Button kind = null;
                kind = Ui.Button(T(Kinds[_kinds[seat]]), "seat-kind", () =>
                {
                    _kinds[seat] = (_kinds[seat] + 1) % Kinds.Length;
                    kind.text = T(Kinds[_kinds[seat]]);
                    field.textEdition.placeholder = DefaultName(seat);
                    kind.EnableInClassList("btn-primary", _kinds[seat] == 0);
                });
                kind.EnableInClassList("btn-primary", _kinds[seat] == 0);
                _options.Add(Ui.Box("seat-row", field, kind));
            }
            _options.Add(Ui.Text(T("passInfo"), "caption"));
        }

        private void PickNames()
        {
            App.RandomNames(_names.Length).ToArray().CopyTo(_names, 0);
            FillOptions();
        }

        private string DefaultName(int seat) => _kinds[seat] == 0 ? T("playerN", seat + 1) : _botNames[seat];

        private void Start()
        {
            if (!_family)
            {
                IEnumerable<SeatConfig> bots = _botNames.Take(_players - 1).Select(n => SeatConfig.Computer(n, _level));
                App.StartMatch(new[] { SeatConfig.Human(App.PlayerName) }.Concat(bots).ToList());
                return;
            }
            if (_kinds.Take(_players).Count(k => k == 0) < 2)
            {
                _message.text = T("needHumans");
                return;
            }
            IReadOnlyList<string> names = PlayerNames.Resolve(_names.Take(_players)
                .Select((n, i) => PlayerNames.Clean(n) == null ? DefaultName(i) : n).ToList());
            App.StartMatch(names.Select((n, i) => _kinds[i] == 0 ? SeatConfig.Human(n) : SeatConfig.Computer(n, (BotLevel)(_kinds[i] - 1))).ToList());
        }
    }

    internal sealed class ResultScreen : AppScreen
    {
        private readonly IReadOnlyList<SeatConfig> _seats;
        private readonly MatchResult _result;
        private readonly TimeSpan _duration;
        private readonly bool _shared;
        private bool _leaving;

        public ResultScreen(App app, IReadOnlyList<SeatConfig> seats, MatchResult result, TimeSpan duration, bool shared) : base(app)
        {
            _seats = seats;
            _result = result;
            _duration = duration;
            _shared = shared;
        }

        public override VisualElement Build()
        {
            string label = T(App.Data.Settings.LoserLabel.ToString());
            string loser = _seats[_result.LoserSeat].Name;
            bool conceded = _result.Reason == EndReason.Conceded;
            string headline = conceded ? T("conceded")
                : _shared ? T("xLoses", loser, label)
                : _result.LoserSeat == 0 ? T("youLose", label) : T("youSafe");

            VisualElement rows = Ui.Box("");
            IEnumerable<int> unfinished = Enumerable.Range(0, _seats.Count).Where(s => s != _result.LoserSeat && !_result.EscapeOrder.Contains(s));
            foreach (int seat in _result.EscapeOrder.Concat(unfinished).Append(_result.LoserSeat)) rows.Add(Row(seat, label, conceded));

            return Ui.Box("screen result",
                Ui.Box("panel",
                    Ui.Text(headline, "title gold").Shrink(),
                    Ui.Text(T("matchStats", _result.TricksPlayed, $"{(int)_duration.TotalMinutes}:{_duration.Seconds:00}"), "body center")),
                Ui.Scroll(Ui.Box("panel", rows)).With("result-rows"),
                Ui.Box("stack",
                    Ui.Button(T("playAgain"), "btn-primary", () => Leave(App.PlayAgain)),
                    Ui.Box("pills gap",
                        Ui.Button(T("restart"), "pill btn-secondary", () => Leave(App.Restart)),
                        Ui.Button(T("home"), "pill btn-secondary", () => Leave(App.ShowHome)))));
        }

        /// <summary>A fast double tap must not start two matches.</summary>
        internal void Leave(Action next)
        {
            if (_leaving) return;
            _leaving = true;
            next();
        }

        private VisualElement Row(int seat, string label, bool conceded)
        {
            bool lost = seat == _result.LoserSeat;
            int rank = _result.EscapeOrder.ToList().IndexOf(seat) + 1;
            int points = _result.PointsFor(seat);
            string badge = lost ? (conceded ? T("concededCount") : label) : rank > 0 ? T("safe", rank) : string.Empty;
            VisualElement row = Ui.Box("result-row",
                SeatAvatar(_seats, seat),
                Ui.Text(_seats[seat].Name, "body grow"),
                Ui.Text(badge, "caption"),
                Ui.Text(T("points", points > 0 ? "+" + points : points.ToString()), "label gold").Indent());
            row.EnableInClassList("result-row-lost", lost);
            return row;
        }
    }

    internal static class LabelExtensions
    {
        public static Label Shrink(this Label label)
        {
            label.style.fontSize = 30;
            label.style.letterSpacing = 0;
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        public static Label Indent(this Label label)
        {
            label.style.marginLeft = 12;
            return label;
        }
    }

    internal sealed class ScoreScreen : AppScreen
    {
        private readonly ScoreMode _mode;

        public ScoreScreen(App app, ScoreMode mode) : base(app)
        {
            _mode = mode;
        }

        /// <summary>One decimal only when it is needed: 0, 66.7, 100.</summary>
        public static string WinPercent(ScoreCard score) => score.WinPercent().ToString("0.#", CultureInfo.InvariantCulture);

        /// <summary>Name and avatar colour. The name is the player's seat name in solo matches.</summary>
        public static VisualElement ProfilePanel(App app)
        {
            PlayerProfile p = app.Data.Profile;
            var name = new TextField { value = app.PlayerName, maxLength = PlayerProfile.MaxNameLength }.With("field");
            name.RegisterCallback<FocusOutEvent>(_ =>
            {
                string typed = PlayerNames.Clean(name.value);
                p.Name = typed == T("defaultName") ? null : typed;
                name.SetValueWithoutNotify(app.PlayerName);
                app.Save();
            });

            VisualElement swatches = Ui.Box("swatches");
            for (int i = 0; i < App.AvatarColourCount; i++)
            {
                int colour = i;
                Button swatch = null;
                swatch = Ui.Button(string.Empty, "swatch", () =>
                {
                    p.Avatar = colour;
                    foreach (VisualElement other in swatches.Children()) other.EnableInClassList("swatch-on", other == swatch);
                    app.Save();
                });
                swatch.style.backgroundColor = App.AvatarColour(i);
                swatch.Add(new Portrait(i));
                swatch.EnableInClassList("swatch-on", p.Avatar == i);
                swatches.Add(swatch);
            }

            return Ui.Box("panel",
                Ui.Text(T("yourName"), "label"),
                Ui.Box("row", name),
                Ui.Text(T("avatarColour"), "label"),
                swatches);
        }

        public override VisualElement Build()
        {
            ScoreCard p = App.Data.Profile.Score(_mode);
            string label = T(App.Data.Settings.LoserLabel.ToString());
            return Ui.Box("screen",
                Ui.Header(T("back"), T("score"), OnBack),
                Ui.Scroll(
                    ProfilePanel(App),
                    Ui.Box("stats",
                        Stat(WinPercent(p) + "%", T("winPercent")),
                        Stat(p.Escapes + " / " + p.GamesPlayed, T("wins")),
                        Stat(T("points", p.Points), T("score")),
                        Stat(Math.Max(p.WinStreak, p.LossStreak).ToString(), T(p.WinStreak > 0 ? "streakWin" : p.LossStreak > 0 ? "streakLoss" : "streakNone")),
                        Stat(p.BestStreak.ToString(), T("bestStreak")),
                        Stat(p.WorstStreak.ToString(), T("worstStreak")),
                        Stat(p.BhabhiCount.ToString(), T("bhabhiCount", label)),
                        Stat(p.Conceded.ToString(), T("concededCount"))),
                    Ui.Text(T("statsNote"), "caption center"),
                    Ui.Button(T("resetScore"), "btn-secondary", ConfirmReset)));
        }

        private static VisualElement Stat(string value, string label) => Ui.Box("stat", Ui.Text(value, "stat-value"), Ui.Text(label, "caption center"));

        private void ConfirmReset() => Ui.Dialog(App, T("resetScore"), T("resetBody"), T("reset"), "btn-danger", () =>
        {
            App.Data.Profile.Score(_mode).Reset();
            App.Save();
            App.ShowScore(_mode);
        }, T("cancel"));
    }

    internal sealed class RulesScreen : AppScreen
    {
        private const int Sections = 7;

        public RulesScreen(App app) : base(app) { }

        public override VisualElement Build() => Ui.Box("screen", Ui.Header(T("back"), T("rules"), OnBack), Content());

        /// <summary>Shared with the in-game menu.</summary>
        public static VisualElement Content() => TextPanels("r", Sections);

        /// <summary>One panel per numbered text: {prefix}1t is the first title and {prefix}1b its body.</summary>
        public static VisualElement TextPanels(string prefix, int count) => Ui.Scroll(Enumerable.Range(1, count)
            .Select(i => Ui.Box("panel", Ui.Text(T(prefix + i + "t"), "heading gold"), Ui.Text(T(prefix + i + "b"), "body"))).ToArray());
    }

    /// <summary>Google Play wants the policy inside the app too. Same content as docs/privacy-policy.md, as text because the game is offline.</summary>
    internal sealed class PrivacyScreen : AppScreen
    {
        private const int Sections = 4;

        public PrivacyScreen(App app) : base(app) { }

        public override VisualElement Build() => Ui.Box("screen", Ui.Header(T("back"), T("privacy"), OnBack), RulesScreen.TextPanels("v", Sections));

        public override void OnBack() => App.ShowSettings();
    }

    internal sealed class SettingsScreen : AppScreen
    {
        public SettingsScreen(App app) : base(app) { }

        public override VisualElement Build() =>
            Ui.Box("screen", Ui.Header(T("back"), T("settings"), OnBack),
                Ui.Scroll(Content(App, App.ShowSettings).Prepend(ScoreScreen.ProfilePanel(App)).Append(Ui.Button(T("privacy"), "btn-secondary", App.ShowPrivacy)).ToArray()));

        /// <summary>Shared with the in-game menu. <paramref name="rebuild"/> refreshes the texts after a language change.</summary>
        public static VisualElement[] Content(App app, Action rebuild)
        {
            GameSettings s = app.Data.Settings;
            VisualElement Toggle(string key, bool value, Action<bool> set) => Ui.Switch(T(key), value, v =>
            {
                set(v);
                app.SettingsChanged();
            });
            VisualElement Choice<TValue>(TValue[] values, TValue selected, Func<TValue, string> label, Action<TValue> set) => Ui.Pills(values, selected, label, v =>
            {
                set(v);
                app.SettingsChanged();
            });

            return new[]
            {
                Ui.Box("panel",
                    Ui.Text(T("language"), "label"),
                    Choice(new[] { Language.Hinglish, Language.English, Language.Hindi }, s.Language,
                        l => l == Language.Hindi ? "हिन्दी" : l.ToString(), l => { s.Language = l; app.SettingsChanged(); rebuild(); }),
                    Ui.Text(T("theme"), "label"),
                    Choice(new[] { TableTheme.Classic, TableTheme.Green, TableTheme.Midnight }, s.Theme, t => T(t.ToString()), t => s.Theme = t),
                    Ui.Text(T("speed"), "label"),
                    Choice(new[] { false, true }, s.FastBots, f => f ? "2x" : "1x", f => s.FastBots = f),
                    Ui.Text(T("handedness"), "label"),
                    Choice(new[] { Handedness.Left, Handedness.Center, Handedness.Right }, s.Handedness, h => T(h.ToString()), h => s.Handedness = h)),
                Ui.Box("panel",
                    Toggle("sound", s.Sound, v => s.Sound = v),
                    Toggle("vibration", s.Vibration, v => s.Vibration = v),
                    Toggle("oneTap", s.OneTapPlay, v => s.OneTapPlay = v),
                    Toggle("autoPlay", s.AutoPlay, v => s.AutoPlay = v),
                    Toggle("showLegal", s.ShowLegalCards, v => s.ShowLegalCards = v),
                    Toggle("reduceMotion", s.ReduceMotion, v => s.ReduceMotion = v),
                    Toggle("fourColour", s.FourColorDeck, v => s.FourColorDeck = v)),
                Ui.Box("panel",
                    Ui.Text(T("gameplay"), "caption"),
                    Toggle("trick1", s.Trick1Protected, v => s.Trick1Protected = v),
                    Toggle("strictAce", s.StrictAceLead, v => s.StrictAceLead = v),
                    Toggle("takeLeft", s.TakeFromLeft, v => s.TakeFromLeft = v),
                    Ui.Text(T("lastCard"), "label"),
                    Choice(new[] { LastCardMode.WasteDraw, LastCardMode.NeighborDraw, LastCardMode.FreeEscape }, s.LastCardMode, m => T(m.ToString()), m => s.LastCardMode = m),
                    Ui.Text(T("loserLabel"), "label"),
                    Choice(new[] { LoserLabel.Bhabhi, LoserLabel.Pabho, LoserLabel.Donkey }, s.LoserLabel, l => T(l.ToString()), l => s.LoserLabel = l)),
            };
        }
    }
}
