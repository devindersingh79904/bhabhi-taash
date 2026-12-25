using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bhabhi.Audio;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Config;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Logging;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Randomness;
using Bhabhi.Core.Session;
using Bhabhi.Core.Updates;
using Bhabhi.Haptics;
using Bhabhi.Persistence;
using Bhabhi.UI.Screens;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Bhabhi.UI
{
    /// <summary>Composition root: loads the save, applies settings, and swaps screens.</summary>
    public sealed class App : MonoBehaviour
    {
        // The smallest page each layout fits on, and the page a tablet is enlarged to.
        private static readonly Vector2 PortraitMinimumDp = new Vector2(360, 640);
        private static readonly Vector2 PortraitContentDp = new Vector2(560, 800);
        private static readonly Vector2 WideMinimumDp = new Vector2(720, 344);
        private static readonly Vector2 WideContentDp = new Vector2(960, 440);
        private const float BaselineDpi = 160;
        private const float DialogMarginDp = 24;
        private const float SheetMarginDp = 16;
        private const float KeyboardClosingSeconds = 0.4f;
        private const float TurningSeconds = 1;

        /// <summary>Marks a question that must be answered. Back then leaves the app instead of closing it.</summary>
        internal const string RequiredDialog = "required";

        private static readonly Color32[] AvatarColours =
        {
            new Color32(0xB4, 0x53, 0x09, 255), new Color32(0x7E, 0x22, 0xCE, 255), new Color32(0x0F, 0x76, 0x6E, 255),
            new Color32(0x1D, 0x4E, 0xD8, 255), new Color32(0xBE, 0x18, 0x5D, 255), new Color32(0x47, 0x55, 0x69, 255),
        };

        // Android reports its Back button as Escape, pressed and released at once. Polling the key misses the first such press.
        private readonly InputAction _back = new InputAction(binding: "<Keyboard>/escape");
        private AppConfig _config;
        private ISaveStore _store;
        private PanelSettings _panel;
        private VisualElement _root;
        private VisualElement _safe;
        private AppScreen _screen;
        private UpdatePrompts _updates;
        private IReadOnlyList<SeatConfig> _seats;
        private int _dealer;
        private bool _firstSeatIsProfile;
        private Rect _lastSafeArea;
        private Vector4 _insets;
        private Vector2Int _lastSize;
        private float _turned = float.NegativeInfinity;
        private float _hideAt = float.PositiveInfinity;
        private float _keyboardHeight;
        private float _keyboardSeen = float.NegativeInfinity;

        /// <summary>Overrides the save location (used by automated tests).</summary>
        public static string SavePathOverride { get; set; }

        /// <summary>Renders into a texture at 1 dp per pixel times this scale (used by automated screenshots).</summary>
        public static RenderTexture CaptureTarget { get; set; }

        /// <summary>Pixels covered by the on-screen keyboard (replaced by automated tests).</summary>
        internal static Func<float> KeyboardHeight { get; set; } = OnScreenKeyboard.Height;

        /// <summary>Closes the app (replaced by automated tests).</summary>
        internal static Action Quit { get; set; } = Application.Quit;

        /// <summary>Where newer versions come from (replaced by automated tests).</summary>
        internal static Func<IStoreUpdate> Store { get; set; } = () => new PlayStoreUpdate();

        /// <summary>Shortens pauses in automated tests.</summary>
        internal static float WaitScale { get; set; } = 1;

        public SaveData Data { get; private set; }
        public SoundPlayer Sounds { get; private set; }
        public HapticPlayer Haptics { get; private set; }
        internal int DefaultPlayers => _config.DefaultPlayers;
        internal AppScreen CurrentScreen => _screen;

        /// <summary>False behind the notification shade or beside another app: the page is still drawn, but nothing may move on.</summary>
        internal bool Focused { get; private set; } = true;

        internal VisualElement Root => _root;

        /// <summary>The profile name, translated while the player has not chosen one.</summary>
        internal string PlayerName => Data.Profile.Name == PlayerProfile.DefaultName ? Strings.Get("defaultName") : Data.Profile.Name;

        internal static int AvatarColourCount => AvatarColours.Length;

        internal static Color AvatarColour(int index) => AvatarColours[index % AvatarColours.Length];

        private void Awake()
        {
            Application.targetFrameRate = FrameRate(Screen.currentResolution.refreshRateRatio.value);
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            _config = Application.isEditor ? AppConfig.Load(".env") : new AppConfig();
            _store = new FileSaveStore(SavePathOverride ?? Path.Combine(Application.persistentDataPath, "save.txt"), new UnityLogger(_config));
            bool firstRun = !File.Exists(SavePathOverride ?? Path.Combine(Application.persistentDataPath, "save.txt"));
            Data = _store.Load();
            if (firstRun) Data.Settings.Language = FirstLanguage(Application.systemLanguage);

            Sounds = new SoundPlayer(gameObject);
            Haptics = new HapticPlayer();
            Ui.Pressed = () => Sounds.Play(Sound.Tap);

            _panel = Instantiate(Resources.Load<PanelSettings>("Panel"));
            _panel.targetTexture = CaptureTarget;
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = _panel;
            _root = document.rootVisualElement;
            _root.styleSheets.Add(Resources.Load<StyleSheet>("App"));
            _root.AddToClassList("root");
            _safe = Ui.Box("safe");
            _root.Add(_safe);

            ApplySettings();
            FitScreen();
            ShowHome();
            if (!Data.Settings.SeenIntro) ShowIntro();
            _back.Enable();
            _updates = new UpdatePrompts(this, Store(), Application.version, firstRun);
        }

        /// <summary>An even share of the display's rate, about 60 to 90 a second, because an uneven one stutters.</summary>
        internal static int FrameRate(double displayRate)
        {
            int rate = (int)Math.Round(displayRate);
            return rate < 60 ? 60 : rate / Mathf.CeilToInt(rate / 90f);
        }

        private void Update()
        {
            HideWhenDue();
            _screen.Tick(Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime));
            _updates.Tick();
            float keyboard = KeyboardHeight();
            if (keyboard > 0) _keyboardSeen = Time.unscaledTime;
            if (_back.WasPerformedThisFrame()) BackPressed();
            if (Screen.safeArea != _lastSafeArea || _lastSize != new Vector2Int(Screen.width, Screen.height)) FitScreen();
            if (Mathf.Approximately(keyboard, _keyboardHeight)) return;
            _keyboardHeight = keyboard;
            _root.EnableInClassList("typing", keyboard > 0);
            FitBottom();
        }

        private void OnApplicationFocus(bool focused) => FocusChanged(focused);

        /// <summary>Turning the screen also takes the focus away for a moment, which is no reason to hide the cards.</summary>
        internal void FocusChanged(bool focused)
        {
            Focused = focused;
            bool turning = _lastSize != new Vector2Int(Screen.width, Screen.height) || Time.unscaledTime - _turned < TurningSeconds;
            _hideAt = focused ? float.PositiveInfinity : Time.unscaledTime + (turning ? TurningSeconds : 0);
            HideWhenDue();
        }

        private void HideWhenDue()
        {
            if (Time.unscaledTime < _hideAt) return;
            _hideAt = float.PositiveInfinity;
            _screen?.OnHidden();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                _updates?.AppReturned();
                return;
            }
            _screen?.OnHidden();
            if (Data != null && !SaveMatch()) Save();
        }

        private void OnDestroy()
        {
            _back.Dispose();
            _screen?.Dispose();
            Ui.Pressed = null;
            if (_panel != null) Destroy(_panel);
        }

        /// <summary>Android closes the keyboard on Back and may already report it hidden; that press must not leave the page.</summary>
        private void BackPressed()
        {
            if (Time.unscaledTime - _keyboardSeen > KeyboardClosingSeconds) Back();
            else (_root.focusController?.focusedElement as VisualElement)?.Blur();
        }

        public void Back()
        {
            VisualElement top = _root.Query("dialog").Last();
            if (top != null && top.ClassListContains(RequiredDialog)) Quit();
            else if (top != null) top.RemoveFromHierarchy();
            else _screen.OnBack();
        }

        public bool Save() => _store.Save(Data);

        /// <summary>Applies preferences everywhere at once. Called at launch and after each change.</summary>
        public void ApplySettings()
        {
            GameSettings s = Data.Settings;
            Strings.Language = s.Language;
            Sounds.Enabled = s.Sound;
            Haptics.Enabled = s.Vibration;
            foreach (TableTheme theme in Enum.GetValues(typeof(TableTheme)))
            {
                _root.EnableInClassList("theme-" + theme.ToString().ToLowerInvariant(), theme == s.Theme);
            }
        }

        public void SettingsChanged()
        {
            bool soundOff = !Sounds.Enabled, vibrationOff = !Haptics.Enabled;
            ApplySettings();
            // Let the player hear or feel what they just switched on.
            if (soundOff) Sounds.Play(Sound.Turn);
            if (vibrationOff) Haptics.Nudge();
            Save();
        }

        public void ShowHome() => Show(new HomeScreen(this));

        internal IReadOnlyList<string> RandomNames(int count) => PlayerNames.PickRandom(count, _config.CreateRandom(), PlayerName);

        public void ShowSetup(bool family) => Show(new SetupScreen(this, family));

        public void ShowRules() => Show(new RulesScreen(this));

        public void ShowScore() => ShowScore(ScoreMode.Offline);

        internal void ShowScore(ScoreMode mode) => Show(new ScoreScreen(this, mode));

        public void ShowSettings() => Show(new SettingsScreen(this));

        public void ShowPrivacy() => Show(new PrivacyScreen(this));

        public void ShowIntro() => Show(new IntroScreen(this));

        /// <summary>Opens the setup page, or first offers the unfinished match.</summary>
        public void Play(bool family)
        {
            using GameSession saved = OpenSavedMatch();
            if (saved == null)
            {
                ShowSetup(family);
                return;
            }
            string where = Strings.Get(saved.IsPassAndPlay ? "resumeFamily" : "resumeSolo", saved.Engine.TrickNumber);
            string cost = Strings.Get(!saved.IsPassAndPlay && saved.Engine.IsActive(0) ? "resumeCost" : "resumeEnds");
            Ui.Dialog(this, Strings.Get("resumeTitle"), where + " " + cost, Strings.Get("resumeYes"), "btn-primary", ResumeMatch, Strings.Get("newGame"), () => ShowSetup(family));
        }

        /// <summary>Continues the unfinished match exactly where it stopped.</summary>
        internal void ResumeMatch()
        {
            GameSession session = OpenSavedMatch();
            if (session == null) return;
            _seats = session.Seats;
            _dealer = session.Engine.Settings.DealerSeat;
            _firstSeatIsProfile = FirstSeatIsProfile(_seats);
            ShowMatch(session, Data.Match.PlayedSeconds);
        }

        /// <summary>Null when there is no unfinished match. One that cannot be read is dropped; the score stays.</summary>
        private GameSession OpenSavedMatch()
        {
            SavedMatch saved = Data.Match;
            if (saved == null) return null;
            var log = NewMatchLog();
            // In solo the first seat is the profile, whose name may have changed since.
            bool solo = saved.Seats.Count(s => s.IsHuman) == 1 && saved.Seats[0].IsHuman;
            IReadOnlyList<SeatConfig> seats = solo ? saved.Seats.Skip(1).Prepend(SeatConfig.Human(PlayerName)).ToList() : saved.Seats;
            if (GameSession.TryResume(saved, seats, _config.CreateRandom(), log, out GameSession session)) return session;
            log.Write(LogLevel.WARN, "saved match does not fit the rules, dropped");
            Data.Match = null;
            Save();
            return null;
        }

        /// <summary>Saves the match on screen together with the score. False when no match is on screen.</summary>
        internal bool SaveMatch()
        {
            if (!(_screen is GameScreen game)) return false;
            Data.Match = game.Session.Save((int)game.PlayedTime.TotalSeconds);
            Save();
            return true;
        }

        private UnityLogger NewMatchLog() => new UnityLogger(_config, Guid.NewGuid().ToString("N").Substring(0, 8));

        private bool FirstSeatIsProfile(IReadOnlyList<SeatConfig> seats) => seats[0].IsHuman && seats[0].Name == PlayerName;

        public void StartMatch(IReadOnlyList<SeatConfig> seats)
        {
            using (GameSession unfinished = OpenSavedMatch())
            {
                unfinished?.Leave();
                if (unfinished != null) RecordResult(unfinished);
            }
            _seats = seats;
            _firstSeatIsProfile = FirstSeatIsProfile(seats);
            IRandomSource rng = _config.CreateRandom();
            _dealer = rng.NextNonNegativeBelow(seats.Count);
            StartRound(rng);
        }

        /// <summary>Same players, next dealer clockwise.</summary>
        public void PlayAgain()
        {
            _dealer = (_dealer + 1) % _seats.Count;
            StartRound(_config.CreateRandom());
        }

        /// <summary>Same players and dealer, freshly shuffled.</summary>
        public void Restart() => StartRound(_config.CreateRandom());

        internal void StartRound(IRandomSource rng, IReadOnlyList<SeatConfig> seats = null)
        {
            if (seats != null)
            {
                _seats = seats;
                _dealer = 0;
                _firstSeatIsProfile = false;
            }
            // The default name follows the language, which can change between rounds.
            if (_firstSeatIsProfile) _seats = _seats.Skip(1).Prepend(SeatConfig.Human(PlayerName)).ToList();
            ShowMatch(new GameSession(Data.Settings.ToMatchSettings(_seats.Count, _dealer), _seats, rng, NewMatchLog()), 0);
        }

        private void ShowMatch(GameSession session, int playedSeconds)
        {
            SetSecure(session.IsPassAndPlay);
            Show(new GameScreen(this, session, playedSeconds));
            session.Moved += () => SaveMatch();
            SaveMatch();
        }

        public void FinishMatch(GameSession session, TimeSpan duration)
        {
            RecordResult(session);
            Show(new ResultScreen(this, session.Seats, session.Engine.Result, duration, session.IsPassAndPlay));
        }

        /// <summary>Only solo matches count, towards the offline score. The human always sits in seat 0.</summary>
        internal void RecordResult(GameSession session)
        {
            if (!session.Engine.IsOver) return;
            Data.Match = null;
            if (!session.IsPassAndPlay) Data.Profile.Score(ScoreMode.Offline).Record(session.Engine.Result, 0);
            Save();
        }

        internal static Color Felt(TableTheme theme) => theme switch
        {
            TableTheme.Classic => new Color32(0x1F, 0x5A, 0x3A, 255),
            TableTheme.Midnight => new Color32(0x1B, 0x2A, 0x4A, 255),
            _ => new Color32(0x0D, 0x4A, 0x2E, 255),
        };

        private void Show(AppScreen screen)
        {
            _screen?.Dispose();
            _screen = screen;
            _safe.Clear();
            VisualElement page = screen.Build();
            if (!Data.Settings.ReduceMotion) Ui.FadeIn(page);
            _safe.Add(page);
            if (!(screen is GameScreen)) SetSecure(false);
        }

        /// <summary>Shows a menu or question over the whole screen, system bars included, with its content inside the safe area.</summary>
        internal void AddOverlay(VisualElement overlay)
        {
            if (!Data.Settings.ReduceMotion) Ui.FadeIn(overlay);
            _root.Add(overlay);
            FitOverlay(overlay);
        }

        private void FitOverlay(VisualElement overlay)
        {
            float margin = overlay.ClassListContains("sheet") ? SheetMarginDp : DialogMarginDp;
            overlay.style.paddingTop = _insets.x + margin;
            overlay.style.paddingRight = _insets.y + margin;
            overlay.style.paddingBottom = _insets.z + margin;
            overlay.style.paddingLeft = _insets.w + margin;
        }

        private void FitScreen()
        {
            _lastSafeArea = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != _lastSize) _turned = Time.unscaledTime;
            _lastSize = size;
            if (CaptureTarget != null) return;
            SetLayout(_lastSafeArea.width, _lastSafeArea.height, Screen.dpi);
            SetInsets(new Vector4(Screen.height - _lastSafeArea.yMax, Screen.width - _lastSafeArea.xMax, _lastSafeArea.yMin, _lastSafeArea.xMin) / _panel.scale);
        }

        /// <summary>Rotating only changes styles, never the screen on show, so a match, an open menu and a selection all survive it.</summary>
        internal void SetLayout(float width, float height, float dpi)
        {
            _panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            _panel.scale = ScaleFor(width, height, dpi);
            _root.EnableInClassList("wide", IsWide(width, height));
        }

        private static bool IsWide(float width, float height) => width > height;

        /// <summary>Space in dp taken by system bars and cutouts, in the order top, right, bottom, left.</summary>
        internal void SetInsets(Vector4 insets)
        {
            _insets = insets;
            _safe.style.paddingTop = insets.x;
            _safe.style.paddingRight = insets.y;
            _safe.style.paddingLeft = insets.w;
            FitBottom();
            foreach (VisualElement child in _root.Children())
                if (child.ClassListContains("overlay")) FitOverlay(child);
        }

        /// <summary>Keeps the page above the system bar, or above the keyboard while it is open.</summary>
        private void FitBottom() =>
            _safe.style.paddingBottom = Mathf.Max(_insets.z, _keyboardHeight / _panel.scale);

        /// <summary>Uses real dp, shrunk on very small screens so the layout always has its minimum size, and enlarged to fill tablets.</summary>
        internal static float ScaleFor(float width, float height, float dpi)
        {
            Vector2 minimum = IsWide(width, height) ? WideMinimumDp : PortraitMinimumDp;
            Vector2 content = IsWide(width, height) ? WideContentDp : PortraitContentDp;
            float real = Mathf.Max(1, dpi / BaselineDpi);
            float filling = Mathf.Min(width / content.x, height / content.y);
            return Mathf.Min(Mathf.Max(real, filling), Mathf.Min(width / minimum.x, height / minimum.y));
        }

        /// <summary>Unsupported system languages fall back to English.</summary>
        internal static Language FirstLanguage(SystemLanguage system) =>
            system == SystemLanguage.Hindi ? Language.Hindi : Language.English;

        /// <summary>Keeps shared-phone hands out of screenshots and the Android recent-apps view.</summary>
        private static void SetSecure(bool secure)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            const int flagSecure = 0x2000;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow");
                window.Call(secure ? "addFlags" : "clearFlags", flagSecure);
                activity.Dispose();
            }));
