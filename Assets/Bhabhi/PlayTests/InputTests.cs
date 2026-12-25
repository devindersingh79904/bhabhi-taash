using System.Collections;
using System.IO;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Session;
using Bhabhi.UI;
using Bhabhi.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Bhabhi.PlayTests
{
    /// <summary>
    /// Sends real key presses, which the other screen tests bypass.
    /// Touch is checked on a device: on desktop, UI Toolkit ignores it while the window is not focused.
    /// </summary>
    public sealed class InputTests
    {
        private App _app;
        private string _save;
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editor;

        [SetUp]
        public void SetUp()
        {
            // Test runs have no focused window, and unfocused input is normally dropped.
            _background = InputSystem.settings.backgroundBehavior;
            _editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [TearDown]
        public void TearDown()
        {
            if (_app != null) Object.DestroyImmediate(_app.gameObject);
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            _keyboard = null;
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
            App.SavePathOverride = null;
            App.Quit = Application.Quit;
            Ui.QuestionGuardSeconds = Ui.DefaultQuestionGuardSeconds;
            App.KeyboardHeight = OnScreenKeyboard.Height;
            foreach (string suffix in new[] { "", ".bak", ".bad", ".tmp" }) File.Delete(_save + suffix);
        }

        [UnityTest]
        public IEnumerator BackClosesTheKeyboardBeforeThePage()
        {
            float keyboard = 500;
            App.KeyboardHeight = () => keyboard;
            Launch();
            _app.ShowSetup(true);
            yield return null;

            keyboard = 0;
            yield return Press();
            Assert.That(_app.CurrentScreen, Is.TypeOf<SetupScreen>(), "this press only closed the keyboard");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Press();
            Assert.That(_app.CurrentScreen, Is.TypeOf<HomeScreen>());
        }

        [UnityTest]
        public IEnumerator BackButtonLeavesTheScreenOncePerPress()
        {
            Launch();
            _app.ShowRules();
            yield return null;

            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Assert.That(_app.CurrentScreen, Is.TypeOf<HomeScreen>());

            _app.ShowRules();
            yield return null;
            yield return null;
            Assert.That(_app.CurrentScreen, Is.TypeOf<RulesScreen>(), "holding the button must not go back again");
        }

        [UnityTest]
        public IEnumerator TheFirstBackPressAfterLaunchCounts()
        {
            Launch();
            _app.ShowRules();
            yield return null;
            yield return Press();
            Assert.That(_app.CurrentScreen, Is.TypeOf<HomeScreen>());
        }

        [UnityTest]
        public IEnumerator BackOnHomeAsksBeforeClosingTheApp()
        {
            bool closed = false;
            App.Quit = () => closed = true;
            Launch();
            _app.ShowHome();
            yield return null;
            yield return Press();
            Assert.That((_app.Root.Q("dialog") != null, closed), Is.EqualTo((true, false)), "it asks");
            yield return Press();
            Assert.That((_app.Root.Q("dialog") == null, closed), Is.EqualTo((true, false)), "back means stay");
            yield return Press();
            Ui.QuestionGuardSeconds = 0;
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                Button exit = _app.Root.Q("dialog").Q<Button>(className: "btn-danger");
                submit.target = exit;
                exit.SendEvent(submit);
            }
            Assert.That(closed, Is.True);
        }

        [UnityTest]
        public IEnumerator BackInAMatchClosesOneLayerAtATime()
        {
            Launch();
            _app.StartMatch(new[] { SeatConfig.Human("A"), SeatConfig.Computer("B", BotLevel.Easy), SeatConfig.Computer("C", BotLevel.Easy), SeatConfig.Computer("D", BotLevel.Easy) });
            var game = (GameScreen)_app.CurrentScreen;
            yield return null;
            yield return Press();
            Assert.That(_app.Root.Q("pause"), Is.Not.Null, "even while dealing");
            foreach (string key in new[] { "rules", "settings", "restart", "home" })
            {
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    Button button = _app.Root.Q("pause").Query<Button>().Where(b => b.text == Strings.Get(key)).First();
                    submit.target = button;
                    button.SendEvent(submit);
                }
                yield return null;
                Assert.That(_app.Root.Q("dialog"), Is.Not.Null, key);
                yield return Press();
                Assert.That((_app.Root.Q("dialog") == null, _app.Root.Q("pause") != null), Is.EqualTo((true, true)), key);
            }
            yield return Press();
            Assert.That(_app.Root.Q("pause"), Is.Null);
            Assert.That(_app.CurrentScreen, Is.SameAs(game));
            Assert.That(_app.Data.Profile.Score(Bhabhi.Core.Profile.ScoreMode.Offline).GamesPlayed, Is.Zero);
        }

        /// <summary>Like Android: the keyboard device appears with its first key, which goes down and up within one frame.</summary>
        private IEnumerator Press()
        {
            _keyboard ??= InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private void Launch()
        {
            _save = Path.Combine(Application.temporaryCachePath, Path.GetRandomFileName());
            App.SavePathOverride = _save;
            _app = new GameObject("App").AddComponent<App>();
            _app.Data.Settings.Sound = false;
            _app.ApplySettings();
        }
    }
}
