using System;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Updates;
using Bhabhi.UI.Screens;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bhabhi.UI
{
    /// <summary>Asks about a newer version on the home screen only, so a match is never interrupted.</summary>
    internal sealed class UpdatePrompts
    {
        private const float SecondsBetweenLooks = 0.5f;
        private const int NewsLines = 4;

        private readonly App _app;
        private readonly IStoreUpdate _store;
        private readonly string _version;
        private float _nextLook;
        private bool _restartPostponed;
        private bool _offerOpen;

        /// <summary>The version of the app that is running; what it brought is shown once after an update.</summary>
        public UpdatePrompts(App app, IStoreUpdate store, string version, bool firstRun)
        {
            _app = app;
            _store = store;
            _version = version;
            if (firstRun) Settings.SeenVersion = version;
            _store.Check();
        }

        private GameSettings Settings => _app.Data.Settings;

        private static int Today => (int)(DateTime.UtcNow - DateTime.UnixEpoch).TotalDays;

        /// <summary>Finds out whether an update finished or was broken off while another app was in front.</summary>
        public void AppReturned() => _store.Check();

        public void Tick()
        {
            if (Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + SecondsBetweenLooks;
            if (!(_app.CurrentScreen is HomeScreen) || !_app.Focused || _app.Root.Q("dialog") != null) return;
            // The offer is gone without a yes: Later, Back, or No in Google Play's own window.
            if (_offerOpen || _store.State == StoreState.Declined) Postpone();
            _offerOpen = false;
            switch (UpdatePolicy.Decide(_store, Settings.PostponedVersion, Settings.PostponedDay, Today))
            {
                case UpdatePrompt.Require:
                    VisualElement required = Ui.Dialog(_app, T("updateNeeded"), T("updateNeededBody"), T("updateNow"), "btn-primary", () => _store.Start(true), null);
                    required.AddToClassList(App.RequiredDialog);
                    break;
                case UpdatePrompt.Offer:
                    _offerOpen = true;
                    Ui.Dialog(_app, T("updateTitle"), T("updateBody"), T("updateNow"), "btn-primary", AcceptOffer, T("later"));
                    break;
                case UpdatePrompt.Restart when !_restartPostponed:
                    _restartPostponed = true;
                    Ui.Dialog(_app, T("updateReady"), T("updateReadyBody"), T("restartNow"), "btn-primary", _store.Install, T("later"));
                    break;
                default:
                    if (Settings.SeenVersion != _version) ShowNews();
                    break;
            }
        }

        private void AcceptOffer()
        {
            _offerOpen = false;
            _store.Start(false);
        }

        private void Postpone()
        {
            if (Settings.PostponedVersion == _store.Version && Settings.PostponedDay == Today) return;
            Settings.PostponedVersion = _store.Version;
            Settings.PostponedDay = Today;
            _app.Save();
        }

        private void ShowNews()
        {
            Settings.SeenVersion = _version;
            _app.Save();
            VisualElement news = Ui.Box("news");
            for (int i = 1; i <= NewsLines; i++) news.Add(Ui.Box("news-line", Ui.Box("news-dot"), Ui.Text(T("news" + i), "body news-text")));
            Ui.Dialog(_app, T("whatsNew"), T("whatsNewBody"), T("gotIt"), "btn-primary", null, null, extra: news);
        }

        private static string T(string key) => Strings.Get(key);
    }
}
