using Bhabhi.Core.Updates;
using UnityEngine;

namespace Bhabhi.UI
{
    /// <summary>Google Play's update service (StoreUpdate.java). Outside Android there is never an update.</summary>
    internal sealed class PlayStoreUpdate : IStoreUpdate
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private readonly AndroidJavaObject _store;

        public PlayStoreUpdate()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _store = new AndroidJavaObject("com.devinder.bhabhitaash.StoreUpdate", activity);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("update check unavailable: " + e.GetType().Name);
            }
        }

        public StoreState State => (StoreState)(_store?.Call<int>("state") ?? 0);
        public int Priority => _store?.Call<int>("priority") ?? 0;
        public int Version => _store?.Call<int>("version") ?? 0;
        public void Check() => _store?.Call("check");
        public void Start(bool required) => _store?.Call("start", required);
        public void Install() => _store?.Call("install");
#else
        public StoreState State => StoreState.None;
        public int Priority => 0;
        public int Version => 0;
        public void Check() { }
        public void Start(bool required) { }
        public void Install() { }
#endif
    }
}