#endif
        }
    }

    /// <summary>One full-screen view.</summary>
    internal abstract class AppScreen : IDisposable
    {
        protected AppScreen(App app) => App = app;

        protected App App { get; }

        public abstract VisualElement Build();

        public virtual void OnBack() => App.ShowHome();

        /// <summary>The app lost focus or was sent to the background.</summary>
        public virtual void OnHidden() { }

        /// <summary>Called every frame with the time since the last one, capped so time in the background is not counted.</summary>
        public virtual void Tick(float seconds) { }

        public virtual void Dispose() { }

        protected static string T(string key, params object[] args) => Strings.Get(key, args);

        /// <summary>The profile's own avatar for seat 0, and a face that suits the name for a bot.</summary>
        protected VisualElement SeatAvatar(IReadOnlyList<SeatConfig> seats, int seat)
        {
            if (seat == 0) return Avatar(App.Data.Profile.Avatar);
            return Avatar(seat, seats[seat].IsHuman ? seat : Portrait.ForBot(seats[seat].Name, seat));
        }

        protected static VisualElement Avatar(int colour) => Avatar(colour, colour);

        private static VisualElement Avatar(int colour, int look)
        {
            VisualElement avatar = Ui.Box("avatar", new Portrait(look));
            avatar.pickingMode = PickingMode.Ignore;
            avatar.style.backgroundColor = App.AvatarColour(colour);
            return avatar;
        }
    }
}
