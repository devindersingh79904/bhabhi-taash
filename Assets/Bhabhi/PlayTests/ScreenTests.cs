using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bhabhi.Audio;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Randomness;
using Bhabhi.Core.Session;
using Bhabhi.Core.Updates;
using Bhabhi.UI;
using Bhabhi.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Bhabhi.PlayTests
{
    /// <summary>Drives the real screens and saves pictures to Builds/screens for visual review.</summary>
    public sealed class ScreenTests
    {
        private const string OutputFolder = "Builds/screens";

        private int _pixelScale = 2;
        private App _app;
        private RenderTexture _target;
        private string _save;

        [TearDown]
        public void TearDown()
        {
            if (_app != null) Object.DestroyImmediate(_app.gameObject);
            App.CaptureTarget = null;
            App.SavePathOverride = null;
            App.WaitScale = 1;
            Ui.QuestionGuardSeconds = Ui.DefaultQuestionGuardSeconds;
            App.KeyboardHeight = OnScreenKeyboard.Height;
            App.Quit = Application.Quit;
            App.Store = () => new PlayStoreUpdate();
            _pixelScale = 2;
            if (_target != null) Object.DestroyImmediate(_target);
            foreach (string suffix in new[] { "", ".bak", ".bad", ".tmp" }) File.Delete(_save + suffix);
        }

        private IEnumerator Launch(int width = 390, int height = 844, float waitScale = 1)
        {
            _save = Path.Combine(Application.temporaryCachePath, Path.GetRandomFileName());
            _target = new RenderTexture(width * _pixelScale, height * _pixelScale, 24);
            App.SavePathOverride = _save;
            App.CaptureTarget = _target;
            App.WaitScale = waitScale;
            Ui.QuestionGuardSeconds = 0;
            _app = new GameObject("App").AddComponent<App>();
            _app.SetLayout(width * _pixelScale, height * _pixelScale, 160 * _pixelScale);
            _app.Data.Settings.SeenIntro = true;
            _app.Data.Settings.Sound = false;
            _app.ApplySettings();
            yield return Frames(3);
        }

        /// <summary>Google Play as the app sees it, with the answer chosen by the test.</summary>
        private sealed class FakeStore : IStoreUpdate
        {
            public StoreState State { get; set; }
            public int Priority { get; set; }
            public int Version { get; set; } = 120;
            public string Calls { get; private set; } = string.Empty;
            public void Check() => Calls += "check ";
            public void Start(bool required) { Calls += required ? "required " : "offered "; State = StoreState.Downloading; }
            public void Install() => Calls += "install ";
        }

        private IEnumerator LaunchWith(FakeStore store, int width = 390)
        {
            App.Store = () => store;
            yield return Launch(width, HeightFor(width), 0.02f);
            yield return LookAgain();
            Assert.That(_app.Root.Q("dialog"), Is.Null, "the first-launch pages come first");
            _app.ShowHome();
        }

        private IEnumerator UpdateQuestion(string title)
        {
            yield return Until(() => _app.Root.Q("dialog") != null);
            Assert.That(_app.Root.Q("dialog").Q<Label>().text, Is.EqualTo(Strings.Get(title)));
        }

        private static IEnumerator LookAgain() { yield return new WaitForSecondsRealtime(0.7f); }

        [UnityTest]
        public IEnumerator AnOfferedUpdateCanBePostponedAndIsNotRepeated([Values(360, 720)] int width)
        {
            var store = new FakeStore { State = StoreState.Available, Priority = 2 };
            yield return LaunchWith(store, width);
            yield return UpdateQuestion("updateTitle");
            yield return Capture($"update-offer-{width}");
            Click(Strings.Get("later"));
            yield return LookAgain();
            Assert.That(_app.Root.Q("dialog"), Is.Null);
            Assert.That((_app.Data.Settings.PostponedVersion, store.Calls), Is.EqualTo((120, "check ")));

            store.Version = 130;
            yield return UpdateQuestion("updateTitle");
            _app.Back();
            yield return LookAgain();
            Assert.That(_app.Root.Q("dialog"), Is.Null, "Back means Later");
            Assert.That(_app.Data.Settings.PostponedVersion, Is.EqualTo(130));
        }

        [UnityTest]
        public IEnumerator AnAcceptedUpdateDownloadsThenAsksToRestartOnce()
        {
            var store = new FakeStore { State = StoreState.Available, Priority = 3 };
            yield return LaunchWith(store);
            yield return UpdateQuestion("updateTitle");
            Click(Strings.Get("updateNow"));
            yield return LookAgain();
            Assert.That((_app.Root.Q("dialog"), store.Calls), Is.EqualTo(((VisualElement)null, "check offered ")));
            Assert.That(_app.Data.Settings.PostponedVersion, Is.Zero, "yes is not Later");

            yield return StartGame("HBBB", 3);
            store.State = StoreState.Ready;
            yield return LookAgain();
            Assert.That(_app.Root.Q("dialog"), Is.Null, "a match is never interrupted");
            _app.ShowHome();
            yield return UpdateQuestion("updateReady");
            yield return Capture("update-ready");
            Click(Strings.Get("later"));
            yield return LookAgain();
            Assert.That(_app.Root.Q("dialog"), Is.Null);
        }

        [UnityTest]
        public IEnumerator ARequiredUpdateCannotBeAvoided([Values(360, 720)] int width)
        {
            bool quit = false;
            App.Quit = () => quit = true;
            var store = new FakeStore { State = StoreState.Available, Priority = 5 };
            yield return LaunchWith(store, width);
            yield return UpdateQuestion("updateNeeded");
            yield return Capture($"update-required-{width}");
            Assert.That(_app.Root.Q("dialog").Query<Button>().ToList().Select(b => b.text), Is.EqualTo(new[] { Strings.Get("updateNow") }));
            _app.Back();
            Assert.That((quit, _app.Root.Q("dialog") != null), Is.EqualTo((true, true)), "Back leaves the app, not the question");
            Click(Strings.Get("updateNow"));
            Assert.That(store.Calls, Is.EqualTo("check required "));
            store.State = StoreState.Interrupted;
            yield return UpdateQuestion("updateNeeded");
        }

        [UnityTest]
        public IEnumerator WithoutAnUpdateNothingIsAsked([Values(StoreState.None, StoreState.Available)] StoreState state)
        {
            yield return LaunchWith(new FakeStore { State = state, Priority = 1 });
            yield return LookAgain();
            Assert.That(_app.Root.Q("dialog"), Is.Null);
            Assert.That(_app.Data.Settings.SeenVersion, Is.EqualTo(Application.version), "a new player has no news to read");
        }

        [UnityTest]
        public IEnumerator NewsShowsOnceAfterAnUpdate([Values(Language.Hinglish, Language.English, Language.Hindi)] Language language)
        {
            yield return Launch(360, 640);
            _app.Data.Settings.Language = language;
            _app.ApplySettings();
            _app.Data.Settings.SeenVersion = string.Empty;
            _app.ShowHome();
            yield return UpdateQuestion("whatsNew");
            yield return Capture("whats-new-" + language);
            Click(Strings.Get("gotIt"));
            yield return LookAgain();
            Assert.That((_app.Root.Q("dialog"), _app.Data.Settings.SeenVersion), Is.EqualTo(((VisualElement)null, Application.version)));
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(0.2f);
            AssertTextFits(name);
            AssertControlsOnScreen(name);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _target;
            var image = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0);
            RenderTexture.active = previous;
            Directory.CreateDirectory(OutputFolder);
            File.WriteAllBytes($"{OutputFolder}/{name}.png", image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }

        /// <summary>Phone sizes under test, portrait and landscape.</summary>
        private static int HeightFor(int width) => width switch { 360 => 640, 390 => 844, 720 => 344, 844 => 390, _ => throw new System.ArgumentOutOfRangeException(nameof(width)) };

        private void AssertControlsOnScreen(string screen)
        {
            Rect whole = _app.Root.worldBound;
            foreach (Button button in _app.Root.Query<Button>().ToList())
            {
                ScrollView scroll = button.GetFirstAncestorOfType<ScrollView>();
                Rect bounds = (scroll ?? (VisualElement)button).worldBound;
                if (bounds.width <= 0) continue;
                Assert.That(bounds.xMin >= -0.5f && bounds.yMin >= -0.5f && bounds.xMax <= whole.xMax + 0.5f && bounds.yMax <= whole.yMax + 0.5f, Is.True,
                    $"'{button.text}' at {bounds} leaves the screen {whole} on {screen}");
                // A pop-up may cover the page, but two controls of the same layer may not touch.
                foreach (Button other in _app.Root.Query<Button>().ToList())
                {
                    if (other == button || scroll != null || other.GetFirstAncestorOfType<ScrollView>() != null || Layer(other) != Layer(button) || other.worldBound.width <= 0) continue;
                    Assert.That(button.worldBound.Overlaps(other.worldBound), Is.False, $"'{button.text}' covers '{other.text}' on {screen}");
                }
            }
        }

        private static VisualElement Layer(VisualElement element)
        {
            while (element != null && !element.ClassListContains("overlay") && !element.ClassListContains("screen")) element = element.parent;
            return element;
        }

        private IEnumerator Rotate()
        {
            RenderTexture old = _target;
            _target = new RenderTexture(old.height, old.width, 24);
            _app.GetComponent<UIDocument>().panelSettings.targetTexture = _target;
            _app.SetLayout(_target.width, _target.height, 160 * _pixelScale);
            Object.DestroyImmediate(old);
            yield return Frames(4);
        }

        /// <summary>Every card is fully on screen, or can be brought there by scrolling sideways.</summary>
        private void AssertHandReachable()
        {
            var scroll = _app.Root.Q<ScrollView>(className: "hand");
            Rect view = scroll.worldBound;
            foreach (VisualElement card in Hand())
            {
                scroll.scrollOffset = new Vector2(card.layout.xMax - view.width, 0);
                Rect bounds = card.worldBound;
                Assert.That(bounds.yMin >= view.yMin - 0.5f && bounds.yMax <= view.yMax + 0.5f && view.yMax <= _app.Root.worldBound.yMax + 0.5f, Is.True, $"{bounds} is cut off by {view}");
            }
            scroll.scrollOffset = Vector2.zero;
        }

        private void AssertTextFits(string screen)
        {
            foreach (TextElement text in _app.Root.Query<TextElement>().ToList())
            {
                if (string.IsNullOrEmpty(text.text) || text.resolvedStyle.display == DisplayStyle.None || text.contentRect.width <= 0) continue;
                if (text.resolvedStyle.whiteSpace == WhiteSpace.Normal || text.resolvedStyle.textOverflow == TextOverflow.Ellipsis) continue;
                float needed = text.MeasureTextSize(text.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                Assert.That(needed, Is.LessThanOrEqualTo(text.contentRect.width + 1.5f), $"'{text.text}' is cut off on {screen}");
            }
        }

        private static List<SeatConfig> Seats(string kinds) =>
            kinds.Select((k, i) => k == 'H' ? SeatConfig.Human("Player " + (i + 1)) : SeatConfig.Computer(new[] { "You", "Priya", "Ravi", "Kavita", "Arjun", "Simran" }[i], BotLevel.Medium)).ToList();

        private IEnumerator Until(System.Func<bool> done, float seconds = 20)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), "timed out");
                yield return null;
            }
        }

        private IEnumerator StartGame(string kinds, long seed)
        {
            _app.StartRound(new SeededRandomSource(seed), Seats(kinds));
            GameScreen game = (GameScreen)_app.CurrentScreen;
            game.AskTake(1);
            Assert.That(_app.Root.Q("dialog"), Is.Null, "input is locked while dealing");
            yield return Until(() => !game.IsDealing && (Session.Phase == SessionPhase.HumanTurn || Session.Phase == SessionPhase.PrivacyShield));
        }

        private GameSession Session => ((GameScreen)_app.CurrentScreen).Session;

        [UnityTest]
        public IEnumerator MenusFitInEveryLanguage([Values(Language.Hinglish, Language.English, Language.Hindi)] Language language, [Values(360, 390, 720, 844)] int width)
        {
            yield return Launch(width, HeightFor(width));
            _app.Data.Settings.Language = language;
            _app.ApplySettings();
            var screens = new (string, System.Action)[]
            {
                ("home", _app.ShowHome), ("intro", _app.ShowIntro), ("solo", () => _app.ShowSetup(false)), ("family", () => _app.ShowSetup(true)),
                ("rules", _app.ShowRules), ("score", _app.ShowScore), ("settings", _app.ShowSettings), ("privacy", _app.ShowPrivacy),
            };
            foreach ((string name, System.Action show) in screens)
            {
                show();
                yield return Capture($"{name}-{language}-{width}");
            }
        }

        [UnityTest]
        public IEnumerator SoloMatchPlaysToTheResult([Values(4, 5, 6)] int players, [Values(360, 390, 720, 844)] int width)
        {
            yield return Launch(width, HeightFor(width), 0.02f);
            _app.Data.Settings.ReduceMotion = true;
            yield return StartGame("H" + new string('B', players - 1), 11);
            bool captured = false;
            float end = Time.realtimeSinceStartup + 60;
            while (_app.CurrentScreen is GameScreen)
            {
                KeepWatching();
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), "match did not finish");
                if (Session.Phase == SessionPhase.HumanTurn)
                {
                    if (!captured && Session.Engine.Trick.Count >= players / 2)
                    {
                        captured = true;
                        yield return Capture($"game-{players}p-{width}");
                        AssertTrickClearsSeats();
                    }
                    Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                }
                yield return null;
            }
            Assert.That(captured, Is.True);
            Assert.That(_app.CurrentScreen, Is.InstanceOf<ResultScreen>());
            Assert.That(_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, Is.EqualTo(1));
            yield return Capture($"result-{players}p-{width}");
            _app.ShowScore();
            yield return Capture($"score-after-{players}p-{width}");
        }

        [UnityTest]
        public IEnumerator SharedPhoneHidesEveryHandUntilConfirmed()
        {
            yield return Launch();
            yield return StartGame("HHBB", 5);
            Assert.That(Hand(), Is.Empty);
            yield return Until(() => _app.Root.Q("shield") != null);
            Assert.That(_app.Root.Query(className: "hand-card").ToList(), Is.Empty);
            Session.ConfirmShield();
            yield return Until(() => _app.Root.Query(className: "hand-card").ToList().Count == 13);
            Assert.That(_app.Root.Q("shield"), Is.Null);
            Session.PlayCard(Session.Engine.LegalCards(Session.Engine.CurrentSeat)[0]);
            yield return Until(() => _app.Root.Q("shield") != null);
            Assert.That(_app.Root.Query(className: "recap-card").ToList().Count, Is.EqualTo(Session.Engine.Trick.Count).And.GreaterThan(0));
            yield return Capture("shield");
            Session.ConfirmShield();
            yield return Until(() => Hand().Count > 0);
            _app.FocusChanged(false);
            Assert.That(Hand(), Is.Empty, "the cards go as soon as another app is in front");
            _app.FocusChanged(true);
            yield return Until(() => _app.Root.Q("shield") != null);
            Assert.That(_app.Root.Query(className: "hand-card").ToList(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator NothingMovesWithoutFocus()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            Session.PlayCard(Session.Engine.LegalCards(0)[0]);
            _app.FocusChanged(false);
            string before = Cards(Session);
            yield return Frames(60);
            Assert.That(Cards(Session), Is.EqualTo(before));
            _app.FocusChanged(true);
            yield return Until(() => Session.Phase == SessionPhase.HumanTurn);
        }

        [UnityTest]
        public IEnumerator TakingFromLeftNeedsConfirmationAndHugeHandsStayUsable([Values(360, 390, 720, 844)] int width)
        {
            yield return Launch(width, HeightFor(width), 0.02f);
            yield return StartGame("HBBBBB", FirstSeedWhereHumanLeads(6));
            var game = (GameScreen)_app.CurrentScreen;
            yield return Capture($"game-start-{width}");
            game.AskTake(2);
            Assert.That(_app.Root.Q("dialog"), Is.Null, "only the left neighbour can be taken");
            game.AskTake(1);
            yield return Capture($"take-{width}");
            Assert.That(Session.Engine.ActiveCount, Is.EqualTo(6), "nothing happens before confirming");
            _app.Back();
            Assert.That(_app.Root.Q("dialog"), Is.Null);
            for (int left = 5; left > 1; left--)
            {
                Assert.That(Session.TakeFromLeft(), Is.EqualTo(MoveError.None));
                yield return Until(() => Session.Phase == SessionPhase.HumanTurn);
            }
            yield return Until(() => _app.Root.Query(className: "hand-card").ToList().Count == Session.Engine.HandOf(0).Count);
            Assert.That(Session.Engine.HandOf(0).Count, Is.GreaterThan(35));
            yield return Capture($"huge-hand-{width}");
            AssertHandReachable();
        }

        [UnityTest]
        public IEnumerator PauseMenuKeepsTheMatchUntilLeavingIsConfirmed([Values("restart", "home")] string leave)
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            GameSession session = Session;
            string before = Cards(session);
            ScoreCard score = _app.Data.Profile.Score(ScoreMode.Offline);
            Click(Strings.Get("menu"));
            yield return Capture("pause");
            Assert.That(_app.Root.Q("pause").Query<Button>().ToList().Select(b => b.text),
                Is.EqualTo(new[] { "continue", "rules", "settings", "restart", "home" }.Select(k => Strings.Get(k))));
            Click(Strings.Get("continue"));
            Assert.That((_app.Root.Q("pause"), Cards(session)), Is.EqualTo(((VisualElement)null, before)));

            Click(Strings.Get("menu"));
            Click(Strings.Get(leave));
            yield return Capture("leave-" + leave);
            _app.Back();
            Assert.That((_app.Root.Q("dialog"), _app.Root.Q("pause") != null), Is.EqualTo(((VisualElement)null, true)), "cancel returns to the menu");
            Assert.That((Session, Cards(session), score.GamesPlayed), Is.EqualTo((session, before, 0)));

            Click(Strings.Get(leave));
            Button confirm = _app.Root.Q("dialog").Query<Button>(className: "btn-danger").First();
            Press(confirm);
            Press(confirm);
            Assert.That((score.GamesPlayed, score.Conceded), Is.EqualTo((1, 1)), "a double tap counts once");
            if (leave == "home") Assert.That((_app.CurrentScreen is HomeScreen, _app.Data.Match), Is.EqualTo((true, (SavedMatch)null)));
            else Assert.That(Session, Is.Not.SameAs(session));
        }

        [UnityTest]
        public IEnumerator EverythingStaysClearOfTheSystemBars([Values("home", "solo", "family", "score", "settings", "rules", "game", "pause", "exit")] string page, [Values] bool wide)
        {
            yield return Launch(wide ? 892 : 390, wide ? 460 : 844, 0.02f);
            const float top = 52, bottom = 48;
            _app.SetInsets(new Vector4(top, 0, bottom, 0));
            if (page == "solo" || page == "family") _app.ShowSetup(page == "family");
            else if (page == "score") _app.ShowScore();
            else if (page == "settings") _app.ShowSettings();
            else if (page == "rules") _app.ShowRules();
            else if (page != "home")
            {
                yield return StartGame("HBBB", 3);
                if (page != "game") Click(Strings.Get("menu"));
                if (page == "exit") Click(Strings.Get("home"));
            }
            yield return Capture($"bars-{page}-{wide}");
            Rect whole = _app.Root.worldBound;
            foreach (VisualElement e in _app.Root.Query<VisualElement>().Where(e => e is Button || e.ClassListContains("hand-card")).ToList())
            {
                // Content that scrolls may pass behind the edge; its scroll area may not.
                Rect bounds = (e.GetFirstAncestorOfType<ScrollView>() ?? e).worldBound;
                Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(top - 0.5f), "under the status bar on " + page);
                Assert.That(bounds.yMax, Is.LessThanOrEqualTo(whole.yMax - bottom + 0.5f), "under the navigation bar on " + page);
            }
            foreach (VisualElement overlay in _app.Root.Children().Where(e => e.ClassListContains("overlay")))
                Assert.That(overlay.worldBound, Is.EqualTo(whole), "the dimming covers the whole screen");
        }

        [UnityTest]
        public IEnumerator RotatingKeepsTheMatchTheSelectionAndWhateverIsOpen()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            GameSession session = Session;
            AppScreen screen = _app.CurrentScreen;
            string before = Cards(session);
            yield return Frames(3);
            Card selected = session.Engine.LegalCards(0)[0];
            Tap(_app.Root.Query<CardView>(className: "hand-card").Where(c => c.Card == selected).First());
            void AssertSame(string when)
            {
                Assert.That((_app.CurrentScreen, Session), Is.EqualTo((screen, session)), when);
                Assert.That(Cards(session), Is.EqualTo(before), when);
                Assert.That(_app.Root.Query<CardView>(className: "hand-card-on").ToList().Select(c => c.Card), Is.EqualTo(new[] { selected }), when);
                Assert.That(_app.Root.Query(className: "hand-card").ToList(), Has.Count.EqualTo(session.Engine.HandOf(0).Count), when);
                foreach (VisualElement card in _app.Root.Query(className: "hand-card").ToList())
                    Assert.That(_app.Root.worldBound.Contains(card.worldBound.min) && _app.Root.worldBound.Contains(card.worldBound.max - Vector2.one), Is.True, "card off screen " + when);
                AssertTrickClearsSeats();
            }
            AssertSame("before");
            for (int i = 0; i < 4; i++)
            {
                yield return Rotate();
                yield return Capture("rotated-game-" + i % 2);
                AssertSame("turn " + i);
            }
            Click(Strings.Get("menu"));
            foreach (string open in new[] { null, "rules", "settings", "restart", "home" })
            {
                if (open != null) Press(_app.Root.Q("pause").Query<Button>().Where(b => b.text == Strings.Get(open)).First());
                for (int i = 0; i < 2; i++)
                {
                    yield return Rotate();
                    yield return Capture($"rotated-{open ?? "pause"}-{i}");
                    Assert.That((_app.Root.Query("pause").ToList().Count, _app.Root.Query("dialog").ToList().Count), Is.EqualTo((1, open == null ? 0 : 1)), open);
                    AssertSame(open ?? "pause");
                }
                if (open != null) _app.Back();
            }
            Assert.That(_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, Is.Zero, "nothing conceded");
            Click(Strings.Get("continue"));
            Click(Strings.Get("play"));
            Assert.That(session.Engine.HandOf(0), Has.None.EqualTo(selected), "the selected card is played");
        }

        [UnityTest]
        public IEnumerator TheShieldFitsInLandscape([Values(Language.Hinglish, Language.English, Language.Hindi)] Language language)
        {
            yield return Launch(720, 344, 0.02f);
            _app.Data.Settings.Language = language;
            _app.ApplySettings();
            _app.StartRound(new SeededRandomSource(5), Seats("HHHH"));
            yield return Until(() => _app.Root.Q("shield") != null);
            yield return Capture("shield-wide-" + language);
            Button ready = _app.Root.Q("shield").Q<Button>();
            foreach (VisualElement child in ready.parent.Children())
                Assert.That(child.worldBound.yMin >= 0 && child.worldBound.yMax <= _app.Root.worldBound.yMax, Is.True, "cut off");
        }

        [UnityTest]
        public IEnumerator TwentyCardsAreAllInView([Values(390, 844)] int width)
        {
            yield return Launch(width, HeightFor(width), 0.02f);
            yield return StartGame("HBBBB", FirstSeedWhereHumanLeads(5));
            Assert.That(Session.TakeFromLeft(), Is.EqualTo(MoveError.None));
            yield return Until(() => Session.Phase == SessionPhase.HumanTurn && Hand().Count == Session.Engine.HandOf(0).Count);
            yield return Capture($"twenty-cards-{width}");
            Assert.That(Hand().Count, Is.GreaterThanOrEqualTo(20));
            foreach (VisualElement card in Hand())
                Assert.That(card.worldBound.xMin >= 0 && card.worldBound.xMax <= width + 0.5f && card.worldBound.yMax <= HeightFor(width) + 0.5f, Is.True, "a card is cut off");
        }

        [UnityTest]
        public IEnumerator TheTakeIconShowsOnlyOnThePlayerOnTheLeftAndAsksFirst()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            yield return Until(() => Hand().Count == 13);
            List<VisualElement> seats = _app.Root.Query(className: "seat").ToList();
            Assert.That(seats.Select(s => s.Q<Button>(className: "take").resolvedStyle.display), Is.EqualTo(new[] { DisplayStyle.None, DisplayStyle.Flex, DisplayStyle.None, DisplayStyle.None }));
            Rect icon = seats[1].Q<Button>(className: "take").worldBound;
            Assert.That((icon.width, icon.height), Is.EqualTo((48f, 48f)));
            Assert.That(icon.xMin, Is.GreaterThanOrEqualTo(0));
            yield return Capture("take-icon");
            Press(seats[1].Q<Button>(className: "take"));
            Assert.That((_app.Root.Q("dialog") != null, Session.Engine.HandOf(0).Count), Is.EqualTo((true, 13)), "it asks, nothing is taken yet");
            _app.Back();
            Session.PlayCard(Session.Engine.LegalCards(0)[0]);
            yield return Frames(3);
            Assert.That(seats.All(s => s.Q<Button>(className: "take").resolvedStyle.display == DisplayStyle.None), Is.True, "gone after leading");
        }

        [UnityTest]
        public IEnumerator TheLastTrickCanBeSeenAgainAndChangesNothing([Values(390, 844)] int width)
        {
            yield return Launch(width, HeightFor(width), 0.02f);
            yield return StartGame("HBBBBB", 11);
            var shown = new List<string>();
            float end = Time.realtimeSinceStartup + 40;
            while (_app.Root.Q(className: "last-trick").resolvedStyle.display == DisplayStyle.None || Session.Phase != SessionPhase.HumanTurn)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), "the player never led again");
                List<string> now = _app.Root.Query<CardView>(className: "trick-card").ToList().Select(c => c.Card.ToDisplayString()).ToList();
                if (now.Count > 0) shown = now;
                if (Session.Phase == SessionPhase.HumanTurn && Session.Engine.Trick.Count > 0) Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                yield return null;
            }
            yield return Capture($"last-trick-table-{width}");
            string before = Cards(Session);
            Press(_app.Root.Q<Button>(className: "last-trick"));
            yield return Capture($"last-trick-{width}");
            Assert.That(_app.Root.Q("dialog").Query<CardView>().ToList().Select(c => c.Card.ToDisplayString()), Is.EquivalentTo(shown));
            Press(_app.Root.Q("dialog").Q<Button>());
            Assert.That((_app.Root.Q("dialog"), Cards(Session)), Is.EqualTo(((VisualElement)null, before)));
            Press(_app.Root.Q<Button>(className: "waste"));
            Assert.That(_app.Root.Q("dialog"), Is.Not.Null, "the waste count opens it too");
            _app.Back();
            Assert.That(_app.Root.Q("dialog"), Is.Null);
        }

        [UnityTest]
        public IEnumerator ContinueGameInTheExitQuestionGoesStraightBackToTheCards()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            GameSession session = Session;
            string before = Cards(session);
            Click(Strings.Get("menu"));
            Click(Strings.Get("home"));
            Click(Strings.Get("home"));
            Assert.That(_app.Root.Query("dialog").ToList().Count, Is.EqualTo(1), "only one question");
            Click(Strings.Get("continueGame"));
            Assert.That((_app.Root.Q("dialog"), _app.Root.Q("pause")), Is.EqualTo(((VisualElement)null, (VisualElement)null)));
            Assert.That((Session, Cards(session), _app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed), Is.EqualTo((session, before, 0)));
        }

        [UnityTest]
        public IEnumerator AFastSecondTapCannotAnswerAQuestion()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            Ui.QuestionGuardSeconds = Ui.DefaultQuestionGuardSeconds;
            Click(Strings.Get("menu"));
            Click(Strings.Get("home"));
            Click(Strings.Get("exit"));
            Assert.That(_app.Root.Q("dialog"), Is.Not.Null, "too fast to have been read");
            yield return new WaitForSecondsRealtime(0.4f);
            Click(Strings.Get("exit"));
            Assert.That(_app.CurrentScreen, Is.InstanceOf<HomeScreen>());
        }

        [UnityTest]
        public IEnumerator SettingsOpenFromThePauseMenuAndReturnToIt()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            GameSession session = Session;
            string before = Cards(session);
            Click(Strings.Get("menu"));
            Click(Strings.Get("settings"));
            yield return Capture("pause-settings");
            Click("हिन्दी");
            Assert.That(Strings.Language, Is.EqualTo(Language.Hindi));
            Assert.That(_app.Root.Query("dialog").ToList().Count, Is.EqualTo(1));
            Assert.That(_app.Root.Query("pause").ToList().Count, Is.EqualTo(1));
            Click(Strings.Get("back"));
            yield return Capture("pause-hindi");
            Assert.That(_app.Root.Q("dialog"), Is.Null);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(Cards(session), Is.EqualTo(before), "still paused");
            Click(Strings.Get("continue"));
            yield return Capture("game-hindi");
            Assert.That((Session, _app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed), Is.EqualTo((session, 0)));
        }

        [UnityTest]
        public IEnumerator ThePauseMenuStopsBotsAndHalfDoneAnimations([Values(SessionPhase.BotTurn, SessionPhase.Replaying)] SessionPhase phase)
        {
            yield return Launch();
            _app.StartRound(new SeededRandomSource(FirstSeedWhereHumanLeads(4)), Seats("HBBB"));
            yield return Until(() => Session.Phase == SessionPhase.HumanTurn && Hand().Count == 13);
            Session.PlayCard(Session.Engine.LegalCards(0)[0]);
            // While a card moves its event has left the queue, so wait until it is on the table but not yet at rest.
            if (phase == SessionPhase.Replaying) yield return Until(() => _app.Root.Q(className: "trick-card") != null);
            else
            {
                yield return Until(() => Session.Phase == SessionPhase.BotTurn);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            Click(Strings.Get("menu"));
            yield return Frames(2);
            string Look() => Cards(Session) + string.Join(" ", _app.Root.Query(className: "trick-card").ToList().Select(c => c.worldBound.center.ToString()))
                + string.Join(" ", _app.Root.Query<Label>(className: "seat-info").ToList().Select(l => l.text));
            string before = Look();
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.That(Look(), Is.EqualTo(before));
            Click(Strings.Get("continue"));
            yield return Until(() => Session.Engine.Trick.Count > 1 || Session.Engine.WasteCount > 0);
        }

        /// <summary>Closes the app without any warning, as Android does, and opens it again on the same save file.</summary>
        private IEnumerator KillAndReopen()
        {
            Object.DestroyImmediate(_app.gameObject);
            _app = new GameObject("App").AddComponent<App>();
            _app.SetLayout(_target.width, _target.height, 160 * _pixelScale);
            yield return Frames(3);
            Assert.That(_app.CurrentScreen, Is.InstanceOf<HomeScreen>());
        }

        private static string Cards(GameSession s) => string.Join("|", Enumerable.Range(0, s.Seats.Count).Select(i => string.Join(" ", s.Engine.HandOf(i).Select(c => c.ToDisplayString()))))
            + "/" + string.Join(" ", s.Engine.Trick.Select(p => p.Seat + p.Card.ToDisplayString())) + "/" + s.Engine.WasteCount + "/" + s.Engine.CurrentSeat;

        [UnityTest]
        public IEnumerator AClosedSoloMatchResumesAndCountsOnce([Values(1, 6, 15)] int turns)
        {
            yield return Launch(waitScale: 0.02f);
            _app.Data.Profile.Name = "Asha";
            yield return StartGame("HBBB", 1);
            for (int i = 0; i < turns && !Session.Engine.IsOver; i++)
            {
                yield return Until(() => Session.Phase == SessionPhase.HumanTurn || Session.Engine.IsOver || !Session.Engine.IsActive(0));
                if (Session.Phase == SessionPhase.HumanTurn) Session.PlayCard(Session.Engine.LegalCards(0)[0]);
            }
            Assume.That(Session.Engine.IsActive(0) && !Session.Engine.IsOver);
            string before = Cards(Session);
            int trick = Session.Engine.TrickNumber;
            yield return KillAndReopen();
            Assert.That(_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, Is.Zero);

            Click(Strings.Get("playSolo"));
            Assert.That(_app.Root.Q("dialog"), Is.Not.Null);
            Assert.That(_app.Root.Query<Label>().ToList().Any(l => l.text.StartsWith(Strings.Get("resumeSolo", trick))), Is.True);
            yield return Capture($"resume-{turns}");
            App.WaitScale = 1;
            Click(Strings.Get("resumeYes"));
            Assert.That(Cards(Session), Is.EqualTo(before));
            Assert.That(Session.Seats[0].Name, Is.EqualTo("Asha"), "the seat follows the profile");
            Assert.That(_app.Root.Query(className: "trick-card").ToList().Count, Is.EqualTo(Session.Engine.Trick.Count), "the open trick is on the table");
            yield return Capture($"resumed-{turns}");
            App.WaitScale = 0.02f;

            float end = Time.realtimeSinceStartup + 60;
            while (_app.CurrentScreen is GameScreen)
            {
                KeepWatching();
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end));
                if (Session.Phase == SessionPhase.HumanTurn) Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                yield return null;
            }
            Assert.That((_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, _app.Data.Match), Is.EqualTo((1, (SavedMatch)null)));
            yield return KillAndReopen();
            Assert.That(_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, Is.EqualTo(1));
            Click(Strings.Get("playSolo"));
            Assert.That(_app.CurrentScreen, Is.InstanceOf<SetupScreen>(), "a finished match is not offered again");
        }

        [UnityTest]
        public IEnumerator ClosingAfterTheLastCardStillCountsTheResult()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 1);
            float end = Time.realtimeSinceStartup + 60;
            while (!Session.Engine.IsOver)
            {
                KeepWatching();
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end));
                if (Session.Phase == SessionPhase.HumanTurn) Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                if (!Session.Engine.IsOver) yield return null;
            }
            int loser = Session.Engine.Result.LoserSeat;
            Assert.That(_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, Is.Zero);
            yield return KillAndReopen();
            Click(Strings.Get("playSolo"));
            Click(Strings.Get("resumeYes"));
            Assert.That(Session.Engine.Result.LoserSeat, Is.EqualTo(loser));
            yield return Until(() => _app.CurrentScreen is ResultScreen);
            Assert.That(_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ANewGameConcedesTheSavedOneOnlyWhenItStarts()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            yield return KillAndReopen();
            Click(Strings.Get("playSolo"));
            _app.Back();
            Assert.That(_app.Root.Q("dialog"), Is.Null, "back only closes the question");
            Click(Strings.Get("playFamily"));
            Click(Strings.Get("newGame"));
            Assert.That(_app.CurrentScreen, Is.InstanceOf<SetupScreen>());
            _app.Back();
            Assert.That((_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, _app.Data.Match == null), Is.EqualTo((0, false)), "still saved");
            Click(Strings.Get("playSolo"));
            Click(Strings.Get("newGame"));
            Click(Strings.Get("start"));
            Assert.That((_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, _app.Data.Profile.Score(ScoreMode.Offline).Conceded), Is.EqualTo((1, 1)));
            Assert.That(Session.HasStarted, Is.False);
        }

        [UnityTest]
        public IEnumerator AClosedFamilyMatchResumesBehindTheShield()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HHBB", 5);
            yield return Until(() => Session.Phase == SessionPhase.PrivacyShield);
            Session.ConfirmShield();
            Session.PlayCard(Session.Engine.LegalCards(Session.Engine.CurrentSeat)[0]);
            string before = Cards(Session);
            yield return KillAndReopen();
            Click(Strings.Get("playFamily"));
            Click(Strings.Get("resumeYes"));
            Assert.That(Cards(Session), Is.EqualTo(before));
            for (int i = 0; i < 5; i++)
            {
                Assert.That(Hand(), Is.Empty, "no hand before someone confirms");
                yield return null;
            }
            yield return Until(() => _app.Root.Q("shield") != null);
            Assert.That(Hand(), Is.Empty);
            yield return Capture("resumed-family");
        }

        [UnityTest]
        public IEnumerator AMatchThatCannotBeReadIsDroppedAndTheScoreStays()
        {
            yield return Launch(waitScale: 0.02f);
            _app.Data.Profile.Score(ScoreMode.Offline).Points = 8;
            yield return StartGame("HBBB", 3);
            SavedMatch m = _app.Data.Match;
            _app.ShowHome();
            _app.Data.Match = new SavedMatch(m.Settings, m.Seats, m.Hands.Reverse(), m.Hands[0].Select(c => (Card?)c), m.Draws, 0);
            Click(Strings.Get("playSolo"));
            Assert.That(_app.CurrentScreen, Is.InstanceOf<SetupScreen>());
            Assert.That((_app.Data.Match, _app.Data.Profile.Score(ScoreMode.Offline).Points), Is.EqualTo(((SavedMatch)null, 8)));
        }

        [UnityTest]
        public IEnumerator EverySoundIsAudibleStartsAtOnceAndEndsWithoutAClick()
        {
            yield return Launch();
            foreach (Sound sound in System.Enum.GetValues(typeof(Sound)))
            {
                Assert.That(_app.Sounds.Clips.ContainsKey(sound), Is.True, sound.ToString());
                foreach (AudioClip clip in _app.Sounds.Clips[sound])
                {
                    Assert.That(clip.loadState, Is.EqualTo(AudioDataLoadState.Loaded), clip.name + " must be ready before its first use");
                    var samples = new float[clip.samples * clip.channels];
                    Assert.That(clip.GetData(samples, 0), Is.True, clip.name);
                    int start = System.Array.FindIndex(samples, v => Mathf.Abs(v) > 0.02f);
                    Assert.That(start, Is.InRange(0, clip.frequency * clip.channels / 50), clip.name + " starts late");
                    Assert.That(samples.Max(Mathf.Abs), Is.InRange(0.1f, 0.95f), clip.name);
                    Assert.That(Mathf.Abs(samples[samples.Length - 1]), Is.LessThan(0.01f), clip.name + " ends with a click");
                }
            }
        }

        [UnityTest]
        public IEnumerator TappingSelectsThenPlaysAndIllegalTapsExplain()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            yield return Until(() => Hand().Count == 13);
            VisualElement ace = Hand()[0];
            VisualElement illegal = Hand()[12];
            Tap(illegal);
            Assert.That(ace.parent.Query(className: "hand-card-on").ToList(), Is.Empty);
            Assert.That(_app.Root.Q<Label>(className: "hint").text, Is.EqualTo(Strings.Get("leadAce")));
            Assert.That(Session.Engine.HandOf(0).Count, Is.EqualTo(13));
            Tap(ace);
            Assert.That(ace.ClassListContains("hand-card-on"), Is.True, "first tap only selects");
            Assert.That(Session.Engine.HandOf(0).Count, Is.EqualTo(13));
            Tap(ace);
            Assert.That(Session.Engine.HandOf(0).Count, Is.EqualTo(12), "second tap plays");
        }

        [UnityTest]
        public IEnumerator ThullaIsShown([Values(390, 800)] int width)
        {
            yield return Launch(width, width == 800 ? 1280 : 844, 0.3f);
            yield return StartGame("HBBBB", 2);
            float end = Time.realtimeSinceStartup + 40;
            while (_app.Root.Q(className: "banner-thulla") == null)
            {
                KeepWatching();
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), "no thulla happened");
                if (Session.Phase == SessionPhase.HumanTurn) Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                yield return null;
            }
            yield return Capture($"thulla-{width}");
        }

        /// <summary>Pictures for the Play listing: phone 1080x1920 and tablet 1600x2560. Run by name with -testFilter.</summary>
        [UnityTest, Explicit]
        public IEnumerator StoreScreenshots([Values(360, 800)] int width)
        {
            string kind = width == 360 ? "phone" : "tablet";
            _pixelScale = width == 360 ? 3 : 2;
            yield return Launch(width, width == 360 ? 640 : 1280, 0.3f);
            PlayerProfile p = _app.Data.Profile;
            ScoreCard score = p.Score(ScoreMode.Offline);
            (p.Name, score.GamesPlayed, score.Escapes, score.Points) = ("Asha", 12, 9, 34);
            _app.ShowHome();
            yield return Capture($"store-{kind}-1-home");
            _app.ShowSetup(true);
            _app.Root.Query<TextField>().ToList()[1].value = "Meera";
            yield return Capture($"store-{kind}-2-setup");
            _app.ShowSettings();
            yield return Capture($"store-{kind}-7-settings");
            List<SeatConfig> seats = new[] { "Priya", "Ravi", "Kavita", "Arjun" }.Select(n => SeatConfig.Computer(n, BotLevel.Medium)).ToList();
            seats.Insert(0, SeatConfig.Human("Asha"));
            _app.StartRound(new SeededRandomSource(2), seats);
            bool hand = false, thulla = false;
            float end = Time.realtimeSinceStartup + 60;
            while (_app.CurrentScreen is GameScreen)
            {
                KeepWatching();
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end));
                if (!thulla && _app.Root.Q(className: "banner-thulla") != null)
                {
                    thulla = true;
                    yield return Capture($"store-{kind}-4-thulla");
                    App.WaitScale = 0.02f;
                }
                if (Session.Phase == SessionPhase.HumanTurn && Hand().Count > 0)
                {
                    if (!hand && Session.Engine.Trick.Count >= 1)
                    {
                        hand = true;
                        yield return Capture($"store-{kind}-3-game");
                    }
                    Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                }
                yield return null;
            }
            yield return Capture($"store-{kind}-6-result");
            seats[1] = SeatConfig.Human("Priya");
            _app.StartRound(new SeededRandomSource(5), seats);
            yield return Until(() => _app.Root.Q("shield") != null);
            yield return Capture($"store-{kind}-5-pass");
        }

        [UnityTest]
        public IEnumerator HoldingTheLeftSeatOpensTheDialogAndLettingGoEarlyDoesNot()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            VisualElement left = _app.Root.Query(className: "seat").ToList()[1];
            foreach (System.Action cancel in new System.Action[] { () => Send<PointerUpEvent>(left), () => Send<PointerLeaveEvent>(left), () => Send<PointerCancelEvent>(left) })
            {
                Send<PointerDownEvent>(left);
                yield return new WaitForSecondsRealtime(0.2f);
                cancel();
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.That(_app.Root.Q("dialog"), Is.Null);
            }
            Send<PointerDownEvent>(left);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(_app.Root.Q("dialog"), Is.Null, "too early");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(_app.Root.Q("dialog"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator RestartGivesACleanMatchAndCountsOneConcede()
        {
            var ids = new HashSet<string>();
            void Collect(string message, string stack, LogType type)
            {
                var match = System.Text.RegularExpressions.Regex.Match(message, @"IST\] \[\w+\] \[([0-9a-f]{8})\]");
                if (match.Success) ids.Add(match.Groups[1].Value);
            }
            Application.logMessageReceived += Collect;
            try
            {
                yield return Launch(waitScale: 0.02f);
                yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
                GameSession first = Session;
                Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                yield return Until(() => Session.Engine.WasteCount > 0);
                _app.Back();
                Click(Strings.Get("restart"));
                Click(Strings.Get("restart"));
                Assert.That(Session, Is.Not.SameAs(first));
                Assert.That(Session.Engine.Settings.DealerSeat, Is.EqualTo(first.Engine.Settings.DealerSeat));
                Assert.That(Enumerable.Range(0, 4).Select(s => Session.Engine.HandOf(s).Count), Is.All.EqualTo(13));
                Assert.That((Session.Engine.Trick.Count, Session.Engine.WasteCount, Session.Engine.TrickNumber), Is.EqualTo((0, 0, 1)));
                Assert.That((_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, _app.Data.Profile.Score(ScoreMode.Offline).Conceded), Is.EqualTo((1, 1)));
                Assert.That(ids.Count, Is.EqualTo(2), "each match has its own log id");
            }
            finally
            {
                Application.logMessageReceived -= Collect;
            }
        }

        [UnityTest]
        public IEnumerator SoloSeatAndTurnTextsReadNaturally()
        {
            yield return Launch(waitScale: 0.02f);
            _app.Data.Settings.ReduceMotion = true;
            yield return StartGame("HBBB", 1);
            bool Shows(string text) => _app.Root.Query<Label>().ToList().Any(l => l.text == text);
            yield return Until(() =>
            {
                KeepWatching();
                if (Session.Phase == SessionPhase.HumanTurn) Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                Assert.That(Shows(Strings.Get("cards", 1)), Is.False);
                Assert.That(Shows(Strings.Get("turnOf", Session.Seats[0].Name)), Is.False, "solo says your turn, even while cards still move");
                return Shows(Strings.Get("oneCard"));
            });
        }

        [UnityTest]
        public IEnumerator MenusAndDialogsFollowTheTheme([Values] TableTheme theme)
        {
            (string page, string dialog) = theme switch
            {
                TableTheme.Classic => ("12301F", "173D28"),
                TableTheme.Midnight => ("0B1220", "16223A"),
                _ => ("072416", "0B2F1E"),
            };
            string Colour(VisualElement e) => ColorUtility.ToHtmlStringRGB(e.resolvedStyle.backgroundColor);

            yield return Launch(waitScale: 0.02f);
            _app.Data.Settings.Theme = theme;
            _app.SettingsChanged();
            yield return StartGame("HBBB", 1);
            _app.Back();
            yield return Frames(2);
            Assert.That(Colour(_app.Root), Is.EqualTo(page));
            Assert.That(Colour(_app.Root.Q("pause").Q(className: "dialog")), Is.EqualTo(dialog), "pause menu");
            Click(Strings.Get("settings"));
            yield return Frames(2);
            Assert.That(Colour(_app.Root.Q(className: "sheet")), Is.EqualTo(page), "settings in the pause menu");
            _app.Back();
            Click(Strings.Get("restart"));
            yield return Frames(2);
            Assert.That(Colour(_app.Root.Q("dialog").Q(className: "dialog")), Is.EqualTo(dialog));
            yield return Capture("theme-" + theme);
        }

        [UnityTest]
        public IEnumerator PlayAgainPassesTheDealAndRestartKeepsIt([Values("playAgain", "restart")] string key)
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 1);
            GameSession finished = Session;
            finished.Leave();
            yield return Until(() => _app.CurrentScreen is ResultScreen);
            var result = (ResultScreen)_app.CurrentScreen;
            Click(Strings.Get(key));
            Assert.That(Session, Is.Not.SameAs(finished));
            int dealer = finished.Engine.Settings.DealerSeat;
            Assert.That(Session.Engine.Settings.DealerSeat, Is.EqualTo(key == "restart" ? dealer : (dealer + 1) % 4));
            result.Leave(() => Assert.Fail("a second tap must do nothing"));
            Assert.That(_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ShortScreensKeepTheTrickClearWithAFullHand()
        {
            yield return Launch(360, 640, 0.02f);
            _app.Data.Settings.ReduceMotion = true;
            long seed = 0;
            while (new MatchEngine(new MatchSettings(4), new SeededRandomSource(seed)).CurrentSeat != 1) seed++;
            yield return StartGame("HBBB", seed);
            Assert.That((Hand().Count, Session.Engine.Trick.Count), Is.EqualTo((13, 3)));
            yield return Capture("full-hand-360");
            AssertTrickClearsSeats();
            Assert.That(_app.Root.Q<Label>(className: "mine").text, Does.EndWith(Strings.Get("cards", 13)));
        }

        [UnityTest]
        public IEnumerator ABotWithTheProfileNameStaysABot()
        {
            yield return Launch(waitScale: 0.02f);
            _app.StartMatch(Seats("BHHB").Skip(1).Prepend(SeatConfig.Computer(_app.PlayerName, BotLevel.Easy)).ToList());
            Assert.That(Session.Seats[0].IsHuman, Is.False);
            _app.Restart();
            Assert.That(Session.Seats[0].IsHuman, Is.False);
        }

        [UnityTest]
        public IEnumerator MatchTimeStopsInThePauseMenu()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            var game = (GameScreen)_app.CurrentScreen;
            _app.Back();
            System.TimeSpan paused = game.PlayedTime;
            Assert.That(paused, Is.GreaterThan(System.TimeSpan.Zero));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(game.PlayedTime, Is.EqualTo(paused));
            _app.Back();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(game.PlayedTime, Is.GreaterThan(paused));
        }

        [UnityTest]
        public IEnumerator ScoreShowsWinPercentAndBothStreaks([Values(Language.Hinglish, Language.English, Language.Hindi)] Language language)
        {
            yield return Launch(360, 640);
            _app.Data.Settings.Language = language;
            _app.ApplySettings();
            ScoreCard p = _app.Data.Profile.Score(ScoreMode.Offline);
            (p.GamesPlayed, p.Escapes, p.BhabhiCount, p.Conceded, p.Points) = (1203, 802, 390, 11, 2719);
            (p.WinStreak, p.BestStreak, p.LossStreak, p.WorstStreak) = (0, 12, 10, 14);
            string[] Shown(string style) => _app.Root.Query<Label>(className: style).ToList().Select(l => l.text).ToArray();

            _app.ShowScore();
            yield return Capture($"score-full-{language}");
            Assert.That(Shown("stat-value"), Is.EqualTo(new[] { "66.7%", "802 / 1203", Strings.Get("points", 2719), "10", "12", "14", "390", "11" }));
            Assert.That(Shown("caption"), Has.Member(Strings.Get("streakLoss")));

            (p.WinStreak, p.LossStreak) = (4, 0);
            _app.ShowScore();
            yield return null;
            Assert.That(Shown("stat-value")[3], Is.EqualTo("4"));
            Assert.That(Shown("caption"), Has.Member(Strings.Get("streakWin")));

            p.Reset();
            _app.ShowScore();
            yield return null;
            Assert.That(Shown("stat-value"), Is.EqualTo(new[] { "0%", "0 / 0", Strings.Get("points", 0), "0", "0", "0", "0", "0" }));
            Assert.That(Shown("caption"), Has.Member(Strings.Get("streakNone")));
        }

        [UnityTest]
        public IEnumerator SoundAndVibrationSwitchesWorkAtOnceAndAreRemembered()
        {
            yield return Launch();
            bool Audible() => _app.GetComponents<AudioSource>().Any(s => s.isPlaying);
            void Flip(string key)
            {
                foreach (AudioSource s in _app.GetComponents<AudioSource>()) s.Stop();
                Press(_app.Root.Query<Button>(className: "switch-row").ToList().Single(b => b.Q<Label>(className: "body").text == Strings.Get(key)));
            }
            _app.Data.Settings.Sound = true;
            _app.ApplySettings();
            _app.ShowSettings();
            yield return null;

            int before = _app.Haptics.Count;
            Flip("vibration");
            _app.Haptics.Thud();
            Assert.That((_app.Data.Settings.Vibration, _app.Haptics.Count), Is.EqualTo((false, before)), "off is silent");
            Flip("vibration");
            Assert.That((_app.Data.Settings.Vibration, _app.Haptics.Count), Is.EqualTo((true, before + 1)), "switching on is felt");

            Flip("sound");
            foreach (AudioSource s in _app.GetComponents<AudioSource>()) s.Stop();
            _app.Sounds.Play(Sound.Deal);
            Assert.That((_app.Data.Settings.Sound, Audible()), Is.EqualTo((false, false)), "off is silent");
            Flip("sound");
            Assert.That((_app.Data.Settings.Sound, Audible()), Is.EqualTo((true, true)), "switching on is heard");

            Flip("sound");
            Flip("vibration");
            yield return KillAndReopen();
            yield return null;
            Assert.That((_app.Sounds.Enabled, _app.Haptics.Enabled), Is.EqualTo((false, false)), "remembered");
        }

        [UnityTest]
        public IEnumerator PrivacyPolicyOpensFromSettingsAndGoesBack()
        {
            yield return Launch();
            _app.ShowSettings();
            yield return null;
            Click(Strings.Get("privacy"));
            yield return null;
            Assert.That(_app.CurrentScreen, Is.InstanceOf<PrivacyScreen>());
            _app.Back();
            Assert.That(_app.CurrentScreen, Is.InstanceOf<SettingsScreen>());
        }

        [UnityTest]
        public IEnumerator DefaultNameFollowsTheLanguage()
        {
            yield return Launch(waitScale: 0.02f);
            _app.Data.Settings.Language = Language.Hindi;
            _app.SettingsChanged();
            string hindi = _app.PlayerName;
            _app.ShowScore();
            yield return null;
            var field = _app.Root.Q<TextField>();
            field.Focus();
            yield return null;
            _app.Data.Profile.Name = "Old";
            field.value = hindi + " ";
            field.Blur();
            yield return null;
            Assert.That(_app.Data.Profile.Name, Is.EqualTo(PlayerProfile.DefaultName));
            _app.StartMatch(Seats("HBBB").Skip(1).Prepend(SeatConfig.Human(hindi)).ToList());
            _app.Data.Settings.Language = Language.English;
            _app.SettingsChanged();
            _app.Restart();
            Assert.That(Session.Seats[0].Name, Is.EqualTo("Player").And.Not.EqualTo(hindi));
        }

        [UnityTest]
        public IEnumerator RulesCanBeReadDuringAMatch()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            GameSession session = Session;
            _app.Back();
            Click(Strings.Get("rules"));
            yield return Capture("pause-rules");
            Assert.That(_app.Root.Query<Label>().Where(l => l.text == Strings.Get("r3b")).First(), Is.Not.Null);
            _app.Back();
            Assert.That(_app.Root.Q("dialog"), Is.Null);
            _app.Back();
            Assert.That(Session, Is.SameAs(session));
            Assert.That(session.Engine.IsOver, Is.False);
        }

        [UnityTest]
        public IEnumerator SoloNeverAsksForNamesAndPicksNewOpponents()
        {
            yield return Launch(waitScale: 0.02f);
            var tables = new HashSet<string>();
            for (int i = 0; i < 4; i++)
            {
                _app.ShowSetup(false);
                yield return Frames(2);
                Assert.That(_app.Root.Q<TextField>(), Is.Null);
                Click(Strings.Get("start"));
                List<string> names = Session.Seats.Select(s => s.Name).ToList();
                Assert.That(names, Is.Unique);
                tables.Add(string.Join(",", names));
            }
            Assert.That(tables, Has.Count.GreaterThan(1));
        }

        [UnityTest]
        public IEnumerator TheNameFromSettingsIsUsedInSolo()
        {
            yield return Launch(waitScale: 0.02f);
            _app.ShowSettings();
            yield return Frames(2);
            TextField name = _app.Root.Q<TextField>();
            name.Focus();
            name.value = "Aman";
            yield return Frames(2);
            name.Blur();
            yield return Frames(2);
            yield return Capture("settings-name-390");
            _app.ShowSetup(false);
            Click(Strings.Get("start"));
            Assert.That(Session.Seats[0].Name, Is.EqualTo("Aman"));
        }

        [UnityTest]
        public IEnumerator RandomNamesFillsEveryFamilySeat()
        {
            yield return Launch(360, 640, 0.02f);
            _app.ShowSetup(true);
            yield return Frames(2);
            Button random = _app.Root.Query<Button>().Where(b => b.text == Strings.Get("randomNames")).First();
            Button six = _app.Root.Query<Button>().Where(b => b.text == "6").First();
            Assert.That(random.worldBound.yMin - six.worldBound.yMax, Is.GreaterThanOrEqualTo(8), "the buttons do not touch");
            Press(random);
            yield return Capture("random-names-360");
            List<string> names = _app.Root.Query<TextField>().ToList().Select(f => f.value).ToList();
            Assert.That(names, Has.Count.EqualTo(4).And.Unique.And.None.Empty);
            Click(Strings.Get("start"));
            Assert.That(Session.Seats.Select(s => s.Name), Is.EqualTo(names));
        }

        [UnityTest]
        public IEnumerator KeyboardNeverCoversTheNameBeingTyped()
        {
            const float keyboardDp = 300;
            const float visibleDp = 640 - keyboardDp;
            float keyboard = 0;
            yield return Launch(360, 640);
            App.KeyboardHeight = () => keyboard;
            _app.ShowSetup(true);
            yield return Frames(3);
            Click("6");
            yield return Frames(3);
            Button start = _app.Root.Query<Button>().Where(b => b.text == Strings.Get("start")).First();
            float startAt = start.worldBound.y;
            ScrollView scroll = _app.Root.Q<ScrollView>();
            List<TextField> fields = _app.Root.Query<TextField>().ToList();
            Assert.That(fields, Has.Count.EqualTo(6));

            fields[5].Focus();
            keyboard = keyboardDp * _pixelScale;
            foreach (TextField field in Enumerable.Reverse(fields))
            {
                field.Focus();
                yield return Frames(5);
                Assert.That(field.worldBound.yMax, Is.LessThanOrEqualTo(visibleDp));
                Assert.That(field.worldBound.yMin, Is.GreaterThanOrEqualTo(scroll.worldBound.yMin - 0.5f));
                Assert.That(field.worldBound.yMax, Is.LessThanOrEqualTo(scroll.worldBound.yMax + 0.5f));
                if (field == fields[5]) yield return Capture("keyboard-360");
            }
            Assert.That(start.worldBound.yMax, Is.LessThanOrEqualTo(visibleDp), "start stays reachable");

            keyboard = 0;
            yield return Frames(5);
            Assert.That(start.worldBound.y, Is.EqualTo(startAt).Within(0.5f));
        }

        private static void Send<T>(VisualElement target) where T : PointerEventBase<T>, new()
        {
            using T e = PointerEventBase<T>.GetPooled();
            e.target = target;
            target.SendEvent(e);
        }

        private void AssertTrickClearsSeats()
        {
            List<VisualElement> seats = _app.Root.Query(className: "seat").Where(s => s.resolvedStyle.display != DisplayStyle.None).ToList();
            foreach (VisualElement card in _app.Root.Query(className: "trick-card").ToList())
                foreach (VisualElement seat in seats)
                    Assert.That(card.worldBound.Overlaps(seat.worldBound), Is.False, $"{card.worldBound} covers {seat.worldBound}");
        }

        [UnityTest]
        public IEnumerator LeavingTheAppHidesASharedHandDuringBotTurnsAndReplays([Values(SessionPhase.BotTurn, SessionPhase.Replaying)] SessionPhase phase)
        {
            yield return Launch();
            yield return StartGame("HHBB", 5);
            int shields = 0;
            while (Session.Phase != phase || Hand().Count == 0)
            {
                Assert.That(++shields, Is.LessThan(5000));
                if (Session.Phase == SessionPhase.PrivacyShield) Session.ConfirmShield();
                else if (Session.Phase == SessionPhase.HumanTurn && Hand().Count > 0) Session.PlayCard(Session.Engine.LegalCards(Session.Engine.CurrentSeat)[0]);
                if (Session.Phase != phase) yield return null;
            }
            _app.CurrentScreen.OnHidden();
            Assert.That(Hand(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator LeavingAfterEscapingKeepsTheWin()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBBBB", SeedWithTheQuickestEscape());
            float end = Time.realtimeSinceStartup + 40;
            while (Session.Engine.IsActive(0))
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end));
                if (Session.Phase == SessionPhase.HumanTurn) Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                if (Session.Engine.IsActive(0)) yield return null;
            }
            Assume.That(Session.Engine.IsOver, Is.False);
            _app.Back();
            Click(Strings.Get("home"));
            Click(Strings.Get("exit"));
            Assert.That((_app.Data.Profile.Score(ScoreMode.Offline).GamesPlayed, _app.Data.Profile.Score(ScoreMode.Offline).Escapes, _app.Data.Profile.Score(ScoreMode.Offline).Conceded), Is.EqualTo((1, 1, 0)));
        }

        [UnityTest]
        public IEnumerator ACardIsPlayedByDraggingItToTheTable([Values(390, 844)] int width)
        {
            yield return Launch(width, HeightFor(width), 0.02f);
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            yield return Until(() => Hand().Count == 13);
            yield return new WaitForSecondsRealtime(0.3f);
            VisualElement ace = Hand()[0], illegal = Hand()[12];
            VisualElement table = _app.Root.Q(className: "table");
            Vector2 home = ace.worldBound.center;

            DragBy(ace, new Vector2(2, -30), new Vector2(3, -40));
            Assert.That(Held(), Has.Count.EqualTo(1));
            Lift(ace, home + new Vector2(3, -40));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That((Held().Count, ace.ClassListContains("hand-card-held"), Session.Engine.HandOf(0).Count), Is.EqualTo((0, false, 13)), "let go too early: back in the hand");

            DragTo(illegal, table.worldBound.center);
            Assert.That(_app.Root.Q(className: "drag-card-ready"), Is.Null, "no gold edge for a card that is not allowed");
            Lift(illegal, table.worldBound.center);
            Assert.That(_app.Root.Q<Label>(className: "hint").text, Is.EqualTo(Strings.Get("leadAce")));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That((Held().Count, Session.Engine.HandOf(0).Count), Is.EqualTo((0, 13)));

            DragTo(ace, table.worldBound.center);
            yield return Capture($"drag-{width}");
            Assert.That(_app.Root.Q(className: "drag-card-ready"), Is.Not.Null);
            _app.Back();
            Lift(ace, table.worldBound.center);
            Assert.That(Session.Engine.HandOf(0).Count, Is.EqualTo(13), "nothing is played behind the pause menu");
            Click(Strings.Get("continue"));
            yield return Frames(3);
            Assert.That(Held(), Is.Empty);

            ace = Hand()[0];
            DragTo(ace, table.worldBound.center);
            Lift(ace, table.worldBound.center);
            Lift(ace, table.worldBound.center);
            Tap(ace);
            Assert.That((Session.Engine.HandOf(0).Count, Session.Engine.Trick.Count), Is.EqualTo((12, 1)), "played exactly once");
            VisualElement next = Hand()[3];
            DragTo(next, table.worldBound.center);
            Assert.That(Held().Count, Is.LessThanOrEqualTo(1), "only the card just played may be in the air");
            yield return Until(() => Session.Engine.Trick.Count > 1);
            Assert.That(Held(), Is.Empty);
            Assert.That(Hand().Count, Is.EqualTo(12));
        }

        [UnityTest]
        public IEnumerator SlidingAlongTheHandRaisesEachCardAndPullingUpTakesIt()
        {
            yield return Launch(waitScale: 0.02f);
            _app.Data.Settings.StrictAceLead = false;
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            yield return Until(() => Hand().Count == 13);
            yield return new WaitForSecondsRealtime(0.3f);
            var cards = Hand().Cast<CardView>().ToList();
            string Raised() => _app.Root.Q<CardView>(className: "hand-card-on")?.Card.ToDisplayString();
            Vector2 Step(int i) => new Vector2(cards[i].worldBound.xMin + 6, cards[0].worldBound.center.y) - cards[0].worldBound.center;
            foreach (int i in new[] { 2, 4, 3 })
            {
                DragBy(cards[0], Step(i) / 2, Step(i));
                Assert.That(Raised(), Is.EqualTo(cards[i].Card.ToDisplayString()));
                Lift(cards[0], cards[0].worldBound.center + Step(i));
                Tap(cards[0]);
                Assert.That((Raised(), Session.Engine.HandOf(0).Count), Is.EqualTo((cards[i].Card.ToDisplayString(), 13)), "sliding only chooses");
            }
            Card chosen = cards[2].Card;
            Vector2 up = Step(2) + new Vector2(0, -90);
            DragBy(cards[0], Step(2) / 2, Step(2), Step(2) + new Vector2(0, -20), up);
            Assert.That(Held().Cast<CardView>().Select(c => c.Card), Is.EqualTo(new[] { chosen }));
            Lift(cards[0], cards[0].worldBound.center + up);
            Assert.That(Session.Engine.HandOf(0), Has.None.EqualTo(chosen));
        }

        [UnityTest]
        public IEnumerator HidingASharedPhoneDropsTheHeldCard()
        {
            yield return Launch(waitScale: 0.02f);
            _app.StartRound(new SeededRandomSource(5), Seats("HHBB"));
            yield return Until(() =>
            {
                if (Session.Phase == SessionPhase.PrivacyShield) Session.ConfirmShield();
                return Session.Phase == SessionPhase.HumanTurn && Hand().Count > 0 && !((GameScreen)_app.CurrentScreen).IsDealing;
            });
            yield return Frames(3);
            DragTo(Hand()[0], _app.Root.Q(className: "table").worldBound.center);
            Assert.That(Held(), Has.Count.EqualTo(1));
            _app.CurrentScreen.OnHidden();
            Assert.That((Held().Count, Hand().Count), Is.EqualTo((0, 0)));
        }

        [UnityTest]
        public IEnumerator OneTapPlaysAtOnceWhenSwitchedOn()
        {
            yield return Launch(waitScale: 0.02f);
            _app.Data.Settings.OneTapPlay = true;
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            yield return Until(() => Hand().Count == 13);
            Tap(Hand()[12]);
            Assert.That(Session.Engine.HandOf(0).Count, Is.EqualTo(13), "not allowed");
            Tap(Hand()[0]);
            Assert.That(Session.Engine.HandOf(0).Count, Is.EqualTo(12));
        }

        [UnityTest]
        public IEnumerator TheHintSelectsAnAllowedCardAndPlaysNothing()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", 3);
            yield return Until(() => Hand().Count == 13);
            Click(Strings.Get("hint"));
            CardView on = _app.Root.Q<CardView>(className: "hand-card-on");
            Assert.That(on, Is.Not.Null);
            Assert.That((Session.Engine.ValidatePlay(0, on.Card), Session.Engine.HandOf(0).Count), Is.EqualTo((MoveError.None, 13)));
            Assert.That(_app.Root.Q<Label>(className: "hint").text, Is.EqualTo(Strings.Get("hintShown")));
            yield return Capture("hint");
            Click(Strings.Get("play"));
            Assert.That(Session.Engine.HandOf(0), Has.None.EqualTo(on.Card));
        }

        [UnityTest]
        public IEnumerator TheOnlyCardIsPlayedForThePlayerWhenSwitchedOn([Values] bool on)
        {
            yield return Launch(waitScale: 0.02f);
            _app.Data.Settings.AutoPlay = on;
            _app.Data.Settings.TakeFromLeft = false;
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Session.Engine.HandOf(0).Count < 13, Is.EqualTo(on), "the ace of spades is the only card that may open");
        }

        [UnityTest]
        public IEnumerator ASafePlayerMayEndTheGameAtOnceOrKeepWatching([Values(390, 844)] int width)
        {
            yield return Launch(width, HeightFor(width), 0.02f);
            yield return StartGame("HBBBBB", SeedWithTheQuickestEscape());
            float end = Time.realtimeSinceStartup + 40;
            while (_app.Root.Q("dialog") == null)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end));
                Assert.That(_app.Root.Q<Button>(className: "end").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                if (Session.Phase == SessionPhase.HumanTurn) Session.PlayCard(Session.Engine.LegalCards(0)[0]);
                yield return null;
            }
            Assert.That((Session.Engine.IsActive(0), Session.Engine.IsOver), Is.EqualTo((false, false)));
            yield return Capture($"end-offer-{width}");
            string before = Cards(Session);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Cards(Session), Is.EqualTo(before), "the bots wait for the answer");
            Click(Strings.Get("keepWatching"));
            App.WaitScale = 1;
            yield return Frames(3);
            Button button = _app.Root.Q<Button>(className: "end");
            Assert.That((button.resolvedStyle.display, _app.Root.Q<Button>(className: "play").resolvedStyle.display), Is.EqualTo((DisplayStyle.Flex, DisplayStyle.None)));
            yield return Capture($"watching-{width}");
            yield return Until(() => Session.Phase == SessionPhase.BotTurn);
            Assert.That(_app.Root.Q("dialog"), Is.Null, "asked once");
            Press(button);
            Press(button);
            Assert.That(_app.CurrentScreen, Is.InstanceOf<ResultScreen>());
            ScoreCard score = _app.Data.Profile.Score(ScoreMode.Offline);
            Assert.That((score.GamesPlayed, score.Escapes, score.Conceded, _app.Data.Match), Is.EqualTo((1, 1, 0, (SavedMatch)null)));
        }

        [UnityTest]
        public IEnumerator APlayerWhoCannotLoseMayEndTheGameWithACardInHand()
        {
            yield return Launch(360, 640, 0.02f);
            _app.Data.Settings.ReduceMotion = true;
            yield return StartGame("HBBB", SeedWhereTheLastCardCannotLose());
            Button end = _app.Root.Q<Button>(className: "end");
            float limit = Time.realtimeSinceStartup + 60;
            while (end.resolvedStyle.display == DisplayStyle.None)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit));
                Assert.That(_app.CurrentScreen, Is.InstanceOf<GameScreen>(), "the match ended before it was certain");
                if (Session.Phase == SessionPhase.HumanTurn) PlayHigh(Session);
                yield return null;
            }
            App.WaitScale = 50;
            Assert.That((Session.HumanCannotLose, Session.Engine.HandOf(0).Count, Hand().Count), Is.EqualTo((true, 1, 1)));
            Assert.That(_app.Root.Q<Button>(className: "suggest").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(_app.Root.Query<Label>(className: "bubble-text").ToList().Any(l => l.text == Strings.Get("sayLost")), Is.True);
            yield return Capture("cannot-lose");
            _app.Back();
            Click(Strings.Get("home"));
            Assert.That(_app.Root.Query<Label>().ToList().Any(l => l.text == Strings.Get("leaveSafe")), Is.True, "leaving now costs nothing");
            _app.Back();
            _app.Back();
            Press(end);
            Press(end);
            Assert.That(_app.CurrentScreen, Is.InstanceOf<ResultScreen>());
            ScoreCard score = _app.Data.Profile.Score(ScoreMode.Offline);
            Assert.That((score.GamesPlayed, score.Escapes, score.Conceded), Is.EqualTo((1, 1, 0)));
        }

        [UnityTest]
        public IEnumerator APlayerWhoCannotWinMayEndTheGameAsANormalLoss()
        {
            yield return Launch(360, 640, 0.02f);
            _app.Data.Settings.ReduceMotion = true;
            yield return StartGame("HBBB", SeedWhere(PlayLow, s => s.HumanCannotWin));
            Button end = _app.Root.Q<Button>(className: "end");
            float limit = Time.realtimeSinceStartup + 60;
            while (end.resolvedStyle.display == DisplayStyle.None)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit));
                Assert.That(_app.CurrentScreen, Is.InstanceOf<GameScreen>(), "the match ended before it was certain");
                if (Session.Phase == SessionPhase.HumanTurn) PlayLow(Session);
                yield return null;
            }
            App.WaitScale = 50;
            Assert.That(Session.HumanCannotWin, Is.True);
            // It can also become certain after the player's lead, while the bot is about to play.
            if (Session.Phase == SessionPhase.HumanTurn) Assert.That(_app.Root.Q<Label>(className: "hint").text, Is.EqualTo(Strings.Get("cantWin")));
            yield return Capture("cannot-win");
            _app.Back();
            Click(Strings.Get("home"));
            Assert.That(_app.Root.Query<Label>().ToList().Any(l => l.text == Strings.Get("leaveLost")), Is.True);
            _app.Back();
            _app.Back();
            Press(end);
            Press(end);
            Assert.That(_app.CurrentScreen, Is.InstanceOf<ResultScreen>());
            ScoreCard score = _app.Data.Profile.Score(ScoreMode.Offline);
            Assert.That((score.GamesPlayed, score.Escapes, score.BhabhiCount, score.Conceded), Is.EqualTo((1, 0, 1, 0)));
        }

        private static void PlayLow(GameSession s) => s.PlayCard(s.Engine.LegalCards(0).OrderBy(c => c.RankValue).First());

        private static void PlayHigh(GameSession s) => s.PlayCard(s.Engine.LegalCards(0).OrderByDescending(c => c.RankValue).First());

        /// <summary>Plays matches without the screen to find one where the player's last card is sure to get them out.</summary>
        private static long SeedWhereTheLastCardCannotLose() => SeedWhere(PlayHigh, s => s.HumanCannotLose);

        /// <summary>The first match in which the result becomes certain before a trick, when the human plays this way.</summary>
        private static long SeedWhere(System.Action<GameSession> play, System.Func<GameSession, bool> certain)
        {
            for (long seed = 0; ; seed++)
            {
                using var session = new GameSession(new MatchSettings(4), Seats("HBBB"), new SeededRandomSource(seed));
                while (session.Phase != SessionPhase.Over && !certain(session))
                {
                    if (session.Phase == SessionPhase.Replaying) session.TryNextEvent(out _);
                    else if (session.Phase == SessionPhase.HumanTurn) play(session);
                    else session.PlayBotTurn();
                }
                // Nobody has played to the trick yet, so the screen has time to show the button.
                if (session.Phase != SessionPhase.Over && session.Engine.Trick.Count == 0) return seed;
            }
        }

        [UnityTest]
        public IEnumerator EveryBubbleFitsAndCoversNothing([Values(Language.Hinglish, Language.English, Language.Hindi)] Language language, [Values(360, 720)] int width)
        {
            yield return Launch(width, HeightFor(width), 0.02f);
            _app.Data.Settings.Language = language;
            _app.ApplySettings();
            yield return StartGame("HBBBBB", 3);
            var seats = _app.Root.Query<GameScreen.SeatView>().ToList();
            foreach (Reaction reaction in new[] { Reaction.Happy, Reaction.Sad, Reaction.Phew, Reaction.Shocked })
            {
                foreach (GameScreen.SeatView seat in seats) seat.React(reaction);
                yield return Capture($"bubbles-{language}-{reaction}-{width}");
                foreach (VisualElement bubble in _app.Root.Query(className: "bubble-text").ToList().Where(b => b.worldBound.width > 0))
                {
                    Assert.That(bubble.worldBound.xMin >= 0 && bubble.worldBound.xMax <= width && bubble.worldBound.yMin >= 0, Is.True, $"{bubble.worldBound}");
                    foreach (string keep in new[] { "trick-card", "seat-name", "seat-info" })
                        foreach (VisualElement other in _app.Root.Query(className: keep).ToList().Where(o => o.worldBound.width > 0))
                            Assert.That(bubble.worldBound.Overlaps(other.worldBound), Is.False, $"a bubble covers {keep}");
                }
            }
        }

        [Test]
        public void FramesDivideTheDisplayRateEvenly() =>
            Assert.That(new[] { 30, 59.94, 60, 90, 120, 144 }.Select(App.FrameRate), Is.EqualTo(new[] { 60, 60, 60, 90, 60, 72 }));

        private List<VisualElement> Held() => _app.Root.Query(className: "drag-card").ToList();

        private static void DragTo(VisualElement card, Vector2 target) => DragBy(card, (target - card.worldBound.center) / 2, target - card.worldBound.center);

        private static void DragBy(VisualElement card, params Vector2[] moves)
        {
            Vector2 start = card.worldBound.center;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = start })) SendTo(card, down);
            foreach (Vector2 move in moves)
                using (var moved = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = start + move })) SendTo(card, moved);
        }

        private static void Lift(VisualElement card, Vector2 at)
        {
            using var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at });
            SendTo(card, up);
        }

        private static void SendTo(VisualElement target, EventBase e)
        {
            e.target = target;
            target.SendEvent(e);
        }

        /// <summary>Answers the question that appears once only bots are left.</summary>
        private void KeepWatching()
        {
            Button button = _app.Root.Q("dialog")?.Query<Button>().Where(b => b.text == Strings.Get("keepWatching")).First();
            if (button != null) Press(button);
        }

        [UnityTest]
        public IEnumerator ClosingTheMenuKeepsTheSelectionAndTheHintComesBack()
        {
            yield return Launch(waitScale: 0.02f);
            yield return StartGame("HBBB", FirstSeedWhereHumanLeads(4));
            yield return Until(() => Hand().Count == 13);
            Button play = _app.Root.Q<Button>(className: "play");
            Tap(Hand()[0]);
            Assert.That(play.enabledSelf, Is.True);
            string selected = ((CardView)Hand()[0]).Card.ToDisplayString();
            _app.Back();
            _app.Back();
            CardView on = _app.Root.Q<CardView>(className: "hand-card-on");
            Assert.That((play.enabledSelf, on?.Card.ToDisplayString()), Is.EqualTo((true, selected)));
            ((GameScreen)_app.CurrentScreen).AskTake(2);
            Label hint = _app.Root.Q<Label>(className: "hint");
            Assert.That(hint.text, Is.EqualTo(Strings.Get("errLeft")));
            yield return Until(() => hint.text == Strings.Get("leadAce"), 4);
        }

        private List<VisualElement> Hand() => _app.Root.Query(className: "hand-card").ToList();

        private static void Tap(VisualElement target)
        {
            using var click = ClickEvent.GetPooled();
            click.target = target;
            target.SendEvent(click);
        }

        private void Click(string text)
        {
            Button button = _app.Root.Query<Button>().Where(b => b.text == text).Last();
            Assert.That(button, Is.Not.Null, text);
            Press(button);
        }

        private static void Press(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        /// <summary>Plays matches without the screen to find one where seat 0 is safe early, which keeps the test short.</summary>
        private static long SeedWithTheQuickestEscape()
        {
            (long seed, int tricks) best = (0, int.MaxValue);
            for (long seed = 0; seed < 200; seed++)
            {
                using var session = new GameSession(new MatchSettings(6), Seats("HBBBBB"), new SeededRandomSource(seed));
                while (session.Phase != SessionPhase.Over && session.Engine.IsActive(0))
                {
                    if (session.Phase == SessionPhase.Replaying) session.TryNextEvent(out _);
                    else if (session.Phase == SessionPhase.HumanTurn) session.PlayCard(session.Engine.LegalCards(0)[0]);
                    else session.PlayBotTurn();
                }
                if (!session.Engine.IsOver && session.Engine.TrickNumber < best.tricks) best = (seed, session.Engine.TrickNumber);
            }
            return best.seed;
        }

        private static long FirstSeedWhereHumanLeads(int players)
        {
            for (long seed = 0; ; seed++)
                if (new MatchEngine(new MatchSettings(players), new SeededRandomSource(seed)).CurrentSeat == 0) return seed;
        }
    }
}
